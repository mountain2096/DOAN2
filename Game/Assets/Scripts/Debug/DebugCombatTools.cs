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
    private PixelRenderController pixelRenderController;
    // Temporary V3 debug reference for toggling foreground hands visibility.
    private HandsRig handsRig;
    [SerializeField] private Transform spawnPoint;
    private PlayerMovement playerMovement;
    private GrappleSystem grappleSystem;
    private float debugReadoutTimer;
    private string speedReadout = "Speed: 0.0 m/s";
    private string grappleReadout = "Rope: 0.0 m | Ready";
    // TEMP V5 debug toggle so the HUD can be inspected cleanly.
    private bool showDebugGui = true;
    private int resolutionPresetIndex = 2;
    private static readonly Vector2Int[] ResolutionPresets =
    {
        new Vector2Int(320, 180),
        new Vector2Int(480, 270),
        new Vector2Int(640, 360)
    };
    private string lastDamageSummary = "None";

    public Camera PlayerCamera
    {
        get => playerCamera;
        set => playerCamera = value;
    }

    public Transform SpawnPoint { get => spawnPoint; set => spawnPoint = value; }

    public GameObject EnemyPrefab
    {
        get => enemyPrefab;
        set => enemyPrefab = value;
    }

    private void Awake()
    {
        playerHealth = GetComponent<Health>();
        playerMovement = GetComponent<PlayerMovement>();
        grappleSystem = GetComponent<GrappleSystem>();
        if (grappleSystem != null) grappleSystem.DebugOverlay = showDebugGui;
        playerExp = GetComponent<ExperienceSystem>();
        playerLevel = GetComponent<LevelSystem>();
        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }
        if (playerCamera != null)
        {
            pixelRenderController = playerCamera.GetComponent<PixelRenderController>();
            handsRig = playerCamera.GetComponentInChildren<HandsRig>();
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

        if (keyboard.yKey.wasPressedThisFrame)
        {
            if (grappleSystem != null) grappleSystem.ResetForRespawn();
            CharacterController controller = GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            transform.position = spawnPoint != null ? spawnPoint.position : new Vector3(0f, 1f, 0f);
            if (controller != null) controller.enabled = true;
            if (playerMovement != null) playerMovement.Velocity = Vector3.zero;
        }

        debugReadoutTimer -= Time.unscaledDeltaTime;
        if (debugReadoutTimer <= 0f)
        {
            float speed = playerMovement != null ? playerMovement.Velocity.magnitude : 0f;
            speedReadout = $"Speed: {speed:0.0} m/s";
            grappleReadout = grappleSystem != null ? $"L {grappleSystem.LeftState} rope {grappleSystem.LeftRopeLength:0.0} dist {grappleSystem.LeftDistance:0.0} CD {grappleSystem.LeftCooldown:0.00}s | R {grappleSystem.RightState} rope {grappleSystem.RightRopeLength:0.0} dist {grappleSystem.RightDistance:0.0} CD {grappleSystem.RightCooldown:0.00}s" : "Grapple: N/A";
            debugReadoutTimer = 0.15f;
        }

        if (keyboard.f3Key.wasPressedThisFrame)
        {
            showDebugGui = !showDebugGui;
            if (grappleSystem != null) grappleSystem.DebugOverlay = showDebugGui;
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

        if (keyboard.pKey.wasPressedThisFrame && pixelRenderController != null)
        {
            pixelRenderController.Enabled = !pixelRenderController.Enabled;
        }

        if (keyboard.oKey.wasPressedThisFrame && pixelRenderController != null)
        {
            resolutionPresetIndex = (resolutionPresetIndex + 1) % ResolutionPresets.Length;
            Vector2Int preset = ResolutionPresets[resolutionPresetIndex];
            pixelRenderController.SetResolution(preset.x, preset.y);
        }

        // Temporary V3 debug hotkey: toggle foreground hands visibility.
        if (keyboard.jKey.wasPressedThisFrame && handsRig != null)
        {
            handsRig.SetVisible(!handsRig.IsVisible);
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
        if (grappleSystem != null) grappleSystem.ResetForRespawn();
        string sourceName = info.source != null ? info.source.name : "Unknown";
        lastDamageSummary = $"DIED ({info.amount} from {sourceName})";
        Debug.Log($"Player died! Killed by {sourceName}.", this);
    }

    private void OnGUI()
    {
        if (!showDebugGui)
        {
            return;
        }

        GUI.Box(new Rect(10f, 10f, 900f, 250f), "Debug Combat (TEMP - F3 to hide)");
        GUI.Label(new Rect(20f, 32f, 480f, 20f), $"Last Damage: {lastDamageSummary}  |  Dead: {playerHealth.IsDead}");

        string pixelText = pixelRenderController != null
            ? $"Pixel Render: {(pixelRenderController.Enabled ? "ON" : "OFF")} ({pixelRenderController.InternalWidth}x{pixelRenderController.InternalHeight})"
            : "Pixel Render: N/A";
        GUI.Label(new Rect(20f, 52f, 480f, 20f), pixelText);

        string handsText = handsRig != null
            ? $"Hands (TEMP): {(handsRig.IsVisible ? "ON" : "OFF")}"
            : "Hands (TEMP): N/A";
        GUI.Label(new Rect(20f, 72f, 480f, 20f), handsText);
        GUI.Label(new Rect(20f, 92f, 860f, 20f), speedReadout);
        GUI.Label(new Rect(20f, 112f, 860f, 20f), grappleReadout);
        if (grappleSystem != null) GUI.Label(new Rect(20f, 132f, 860f, 20f), grappleSystem.SwingFeelDebug);
        if (grappleSystem != null) GUI.Label(new Rect(20f, 152f, 860f, 20f), grappleSystem.SwingFeelTuningDebug);
        if (grappleSystem != null) GUI.Label(new Rect(20f, 172f, 860f, 20f), grappleSystem.GasDebug);
        GUI.Label(new Rect(20f, 192f, 860f, 20f), "TEMP [Y] Return to spawn | Keys: H Damage, T Enemy, G EXP, N Wave, K Kill, P Pixel, O Resolution, J Hands, F3 Debug");
        Vector3 world = transform.position;
        int chunkX = Mathf.FloorToInt((world.x + 128f) / 64f);
        int chunkZ = Mathf.FloorToInt((world.z + 128f) / 64f);
        GUI.Label(new Rect(20f, 212f, 860f, 20f), $"World: {world.x:0.0}, {world.y:0.0}, {world.z:0.0} | Chunk: {chunkX}, {chunkZ}");
        if (grappleSystem != null) GUI.Label(new Rect(500f, 32f, 360f, 20f), "F3 aim marker: " + (grappleSystem.DebugOverlay ? "ON" : "OFF"));
    }
}
