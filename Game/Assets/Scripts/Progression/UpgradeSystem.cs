using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LevelSystem))]
public sealed class UpgradeSystem : MonoBehaviour
{
    [SerializeField] private List<UpgradeData> upgradePool = new List<UpgradeData>();
    // PROVISIONAL test value; GDD 9.2 leaves pause-on-level-up TBD.
    [SerializeField] private bool pauseOnLevelUp = true;

    private LevelSystem levelSystem;
    private IInputProvider inputProvider;
    private Health playerHealth;
    private PlayerMovement playerMovement;

    private int pendingLevelUps;
    private readonly List<UpgradeData> currentChoices = new List<UpgradeData>(3);
    private readonly Dictionary<UpgradeData, int> takenCounts = new Dictionary<UpgradeData, int>();
    private bool isPausedByUpgrade;
    private float previousTimeScale = 1f;

    public IReadOnlyDictionary<UpgradeData, int> TakenCounts => takenCounts;
    public IReadOnlyList<UpgradeData> CurrentChoices => currentChoices;
    public event Action<IReadOnlyList<UpgradeData>> OnChoicesChanged;

    public void SetUpgradePool(List<UpgradeData> pool)
    {
        upgradePool = pool ?? new List<UpgradeData>();
    }

    private void Awake()
    {
        levelSystem = GetComponent<LevelSystem>();
        inputProvider = GetComponent<IInputProvider>();
        playerHealth = GetComponent<Health>();
        playerMovement = GetComponent<PlayerMovement>();
    }

    private void OnEnable()
    {
        levelSystem.OnLevelUp += HandleLevelUp;
    }

    private void OnDisable()
    {
        levelSystem.OnLevelUp -= HandleLevelUp;
        RestoreTimeScale();
    }

    private void OnDestroy()
    {
        RestoreTimeScale();
    }

    private void Update()
    {
        if (currentChoices.Count == 0 || inputProvider == null)
        {
            return;
        }

        int choice = inputProvider.UpgradeChoice;
        if (choice >= 1 && choice <= currentChoices.Count)
        {
            ApplyUpgrade(currentChoices[choice - 1]);
            currentChoices.Clear();
            OnChoicesChanged?.Invoke(currentChoices);
            pendingLevelUps = Mathf.Max(0, pendingLevelUps - 1);

            if (pendingLevelUps > 0)
            {
                PresentNextChoice();
            }
            else
            {
                RestoreTimeScale();
            }
        }
    }

    private void HandleLevelUp(int _)
    {
        pendingLevelUps++;
        if (currentChoices.Count == 0)
        {
            PresentNextChoice();
        }
    }

    private void PresentNextChoice()
    {
        currentChoices.Clear();

        if (upgradePool == null || upgradePool.Count == 0)
        {
            pendingLevelUps = 0;
            RestoreTimeScale();
            OnChoicesChanged?.Invoke(currentChoices);
            return;
        }

        List<UpgradeData> candidates = new List<UpgradeData>();
        foreach (UpgradeData item in upgradePool)
        {
            if (item != null && !candidates.Contains(item))
            {
                candidates.Add(item);
            }
        }

        int count = Mathf.Min(3, candidates.Count);
        for (int i = 0; i < count; i++)
        {
            int index = UnityEngine.Random.Range(i, candidates.Count);
            (candidates[i], candidates[index]) = (candidates[index], candidates[i]);
            currentChoices.Add(candidates[i]);
        }

        if (currentChoices.Count == 0)
        {
            pendingLevelUps = 0;
            RestoreTimeScale();
            OnChoicesChanged?.Invoke(currentChoices);
            return;
        }

        if (pauseOnLevelUp && !isPausedByUpgrade)
        {
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            isPausedByUpgrade = true;
        }

        OnChoicesChanged?.Invoke(currentChoices);
    }

    private void ApplyUpgrade(UpgradeData upgrade)
    {
        if (upgrade == null)
        {
            return;
        }

        takenCounts.TryGetValue(upgrade, out int count);
        takenCounts[upgrade] = count + 1;

        switch (upgrade.effectType)
        {
            case UpgradeEffectType.AddMaxHealth:
                if (playerHealth != null)
                {
                    playerHealth.AddMaxHealth(upgrade.value);
                }
                break;

            case UpgradeEffectType.MultiplyMoveSpeed:
                if (playerMovement != null)
                {
                    playerMovement.MultiplyMoveSpeed(upgrade.value);
                }
                break;

            case UpgradeEffectType.LogOnly:
                Debug.Log($"[TEST Upgrade] Picked '{upgrade.displayName}' (id: {upgrade.id}, count: {takenCounts[upgrade]}).", this);
                break;
        }
    }

    private void RestoreTimeScale()
    {
        if (!isPausedByUpgrade)
        {
            return;
        }

        Time.timeScale = previousTimeScale;
        isPausedByUpgrade = false;
    }
}
