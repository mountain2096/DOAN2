using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// PROVISIONAL V5 HUD built with Unity UI (uGUI) at runtime.
// Reads gameplay state only; does not reference input devices (GDD 0.2 rule 14).
public sealed class HudController : MonoBehaviour
{
    [Header("Data Sources")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private ExperienceSystem experienceSystem;
    [SerializeField] private LevelSystem levelSystem;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private GrappleSystem grappleSystem;
    [SerializeField] private AbilitySystem abilitySystem;
    [SerializeField] private UpgradeSystem upgradeSystem;
    [SerializeField] private Camera targetCamera;

    [Header("Typography")]
    // Optional custom pixel font; falls back to Unity's built-in font when null.
    [SerializeField] private Font hudFont;

    [Header("PROVISIONAL Layout (640x360 Reference)")]
    [SerializeField] private Vector2 healthBarPosition = new Vector2(0f, 12f);
    [SerializeField] private Vector2 healthBarSize = new Vector2(160f, 16f);
    [SerializeField] private Vector2 expBarPosition = new Vector2(0f, 32f);
    [SerializeField] private Vector2 expBarSize = new Vector2(160f, 12f);
    [SerializeField] private Vector2 heatBarPosition = new Vector2(0f, 48f);
    [SerializeField] private Vector2 heatBarSize = new Vector2(160f, 8f);
    [SerializeField] private Vector2 wavePanelPosition = new Vector2(0f, -10f);
    [SerializeField] private Vector2 wavePanelSize = new Vector2(180f, 20f);
    [SerializeField] private Vector2 grapplePanelPosition = new Vector2(-12f, 12f);
    [SerializeField] private Vector2 grapplePanelSize = new Vector2(110f, 20f);
    [SerializeField] private float crosshairSize = 4f;
    [SerializeField] private Vector2 upgradePanelSize = new Vector2(380f, 180f);
    [SerializeField] private float cameraPlaneOffset = 0.02f;

    // GDD v0.3 section 1.3 palette (PROVISIONAL).
    private static readonly Color PanelDark = Hex("#14161C");
    private static readonly Color PanelMid = Hex("#2A2E38");
    private static readonly Color BorderColor = Hex("#4A5060");
    private static readonly Color TextColor = Hex("#F2F4F8");
    private static readonly Color HealthFillColor = Hex("#E8553A");
    private static readonly Color HealthBgColor = Hex("#8C2F39");
    private static readonly Color ExpFillColor = Hex("#4FE3D5");
    private static readonly Color ExpBgColor = Hex("#0E5A66");
    private static readonly Color HeatNormalColor = Hex("#4FE3D5");
    private static readonly Color HeatWarnColor = Hex("#FFB03B");
    private static readonly Color HeatOverheatColor = Hex("#E8553A");
    private static readonly Color GrappleReadyColor = Hex("#4FE3D5");
    private static readonly Color GrappleCooldownColor = Hex("#727889");

    private Canvas hudCanvas;
    private Sprite whiteSprite;
    private Image healthFill;
    private Text healthText;
    private Image expFill;
    private Image heatFill;
    private Text overheatText;
    private Text levelText;
    private Text waveText;
    private Image grappleFill;
    private Text grappleText;
    private Image gasFill;
    private Text gasText;
    private GasTank gasTank;
    private AirDash airDash;
    private Image crosshairImage;
    private GameObject upgradePanel;
    private readonly Text[] upgradeTitles = new Text[3];
    private readonly Text[] upgradeDescriptions = new Text[3];
    private readonly GameObject[] upgradeCards = new GameObject[3];

    // Cached values to avoid per-frame string allocations.
    private WaveState lastWaveState = (WaveState)(-1);
    private int lastWaveIndex = -2;
    private int lastTotalWaves = -1;
    private int lastIntermissionTenths = -1;
    private GrappleSystem.GrappleState lastGrappleState = (GrappleSystem.GrappleState)(-1);
    private float lastGrappleFill = -1f;
    private float lastHeat01 = -1f;
    private bool lastOverheated;
    private int lastGasTenths = -1;

    public AbilitySystem AbilitySystemRef
    {
        get => abilitySystem;
        set => abilitySystem = value;
    }

    public void Configure(
        Health health,
        ExperienceSystem exp,
        LevelSystem level,
        WaveManager waves,
        GrappleSystem grapple,
        UpgradeSystem upgrades,
        Camera cam)
    {
        if (isActiveAndEnabled)
        {
            UnsubscribeEvents();
        }

        playerHealth = health;
        experienceSystem = exp;
        levelSystem = level;
        waveManager = waves;
        grappleSystem = grapple;
        airDash = grappleSystem != null ? grappleSystem.GetComponent<AirDash>() : null;
        gasTank = grappleSystem != null ? grappleSystem.GetComponent<GasTank>() : null;
        upgradeSystem = upgrades;
        targetCamera = cam;

        if (isActiveAndEnabled)
        {
            SubscribeEvents();
            RefreshAll();
        }
    }

    private void Awake()
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));

        if (hudFont == null)
        {
            hudFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (hudFont == null)
            {
                hudFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
        }

        if (airDash == null && grappleSystem != null) airDash = grappleSystem.GetComponent<AirDash>();
        if (gasTank == null && grappleSystem != null) gasTank = grappleSystem.GetComponent<GasTank>();

        BuildHud();
    }

    private void OnDestroy()
    {
        if (whiteSprite != null)
        {
            if (whiteSprite.texture != null) Destroy(whiteSprite.texture);
            Destroy(whiteSprite);
        }
    }

    private void OnEnable()
    {
        SubscribeEvents();
        RefreshAll();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void SubscribeEvents()
    {
        if (playerHealth != null) playerHealth.OnHealthChanged += HandleHealthChanged;
        if (experienceSystem != null) experienceSystem.OnExpChanged += HandleExpChanged;
        if (levelSystem != null) levelSystem.OnLevelUp += HandleLevelUp;
        if (upgradeSystem != null) upgradeSystem.OnChoicesChanged += HandleChoicesChanged;
    }

    private void UnsubscribeEvents()
    {
        if (playerHealth != null) playerHealth.OnHealthChanged -= HandleHealthChanged;
        if (experienceSystem != null) experienceSystem.OnExpChanged -= HandleExpChanged;
        if (levelSystem != null) levelSystem.OnLevelUp -= HandleLevelUp;
        if (upgradeSystem != null) upgradeSystem.OnChoicesChanged -= HandleChoicesChanged;
    }

    private void Update()
    {
        UpdateWaveDisplay();
        UpdateGrappleDisplay();
        UpdateGasDisplay();
        UpdateHeatDisplay();

        if (upgradePanel != null && upgradePanel.activeSelf && !HasActiveChoices())
        {
            upgradePanel.SetActive(false);
        }
    }

    private void UpdateGasDisplay()
    {
        if (gasFill == null || gasTank == null) return;
        float ratio = gasTank.Normalized;
        gasFill.fillAmount = ratio;
        bool warning = ratio <= .25f || gasTank.LockedOut;
        gasFill.color = warning && Time.unscaledTime % .5f < .25f ? HeatOverheatColor : ExpFillColor;
        if (gasText != null)
        {
            int tenths = Mathf.RoundToInt(gasTank.Gas * 10f);
            if (tenths != lastGasTenths)
            {
                lastGasTenths = tenths;
                gasText.text = gasTank.LockedOut ? "GAS LOCK" : $"GAS {Mathf.CeilToInt(gasTank.Gas)}";
            }
        }
    }

    private bool HasActiveChoices()
    {
        return upgradeSystem != null &&
               upgradeSystem.CurrentChoices != null &&
               upgradeSystem.CurrentChoices.Count > 0;
    }

    private void RefreshAll()
    {
        if (playerHealth != null)
        {
            HandleHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        UpdateExpDisplay();
        UpdateWaveDisplay();
        UpdateGrappleDisplay();
        UpdateHeatDisplay();
        HandleChoicesChanged(upgradeSystem != null ? upgradeSystem.CurrentChoices : null);
    }

    private void HandleHealthChanged(float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        if (healthFill != null) healthFill.fillAmount = ratio;
        if (healthText != null) healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    private void HandleExpChanged(float _) => UpdateExpDisplay();
    private void HandleLevelUp(int _) => UpdateExpDisplay();

    private void UpdateExpDisplay()
    {
        if (experienceSystem == null || levelSystem == null) return;
        float ratio = levelSystem.ExpToNext > 0f
            ? Mathf.Clamp01(experienceSystem.CurrentExp / levelSystem.ExpToNext)
            : 0f;
        if (expFill != null) expFill.fillAmount = ratio;
        if (levelText != null) levelText.text = $"LV {levelSystem.Level}";
    }

    private void UpdateWaveDisplay()
    {
        if (waveManager == null || waveText == null) return;

        WaveState state = waveManager.State;
        int waveIndex = waveManager.CurrentWaveIndex;
        int totalWaves = waveManager.TotalWaves;
        int tenths = state == WaveState.Intermission
            ? Mathf.CeilToInt(waveManager.IntermissionRemaining * 10f)
            : -1;

        if (state == lastWaveState && waveIndex == lastWaveIndex && totalWaves == lastTotalWaves && tenths == lastIntermissionTenths)
        {
            return;
        }

        lastWaveState = state;
        lastWaveIndex = waveIndex;
        lastTotalWaves = totalWaves;
        lastIntermissionTenths = tenths;

        switch (state)
        {
            case WaveState.Active:
                waveText.text = $"WAVE {waveIndex + 1}/{totalWaves}";
                break;
            case WaveState.Intermission:
                waveText.text = $"NEXT WAVE IN {tenths * 0.1f:0.0}s";
                break;
            case WaveState.Finished:
                waveText.text = "ALL WAVES CLEARED";
                break;
            default:
                waveText.text = "WAVE READY";
                break;
        }
    }

    private void UpdateGrappleDisplay()
    {
        if (grappleSystem == null || grappleFill == null || grappleText == null) return;

        GrappleSystem.GrappleState state = grappleSystem.State;
        if (crosshairImage != null) crosshairImage.color = grappleSystem.HasValidAimTarget ? GrappleReadyColor : TextColor;
        float fill = 1f;
        if ((state == GrappleSystem.GrappleState.Cooldown || state == GrappleSystem.GrappleState.Retracting) && grappleSystem.CooldownDuration > 0f)
        {
            fill = 1f - Mathf.Clamp01(grappleSystem.CooldownRemaining / grappleSystem.CooldownDuration);
        }

        if (state == lastGrappleState && Mathf.Abs(fill - lastGrappleFill) < 0.01f)
        {
            return;
        }

        lastGrappleState = state;
        lastGrappleFill = fill;
        grappleFill.fillAmount = fill;

        switch (state)
        {
            case GrappleSystem.GrappleState.Ready:
                grappleFill.color = GrappleReadyColor;
                grappleText.text = "GRAPPLE READY";
                break;
            case GrappleSystem.GrappleState.Flying:
                grappleFill.color = GrappleReadyColor;
                grappleText.text = "FLYING";
                break;
            case GrappleSystem.GrappleState.Attached:
                grappleFill.color = GrappleReadyColor;
                grappleText.text = "SWINGING";
                break;
            case GrappleSystem.GrappleState.Retracting:
                grappleFill.color = GrappleCooldownColor;
                grappleText.text = "COOLDOWN";
                break;
            case GrappleSystem.GrappleState.Cooldown:
                grappleFill.color = GrappleCooldownColor;
                grappleText.text = "COOLDOWN";
                break;
        }
    }

    private void UpdateHeatDisplay()
    {
        if (abilitySystem == null || heatFill == null) return;

        float heat = Mathf.Clamp01(abilitySystem.Heat01);
        bool overheated = abilitySystem.IsOverheated;

        if (overheated == lastOverheated && Mathf.Abs(heat - lastHeat01) < 0.005f)
        {
            return;
        }

        lastHeat01 = heat;
        lastOverheated = overheated;
        heatFill.fillAmount = heat;

        if (overheated)
        {
            heatFill.color = HeatOverheatColor;
        }
        else if (heat >= 0.8f)
        {
            heatFill.color = HeatWarnColor;
        }
        else
        {
            heatFill.color = HeatNormalColor;
        }

        if (overheatText != null && overheatText.gameObject.activeSelf != overheated)
        {
            overheatText.gameObject.SetActive(overheated);
        }
    }

    private void HandleChoicesChanged(IReadOnlyList<UpgradeData> choices)
    {
        if (upgradePanel == null) return;

        bool hasChoices = choices != null && choices.Count > 0;
        upgradePanel.SetActive(hasChoices);
        if (!hasChoices) return;

        for (int i = 0; i < upgradeCards.Length; i++)
        {
            bool active = i < choices.Count && choices[i] != null;
            upgradeCards[i].SetActive(active);
            if (!active) continue;

            upgradeTitles[i].text = $"[{i + 1}] {choices[i].displayName}";
            upgradeDescriptions[i].text = choices[i].description;
        }
    }

    private void BuildHud()
    {
        GameObject canvasGo = new GameObject("HudCanvas");
        canvasGo.transform.SetParent(transform, false);
        hudCanvas = canvasGo.AddComponent<Canvas>();

        if (targetCamera != null)
        {
            hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            hudCanvas.worldCamera = targetCamera;
            hudCanvas.planeDistance = targetCamera.nearClipPlane + cameraPlaneOffset;
            hudCanvas.sortingOrder = 10;
        }
        else
        {
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 20;
        }

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640f, 360f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        hudCanvas.pixelPerfect = true;

        RectTransform root = canvasGo.GetComponent<RectTransform>();

        // 1. Health Bar (bottom-center, clear of both hands)
        RectTransform hpPanel = CreateBorderedPanel(root, "HealthPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), healthBarPosition, healthBarSize, PanelDark);
        healthFill = CreateFillBar(hpPanel, HealthBgColor, HealthFillColor);
        healthText = CreateText(hpPanel, "HealthText", "100 / 100", 10, TextAnchor.MiddleCenter, TextColor);

        // 2. EXP Bar + LV (bottom-center, above health bar)
        RectTransform expPanel = CreateBorderedPanel(root, "ExpPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), expBarPosition, expBarSize, PanelDark);
        expFill = CreateFillBar(expPanel, ExpBgColor, ExpFillColor);
        levelText = CreateText(expPanel, "LevelText", "LV 1", 9, TextAnchor.MiddleLeft, TextColor, new Vector2(4f, 0f));

        // 2b. Energy Beam Heat Bar (bottom-center, above EXP bar)
        RectTransform heatPanel = CreateBorderedPanel(root, "HeatPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), heatBarPosition, heatBarSize, PanelDark);
        heatFill = CreateFillBar(heatPanel, PanelMid, HeatNormalColor);
        overheatText = CreateText(heatPanel, "OverheatText", "OVERHEAT", 8, TextAnchor.MiddleCenter, TextColor);
        overheatText.gameObject.SetActive(false);

        // 3. Wave Info (top-center)
        RectTransform wavePanel = CreateBorderedPanel(root, "WavePanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), wavePanelPosition, wavePanelSize, PanelDark);
        waveText = CreateText(wavePanel, "WaveText", "WAVE READY", 10, TextAnchor.MiddleCenter, TextColor);

        // 4. Grapple Status (bottom-right)
        RectTransform grapplePanel = CreateBorderedPanel(root, "GrapplePanel", new Vector2(1f, 0f), new Vector2(1f, 0f), grapplePanelPosition, grapplePanelSize, PanelDark);
        grappleFill = CreateFillBar(grapplePanel, PanelMid, GrappleReadyColor);
        grappleText = CreateText(grapplePanel, "GrappleText", "GRAPPLE READY", 9, TextAnchor.MiddleCenter, TextColor);

        RectTransform gasPanel = CreateBorderedPanel(root, "GasPanel", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-128f, 12f), new Vector2(82f, 8f), PanelDark);
        gasFill = CreateFillBar(gasPanel, PanelMid, ExpFillColor);
        gasText = CreateText(root, "GasStatus", "GAS 100", 8, TextAnchor.MiddleRight, TextColor);
        RectTransform gasTextRt = gasText.rectTransform;
        gasTextRt.anchorMin = gasTextRt.anchorMax = new Vector2(1f, 0f);
        gasTextRt.pivot = new Vector2(1f, 0f);
        gasTextRt.anchoredPosition = new Vector2(-128f, 20f);
        gasTextRt.sizeDelta = new Vector2(82f, 12f);

        // 5. Crosshair (PROVISIONAL, center dot)
        GameObject crosshairGo = new GameObject("Crosshair");
        crosshairGo.transform.SetParent(root, false);
        RectTransform crossRt = crosshairGo.AddComponent<RectTransform>();
        crossRt.anchorMin = new Vector2(0.5f, 0.5f);
        crossRt.anchorMax = new Vector2(0.5f, 0.5f);
        crossRt.sizeDelta = new Vector2(crosshairSize, crosshairSize);
        crosshairImage = crosshairGo.AddComponent<Image>();
        crosshairImage.color = TextColor;
        crosshairImage.raycastTarget = false;

        // 6. Level-up Choice Panel (center, hidden by default)
        RectTransform upgRt = CreateBorderedPanel(root, "UpgradePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, upgradePanelSize, PanelDark);
        upgradePanel = upgRt.parent.gameObject;
        Text header = CreateText(upgRt, "UpgradeHeader", "LEVEL UP - CHOOSE 1 (KEYS 1 / 2 / 3)", 11, TextAnchor.MiddleCenter, ExpFillColor);
        RectTransform headerRt = header.rectTransform;
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = new Vector2(0f, -6f);
        headerRt.sizeDelta = new Vector2(-16f, 18f);
        header.horizontalOverflow = HorizontalWrapMode.Overflow;
        header.verticalOverflow = VerticalWrapMode.Overflow;

        float cardHeight = 42f;
        float rowGap = 5f;
        float startY = -29f;
        for (int i = 0; i < 3; i++)
        {
            RectTransform card = CreateBorderedPanel(
                upgRt,
                $"UpgradeCard_{i + 1}",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, startY - i * (cardHeight + rowGap)),
                new Vector2(upgradePanelSize.x - 16f, cardHeight),
                PanelMid);
            upgradeCards[i] = card.gameObject;

            upgradeTitles[i] = CreateText(card, "Title", string.Empty, 10, TextAnchor.MiddleLeft, ExpFillColor);
            RectTransform titleRt = upgradeTitles[i].rectTransform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -3f);
            titleRt.sizeDelta = new Vector2(-12f, 17f);
            upgradeTitles[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            upgradeTitles[i].verticalOverflow = VerticalWrapMode.Truncate;

            upgradeDescriptions[i] = CreateText(card, "Desc", string.Empty, 9, TextAnchor.MiddleLeft, TextColor);
            RectTransform descRt = upgradeDescriptions[i].rectTransform;
            descRt.anchorMin = Vector2.zero;
            descRt.anchorMax = Vector2.one;
            descRt.pivot = new Vector2(0.5f, 0f);
            descRt.offsetMin = new Vector2(6f, 3f);
            descRt.offsetMax = new Vector2(-6f, -22f);
            upgradeDescriptions[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            upgradeDescriptions[i].verticalOverflow = VerticalWrapMode.Truncate;
        }

        upgradePanel.SetActive(false);

#if UNITY_EDITOR
        LogLargeActiveHudGraphicsTemp();
#endif
    }

#if UNITY_EDITOR
    // TEMP: Safety log to detect any active HUD Graphic larger than 200x100 reference pixels at Play start.
    private void LogLargeActiveHudGraphicsTemp()
    {
        if (hudCanvas == null) return;
        Graphic[] graphics = hudCanvas.GetComponentsInChildren<Graphic>(false);
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic g = graphics[i];
            Rect r = g.rectTransform.rect;
            if (r.width > 200f && r.height > 100f)
            {
                Debug.LogWarning($"[TEMP HUD Check] Active large HUD Graphic at Play start: {g.gameObject.name} ({r.width:0.#}x{r.height:0.#})", g.gameObject);
            }
        }
    }
#endif

    private RectTransform CreateBorderedPanel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color bgColor)
    {
        GameObject borderGo = new GameObject(name);
        borderGo.transform.SetParent(parent, false);
        RectTransform borderRt = borderGo.AddComponent<RectTransform>();
        borderRt.anchorMin = anchorMin;
        borderRt.anchorMax = anchorMax;
        borderRt.pivot = anchorMin;
        borderRt.anchoredPosition = anchoredPos;
        borderRt.sizeDelta = size;
        Image borderImg = borderGo.AddComponent<Image>();
        borderImg.color = BorderColor;
        borderImg.raycastTarget = false;

        GameObject innerGo = new GameObject("Inner");
        innerGo.transform.SetParent(borderRt, false);
        RectTransform innerRt = innerGo.AddComponent<RectTransform>();
        innerRt.anchorMin = Vector2.zero;
        innerRt.anchorMax = Vector2.one;
        innerRt.offsetMin = new Vector2(1f, 1f);
        innerRt.offsetMax = new Vector2(-1f, -1f);
        Image innerImg = innerGo.AddComponent<Image>();
        innerImg.color = bgColor;
        innerImg.raycastTarget = false;

        return innerRt;
    }

    private Image CreateFillBar(RectTransform parent, Color bgColor, Color fillColor)
    {
        GameObject bgGo = new GameObject("BarBg");
        bgGo.transform.SetParent(parent, false);
        RectTransform bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bgImg = bgGo.AddComponent<Image>();
        bgImg.color = bgColor;
        bgImg.raycastTarget = false;

        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(bgRt, false);
        RectTransform fillRt = fillGo.AddComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        Image fillImg = fillGo.AddComponent<Image>();
        fillImg.sprite = whiteSprite;
        fillImg.color = fillColor;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 1f;
        fillImg.raycastTarget = false;
        return fillImg;
    }

    private Text CreateText(RectTransform parent, string name, string content, int fontSize, TextAnchor alignment, Color color, Vector2 offset = default)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(Mathf.Max(0f, offset.x), Mathf.Max(0f, offset.y));
        rt.offsetMax = new Vector2(Mathf.Min(0f, offset.x), Mathf.Min(0f, offset.y));

        Text text = go.AddComponent<Text>();
        text.font = hudFont;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.text = content;
        text.raycastTarget = false;
        return text;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }
}
