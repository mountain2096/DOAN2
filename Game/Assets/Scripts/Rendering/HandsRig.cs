using UnityEngine;

/// <summary>
/// First-person foreground hands rig (V3). Holds swappable LeftHandSlot and RightHandSlot
/// transforms with provisional idle bob, look sway, and minimal grapple recoil hooks.
/// </summary>
[DefaultExecutionOrder(50)]
public sealed class HandsRig : MonoBehaviour
{
    [Header("Slots")]
    [SerializeField] private Transform leftHandSlot;
    [SerializeField] private Transform rightHandSlot;

    // PROVISIONAL offsets/scales, tuned for the 640x360 first-person view.
    [Header("Slot Offsets (PROVISIONAL)")]
    [SerializeField] private Vector3 leftSlotOffset = new Vector3(-0.33f, -0.17f, 0.8f);
    [SerializeField] private Vector3 leftSlotRotation = new Vector3(0f, 22f, -8f);
    [SerializeField] private Vector3 leftSlotScale = new Vector3(2.8f, 2.8f, 2.8f);
    [SerializeField] private Vector3 rightSlotOffset = new Vector3(0.33f, -0.17f, 0.8f);
    [SerializeField] private Vector3 rightSlotRotation = new Vector3(0f, -22f, 8f);
    [SerializeField] private Vector3 rightSlotScale = new Vector3(2.8f, 2.8f, 2.8f);

    [Header("Idle Bob (PROVISIONAL)")]
    [SerializeField] private float bobAmplitude = 0.005f;
    [SerializeField] private float bobSpeed = 2.2f;

    [Header("Look Sway (PROVISIONAL)")]
    [SerializeField] private float swayAmount = 0.0012f;
    [SerializeField] private float maxSwayOffset = 0.015f;
    [SerializeField] private float swaySmoothSpeed = 12f;

    [Header("Grapple Recoil (PROVISIONAL)")]
    [SerializeField] private Vector3 grappleRecoilOffset = new Vector3(0f, -0.008f, -0.025f);
    [SerializeField] private float grappleRecoilDuration = 0.08f;
    [SerializeField] private float grappleAimSmooth = 14f;

    [Header("Beam Firing Feedback (PROVISIONAL)")]
    [SerializeField] private Vector3 beamRecoilOffset = new Vector3(0f, 0f, -0.018f);
    [SerializeField] private float beamShakeAmplitude = 0.004f;
    [SerializeField] private float beamShakeSpeed = 35f;

    private IInputProvider inputProvider;
    private AbilitySystem abilitySystem;
    private GrappleSystem grappleSystem;
    private float bobPhase;
    private Vector3 currentSway;
    private Vector3 currentLeftRecoil;
    private float grappleRecoilRemaining;
    private bool isPrimaryFiring;
    private bool isOverheated;
    private float overheatFeedbackTimer;
    private bool isVisible = true;
    private Renderer[] rightHandRenderers;
    private MaterialPropertyBlock veinPropertyBlock;
    private Color firingGlowColor;
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    public Transform LeftHandSlot
    {
        get => leftHandSlot;
        set => leftHandSlot = value;
    }

    public Transform RightHandSlot
    {
        get => rightHandSlot;
        set => rightHandSlot = value;
    }

    public bool IsVisible => isVisible;

    private void Awake()
    {
        inputProvider = GetComponentInParent<IInputProvider>();
        abilitySystem = GetComponentInParent<AbilitySystem>();
        grappleSystem = GetComponentInParent<GrappleSystem>();
        veinPropertyBlock = new MaterialPropertyBlock();
        ColorUtility.TryParseHtmlString("#C8FFF4", out firingGlowColor);
        if (rightHandSlot != null)
        {
            rightHandRenderers = rightHandSlot.GetComponentsInChildren<Renderer>(true);
        }
        ApplyBaseTransforms();
    }

    private void OnEnable()
    {
        if (abilitySystem != null)
        {
            abilitySystem.OnPrimaryStarted += HandlePrimaryStarted;
            abilitySystem.OnPrimaryStopped += HandlePrimaryStopped;
            abilitySystem.OnOverheated += HandleOverheated;
            abilitySystem.OnOverheatRecovered += HandleOverheatRecovered;
            isPrimaryFiring = abilitySystem.IsFiring;
        }
        if (grappleSystem != null)
        {
            grappleSystem.OnGrappleFired += OnGrappleFired;
            grappleSystem.OnGrappleEnded += OnGrappleEnded;
            grappleSystem.OnGrappleMissed += OnGrappleMissed;
        }
    }

    private void OnDisable()
    {
        if (abilitySystem != null)
        {
            abilitySystem.OnPrimaryStarted -= HandlePrimaryStarted;
            abilitySystem.OnPrimaryStopped -= HandlePrimaryStopped;
            abilitySystem.OnOverheated -= HandleOverheated;
            abilitySystem.OnOverheatRecovered -= HandleOverheatRecovered;
        }
        isPrimaryFiring = false;
        isOverheated = false;
        SetRightHandGlow(false);
        if (grappleSystem != null)
        {
            grappleSystem.OnGrappleFired -= OnGrappleFired;
            grappleSystem.OnGrappleEnded -= OnGrappleEnded;
            grappleSystem.OnGrappleMissed -= OnGrappleMissed;
        }
    }

    private void HandlePrimaryStarted()
    {
        isPrimaryFiring = true;
        SetRightHandGlow(true);
    }

    private void HandlePrimaryStopped()
    {
        isPrimaryFiring = false;
        SetRightHandGlow(false);
    }

    private void HandleOverheated()
    {
        isOverheated = true;
        isPrimaryFiring = false;
        overheatFeedbackTimer = 0.35f;
        SetRightHandGlow(false);
    }

    private void HandleOverheatRecovered()
    {
        isOverheated = false;
    }

    private void SetRightHandGlow(bool active)
    {
        if (rightHandRenderers == null || veinPropertyBlock == null)
        {
            return;
        }

        if (active)
        {
            veinPropertyBlock.SetColor(EmissionColorId, firingGlowColor);
        }
        else
        {
            veinPropertyBlock.Clear();
        }

        for (int i = 0; i < rightHandRenderers.Length; i++)
        {
            if (rightHandRenderers[i] != null)
            {
                rightHandRenderers[i].SetPropertyBlock(veinPropertyBlock);
            }
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        float dt = Time.deltaTime;
        bobPhase += dt * bobSpeed;
        float bobY = Mathf.Sin(bobPhase) * bobAmplitude;
        float bobX = Mathf.Cos(bobPhase * 0.5f) * (bobAmplitude * 0.5f);

        Vector2 look = inputProvider != null ? inputProvider.Look : Vector2.zero;
        Vector3 targetSway = new Vector3(
            Mathf.Clamp(-look.x * swayAmount, -maxSwayOffset, maxSwayOffset),
            Mathf.Clamp(-look.y * swayAmount, -maxSwayOffset, maxSwayOffset),
            0f);

        float swayLerp = 1f - Mathf.Exp(-swaySmoothSpeed * dt);
        currentSway = Vector3.Lerp(currentSway, targetSway, swayLerp);

        grappleRecoilRemaining = Mathf.Max(0f, grappleRecoilRemaining - dt);
        currentLeftRecoil = grappleRecoilDuration <= 0f ? Vector3.zero : grappleRecoilOffset * (grappleRecoilRemaining / grappleRecoilDuration);

        Vector3 sharedOffset = new Vector3(bobX, bobY, 0f) + currentSway;

        if (leftHandSlot != null)
        {
            leftHandSlot.localPosition = leftSlotOffset + sharedOffset + currentLeftRecoil;
            Quaternion leftRotation = Quaternion.Euler(leftSlotRotation);
            if (grappleSystem != null && grappleSystem.IsHookAttached(true))
            {
                Vector3 localAim = leftHandSlot.parent != null ? leftHandSlot.parent.InverseTransformDirection(grappleSystem.GetHookPoint(true) - leftHandSlot.position) : grappleSystem.GetHookPoint(true) - leftHandSlot.position;
                Quaternion aim = Quaternion.LookRotation(localAim.normalized, Vector3.up);
                leftRotation = Quaternion.Slerp(leftRotation, aim, 1f - Mathf.Exp(-grappleAimSmooth * dt));
            }
            else if (grappleSystem != null && grappleSystem.LeftMissFlick > 0f)
            {
                float flick = grappleSystem.MissFlickDegrees * grappleSystem.LeftMissFlick;
                leftRotation *= Quaternion.Euler(-flick, -flick * 0.67f, 0f);
            }
            leftHandSlot.localRotation = leftRotation;
            leftHandSlot.localScale = leftSlotScale;
        }

        if (rightHandSlot != null)
        {
            Vector3 rightFiringOffset = Vector3.zero;
            if (isPrimaryFiring)
            {
                float shakeX = Mathf.Sin(Time.time * beamShakeSpeed) * beamShakeAmplitude;
                float shakeY = Mathf.Cos(Time.time * (beamShakeSpeed * 1.3f)) * beamShakeAmplitude;
                rightFiringOffset = beamRecoilOffset + new Vector3(shakeX, shakeY, 0f);
            }
            else if (overheatFeedbackTimer > 0f)
            {
                overheatFeedbackTimer -= dt;
                float shakeX = Mathf.Sin(Time.time * (beamShakeSpeed * 1.4f)) * (beamShakeAmplitude * 1.5f);
                float shakeY = Mathf.Cos(Time.time * (beamShakeSpeed * 1.7f)) * (beamShakeAmplitude * 1.5f);
                rightFiringOffset = new Vector3(shakeX, shakeY, -0.01f);
            }

            rightHandSlot.localPosition = rightSlotOffset + sharedOffset + rightFiringOffset;
            Quaternion rightRotation = Quaternion.Euler(rightSlotRotation);
            if (grappleSystem != null && grappleSystem.IsHookAttached(false))
            {
                Vector3 localAim = rightHandSlot.parent != null ? rightHandSlot.parent.InverseTransformDirection(grappleSystem.GetHookPoint(false) - rightHandSlot.position) : grappleSystem.GetHookPoint(false) - rightHandSlot.position;
                rightRotation = Quaternion.Slerp(rightRotation, Quaternion.LookRotation(localAim.normalized, Vector3.up), 1f - Mathf.Exp(-grappleAimSmooth * dt));
            }
            else if (grappleSystem != null && grappleSystem.RightMissFlick > 0f)
            {
                float flick = grappleSystem.MissFlickDegrees * grappleSystem.RightMissFlick;
                rightRotation *= Quaternion.Euler(-flick, -flick * 0.67f, 0f);
            }
            rightHandSlot.localRotation = rightRotation;
            rightHandSlot.localScale = rightSlotScale;
        }
    }

    public void SetVisible(bool visible)
    {
        isVisible = visible;
        if (leftHandSlot != null)
        {
            leftHandSlot.gameObject.SetActive(visible);
        }
        if (rightHandSlot != null)
        {
            rightHandSlot.gameObject.SetActive(visible);
        }
    }

    // Minimal feedback hooks for GrappleSystem (not wired until GrappleSystem exposes events).
    public void OnGrappleFired()
    {
        grappleRecoilRemaining = grappleRecoilDuration;
        currentLeftRecoil = grappleRecoilOffset;
    }

    public void OnGrappleEnded()
    {
        grappleRecoilRemaining = grappleRecoilDuration * 0.5f;
    }

    private void OnGrappleMissed()
    {
        grappleRecoilRemaining = grappleRecoilDuration * 0.35f;
    }

    private void ApplyBaseTransforms()
    {
        if (leftHandSlot != null)
        {
            leftHandSlot.localPosition = leftSlotOffset;
            leftHandSlot.localRotation = Quaternion.Euler(leftSlotRotation);
            leftHandSlot.localScale = leftSlotScale;
        }

        if (rightHandSlot != null)
        {
            rightHandSlot.localPosition = rightSlotOffset;
            rightHandSlot.localRotation = Quaternion.Euler(rightSlotRotation);
            rightHandSlot.localScale = rightSlotScale;
        }
    }
}
