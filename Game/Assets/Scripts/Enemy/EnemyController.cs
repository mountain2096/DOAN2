using UnityEngine;

[RequireComponent(typeof(Health), typeof(Rigidbody))]
public sealed class EnemyController : MonoBehaviour
{
    // PROVISIONAL test value; the GDD leaves enemy speed TBD.
    [SerializeField] private float moveSpeed = 3f;
    // PROVISIONAL test value; the GDD leaves enemy stop distance TBD.
    [SerializeField] private float stopDistance = 1.2f;
    // PROVISIONAL test value; the GDD leaves enemy contact damage TBD.
    [SerializeField] private float contactDamage = 5f;
    // PROVISIONAL test value; the GDD leaves enemy attack range TBD.
    [SerializeField] private float attackRange = 1.6f;
    // PROVISIONAL test value; the GDD leaves enemy attack interval TBD.
    [SerializeField] private float attackInterval = 1f;
    [SerializeField] private Health targetPlayerHealth;

    private Health health;
    private Rigidbody rb;
    private float attackTimer;

    private void Awake()
    {
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody>();
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        if (targetPlayerHealth == null)
        {
            PlayerMovement playerMovement = FindFirstObjectByType<PlayerMovement>();
            if (playerMovement != null)
            {
                targetPlayerHealth = playerMovement.GetComponent<Health>();
            }
        }
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
    }

    private void Update()
    {
        if (health.IsDead || targetPlayerHealth == null || targetPlayerHealth.IsDead)
        {
            return;
        }

        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;
        }

        Vector3 toPlayer = targetPlayerHealth.transform.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        if (distance <= attackRange && attackTimer <= 0f)
        {
            targetPlayerHealth.TakeDamage(new DamageInfo(contactDamage, gameObject));
            attackTimer = attackInterval;
        }
    }

    private void FixedUpdate()
    {
        if (health.IsDead || targetPlayerHealth == null || targetPlayerHealth.IsDead)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        Vector3 toPlayer = targetPlayerHealth.transform.position - rb.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        if (distance > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            rb.MoveRotation(targetRotation);
        }

        if (distance > stopDistance)
        {
            Vector3 horizontalVelocity = toPlayer.normalized * moveSpeed;
            rb.linearVelocity = new Vector3(horizontalVelocity.x, rb.linearVelocity.y, horizontalVelocity.z);
        }
        else
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }

    public void ApplyScaling(float healthMultiplier = 1f, float damageMultiplier = 1f, float moveSpeedMultiplier = 1f)
    {
        if (health == null)
        {
            health = GetComponent<Health>();
        }

        if (health != null)
        {
            health.SetMaxHealth(health.MaxHealth * Mathf.Max(0.01f, healthMultiplier), true);
        }

        contactDamage *= Mathf.Max(0f, damageMultiplier);
        moveSpeed *= Mathf.Max(0f, moveSpeedMultiplier);
    }

    private void HandleDied(DamageInfo info)
    {
        Destroy(gameObject);
    }
}
