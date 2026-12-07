using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum WaveState
{
    Idle,
    Active,
    Intermission,
    Finished
}

public sealed class WaveManager : MonoBehaviour
{
    [SerializeField] private WaveConfig waveConfig;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Health playerHealth;
    [SerializeField] private Transform[] spawnPoints = Array.Empty<Transform>();

    // PROVISIONAL test value; auto-start behavior is for prototype testing.
    [SerializeField] private bool autoStart = true;
    // PROVISIONAL test value; initial delay before wave 1 begins.
    [SerializeField, Min(0f)] private float startDelay = 3f;
    // PROVISIONAL test value; caps concurrent alive wave enemies for playability and performance (GDD 13.3).
    [SerializeField, Min(1)] private int maxAliveEnemies = 15;
    // PROVISIONAL test value; inner radius of spawn ring around player.
    [SerializeField, Min(0.5f)] private float minSpawnDistance = 12f;
    // PROVISIONAL test value; outer radius of spawn ring around player.
    [SerializeField, Min(1f)] private float maxSpawnDistance = 20f;
    // PROVISIONAL test value; obstacle overlap check radius around candidate spawn point.
    [SerializeField, Min(0.1f)] private float spawnOverlapRadius = 0.6f;
    // PROVISIONAL test value; max attempts to find a valid spawn point per spawn tick.
    [SerializeField, Min(1)] private int maxSpawnPositionAttempts = 8;
    // PROVISIONAL test value; raycast height above player Y to find ground.
    [SerializeField, Min(1f)] private float spawnRaycastHeight = 15f;
    // PROVISIONAL test value; raycast max distance downward.
    [SerializeField, Min(2f)] private float spawnRaycastDistance = 40f;
    // PROVISIONAL test value; vertical offset above ground hit point.
    [SerializeField, Min(0f)] private float spawnGroundOffset = 1f;
    private bool useCustomSpawnDistanceBand;
    // PROVISIONAL test value; minimum seconds between repeated spawn-failure warnings.
    [SerializeField, Min(0.5f)] private float spawnWarningThrottleSeconds = 3f;

    private sealed class GroupRuntime
    {
        public SpawnGroup Group;
        public int SpawnedCount;
        public float NextSpawnTime;
    }

    private sealed class TrackedEnemy
    {
        public EnemyController Enemy;
        public Health Health;
        public Action<DamageInfo> DiedHandler;
    }

    private readonly List<GroupRuntime> activeGroups = new List<GroupRuntime>();
    private readonly List<TrackedEnemy> aliveEnemies = new List<TrackedEnemy>();

    private WaveState state = WaveState.Idle;
    private int currentWaveIndex = -1;
    private float startDelayTimer;
    private float waveElapsedTime;
    private float intermissionRemaining;
    private float lastSpawnWarningTime = float.NegativeInfinity;
    private bool loggedPlayerDead;

    public WaveState State => state;
    public int CurrentWaveIndex => currentWaveIndex;
    public int TotalWaves => waveConfig != null && waveConfig.Waves != null ? waveConfig.Waves.Count : 0;
    public int AliveEnemyCount => aliveEnemies.Count;
    public float IntermissionRemaining => state == WaveState.Intermission ? Mathf.Max(0f, intermissionRemaining) : 0f;

    public int RemainingToSpawnCount
    {
        get
        {
            if (state != WaveState.Active)
            {
                return 0;
            }

            int remaining = 0;
            for (int i = 0; i < activeGroups.Count; i++)
            {
                GroupRuntime runtime = activeGroups[i];
                remaining += Mathf.Max(0, runtime.Group.Count - runtime.SpawnedCount);
            }
            return remaining;
        }
    }

    public event Action<int> OnWaveStarted;
    public event Action<int> OnWaveCleared;
    public event Action<int, float> OnIntermissionStarted;
    public event Action OnAllWavesFinished;

    public void Configure(WaveConfig config, Transform player, Health health = null)
    {
        waveConfig = config;
        playerTransform = player;
        playerHealth = health != null ? health : (player != null ? player.GetComponent<Health>() : null);
    }

    public void SetSpawnDistanceBand(float minimum, float maximum)
    {
        minSpawnDistance = Mathf.Max(0.5f, minimum);
        maxSpawnDistance = Mathf.Max(minSpawnDistance, maximum);
        useCustomSpawnDistanceBand = true;
    }

    public void SetSpawnPoints(Transform[] points)
    {
        spawnPoints = points ?? Array.Empty<Transform>();
    }

    private void Awake()
    {
        if (playerTransform == null)
        {
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }

        if (playerHealth == null && playerTransform != null)
        {
            playerHealth = playerTransform.GetComponent<Health>();
        }

        startDelayTimer = startDelay;
    }

    private void OnDestroy()
    {
        ClearTrackedEnemies();
    }

    private void Update()
    {
        if (playerHealth != null && playerHealth.IsDead)
        {
            if (!loggedPlayerDead)
            {
                loggedPlayerDead = true;
                Debug.Log("WaveManager: Player is dead; pausing wave spawning and progression.", this);
            }
            return;
        }

        if (state == WaveState.Idle)
        {
            if (autoStart)
            {
                startDelayTimer -= Time.deltaTime;
                if (startDelayTimer <= 0f)
                {
                    StartNextWaveOrFinish();
                }
            }
            return;
        }

        if (state == WaveState.Active)
        {
            UpdateActiveWave();
            return;
        }

        if (state == WaveState.Intermission)
        {
            intermissionRemaining -= Time.deltaTime;
            if (intermissionRemaining <= 0f)
            {
                StartNextWaveOrFinish();
            }
        }
    }

    public void DebugSkipOrStart()
    {
        if (state == WaveState.Idle)
        {
            StartNextWaveOrFinish();
        }
        else if (state == WaveState.Intermission)
        {
            intermissionRemaining = 0f;
            StartNextWaveOrFinish();
        }
    }

    public void DebugKillActiveWaveEnemies()
    {
        if (state != WaveState.Active)
        {
            return;
        }

        for (int i = aliveEnemies.Count - 1; i >= 0; i--)
        {
            TrackedEnemy tracked = aliveEnemies[i];
            if (tracked.Health != null && !tracked.Health.IsDead)
            {
                tracked.Health.TakeDamage(new DamageInfo(tracked.Health.MaxHealth + 1f, gameObject));
            }
            else if (tracked.Enemy != null)
            {
                Destroy(tracked.Enemy.gameObject);
                RemoveTrackedEnemyAt(i);
            }
            else
            {
                RemoveTrackedEnemyAt(i);
            }
        }
    }

    private void StartNextWaveOrFinish()
    {
        int nextIndex = currentWaveIndex + 1;
        if (waveConfig == null || waveConfig.Waves == null || nextIndex >= waveConfig.Waves.Count)
        {
            state = WaveState.Finished;
            OnAllWavesFinished?.Invoke();
            Debug.Log("WaveManager: All waves finished.", this);
            return;
        }

        currentWaveIndex = nextIndex;
        WaveDefinition wave = waveConfig.Waves[currentWaveIndex];
        activeGroups.Clear();
        waveElapsedTime = 0f;

        if (wave.SpawnGroups != null)
        {
            for (int i = 0; i < wave.SpawnGroups.Count; i++)
            {
                SpawnGroup group = wave.SpawnGroups[i];
                if (group == null || group.Count <= 0 || group.EnemyPrefab == null)
                {
                    continue;
                }

                activeGroups.Add(new GroupRuntime
                {
                    Group = group,
                    SpawnedCount = 0,
                    NextSpawnTime = group.StartDelay
                });
            }
        }

        state = WaveState.Active;
        OnWaveStarted?.Invoke(currentWaveIndex);
    }

    private void UpdateActiveWave()
    {
        PruneDestroyedEnemies();
        waveElapsedTime += Time.deltaTime;

        WaveDefinition wave = waveConfig.Waves[currentWaveIndex];
        bool allGroupsFinished = true;

        for (int i = 0; i < activeGroups.Count; i++)
        {
            GroupRuntime runtime = activeGroups[i];
            if (runtime.SpawnedCount >= runtime.Group.Count)
            {
                continue;
            }

            allGroupsFinished = false;

            if (waveElapsedTime < runtime.NextSpawnTime)
            {
                continue;
            }

            if (aliveEnemies.Count >= maxAliveEnemies)
            {
                continue;
            }

            if (TryFindSpawnPosition(out Vector3 spawnPos))
            {
                SpawnEnemy(runtime.Group.EnemyPrefab, spawnPos, wave);
                runtime.SpawnedCount++;
                runtime.NextSpawnTime = waveElapsedTime + runtime.Group.SpawnInterval;
            }
            else if (Time.time - lastSpawnWarningTime >= spawnWarningThrottleSeconds)
            {
                lastSpawnWarningTime = Time.time;
                Debug.LogWarning("WaveManager: Could not find a valid spawn position; retrying on next tick.", this);
            }
        }

        if (allGroupsFinished && aliveEnemies.Count == 0)
        {
            OnWaveCleared?.Invoke(currentWaveIndex);
            intermissionRemaining = wave.IntermissionSeconds;
            if (currentWaveIndex + 1 >= TotalWaves)
            {
                StartNextWaveOrFinish();
            }
            else
            {
                state = WaveState.Intermission;
                OnIntermissionStarted?.Invoke(currentWaveIndex, intermissionRemaining);
            }
        }
    }

    // Single spawn entry point so object pooling can replace Instantiate later.
    private EnemyController SpawnEnemy(EnemyController prefab, Vector3 position, WaveDefinition wave)
    {
        EnemyController enemy = Instantiate(prefab, position, Quaternion.identity);
        enemy.ApplyScaling(wave.EnemyHealthMultiplier, wave.EnemyDamageMultiplier, wave.EnemyMoveSpeedMultiplier);
        TrackEnemy(enemy);
        return enemy;
    }

    private void TrackEnemy(EnemyController enemy)
    {
        Health health = enemy.GetComponent<Health>();
        TrackedEnemy tracked = new TrackedEnemy
        {
            Enemy = enemy,
            Health = health
        };

        if (health != null)
        {
            tracked.DiedHandler = _ => HandleTrackedEnemyDied(tracked);
            health.OnDied += tracked.DiedHandler;
        }

        aliveEnemies.Add(tracked);
    }

    private void HandleTrackedEnemyDied(TrackedEnemy tracked)
    {
        int index = aliveEnemies.IndexOf(tracked);
        if (index >= 0)
        {
            RemoveTrackedEnemyAt(index);
        }
    }

    private void PruneDestroyedEnemies()
    {
        for (int i = aliveEnemies.Count - 1; i >= 0; i--)
        {
            TrackedEnemy tracked = aliveEnemies[i];
            if (tracked.Enemy == null || (tracked.Health != null && tracked.Health.IsDead))
            {
                RemoveTrackedEnemyAt(i);
            }
        }
    }

    private void RemoveTrackedEnemyAt(int index)
    {
        TrackedEnemy tracked = aliveEnemies[index];
        if (tracked.Health != null && tracked.DiedHandler != null)
        {
            tracked.Health.OnDied -= tracked.DiedHandler;
        }
        aliveEnemies.RemoveAt(index);
    }

    private void ClearTrackedEnemies()
    {
        for (int i = aliveEnemies.Count - 1; i >= 0; i--)
        {
            RemoveTrackedEnemyAt(i);
        }
    }

    private bool TryFindSpawnPosition(out Vector3 position)
    {
        if (playerTransform == null)
        {
            position = Vector3.zero;
            return false;
        }

        bool hasNavMesh = NavMesh.CalculateTriangulation().vertices.Length > 0;
        if (hasNavMesh && spawnPoints != null && spawnPoints.Length > 0)
        {
            for (int attempt = 0; attempt < maxSpawnPositionAttempts; attempt++)
            {
                Transform spawn = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)];
                if (spawn == null || !NavMesh.SamplePosition(spawn.position, out NavMeshHit spawnHit, 12f, NavMesh.AllAreas)) continue;
                Vector3 spawnCandidate = spawnHit.position + Vector3.up * spawnGroundOffset;
                if (Physics.CheckSphere(spawnCandidate, spawnOverlapRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                position = spawnCandidate;
                return true;
            }
        }
        float minDist = hasNavMesh && !useCustomSpawnDistanceBand ? 25f : Mathf.Min(minSpawnDistance, maxSpawnDistance);
        float maxDist = hasNavMesh && !useCustomSpawnDistanceBand ? 45f : Mathf.Max(minSpawnDistance, maxSpawnDistance);

        for (int attempt = 0; attempt < maxSpawnPositionAttempts; attempt++)
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float distance = UnityEngine.Random.Range(minDist, maxDist);
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            Vector3 candidate;
            if (hasNavMesh)
            {
                Vector3 query = playerTransform.position + offset;
                float sampleRadius = useCustomSpawnDistanceBand ? 16f : 120f;
                if (!NavMesh.SamplePosition(query, out NavMeshHit navHit, sampleRadius, NavMesh.AllAreas)) continue;
                candidate = navHit.position + Vector3.up * spawnGroundOffset;
                float playerDistance = Vector3.Distance(candidate, playerTransform.position);
                if (!useCustomSpawnDistanceBand && (candidate.y > 13f || Mathf.Abs(candidate.x) > 66f || Mathf.Abs(candidate.z) > 66f)) continue;
                if (playerDistance < minDist || playerDistance > maxDist) continue;
            }
            else
            {
                Vector3 rayOrigin = new Vector3(playerTransform.position.x + offset.x,
                    playerTransform.position.y + spawnRaycastHeight, playerTransform.position.z + offset.z);
                if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, spawnRaycastDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                candidate = hit.point + Vector3.up * spawnGroundOffset;
            }
            if (Physics.CheckSphere(candidate, spawnOverlapRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            position = candidate;
            return true;
        }

        position = Vector3.zero;
        return false;
    }
}
