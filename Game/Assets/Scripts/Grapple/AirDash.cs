using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(GasTank))]
public sealed class AirDash : MonoBehaviour
{
    [Header("Forward Gas Burst")]
    [SerializeField] private bool dashEnabled = true;
    [SerializeField] private Key dashKey = Key.Space;
    [Min(0.05f)][SerializeField] private float doubleTapWindow = 1f;
    [Min(0f)][SerializeField] private float dashSpeed = 38f;
    [Min(0f)][SerializeField] private float dashImpulse = 14f;
    [Min(0f)][SerializeField] private float maxDashSpeed = 50f;
    [Range(0f, 1f)][SerializeField] private float dashKeepSideways = 0.3f;
    [Min(0f)][SerializeField] private float dashDuration = 0.25f;
    [Min(0f)][SerializeField] private float dashGravityScale = 0.2f;

    [Header("Back Burst")]
    [SerializeField] private bool enableBackBurst = true;
    [SerializeField] private Key backDashKey = Key.S;
    [Min(0.05f)][SerializeField] private float backDoubleTapWindow = 0.3f;
    [SerializeField] private bool backUseAimPitch;
    [Min(0f)][SerializeField] private float backDashSpeed = 32f;
    [Min(0f)][SerializeField] private float backDashImpulse = 12f;
    [Min(0f)][SerializeField] private float maxBackDashSpeed = 45f;
    [Range(0f, 1f)][SerializeField] private float backDashKeepSideways = 0.3f;
    [Min(0f)][SerializeField] private float backDashDuration = 0.2f;
    [Min(0f)][SerializeField] private float backDashGravityScale = 0.3f;
    [Min(0f)][SerializeField] private float backDashGasCost = 20f;
    [SerializeField] private AudioClip backDashHiss;

    [Header("Shared Burst")]
    [Min(0f)][SerializeField] private float gravityRestoreDuration = 0.2f;
    [Min(0f)][SerializeField] private float dashCooldown = 0.4f;
    [Min(0f)][SerializeField] private float dashGasCost = 25f;
    [SerializeField] private bool dashRaisesCap = true;
    [SerializeField] private AudioClip dashHiss;
    [SerializeField] private float dashFovKick = 8f;
    [SerializeField] private float backDashFovKick = 5f;
    [SerializeField] private float dashShakeAmount = 0.08f;
    [SerializeField] private float dashShakeDuration = 0.12f;

    private PlayerMovement movement;
    private GrappleSystem grapple;
    private GasTank gasTank;
    private Camera playerCamera;
    private AudioSource audioSource;
    private ParticleSystem dashParticles;
    private bool dashParticlesReady;
    private Material runtimeMaterial;
    private ParticleSystem.EmitParams dashEmit;
    private float lastForwardTapTime = -10f;
    private float lastBackTapTime = -10f;
    private float cooldownRemaining;
    private float dashRemaining;
    private float gravityRestoreRemaining;
    private float activeMaxSpeed;
    private bool forwardTapPending;
    private bool backTapPending;
    private bool dashActive;
    private bool activeBackBurst;
    private bool consumeJumpThisFrame;
    private bool suppressPullThisFrame;
    private float fovKick;
    private float fovVelocity;

    public event System.Action OnDashTriggered;
    public float GasCost => dashGasCost;
    public bool IsEnabled => enabled && dashEnabled;
    public bool BackBurstEnabled => enabled && enableBackBurst;
    public float CooldownRemaining => cooldownRemaining;
    public bool IsDashing => dashActive;
    public bool IsBackBursting => dashActive && activeBackBurst;
    public bool DoubleTapPending => forwardTapPending;
    public bool BackDoubleTapPending => backTapPending;
    public bool ConsumeJumpThisFrame => consumeJumpThisFrame;
    public bool SuppressPullThisFrame => suppressPullThisFrame;
    public float FovKick => fovKick;
    public string DebugStatus =>
        $"FWD {(!IsEnabled ? "OFF" : IsDashing && !activeBackBurst ? "ACTIVE" : cooldownRemaining > 0f ? "COOLDOWN" : "READY")} tap {(forwardTapPending ? "WAIT" : "OFF")} | BACK {(!BackBurstEnabled ? "OFF" : IsBackBursting ? "ACTIVE" : cooldownRemaining > 0f ? "COOLDOWN" : "READY")} tap {(backTapPending ? "WAIT" : "OFF")} cd {cooldownRemaining:0.00}s gas {gasTank?.Gas:0}/{gasTank?.MaxGas:0}";

    private void Reset()
    {
        dashKey = Key.Space;
        backDashKey = Key.S;
    }

    private void OnValidate()
    {
        if (dashKey == Key.None) dashKey = Key.Space;
        if (backDashKey == Key.None) backDashKey = Key.S;
    }

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        gasTank = GetComponent<GasTank>();
        if (gasTank == null) gasTank = gameObject.AddComponent<GasTank>();
        grapple = GetComponent<GrappleSystem>();
        playerCamera = grapple != null && grapple.PlayerCamera != null ? grapple.PlayerCamera : GetComponentInChildren<Camera>();
        audioSource = GetComponent<AudioSource>();
        InitializeParticles();
    }

    private void OnDisable()
    {
        movement?.SetGravityScale(1f);
        forwardTapPending = false;
        backTapPending = false;
        dashActive = false;
        gravityRestoreRemaining = 0f;
        fovKick = 0f;
        if (dashParticles != null) dashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        consumeJumpThisFrame = false;
        suppressPullThisFrame = false;
        cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);

        bool forwardPressed = InputKeys.WasPressedThisFrame(dashKey);
        bool backPressed = InputKeys.WasPressedThisFrame(backDashKey);
        if (forwardPressed)
        {
            backTapPending = false;
            float now = Time.unscaledTime;
            if (forwardTapPending && now - lastForwardTapTime <= doubleTapWindow)
            {
                forwardTapPending = false;
                bool dashed = dashEnabled && TryBurst(playerCamera != null ? playerCamera.transform.forward : Vector3.zero,
                    dashSpeed, dashImpulse, maxDashSpeed, dashKeepSideways, dashDuration, dashGravityScale,
                    dashGasCost, dashFovKick, dashHiss, false);
                consumeJumpThisFrame = dashed;
                suppressPullThisFrame = dashed;
            }
            else
            {
                forwardTapPending = true;
                lastForwardTapTime = now;
            }
        }

        if (backPressed)
        {
            forwardTapPending = false;
            float now = Time.unscaledTime;
            if (backTapPending && now - lastBackTapTime <= backDoubleTapWindow)
            {
                backTapPending = false;
                if (enableBackBurst && playerCamera != null)
                {
                    Vector3 direction = -playerCamera.transform.forward;
                    if (!backUseAimPitch) direction = Vector3.ProjectOnPlane(direction, Vector3.up);
                    TryBurst(direction, backDashSpeed, backDashImpulse, maxBackDashSpeed, backDashKeepSideways,
                        backDashDuration, backDashGravityScale, backDashGasCost, backDashFovKick, backDashHiss, true);
                }
            }
            else
            {
                backTapPending = true;
                lastBackTapTime = now;
            }
        }

        float unscaledNow = Time.unscaledTime;
        if (forwardTapPending && unscaledNow - lastForwardTapTime > doubleTapWindow) forwardTapPending = false;
        if (backTapPending && unscaledNow - lastBackTapTime > backDoubleTapWindow) backTapPending = false;

        if (dashActive)
        {
            dashRemaining -= dt;
            if (dashRemaining <= 0f)
            {
                dashActive = false;
                gravityRestoreRemaining = Mathf.Max(0f, gravityRestoreDuration);
            }
        }
        if (gravityRestoreRemaining > 0f)
        {
            gravityRestoreRemaining = Mathf.Max(0f, gravityRestoreRemaining - dt);
            float t = gravityRestoreDuration > 0f ? 1f - gravityRestoreRemaining / gravityRestoreDuration : 1f;
            movement.SetGravityScale(Mathf.Lerp(activeGravityScale, 1f, Mathf.SmoothStep(0f, 1f, t)));
        }
        else if (!dashActive) movement?.SetGravityScale(1f);
        fovKick = Mathf.SmoothDamp(fovKick, 0f, ref fovVelocity, 0.3f, Mathf.Infinity, dt);
    }

    private float activeGravityScale = 1f;

    private bool TryBurst(Vector3 direction, float speed, float impulse, float maxSpeed, float keepSideways,
        float duration, float gravityScale, float gasCost, float fovAmount, AudioClip hiss, bool backBurst)
    {
        if (gasTank == null || !gasTank.CanSpend(gasCost) || cooldownRemaining > 0f || movement == null || playerCamera == null) return false;
        if (direction.sqrMagnitude < 0.0001f) return false;
        direction.Normalize();

        Vector3 velocity = movement.Velocity;
        float alongSpeed = Vector3.Dot(velocity, direction);
        Vector3 sideways = Vector3.ProjectOnPlane(velocity, direction) * keepSideways;
        float newAlongSpeed = Mathf.Max(speed, alongSpeed + impulse);
        newAlongSpeed = Mathf.Min(newAlongSpeed, Mathf.Max(maxSpeed, alongSpeed));
        if (!gasTank.Spend(gasCost)) return false;

        movement.Velocity = direction * newAlongSpeed + sideways;
        OnDashTriggered?.Invoke();
        cooldownRemaining = dashCooldown;
        dashActive = true;
        activeBackBurst = backBurst;
        activeMaxSpeed = maxSpeed;
        dashRemaining = duration;
        gravityRestoreRemaining = 0f;
        activeGravityScale = gravityScale;
        movement.SetGravityScale(gravityScale);
        fovKick = fovAmount;
        if (grapple != null) grapple.AddDashCameraShake(dashShakeAmount, dashShakeDuration);
        EmitDashParticles(direction, Mathf.Max(speed, newAlongSpeed), backBurst);
        if (hiss != null && audioSource != null) audioSource.PlayOneShot(hiss);
        return true;
    }

    public float ActiveSpeedCap(float normalCap) => dashRaisesCap && dashActive
        ? Mathf.Max(Mathf.Max(normalCap, activeMaxSpeed), movement != null ? movement.Velocity.magnitude : 0f)
        : normalCap;

    public void ResetForRespawn()
    {
        gasTank?.ResetGas();
        cooldownRemaining = 0f;
        dashActive = false;
        activeBackBurst = false;
        dashRemaining = 0f;
        gravityRestoreRemaining = 0f;
        forwardTapPending = false;
        backTapPending = false;
        movement?.SetGravityScale(1f);
    }

    private void InitializeParticles()
    {
        if (playerCamera == null) return;
        GameObject go = new GameObject("AirDashStreakBurst");
        go.transform.SetParent(playerCamera.transform, false);
        dashParticles = go.AddComponent<ParticleSystem>();
        var main = dashParticles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 30;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.02f);
        var emission = dashParticles.emission;
        emission.enabled = false;
        var renderer = dashParticles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 8f;
        renderer.velocityScale = 0.05f;
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            runtimeMaterial = new Material(shader);
            runtimeMaterial.name = "Runtime Dash Streaks (URP Safe)";
            runtimeMaterial.color = new Color(0.85f, 0.92f, 1f, 0.25f);
            renderer.material = runtimeMaterial;
            dashParticlesReady = true;
        }
        else renderer.enabled = false;
        var colorLife = dashParticles.colorOverLifetime;
        colorLife.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(.85f,.92f,1f),1f) }, new[] { new GradientAlphaKey(0f,0f), new GradientAlphaKey(1f,.2f), new GradientAlphaKey(0f,1f) });
        colorLife.color = new ParticleSystem.MinMaxGradient(gradient);
    }

    private void EmitDashParticles(Vector3 direction, float speed, bool backBurst)
    {
        if (dashParticles == null || !dashParticlesReady) return;
        if (!dashParticles.isPlaying) dashParticles.Play();
        if (!backBurst)
        {
            Vector3 forwardCenter = transform.position + Vector3.up * 1.1f - direction * 0.35f;
            for (int i = 0; i < 30; i++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                float radius = Random.Range(1.2f, 2.8f);
                float depth = Random.Range(0f, 2.5f);
                Vector3 offset = (playerCamera.transform.right * Mathf.Cos(angle) + playerCamera.transform.up * Mathf.Sin(angle)) * radius;
                dashEmit.position = forwardCenter + offset + playerCamera.transform.forward * depth;
                dashEmit.velocity = -direction * speed;
                dashEmit.startSize = Random.Range(.01f, .02f);
                dashParticles.Emit(dashEmit, 1);
            }
            return;
        }

        Vector3 aim = playerCamera.transform.forward;
        Vector3 center = transform.position + Vector3.up * 1.1f + aim * 0.35f;
        for (int i = 0; i < 30; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float radius = Random.Range(0.08f, 0.3f);
            Vector3 offset = (playerCamera.transform.right * Mathf.Cos(angle) + playerCamera.transform.up * Mathf.Sin(angle)) * radius;
            dashEmit.position = center + offset;
            dashEmit.velocity = aim * speed * 0.15f;
            dashEmit.startSize = Random.Range(.01f, .02f);
            dashParticles.Emit(dashEmit, 1);
        }
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
    }
}
