using UnityEngine;

[RequireComponent(typeof(Health))]
public sealed class EnemyExpDrop : MonoBehaviour
{
    // PROVISIONAL test value; the GDD leaves EXP values TBD.
    [SerializeField] private float enemyExpReward = 10f;
    [SerializeField] private ExpOrb expOrbPrefab;

    private Health health;

    public ExpOrb ExpOrbPrefab
    {
        get => expOrbPrefab;
        set => expOrbPrefab = value;
    }

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
    }

    private void HandleDied(DamageInfo _)
    {
        SpawnOrb();
    }

    private void SpawnOrb()
    {
        if (expOrbPrefab == null)
        {
            return;
        }

        ExpOrb orb = Instantiate(expOrbPrefab, transform.position, Quaternion.identity);
        orb.SetExpAmount(enemyExpReward);
    }
}
