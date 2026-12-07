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
    private EnergyBeamAbility energyBeamAbility;
    private bool wasFiring;
    private float heat01;
    private bool isOverheated;
    private float overheatTimer;

    public event Action OnPrimaryStarted;
    public event Action OnPrimaryStopped;
    public event Action OnOverheated;
    public event Action OnOverheatRecovered;

    public Camera PlayerCamera
    {
        get => playerCamera;
        set => playerCamera = value;
    }

    public bool IsFiring => primaryAbility != null && primaryAbility.IsFiring;
    public bool HasHit => primaryAbility != null && primaryAbility.HasHit;
    public Vector3 LastHitPoint => primaryAbility != null ? primaryAbility.LastHitPoint : Vector3.zero;
    public Vector3 LastEndPoint => primaryAbility != null ? primaryAbility.LastEndPoint : Vector3.zero;
    public float Heat01 => heat01;
    public bool IsOverheated => isOverheated;

    private void Awake()
    {
        inputProvider = GetComponent<IInputProvider>();
        playerHealth = GetComponent<Health>();
        upgradeSystem = GetComponent<UpgradeSystem>();
        primaryAbility = GetComponent<IAbility>();
        energyBeamAbility = GetComponent<EnergyBeamAbility>();

        if (energyBeamAbility != null)
        {
            Transform[] childTransforms = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < childTransforms.Length; i++)
            {
                if (childTransforms[i].name == "RightHandMuzzle")
                {
                    energyBeamAbility.Muzzle = childTransforms[i];
                    break;
                }
            }
        }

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

        bool timeActive = Time.timeScale > 0f;
        EnergyBeamData beamData = energyBeamAbility != null ? energyBeamAbility.Data : null;
        float maxFire = beamData != null ? Mathf.Max(0.1f, beamData.MaxFireSeconds) : 5f;
        float lockSec = beamData != null ? Mathf.Max(0.05f, beamData.OverheatLockSeconds) : 1f;
        float cooldownSec = beamData != null ? Mathf.Max(0.1f, beamData.CooldownSecondsWhenReleased) : 2f;

        if (timeActive && isOverheated)
        {
            overheatTimer -= Time.deltaTime;
            if (overheatTimer <= 0f)
            {
                isOverheated = false;
                overheatTimer = 0f;
                heat01 = 0f;
                OnOverheatRecovered?.Invoke();
            }
        }

        bool canFire = timeActive
            && !isOverheated
            && (playerHealth == null || !playerHealth.IsDead)
            && (upgradeSystem == null || upgradeSystem.CurrentChoices.Count == 0);

        bool held = inputProvider != null && inputProvider.PrimaryFireHeld;
        primaryAbility.TickAbility(held, canFire, Time.deltaTime, playerCamera, transform);

        if (timeActive && !isOverheated)
        {
            if (primaryAbility.IsFiring)
            {
                heat01 += Time.deltaTime / maxFire;
                if (heat01 >= 1f)
                {
                    heat01 = 1f;
                    isOverheated = true;
                    overheatTimer = lockSec;
                    primaryAbility.ForceStop();
                    OnOverheated?.Invoke();
                }
            }
            else if (heat01 > 0f)
            {
                heat01 = Mathf.Max(0f, heat01 - Time.deltaTime / cooldownSec);
            }
        }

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
