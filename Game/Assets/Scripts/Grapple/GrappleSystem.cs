using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(PlayerMovement))]
public sealed class GrappleSystem : MonoBehaviour
{
    public enum GrappleState { Ready, Flying, Attached, Retracting, Cooldown }

    [System.Serializable]
    private sealed class SwingSettings
    {
        [Header("Hook")]
        [Min(0.5f)] public float maxRange = 40f;
        [Min(0f)] public float hookSpeed = 110f;
        [Min(0f)] public float minFlightTime = 0.06f;
        [Min(0f)] public float retractSpeed = 160f;
        [Header("Swing Tuning")]
        [Tooltip("Gravity multiplier while attached.")][Min(0f)] public float swingGravityMultiplier = 1f;
        [Tooltip("Minimum rope length in meters.")][Min(0.5f)] public float minRopeLength = 3f;
        [Tooltip("Lateral acceleration from A/D in m/s².")][Min(0f)] public float swingLateralAccel = 30f;
        [Tooltip("Forward acceleration from W/S in m/s².")][Min(0f)] public float swingForwardAccel = 15f;
        [Tooltip("Rope shortening speed while Space is held, in m/s.")][Min(0f)] public float reelSpeed = 20f;
        [Tooltip("Additional acceleration toward the hook while reeling, in m/s².")][Min(0f)] public float reelPullAccel = 25f;
        [Tooltip("Air drag per second while swinging.")][Min(0f)] public float swingAirDrag = 0.05f;
        [Tooltip("Maximum swing speed in m/s.")][Min(0f)] public float maxSwingSpeed = 45f;
        [Tooltip("Detach speed multiplier when above the threshold.")][Min(0f)] public float releaseBoost = 1.08f;
        [Tooltip("Minimum speed for detach boost in m/s.")][Min(0f)] public float releaseBoostMinSpeed = 5f;
        [Tooltip("Air control multiplier immediately after release.")][Min(0f)] public float releaseAirControlMultiplier = 0.1f;
        [Tooltip("Duration of reduced air control after release.")][Min(0f)] public float releaseAirControlDuration = 0.4f;
        [Tooltip("Maximum time the rope may stay attached, in seconds.")][Min(0f)] public float maxAttachSeconds = 20f;
        [Tooltip("Cooldown between grapple attempts, in seconds.")][Min(0f)] public float grappleCooldown = 0.25f;
        [Header("Camera")]
        [Min(0f)] public float maxFovBoost = 8f;
        [Min(0f)] public float fovSpeedStart = 0f;
        [Min(0.1f)] public float fovSpeedFull = 45f;
        [Min(0f)] public float cameraEffectSmooth = 5f;
        [Range(0f, 15f)] public float maxCameraRoll = 6f;
        [Header("Rope and feedback")]
        [Min(0.01f)] public float ropeWidth = 0.05f;
        [Min(0f)] public float ropeShootSeconds = 0.1f;
        [Min(0f)] public float missFlickSeconds = 0.16f;
        [Min(0f)] public float missFlickDegrees = 12f;
        [Min(0f)] public float handAimSmooth = 14f;
        [Min(0f)] public float releaseWhooshSpeed = 1f;
    }

    [SerializeField] private SwingSettings swing = new SwingSettings();
    [SerializeField] private Transform muzzle;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip attachClip;
    [SerializeField] private AudioClip releaseClip;
    [SerializeField] private AudioClip swingWhooshClip;
    private IInputProvider input;
    private PlayerMovement movement;
    private GrappleState state;
    private Vector3 anchorPoint, anchorNormal = Vector3.up, hookPosition, fireOrigin;
    private Collider anchorCollider;
    private float ropeLength, cooldownRemaining, attachedTime, jumpBlockUntil, flightElapsed, flightDuration, releaseAirControlRemaining, missElapsed;
    private bool validAimTarget, missConsumed, targetHit, wasMiss;
    private bool hasStoredTarget;
    private bool debugOverlay;
    private float grappleBufferRemaining;
    private string lastAttachFailureReason = "None";
    private float baseFov, cameraRoll;

    public Camera PlayerCamera { get => playerCamera; set => playerCamera = value; }
    public Transform Muzzle { get => muzzle; set => muzzle = value; }
    public event System.Action OnGrappleFired;
    public event System.Action OnGrappleEnded;
    public event System.Action OnGrappleMissed;
    public GrappleState State => state;
    public float CooldownRemaining => state == GrappleState.Cooldown || state == GrappleState.Retracting ? Mathf.Max(0f, cooldownRemaining) : 0f;
    public float CooldownDuration => swing.grappleCooldown;
    public bool IsPulling => IsAttached && input != null && input.PullHeld;
    public Vector3 AnchorPoint => anchorPoint;
    public Collider AnchorCollider => anchorCollider;
    public Vector3 AnchorNormal => anchorNormal;
    public bool HasStoredTarget => hasStoredTarget;
    public bool HasValidAimTarget => validAimTarget;
    public float RopeLength => ropeLength;
    public float CurrentDistance => Vector3.Distance(transform.position + GetPivotOffset(), anchorPoint);
    public float TangentialSpeed => IsAttached ? Vector3.ProjectOnPlane(movement.Velocity, (transform.position + GetPivotOffset() - anchorPoint).normalized).magnitude : 0f;
    public float RadialSpeed => IsAttached ? Vector3.Dot(movement.Velocity, (transform.position + GetPivotOffset() - anchorPoint).normalized) : 0f;
    public float PlayerSpeed => movement != null ? movement.Velocity.magnitude : 0f;
    public float AnchorHeight => anchorPoint.y - transform.position.y;
    public bool IsAttached => state == GrappleState.Attached;
    public bool DebugOverlay { get => debugOverlay; set => debugOverlay = value; }
    public Vector3 HookPosition => hookPosition;
    public Vector3 HookDirection => state == GrappleState.Attached ? anchorNormal : (hookPosition - fireOrigin).normalized;
    public float HookDistance => Vector3.Distance(RopeStartPoint, hookPosition);
    public float FlightEtaMs => state == GrappleState.Flying ? Mathf.Max(0f, flightDuration - flightElapsed) * 1000f : 0f;
    public string FailureStatus => wasMiss ? "Miss" : lastAttachFailureReason;
    public float InwardSpeed => IsAttached ? Mathf.Max(0f, Vector3.Dot(movement.Velocity, (anchorPoint - (transform.position + GetPivotOffset())).normalized)) : 0f;
    public float PullInput => input != null ? Mathf.Clamp(input.Move.x, -1f, 1f) : 0f;
    public float PullDirectionAngle { get; private set; }
    public Vector3 PullDirection { get; private set; }
    public float RopeDrawProgress => 1f;
    public float MissFlick => swing.missFlickSeconds <= 0f ? 0f : Mathf.Clamp01(1f - missElapsed / swing.missFlickSeconds);
    public float RopeWidth => swing.ropeWidth;
    public float MissFlickDegrees => swing.missFlickDegrees;
    public float MaxSpeed => swing.maxSwingSpeed;
    public string LastAttachFailureReason => lastAttachFailureReason;
    public Vector3 RopeStartPoint
    {
        get
        {
            return muzzle != null ? muzzle.position : transform.position;
        }
    }

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>(); input = GetComponent<IInputProvider>();
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        if (muzzle == null) muzzle = FindChildTransform("LeftMuzzle");
        if (muzzle == null) muzzle = FindChildTransform("LeftHandMuzzle");
        if (muzzle != null && muzzle.name == "LeftHandMuzzle") muzzle.name = "LeftMuzzle";
        if (muzzle != null)
        {
            Transform slot = muzzle.parent;
            Transform handMesh = slot != null ? slot.Find("LeftHand") : null;
            if (handMesh != null && muzzle.parent != handMesh)
            {
                muzzle.SetParent(handMesh, false);
                muzzle.localPosition = new Vector3(0f, 0.02f, 0.14f);
            }
        }
        if (playerCamera != null) baseFov = playerCamera.fieldOfView;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (input == null || movement == null || playerCamera == null) enabled = false;
    }

    private void Update()
    {
        float unscaledDt = Time.unscaledDeltaTime;
        if (state == GrappleState.Cooldown || state == GrappleState.Retracting)
        {
            cooldownRemaining -= unscaledDt;
            if (cooldownRemaining <= 0f) { cooldownRemaining = 0f; if (state == GrappleState.Cooldown) state = GrappleState.Ready; }
        }
        if (Time.timeScale <= 0f) return;
        float dt = Time.deltaTime;
        if (input.GrapplePressed) grappleBufferRemaining = 0.15f;
        else grappleBufferRemaining = Mathf.Max(0f, grappleBufferRemaining - unscaledDt);
        if (!input.GrappleHeld) missConsumed = false;
        validAimTarget = FindHookTarget(out RaycastHit aimHit);
        if (releaseAirControlRemaining > 0f)
        {
            releaseAirControlRemaining = Mathf.Max(0f, releaseAirControlRemaining - dt);
            if (releaseAirControlRemaining <= 0f) movement.SetAirControlMultiplier(1f);
        }
        if (missElapsed > 0f) missElapsed = Mathf.Max(0f, missElapsed - dt);

        if (state == GrappleState.Ready && (input.GrappleHeld || grappleBufferRemaining > 0f) && !missConsumed)
        {
            grappleBufferRemaining = 0f;
            FireHook(validAimTarget, aimHit);
        }
        else if (state == GrappleState.Flying)
        {
            if (!input.GrappleHeld) BeginRetract();
            else StepFlight(dt);
        }
        else if (state == GrappleState.Attached) { if (!input.GrappleHeld) Detach(); else StepSwing(dt); }
        else if (state == GrappleState.Retracting) StepRetract(dt);
        UpdateCameraEffects(dt);
    }

    private void FixedUpdate()
    {
        // Rope is visual only; terrain may pass through it.
    }

    private void StepSwing(float dt)
    {
        attachedTime += dt;
        if (attachedTime >= swing.maxAttachSeconds) { Detach(); return; }
        Vector3 velocity = movement.Velocity;
        Vector2 axis = input.Move;
        Transform cam = playerCamera.transform;
        int substeps = Mathf.Clamp(Mathf.CeilToInt(dt / (1f / 120f)), 1, 8);
        float step = dt / substeps;
        PullDirection = Vector3.zero; PullDirectionAngle = 0f;
        for (int i = 0; i < substeps; i++)
        {
            Vector3 pivot = transform.position + GetPivotOffset();
            Vector3 fromHook = pivot - anchorPoint;
            float distance = fromHook.magnitude;
            Vector3 n = distance > 0.0001f ? fromHook / distance : Vector3.up;
            velocity += Physics.gravity * swing.swingGravityMultiplier * step;

            Vector3 lateral = Vector3.ProjectOnPlane(cam.right * axis.x, n);
            if (lateral.sqrMagnitude > 0.0001f) velocity += lateral.normalized * swing.swingLateralAccel * step;
            Vector3 forward = Vector3.ProjectOnPlane(cam.forward * axis.y, n);
            if (forward.sqrMagnitude > 0.0001f) velocity += forward.normalized * swing.swingForwardAccel * step;

            if (input.PullHeld)
            {
                ropeLength = Mathf.Max(swing.minRopeLength, ropeLength - swing.reelSpeed * step);
                Vector3 towardHook = -n;
                velocity += towardHook * swing.reelPullAccel * step;
                PullDirection = towardHook;
                PullDirectionAngle = 0f;
            }

            velocity *= Mathf.Max(0f, 1f - swing.swingAirDrag * step);
            velocity = Vector3.ClampMagnitude(velocity, swing.maxSwingSpeed);
            pivot += velocity * step;
            Vector3 radial = pivot - anchorPoint;
            if (radial.magnitude > ropeLength)
            {
                Vector3 constraintNormal = radial.normalized;
                float outward = Vector3.Dot(velocity, constraintNormal);
                if (outward > 0f) velocity -= constraintNormal * outward;
                pivot = anchorPoint + constraintNormal * ropeLength;
            }
            movement.Velocity = velocity;
            movement.MoveSwing(pivot - (transform.position + GetPivotOffset()));
            velocity = movement.Velocity;

            Vector3 actualRadial = transform.position + GetPivotOffset() - anchorPoint;
            float actualDistance = actualRadial.magnitude;
            if (actualDistance > ropeLength && actualDistance > 0.0001f)
            {
                Vector3 normal = actualRadial / actualDistance;
                float outward = Vector3.Dot(velocity, normal);
                if (outward > 0f) velocity -= normal * outward;
                Vector3 corrected = anchorPoint + normal * ropeLength;
                movement.MoveSwing(corrected - (transform.position + GetPivotOffset()));
                velocity = movement.Velocity;
            }
        }
        movement.Velocity = Vector3.ClampMagnitude(velocity, swing.maxSwingSpeed);
        if (swingWhooshClip != null && audioSource != null && movement.Velocity.magnitude > 12f && !audioSource.isPlaying)
            audioSource.PlayOneShot(swingWhooshClip, Mathf.Clamp01(movement.Velocity.magnitude / 45f));
    }
    private bool FindHookTarget(out RaycastHit chosen)
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out chosen, swing.maxRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && IsValidSurface(chosen.collider)) return true;
        if (Physics.SphereCast(ray, 0.3f, out chosen, swing.maxRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && IsValidSurface(chosen.collider) && Vector3.Distance(chosen.point, ray.GetPoint(chosen.distance)) <= 0.5f) return true;
        chosen = default; return false;
    }

    private void FireHook(bool hit, RaycastHit result)
    {
        wasMiss = !hit; targetHit = hit; missConsumed = !hit; hasStoredTarget = true;
        if (!hit) missElapsed = swing.missFlickSeconds;
        fireOrigin = RopeStartPoint; hookPosition = fireOrigin;
        if (hit) { anchorPoint = result.point; anchorNormal = result.normal; anchorCollider = result.collider; }
        else { anchorPoint = playerCamera.transform.position + playerCamera.transform.forward * swing.maxRange; anchorNormal = -playerCamera.transform.forward; anchorCollider = null; lastAttachFailureReason = "Miss"; }
        float distance = Vector3.Distance(fireOrigin, anchorPoint);
        flightDuration = Mathf.Max(swing.minFlightTime, distance / Mathf.Max(0.01f, swing.hookSpeed)); flightElapsed = 0f;
        state = GrappleState.Flying;
        OnGrappleFired?.Invoke();
        if (!hit) OnGrappleMissed?.Invoke();
    }

    private void StepFlight(float dt)
    {
        flightElapsed += dt;
        float t = Mathf.Clamp01(flightElapsed / flightDuration);
        hookPosition = Vector3.Lerp(fireOrigin, anchorPoint, t);
        if (t < 1f) return;
        hookPosition = anchorPoint;
        if (targetHit && input.GrappleHeld) Attach(anchorPoint, anchorNormal);
        else BeginRetract();
    }

    private void BeginRetract()
    {
        if (state == GrappleState.Attached) { Detach(); return; }
        if (state != GrappleState.Flying) return;
        state = GrappleState.Retracting; StartCooldown();
    }

    private void StepRetract(float dt)
    {
        Vector3 hand = RopeStartPoint;
        hookPosition = Vector3.MoveTowards(hookPosition, hand, swing.retractSpeed * dt);
        if ((hookPosition - hand).sqrMagnitude < 0.0025f) { hookPosition = hand; state = cooldownRemaining > 0f ? GrappleState.Cooldown : GrappleState.Ready; }
    }

    private bool IsValidSurface(Collider c) => c != null && !c.isTrigger && c.transform != transform && !c.transform.IsChildOf(transform) && c.attachedRigidbody == null && c.GetComponentInParent<Health>() == null && c.GetComponentInParent<EnemyController>() == null && c.GetComponentInParent<ExpOrb>() == null && c.GetComponentInParent<TargetDummy>() == null && c.gameObject.isStatic;

    private void Attach(Vector3 point, Vector3 normal)
    {
        anchorPoint = point; anchorNormal = normal;
        Vector3 pivot = transform.position + GetPivotOffset();
        ropeLength = Mathf.Max(swing.minRopeLength, Vector3.Distance(pivot, anchorPoint));
        movement.SetExternalControl(true);
        movement.SuppressGroundResponse(0.25f);
        lastAttachFailureReason = "None";
        attachedTime = 0f; jumpBlockUntil = Time.unscaledTime + 0.25f; state = GrappleState.Attached;
        hookPosition = anchorPoint;
        if (attachClip != null && audioSource != null) audioSource.PlayOneShot(attachClip);
    }

    private void Detach(bool applyBoost = true)
    {
        if (state != GrappleState.Attached) { BeginRetract(); return; }
        Vector3 velocity = movement.Velocity;
        if (applyBoost && velocity.magnitude > swing.releaseBoostMinSpeed)
            velocity *= swing.releaseBoost;
        movement.Velocity = velocity;
        movement.SetExternalControl(false);
        releaseAirControlRemaining = swing.releaseAirControlDuration;
        movement.SetAirControlMultiplier(swing.releaseAirControlMultiplier);
        movement.SuppressGroundResponse(swing.releaseAirControlDuration);
        state = GrappleState.Retracting; cooldownRemaining = swing.grappleCooldown; jumpBlockUntil = Time.unscaledTime + 0.25f;
        if (releaseClip != null && audioSource != null) audioSource.PlayOneShot(releaseClip, swing.releaseWhooshSpeed);
        OnGrappleEnded?.Invoke();
    }

    private void StartCooldown() { cooldownRemaining = swing.grappleCooldown; if (state != GrappleState.Retracting) state = cooldownRemaining > 0f ? GrappleState.Cooldown : GrappleState.Ready; }
    public bool ShouldSuppressJump => IsAttached || Time.unscaledTime < jumpBlockUntil;

    private void UpdateCameraEffects(float dt)
    {
        float speed = movement.Velocity.magnitude;
        float targetFov = baseFov + (IsAttached ? swing.maxFovBoost * Mathf.InverseLerp(swing.fovSpeedStart, swing.fovSpeedFull, speed) : 0f);
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-swing.cameraEffectSmooth * dt));
        Vector3 right = Vector3.ProjectOnPlane(playerCamera.transform.right, Vector3.up).normalized;
        float targetRoll = state == GrappleState.Attached ? Mathf.Clamp(Vector3.Dot(movement.Velocity.normalized, right) * swing.maxCameraRoll, -swing.maxCameraRoll, swing.maxCameraRoll) : 0f;
        cameraRoll = Mathf.Lerp(cameraRoll, targetRoll, 1f - Mathf.Exp(-swing.cameraEffectSmooth * dt));
        Vector3 euler = playerCamera.transform.localEulerAngles;
        playerCamera.transform.localRotation = Quaternion.Euler(euler.x, euler.y, -cameraRoll);
    }

    private void LateUpdate() { }

    private Vector3 GetPivotOffset() => Vector3.up * (movement.Controller != null ? movement.Controller.height * 0.5f : 1f);
    private void ResetToReady() { if (state == GrappleState.Attached) { movement?.SetExternalControl(false); StartCooldown(); } else state = GrappleState.Ready; }
    public void ResetForRespawn()
    {
        movement?.SetExternalControl(false);
        movement?.SetAirDragMultiplier(1f);
        movement?.SetAirControlMultiplier(1f);
        releaseAirControlRemaining = 0f;
        grappleBufferRemaining = 0f;
        missConsumed = false;
        if (state == GrappleState.Attached) StartCooldown(); else state = cooldownRemaining > 0f ? GrappleState.Cooldown : GrappleState.Ready;
        lastAttachFailureReason = "Respawn reset";
    }
    private void OnDisable() { ResetForRespawn(); }
    private Transform FindChildTransform(string childName) { Transform[] children = GetComponentsInChildren<Transform>(true); for (int i = 0; i < children.Length; i++) if (children[i].name == childName) return children[i]; return null; }
    private void OnDrawGizmosSelected() { if (state == GrappleState.Attached) { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(anchorPoint, ropeLength); } }
    private void OnGUI()
    {
        if (!debugOverlay || movement == null) return;
        GUI.Box(new Rect(10f, 10f, 250f, 118f), "Swing Debug (F3)");
        GUI.Label(new Rect(20f, 34f, 230f, 18f), $"Speed: {movement.Velocity.magnitude:F1} m/s");
        GUI.Label(new Rect(20f, 52f, 230f, 18f), $"Rope: {ropeLength:F1} m | Distance: {CurrentDistance:F1} m");
        GUI.Label(new Rect(20f, 70f, 230f, 18f), $"Swinging: {(IsAttached ? "Yes" : "No")}");
        GUI.Label(new Rect(20f, 88f, 230f, 18f), $"Tangential: {TangentialSpeed:F1} | Radial: {RadialSpeed:F1} m/s");
    }
}
