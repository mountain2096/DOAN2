using UnityEngine;

/// <summary>
/// Hold-to-fire Energy Beam ability: SphereCast from camera, damages first Health target in ticks.
/// </summary>
public sealed class EnergyBeamAbility : MonoBehaviour, IAbility
{
    [SerializeField] private EnergyBeamData data;
    public Transform Muzzle { get; set; }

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
        Ray aimRay = new Ray(camTransform.position, camTransform.forward);
        int aimHitCount = Physics.SphereCastNonAlloc(
            aimRay, radius, hitBuffer, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Vector3 aimPoint = aimRay.origin + aimRay.direction * range;
        float aimClosest = float.MaxValue;
        RaycastHit aimHit = default;
        for (int i = 0; i < aimHitCount; i++)
        {
            RaycastHit candidate = hitBuffer[i];
            Collider col = candidate.collider;
            if (col == null || (ownerRoot != null && (col.transform == ownerRoot || col.transform.IsChildOf(ownerRoot)))) continue;
            if (candidate.distance < aimClosest) { aimClosest = candidate.distance; aimPoint = candidate.point; aimHit = candidate; }
        }
        // The camera cast is authoritative for both damage and endpoint. The hand only changes
        // where the visual begins, so its lateral offset cannot make the beam miss the crosshair.
        HasHit = aimClosest < float.MaxValue;
        if (HasHit)
        {
            LastHitPoint = aimPoint;
            LastEndPoint = aimPoint;
        }
        else
        {
            LastHitPoint = Vector3.zero;
            LastEndPoint = aimPoint;
        }

        float interval = Mathf.Max(0.01f, data.TickInterval);
        tickTimer += deltaTime;
        while (tickTimer >= interval)
        {
            tickTimer -= interval;
            if (HasHit)
            {
                Health targetHealth = aimHit.collider != null ? aimHit.collider.GetComponentInParent<Health>() : null;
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
