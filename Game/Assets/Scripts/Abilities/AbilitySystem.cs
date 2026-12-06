using System;
using UnityEngine;

/// <summary>
/// Drives the player's equipped primary ability from IInputProvider and exposes read-only state/events.
/// </summary>
public sealed class AbilitySystem : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;

    private IInputProvider inputProvider;
    private Health playerHealth;
    private UpgradeSystem upgradeSystem;
    private IAbility primaryAbility;
    private bool wasFiring;

    public event Action OnPrimaryStarted;
    public event Action OnPrimaryStopped;

    public Camera PlayerCamera
    {
        get => playerCamera;
        set => playerCamera = value;
    }

    public bool IsFiring => primaryAbility != null && primaryAbility.IsFiring;
    public bool HasHit => primaryAbility != null && primaryAbility.HasHit;
    public Vector3 LastHitPoint => primaryAbility != null ? primaryAbility.LastHitPoint : Vector3.zero;
    public Vector3 LastEndPoint => primaryAbility != null ? primaryAbility.LastEndPoint : Vector3.zero;

    private void Awake()
    {
        inputProvider = GetComponent<IInputProvider>();
        playerHealth = GetComponent<Health>();
        upgradeSystem = GetComponent<UpgradeSystem>();
        primaryAbility = GetComponent<IAbility>();

        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }
    }

    private void OnDisable()
    {
        if (primaryAbility != null)
        {
            primaryAbility.ForceStop();
        }

        if (wasFiring)
        {
            wasFiring = false;
            OnPrimaryStopped?.Invoke();
        }
    }

    private void Update()
    {
        if (primaryAbility == null)
        {
            return;
        }

        bool canFire = Time.timeScale > 0f
            && (playerHealth == null || !playerHealth.IsDead)
            && (upgradeSystem == null || upgradeSystem.CurrentChoices.Count == 0);

        bool held = inputProvider != null && inputProvider.PrimaryFireHeld;
        primaryAbility.TickAbility(held, canFire, Time.deltaTime, playerCamera, transform);

        bool isFiringNow = primaryAbility.IsFiring;
        if (isFiringNow && !wasFiring)
        {
            wasFiring = true;
            OnPrimaryStarted?.Invoke();
        }
        else if (!isFiringNow && wasFiring)
        {
            wasFiring = false;
            OnPrimaryStopped?.Invoke();
        }
    }
}
