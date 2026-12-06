using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WaveConfig", menuName = "DoAn2/Waves/Wave Config")]
public sealed class WaveConfig : ScriptableObject
{
    [SerializeField] private List<WaveDefinition> waves = new List<WaveDefinition>();

    public IReadOnlyList<WaveDefinition> Waves => waves;

    public void SetWaves(List<WaveDefinition> newWaves)
    {
        waves = newWaves ?? new List<WaveDefinition>();
    }
}

[Serializable]
public sealed class WaveDefinition
{
    [SerializeField] private string waveName = "TEST Wave";
    [SerializeField] private List<SpawnGroup> spawnGroups = new List<SpawnGroup>();
    // PROVISIONAL test value; the GDD leaves intermission duration TBD.
    [SerializeField, Min(0f)] private float intermissionSeconds = 5f;
    // PROVISIONAL test value; the GDD leaves difficulty scaling TBD.
    [SerializeField, Min(0.01f)] private float enemyHealthMultiplier = 1f;
    // PROVISIONAL test value; the GDD leaves difficulty scaling TBD.
    [SerializeField, Min(0.01f)] private float enemyDamageMultiplier = 1f;
    // PROVISIONAL test value; the GDD leaves difficulty scaling TBD.
    [SerializeField, Min(0.01f)] private float enemyMoveSpeedMultiplier = 1f;

    public string WaveName => waveName;
    public IReadOnlyList<SpawnGroup> SpawnGroups => spawnGroups;
    public float IntermissionSeconds => intermissionSeconds;
    public float EnemyHealthMultiplier => enemyHealthMultiplier;
    public float EnemyDamageMultiplier => enemyDamageMultiplier;
    public float EnemyMoveSpeedMultiplier => enemyMoveSpeedMultiplier;

    public WaveDefinition()
    {
    }

    public WaveDefinition(
        string waveName,
        List<SpawnGroup> spawnGroups,
        float intermissionSeconds,
        float enemyHealthMultiplier,
        float enemyDamageMultiplier,
        float enemyMoveSpeedMultiplier)
    {
        this.waveName = waveName;
        this.spawnGroups = spawnGroups ?? new List<SpawnGroup>();
        this.intermissionSeconds = Mathf.Max(0f, intermissionSeconds);
        this.enemyHealthMultiplier = Mathf.Max(0.01f, enemyHealthMultiplier);
        this.enemyDamageMultiplier = Mathf.Max(0.01f, enemyDamageMultiplier);
        this.enemyMoveSpeedMultiplier = Mathf.Max(0.01f, enemyMoveSpeedMultiplier);
    }
}

[Serializable]
public sealed class SpawnGroup
{
    [SerializeField] private EnemyController enemyPrefab;
    // PROVISIONAL test value; the GDD leaves spawn counts TBD.
    [SerializeField, Min(0)] private int count = 5;
    // PROVISIONAL test value; the GDD leaves group start delay TBD.
    [SerializeField, Min(0f)] private float startDelay;
    // PROVISIONAL test value; the GDD leaves spawn interval TBD.
    [SerializeField, Min(0f)] private float spawnInterval = 1f;

    public EnemyController EnemyPrefab => enemyPrefab;
    public int Count => count;
    public float StartDelay => startDelay;
    public float SpawnInterval => spawnInterval;

    public SpawnGroup()
    {
    }

    public SpawnGroup(EnemyController enemyPrefab, int count, float startDelay, float spawnInterval)
    {
        this.enemyPrefab = enemyPrefab;
        this.count = Mathf.Max(0, count);
        this.startDelay = Mathf.Max(0f, startDelay);
        this.spawnInterval = Mathf.Max(0f, spawnInterval);
    }
}
