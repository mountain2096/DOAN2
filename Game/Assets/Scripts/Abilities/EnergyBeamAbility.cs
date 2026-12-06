using UnityEngine;

/// <summary>
/// Hold-to-fire Energy Beam ability: SphereCast from camera, damages first Health target in ticks.
/// </summary>
public sealed class EnergyBeamAbility : MonoBehaviour, IAbility
{
    [SerializeField] private EnergyBeamData data;

    private readonly RaycastHit[] hitBuffer = new RaycastHit[16];
    private float tickTimer;

    public EnergyBeamData Data
    {
        get => data;
        set => data = value;
    }

    public bool IsFiring { get; private set; }
    public bool HasHit { get; private set; }
    public Vector3 LastHitPoint { get; private set; }
    public Vector3 LastEndPoint { get; private set; }

    public void TickAbility(bool inputHeld, bool canFire, float deltaTime, Camera aimCamera, Transform ownerRoot)
    {
        if (!canFire || !inputHeld || data == null || aimCamera == null)
        {
            ForceStop();
            return;
        }

        if (!IsFiring)
        {
            IsFiring = true;
            // Start with 0 so first tick fires after tickInterval (or set to tickInterval for immediate first tick).
            tickTimer = 0f;
        }

        float range = Mathf.Max(0.1f, data.Range);
        float radius = Mathf.Max(0.01f, data.SphereCastRadius);
        Transform camTransform = aimCamera.transform;
        Ray ray = new Ray(camTransform.position, camTransform.forward);

        int hitCount = Physics.SphereCastNonAlloc(
            ray,
            radius,
            hitBuffer,
            range,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        bool foundHit = false;
        float closestDistance = float.MaxValue;
        RaycastHit closestHit = default;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit candidate = hitBuffer[i];
            Collider col = candidate.collider;
            if (col == null)
            {
                continue;
            }

            if (ownerRoot != null && (col.transform == ownerRoot || col.transform.IsChildOf(ownerRoot)))
            {
                continue;
            }

            if (candidate.distance < closestDistance)
            {
                closestDistance = candidate.distance;
                closestHit = candidate;
                foundHit = true;
            }
        }

        HasHit = foundHit;
        if (foundHit)
        {
            LastHitPoint = closestHit.point;
            LastEndPoint = closestHit.point;
        }
        else
        {
            LastHitPoint = Vector3.zero;
            LastEndPoint = ray.origin + ray.direction * range;
        }

        float interval = Mathf.Max(0.01f, data.TickInterval);
        tickTimer += deltaTime;
        while (tickTimer >= interval)
        {
            tickTimer -= interval;
            if (foundHit && closestHit.collider != null)
            {
                Health targetHealth = closestHit.collider.GetComponentInParent<Health>();
                if (targetHealth != null)
                {
                    targetHealth.TakeDamage(new DamageInfo(data.DamagePerTick, ownerRoot != null ? ownerRoot.gameObject : gameObject));
                }
            }
        }
    }

    public void ForceStop()
    {
        IsFiring = false;
        HasHit = false;
        tickTimer = 0f;
    }
}
