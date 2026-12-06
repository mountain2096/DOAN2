using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public sealed class GrappleSystem : MonoBehaviour
{
    public enum GrappleState
    {
        Ready,
        SearchingTarget,
        Attached,
        Pulling,
        Cooldown
    }

    // PROVISIONAL test value; the GDD leaves grapple range TBD.
    [SerializeField] private float maxRange = 25f;
    // PROVISIONAL test value; the GDD leaves aim radius TBD.
    [SerializeField] private float aimRadius = 0.3f;
    // PROVISIONAL test value; the GDD leaves pull speed TBD.
    [SerializeField] private float pullSpeed = 25f;
    // PROVISIONAL test value; the GDD leaves stopping distance TBD.
    [SerializeField] private float stopDistance = 2f;
    // PROVISIONAL test value; the GDD leaves cooldown duration TBD.
    [SerializeField] private float cooldownSeconds = 1f;
    // PROVISIONAL test value; the GDD leaves the blocked-pull timeout TBD.
    [SerializeField] private float stallTimeout = 0.5f;
    // PROVISIONAL test value; the GDD leaves maximum pull duration TBD.
    [SerializeField] private float maxPullDuration = 3f;
    // PROVISIONAL test value; minimum measurable distance change for stall detection.
    [SerializeField] private float progressEpsilon = 0.01f;
    [SerializeField] private bool logInvalidTarget;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayerMovement playerMovement;
    // PROVISIONAL test value; visual offset for the left-hand rope origin.
    [SerializeField] private Vector3 ropeCameraOffset = new Vector3(-0.25f, -0.2f, 0.5f);
    // PROVISIONAL test value; visual rope thickness.
    [SerializeField] private float ropeWidth = 0.025f;

    private IInputProvider inputProvider;
    private GrappleState state = GrappleState.Ready;
    private GrappleAnchor currentAnchor;
    private LineRenderer rope;
    private Material ropeMaterial;
    private float cooldownRemaining;
    private float pullElapsed;
    private float stallElapsed;
    private float previousDistance;

    public Camera PlayerCamera
    {
        get => playerCamera;
        set => playerCamera = value;
    }

    public GrappleState State => state;
    public float CooldownRemaining => state == GrappleState.Cooldown ? Mathf.Max(0f, cooldownRemaining) : 0f;
    public float CooldownDuration => cooldownSeconds;

    private void Awake()
    {
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        inputProvider = GetComponent<IInputProvider>();

        if (playerMovement == null || playerCamera == null || inputProvider == null)
        {
            Debug.LogError("GrappleSystem requires PlayerMovement, a child Camera, and IInputProvider on the Player.", this);
            enabled = false;
            return;
        }

        CreateRope();
    }

    private void Update()
    {
        if ((state == GrappleState.Attached || state == GrappleState.Pulling) && inputProvider.GrapplePressed)
        {
            EndPull();
            return;
        }

        switch (state)
        {
            case GrappleState.Ready:
                if (inputProvider.GrapplePressed)
                {
                    state = GrappleState.SearchingTarget;
                    SearchForTarget();
                }
                break;
            case GrappleState.SearchingTarget:
                SearchForTarget();
                break;
            case GrappleState.Attached:
                UpdateRope();
                state = GrappleState.Pulling;
                break;
            case GrappleState.Pulling:
                PullTowardAnchor();
                break;
            case GrappleState.Cooldown:
                cooldownRemaining -= Time.deltaTime;
                if (cooldownRemaining <= 0f)
                {
                    state = GrappleState.Ready;
                }
                break;
        }

        if (state != GrappleState.Attached && state != GrappleState.Pulling)
        {
            HideRope();
        }
    }

    private void SearchForTarget()
    {
        currentAnchor = null;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit[] hits = Physics.SphereCastAll(ray, aimRadius, maxRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            GrappleAnchor anchor = hit.collider.GetComponentInParent<GrappleAnchor>();
            if (anchor == null)
            {
                if (logInvalidTarget) Debug.Log("Grapple target blocked by an object without GrappleAnchor.", this);
                state = GrappleState.Ready;
                return;
            }

            if (!anchor.isActiveAndEnabled || !anchor.AllowGrapple || !IsStationaryAnchor(anchor))
            {
                if (logInvalidTarget) Debug.Log("Grapple target is disabled, disallowed, or not stationary.", this);
                state = GrappleState.Ready;
                return;
            }

            currentAnchor = anchor;
            if (!playerMovement.BeginGrappleControl())
            {
                currentAnchor = null;
                state = GrappleState.Ready;
                return;
            }

            pullElapsed = 0f;
            stallElapsed = 0f;
            previousDistance = DistanceToAnchor();
            state = GrappleState.Attached;
            UpdateRope();
            return;
        }

        if (logInvalidTarget) Debug.Log("No grapple target in range.", this);
        state = GrappleState.Ready;
    }

    private static bool IsStationaryAnchor(GrappleAnchor anchor)
    {
        for (Transform item = anchor.transform; item != null; item = item.parent)
        {
            if (!item.gameObject.isStatic || item.GetComponent<Rigidbody>() != null)
            {
                return false;
            }
        }

        return true;
    }

    private void PullTowardAnchor()
    {
        if (currentAnchor == null || !currentAnchor.isActiveAndEnabled)
        {
            EndPull();
            return;
        }

        UpdateRope();
        float distance = DistanceToAnchor();
        if (distance <= stopDistance)
        {
            EndPull();
            return;
        }

        pullElapsed += Time.deltaTime;
        if (pullElapsed >= maxPullDuration)
        {
            EndPull();
            return;
        }

        Vector3 direction = (currentAnchor.AttachPoint.position - transform.position).normalized;
        float travel = Mathf.Min(pullSpeed * Time.deltaTime, distance - stopDistance);
        playerMovement.MoveByGrapple(direction * travel);

        float newDistance = DistanceToAnchor();
        if (newDistance < previousDistance - progressEpsilon)
        {
            stallElapsed = 0f;
        }
        else
        {
            stallElapsed += Time.deltaTime;
        }

        previousDistance = newDistance;
        if (newDistance <= stopDistance || stallElapsed >= stallTimeout)
        {
            EndPull();
        }
    }

    private float DistanceToAnchor()
    {
        return currentAnchor != null ? Vector3.Distance(transform.position, currentAnchor.AttachPoint.position) : 0f;
    }

    private void EndPull()
    {
        if (playerMovement != null) playerMovement.EndGrappleControl();
        currentAnchor = null;
        HideRope();
        cooldownRemaining = cooldownSeconds;
        state = GrappleState.Cooldown;
    }

    private void CreateRope()
    {
        GameObject ropeObject = new GameObject("GrappleRope");
        ropeObject.transform.SetParent(transform, false);
        rope = ropeObject.AddComponent<LineRenderer>();
        rope.useWorldSpace = true;
        rope.positionCount = 2;
        rope.startWidth = ropeWidth;
        rope.endWidth = ropeWidth;
        rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rope.receiveShadows = false;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            ropeMaterial = new Material(shader);
            ropeMaterial.color = Color.cyan;
            rope.material = ropeMaterial;
        }
        rope.enabled = false;
    }

    private void UpdateRope()
    {
        if (rope == null || currentAnchor == null) return;
        rope.startWidth = ropeWidth;
        rope.endWidth = ropeWidth;
        rope.SetPosition(0, playerCamera.transform.TransformPoint(ropeCameraOffset));
        rope.SetPosition(1, currentAnchor.AttachPoint.position);
        rope.enabled = true;
    }

    private void HideRope()
    {
        if (rope != null) rope.enabled = false;
    }

    private void OnDisable()
    {
        if (playerMovement != null) playerMovement.EndGrappleControl();
        HideRope();
    }

    private void OnDestroy()
    {
        if (ropeMaterial != null) Destroy(ropeMaterial);
    }
}
