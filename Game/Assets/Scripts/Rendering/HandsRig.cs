using UnityEngine;

/// <summary>
/// First-person foreground hands rig (V3). Holds swappable LeftHandSlot and RightHandSlot
/// transforms with provisional idle bob, look sway, and minimal grapple recoil hooks.
/// </summary>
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
    [SerializeField] private Vector3 grappleRecoilOffset = new Vector3(0f, -0.015f, -0.04f);
    [SerializeField] private float grappleRecoilReturnSpeed = 10f;

    private IInputProvider inputProvider;
    private float bobPhase;
    private Vector3 currentSway;
    private Vector3 currentLeftRecoil;
    private bool isVisible = true;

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
        ApplyBaseTransforms();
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

        float recoilLerp = 1f - Mathf.Exp(-grappleRecoilReturnSpeed * dt);
        currentLeftRecoil = Vector3.Lerp(currentLeftRecoil, Vector3.zero, recoilLerp);

        Vector3 sharedOffset = new Vector3(bobX, bobY, 0f) + currentSway;

        if (leftHandSlot != null)
        {
            leftHandSlot.localPosition = leftSlotOffset + sharedOffset + currentLeftRecoil;
            leftHandSlot.localRotation = Quaternion.Euler(leftSlotRotation);
            leftHandSlot.localScale = leftSlotScale;
        }

        if (rightHandSlot != null)
        {
            rightHandSlot.localPosition = rightSlotOffset + sharedOffset;
            rightHandSlot.localRotation = Quaternion.Euler(rightSlotRotation);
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
        currentLeftRecoil = grappleRecoilOffset;
    }

    public void OnGrappleEnded()
    {
        currentLeftRecoil = grappleRecoilOffset * 0.5f;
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
