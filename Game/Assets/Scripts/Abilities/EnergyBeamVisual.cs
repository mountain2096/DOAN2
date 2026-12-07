using UnityEngine;

/// <summary>
/// Renders the Energy Beam using a single reused LineRenderer and a tiny impact marker.
/// Reads state from AbilitySystem only; zero per-frame allocations.
/// </summary>
[DefaultExecutionOrder(100)]
public sealed class EnergyBeamVisual : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AbilitySystem abilitySystem;
    [SerializeField] private Transform muzzleTransform;
    [SerializeField] private Material beamMaterial;
    [SerializeField] private float handStartDepth = 0.8f;
    [SerializeField] private Vector3 handStartScreenOffset;

    [Header("Beam Width & Pulse (PROVISIONAL)")]
    [SerializeField] private float coreWidth = 0.03f;
    [SerializeField] private float glowWidth = 0.07f;
    [SerializeField] private float pulseAmplitude = 0.015f;
    [SerializeField] private float pulseSpeed = 24f;

    [Header("Muzzle Glow (PROVISIONAL)")]
    [SerializeField] private float muzzleGlowSize = 0.12f;

#if UNITY_EDITOR
    [Header("TEMP Diagnostic")]
    [SerializeField] private bool debugLogBeamPositions;
#endif

    [Header("Impact Marker & Sparks (PROVISIONAL)")]
    [SerializeField] private float impactMarkerSize = 0.22f;
    [SerializeField] private float flickerSpeed = 22f;
    [SerializeField] private int sparkPoolSize = 8;
    [SerializeField] private float sparkSize = 0.08f;
    [SerializeField] private float sparkLifetime = 0.15f;
    [SerializeField] private float sparkSpeed = 4.5f;
    [SerializeField] private float sparkSpawnInterval = 0.04f;

    private LineRenderer coreLineRenderer;
    private LineRenderer glowLineRenderer;
    private GameObject muzzleGlow;
    private Renderer muzzleGlowRenderer;
    private GameObject impactMarker;
    private Renderer impactRenderer;
    private MaterialPropertyBlock sharedPropertyBlock;
    private Color coreColor;
    private Color glowColor;
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private struct Spark
    {
        public GameObject Go;
        public Vector3 Velocity;
        public float Age;
        public bool Active;
    }

    private Spark[] sparkPool;
    private int nextSparkIndex;
    private float sparkSpawnTimer;
#if UNITY_EDITOR
    private bool wasFiringLastFrame;
#endif

    public AbilitySystem AbilitySystemRef
    {
        get => abilitySystem;
        set => abilitySystem = value;
    }

    public Transform MuzzleTransform
    {
        get => muzzleTransform;
        set => muzzleTransform = value;
    }

    public Material BeamMaterial
    {
        get => beamMaterial;
        set => beamMaterial = value;
    }

    private void Awake()
    {
        if (abilitySystem == null)
        {
            abilitySystem = GetComponent<AbilitySystem>();
        }

        ColorUtility.TryParseHtmlString("#C8FFF4", out coreColor);
        ColorUtility.TryParseHtmlString("#4FE3D5", out glowColor);

        sharedPropertyBlock = new MaterialPropertyBlock();
        SetupLineRenderers();
        SetupMuzzleGlow();
        SetupImpactMarker();
        SetupSparkPool();
    }

    private LineRenderer CreateBeamLine(string childName, Color color)
    {
        GameObject child = new GameObject(childName);
        child.transform.SetParent(transform, false);
        LineRenderer lr = child.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.numCapVertices = 0;
        lr.numCornerVertices = 0;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.textureMode = LineTextureMode.Stretch;
        if (beamMaterial != null)
        {
            lr.sharedMaterial = beamMaterial;
        }
        lr.startColor = color;
        lr.endColor = color;
        lr.enabled = false;
        return lr;
    }

    private void SetupLineRenderers()
    {
        glowLineRenderer = CreateBeamLine("EnergyBeamGlow", glowColor);
        glowLineRenderer.sortingOrder = 1;
        coreLineRenderer = CreateBeamLine("EnergyBeamCore", coreColor);
        coreLineRenderer.sortingOrder = 2;
    }

    private GameObject CreateUnlitCube(string cubeName, float size, Color color, out Renderer rend)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = cubeName;
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * size;
        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            Destroy(col);
        }
        rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            if (beamMaterial != null)
            {
                rend.sharedMaterial = beamMaterial;
            }
            sharedPropertyBlock.SetColor(ColorId, color);
            rend.SetPropertyBlock(sharedPropertyBlock);
        }
        go.SetActive(false);
        return go;
    }

    private void SetupMuzzleGlow()
    {
        muzzleGlow = CreateUnlitCube("EnergyBeamMuzzleGlow", muzzleGlowSize, glowColor, out muzzleGlowRenderer);
    }

    private void SetupImpactMarker()
    {
        impactMarker = CreateUnlitCube("EnergyBeamImpactMarker", impactMarkerSize, coreColor, out impactRenderer);
    }

    private void SetupSparkPool()
    {
        int count = Mathf.Max(1, sparkPoolSize);
        sparkPool = new Spark[count];
        for (int i = 0; i < count; i++)
        {
            GameObject go = CreateUnlitCube("EnergyBeamSpark", sparkSize, coreColor, out _);
            sparkPool[i] = new Spark { Go = go, Active = false };
        }
    }

    private void LateUpdate()
    {
        UpdateSparks(Time.deltaTime);

        if (abilitySystem == null || !abilitySystem.IsFiring || muzzleTransform == null)
        {
            if (glowLineRenderer != null && glowLineRenderer.enabled)
            {
                glowLineRenderer.enabled = false;
            }

            if (coreLineRenderer != null && coreLineRenderer.enabled)
            {
                coreLineRenderer.enabled = false;
            }

            if (muzzleGlow != null && muzzleGlow.activeSelf)
            {
                muzzleGlow.SetActive(false);
            }

            if (impactMarker != null && impactMarker.activeSelf)
            {
                impactMarker.SetActive(false);
            }

            sparkSpawnTimer = 0f;
#if UNITY_EDITOR
            wasFiringLastFrame = false;
#endif
            return;
        }

        if (!glowLineRenderer.enabled)
        {
            glowLineRenderer.enabled = true;
        }

        if (!coreLineRenderer.enabled)
        {
            coreLineRenderer.enabled = true;
        }

        float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseAmplitude;
        float currentGlowWidth = Mathf.Max(0.02f, glowWidth + pulse);
        float currentCoreWidth = Mathf.Max(0.01f, coreWidth + pulse * 0.5f);

        Camera handCamera = abilitySystem.PlayerCamera != null ? abilitySystem.PlayerCamera : Camera.main;
        Vector3 startPos = muzzleTransform.position;
        if (handCamera != null)
        {
            Vector3 viewport = handCamera.WorldToViewportPoint(startPos);
            startPos = handCamera.ViewportToWorldPoint(new Vector3(viewport.x, viewport.y, handStartDepth)) + handStartScreenOffset;
        }
        Vector3 endPos = abilitySystem.LastEndPoint;

#if UNITY_EDITOR
        if (debugLogBeamPositions && !wasFiringLastFrame)
        {
            Camera cam = abilitySystem.PlayerCamera != null ? abilitySystem.PlayerCamera : Camera.main;
            if (cam != null)
            {
                Vector3 camPos = cam.transform.position;
                Vector3 muzzleScreen = cam.WorldToScreenPoint(startPos);
                Vector3 endScreen = cam.WorldToScreenPoint(endPos);
                Debug.Log($"[TEMP EnergyBeam] Cam={camPos} | Muzzle={startPos} (screen={muzzleScreen}) | End={endPos} (screen={endScreen})");
            }
        }
        wasFiringLastFrame = true;
#endif

        glowLineRenderer.startWidth = currentGlowWidth;
        glowLineRenderer.endWidth = currentGlowWidth * 1.2f;
        glowLineRenderer.SetPosition(0, startPos);
        glowLineRenderer.SetPosition(1, endPos);

        coreLineRenderer.startWidth = currentCoreWidth;
        coreLineRenderer.endWidth = currentCoreWidth * 1.2f;
        coreLineRenderer.SetPosition(0, startPos);
        coreLineRenderer.SetPosition(1, endPos);

        float flickerT = 0.5f + 0.5f * Mathf.Sin(Time.time * flickerSpeed);
        Color flickerColor = flickerT > 0.5f ? coreColor : glowColor;

        if (!muzzleGlow.activeSelf)
        {
            muzzleGlow.SetActive(true);
        }
        muzzleGlow.transform.position = startPos;
        muzzleGlow.transform.localScale = Vector3.one * (muzzleGlowSize + pulse * 0.8f);
        sharedPropertyBlock.SetColor(ColorId, flickerColor);
        muzzleGlowRenderer.SetPropertyBlock(sharedPropertyBlock);

        bool showImpact = abilitySystem.HasHit;
        if (impactMarker.activeSelf != showImpact)
        {
            impactMarker.SetActive(showImpact);
        }

        if (showImpact)
        {
            impactMarker.transform.position = abilitySystem.LastHitPoint;
            impactMarker.transform.localScale = Vector3.one * (impactMarkerSize + pulse * 0.5f);
            sharedPropertyBlock.SetColor(ColorId, flickerColor);
            impactRenderer.SetPropertyBlock(sharedPropertyBlock);

            sparkSpawnTimer -= Time.deltaTime;
            if (sparkSpawnTimer <= 0f)
            {
                sparkSpawnTimer = sparkSpawnInterval;
                SpawnSpark(abilitySystem.LastHitPoint);
            }
        }
    }

    private void SpawnSpark(Vector3 origin)
    {
        if (sparkPool == null || sparkPool.Length == 0)
        {
            return;
        }

        ref Spark spark = ref sparkPool[nextSparkIndex];
        nextSparkIndex = (nextSparkIndex + 1) % sparkPool.Length;

        float angle = nextSparkIndex * 2.39996f + Time.time * 7f;
        Vector3 dir = new Vector3(Mathf.Cos(angle), 0.35f + 0.45f * Mathf.Sin(angle * 1.7f), Mathf.Sin(angle)).normalized;
        spark.Go.transform.position = origin;
        spark.Go.SetActive(true);
        spark.Velocity = dir * sparkSpeed;
        spark.Age = 0f;
        spark.Active = true;
    }

    private void UpdateSparks(float dt)
    {
        if (sparkPool == null)
        {
            return;
        }

        for (int i = 0; i < sparkPool.Length; i++)
        {
            if (!sparkPool[i].Active)
            {
                continue;
            }

            sparkPool[i].Age += dt;
            if (sparkPool[i].Age >= sparkLifetime)
            {
                sparkPool[i].Active = false;
                sparkPool[i].Go.SetActive(false);
                continue;
            }

            sparkPool[i].Go.transform.position += sparkPool[i].Velocity * dt;
        }
    }
}
