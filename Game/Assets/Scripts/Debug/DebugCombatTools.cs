using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Throwaway debug tool for Milestone 3; uses Input System devices directly.
// Do NOT ship this as a gameplay skill or input pattern.
[RequireComponent(typeof(Health))]
public sealed class DebugCombatTools : MonoBehaviour
{
    // PROVISIONAL test value; the GDD leaves damage values TBD.
    [SerializeField] private float debugDamage = 10f;
    // PROVISIONAL test value; hitscan range for debug F key.
    [SerializeField] private float debugRange = 50f;
    // PROVISIONAL test value; spawn ring radius for debug T key.
    [SerializeField] private float spawnRadius = 15f;
    // PROVISIONAL test value; EXP granted by debug G key.
    [SerializeField] private float debugExp = 15f;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private WaveManager waveManager;

    private Health playerHealth;
    private ExperienceSystem playerExp;
    private LevelSystem playerLevel;
    private string lastDamageSummary = "None";

    public Camera PlayerCamera
    {
        get => playerCamera;
        set => playerCamera = value;
    }

    public GameObject EnemyPrefab
    {
        get => enemyPrefab;
        set => enemyPrefab = value;
    }

    private void Awake()
    {
        playerHealth = GetComponent<Health>();
        playerExp = GetComponent<ExperienceSystem>();
        playerLevel = GetComponent<LevelSystem>();
        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }
        if (waveManager == null)
        {
            waveManager = FindFirstObjectByType<WaveManager>();
        }
    }

    private void OnEnable()
    {
        playerHealth.OnDamaged += HandlePlayerDamaged;
        playerHealth.OnDied += HandlePlayerDied;
    }

    private void OnDisable()
    {
        playerHealth.OnDamaged -= HandlePlayerDamaged;
        playerHealth.OnDied -= HandlePlayerDied;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.fKey.wasPressedThisFrame)
        {
            FireDebugHitscan();
        }

        if (keyboard.hKey.wasPressedThisFrame)
        {
            playerHealth.TakeDamage(new DamageInfo(debugDamage, gameObject));
        }

        if (keyboard.tKey.wasPressedThisFrame)
        {
            SpawnEnemyOnRing();
        }

        if (keyboard.gKey.wasPressedThisFrame && playerExp != null)
        {
            playerExp.AddExp(debugExp);
        }

        if (keyboard.nKey.wasPressedThisFrame && waveManager != null)
        {
            waveManager.DebugSkipOrStart();
        }

        if (keyboard.kKey.wasPressedThisFrame && waveManager != null)
        {
            waveManager.DebugKillActiveWaveEnemies();
        }
    }

    private void FireDebugHitscan()
    {
        if (playerCamera == null)
        {
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, debugRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            Health targetHealth = hit.collider.GetComponentInParent<Health>();
            if (targetHealth != null)
            {
                targetHealth.TakeDamage(new DamageInfo(debugDamage, gameObject));
            }
            return;
        }
    }

    private void SpawnEnemyOnRing()
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning("DebugCombatTools: enemyPrefab is not assigned.", this);
            return;
        }

        float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * spawnRadius;
        Vector3 spawnPos = new Vector3(transform.position.x + offset.x, 1f, transform.position.z + offset.z);
        Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
    }

    private void HandlePlayerDamaged(DamageInfo info, float currentHealth)
    {
        string sourceName = info.source != null ? info.source.name : "Unknown";
        lastDamageSummary = $"{info.amount} from {sourceName} -> HP {currentHealth:0.##}";
    }

    private void HandlePlayerDied(DamageInfo info)
    {
        string sourceName = info.source != null ? info.source.name : "Unknown";
        lastDamageSummary = $"DIED ({info.amount} from {sourceName})";
        Debug.Log($"Player died! Killed by {sourceName}.", this);
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(10f, 10f, 410f, 138f), "Debug Combat (PROVISIONAL)");
        GUI.Label(new Rect(20f, 32f, 390f, 20f), $"Player HP: {playerHealth.CurrentHealth:0.##} / {playerHealth.MaxHealth:0.##} (Dead: {playerHealth.IsDead})");
        GUI.Label(new Rect(20f, 52f, 390f, 20f), $"Last Damage: {lastDamageSummary}");

        string levelText = playerLevel != null && playerExp != null
            ? $"Level: {playerLevel.Level}  |  EXP: {playerExp.CurrentExp:0.##} / {playerLevel.ExpToNext:0.##}"
            : "Level/EXP: N/A";
        GUI.Label(new Rect(20f, 72f, 390f, 20f), levelText);

        string waveText = "Wave: N/A";
        if (waveManager != null)
        {
            int waveNumber = waveManager.CurrentWaveIndex >= 0 ? waveManager.CurrentWaveIndex + 1 : 0;
            string intermissionText = waveManager.State == WaveState.Intermission
                ? $"  |  Next: {waveManager.IntermissionRemaining:0.0}s"
                : string.Empty;
            waveText = $"Wave: {waveManager.State} ({waveNumber}/{waveManager.TotalWaves})  |  Alive: {waveManager.AliveEnemyCount}  |  Left: {waveManager.RemainingToSpawnCount}{intermissionText}";
        }
        GUI.Label(new Rect(20f, 92f, 390f, 20f), waveText);
        GUI.Label(new Rect(20f, 112f, 390f, 20f), "Keys: [F] Hitscan  [H] Self-Dmg  [T] Enemy  [G] +EXP  [N] Skip  [K] Kill Wave");
    }
}
