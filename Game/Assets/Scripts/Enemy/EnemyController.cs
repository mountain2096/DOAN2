using UnityEngine;
using UnityEngine.AI;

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
    [SerializeField] private float destinationInterval = 0.3f;
    [SerializeField] private float destinationRandomRadius = 1.5f;
    private NavMeshAgent steeringAgent;
    private float destinationTimer;
    private float destinationOffsetSeed;

    private void Awake()
    {
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody>();
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        steeringAgent = GetComponent<NavMeshAgent>();
        if (steeringAgent == null) steeringAgent = gameObject.AddComponent<NavMeshAgent>();
        steeringAgent.updatePosition = false; steeringAgent.updateRotation = false;
        steeringAgent.speed = moveSpeed; steeringAgent.radius = 0.5f; steeringAgent.height = 2f;
        steeringAgent.enabled = NavMesh.CalculateTriangulation().vertices.Length > 0;
        destinationOffsetSeed = Random.value * 6.28f;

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
        Vector3 steer = toPlayer;
        if (steeringAgent != null && steeringAgent.enabled)
        {
            if (steeringAgent.isOnNavMesh)
            {
                steeringAgent.nextPosition = rb.position;
                destinationTimer -= Time.fixedDeltaTime;
                if (destinationTimer <= 0f)
                {
                    Vector3 offset = new Vector3(Mathf.Cos(destinationOffsetSeed), 0f, Mathf.Sin(destinationOffsetSeed)) * destinationRandomRadius;
                    Vector3 target = targetPlayerHealth.transform.position + offset;
                    if (NavMesh.SamplePosition(target, out NavMeshHit navHit, 8f, steeringAgent.areaMask)) target = navHit.position;
                    steeringAgent.SetDestination(target);
                    destinationTimer = destinationInterval + (destinationOffsetSeed % 0.2f);
                }
                steer = steeringAgent.desiredVelocity;
                steer.y = 0f;
                if (steer.sqrMagnitude < 0.01f) steer = toPlayer;
            }
            else if (NavMesh.SamplePosition(rb.position, out NavMeshHit ownHit, 2f, NavMesh.AllAreas)) steeringAgent.Warp(ownHit.position);
        }
        if (steer.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(steer.normalized, Vector3.up);
            rb.MoveRotation(targetRotation);
        }

        if (distance > stopDistance)
        {
            Vector3 horizontalVelocity = steer.normalized * moveSpeed;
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
