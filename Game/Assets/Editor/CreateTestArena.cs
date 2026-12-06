using System.Collections.Generic;
using DoAn2.Visual;
using DoAn2.Visual.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CreateTestArena
{
    private const string ScenePath = "Assets/Scenes/TestArena.unity";
    private const string MaterialFolder = "Assets/Materials";
    private const string PrefabFolder = "Assets/Prefabs";
    private const string UpgradeDataFolder = "Assets/Data/Upgrades";
    private const string WaveDataFolder = "Assets/Data/Waves";
    private const string TestWaveConfigPath = WaveDataFolder + "/TestWaveConfig.asset";
    private const string EnemyPrefabPath = PrefabFolder + "/EnemyPlaceholder.prefab";
    private const string ExpOrbPrefabPath = PrefabFolder + "/ExpOrb.prefab";

    [MenuItem("Tools/DoAn2/Create TestArena")]
    private static void Create()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCube("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f));
        CreateCube("Obstacle_Low", new Vector3(3f, 0.5f, 4f), new Vector3(2f, 1f, 2f));
        CreateCube("Obstacle_Tall", new Vector3(-4f, 1f, 7f), new Vector3(2f, 2f, 2f));
        CreateCube("Obstacle_Wall", new Vector3(6f, 1f, 10f), new Vector3(4f, 2f, 1f));
        CreateCube("Jump_Step", new Vector3(-2f, 0.25f, 4f), new Vector3(2f, 0.5f, 2f));
        CreateCube("Jump_Step_Top", new Vector3(-2f, 0.75f, 6f), new Vector3(2f, 0.5f, 2f));

        CreateGrappleTestCases();

        GameObject lightObject = new GameObject("Directional Light", typeof(Light));
        Light light = lightObject.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        GameObject player = new GameObject("Player", typeof(CharacterController), typeof(KeyboardMouseInput), typeof(PlayerMovement));
        player.transform.position = new Vector3(0f, 1f, 0f);

        CharacterController characterController = player.GetComponent<CharacterController>();
        characterController.height = 1.8f;
        characterController.radius = 0.4f;
        characterController.center = new Vector3(0f, 0.9f, 0f);

        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        cameraObject.transform.localRotation = Quaternion.identity;
        CameraController cameraController = cameraObject.AddComponent<CameraController>();
        cameraController.PlayerBody = player.transform;
        cameraObject.AddComponent<PixelRenderController>();
        Transform rightHandMuzzle = CreateHandsRig(cameraObject.transform);
        GrappleSystem grappleSystem = player.AddComponent<GrappleSystem>();
        grappleSystem.PlayerCamera = cameraObject.GetComponent<Camera>();

        EnergyBeamData beamData = GetOrCreateEnergyBeamData();
        Material beamMaterial = GetOrCreateEnergyBeamMaterial();

        EnergyBeamAbility beamAbility = player.AddComponent<EnergyBeamAbility>();
        beamAbility.Data = beamData;

        AbilitySystem abilitySystem = player.AddComponent<AbilitySystem>();
        abilitySystem.PlayerCamera = cameraObject.GetComponent<Camera>();

        EnergyBeamVisual beamVisual = player.AddComponent<EnergyBeamVisual>();
        beamVisual.AbilitySystemRef = abilitySystem;
        beamVisual.MuzzleTransform = rightHandMuzzle;
        beamVisual.BeamMaterial = beamMaterial;

        Health playerHealth = player.AddComponent<Health>();
        playerHealth.MaxHealth = 100f;

        player.AddComponent<ExperienceSystem>();
        player.AddComponent<LevelSystem>();
        UpgradeSystem upgradeSystem = player.AddComponent<UpgradeSystem>();
        upgradeSystem.SetUpgradePool(CreateOrUpdateTestUpgrades());

        ExpOrb expOrbPrefab = CreateOrUpdateExpOrbPrefab();
        GameObject enemyPrefab = CreateOrUpdateEnemyPrefab(expOrbPrefab);
        CreateCombatTestCases(enemyPrefab);

        WaveConfig waveConfig = CreateOrUpdateTestWaveConfig(enemyPrefab.GetComponent<EnemyController>());
        GameObject waveManagerObject = new GameObject("WaveManager");
        WaveManager waveManager = waveManagerObject.AddComponent<WaveManager>();
        waveManager.Configure(waveConfig, player.transform, playerHealth);

        DebugCombatTools debugCombat = player.AddComponent<DebugCombatTools>();
        debugCombat.PlayerCamera = cameraObject.GetComponent<Camera>();
        debugCombat.EnemyPrefab = enemyPrefab;

        GameObject existingHud = GameObject.Find("HUD");
        if (existingHud != null)
        {
            Object.DestroyImmediate(existingHud);
        }

        GameObject hudObject = new GameObject("HUD");
        HudController hud = hudObject.AddComponent<HudController>();
        hud.Configure(
            playerHealth,
            player.GetComponent<ExperienceSystem>(),
            player.GetComponent<LevelSystem>(),
            waveManager,
            player.GetComponent<GrappleSystem>(),
            player.GetComponent<UpgradeSystem>(),
            cameraObject.GetComponent<Camera>());

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    private static Transform CreateHandsRig(Transform cameraTransform)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        ColorUtility.TryParseHtmlString("#4A5060", out Color leftStoneDark);
        ColorUtility.TryParseHtmlString("#727889", out Color leftStoneLight);
        ColorUtility.TryParseHtmlString("#1FA7A8", out Color leftTeal);
        ColorUtility.TryParseHtmlString("#2A2E38", out Color rightDark);
        ColorUtility.TryParseHtmlString("#4FE3D5", out Color rightCyan);

        Material leftStoneDarkMat = GetOrCreateAnchorMaterial("Hand_LeftStoneDark.mat", leftStoneDark);
        Material leftStoneLightMat = GetOrCreateAnchorMaterial("Hand_LeftStoneLight.mat", leftStoneLight);
        Material leftTealMat = GetOrCreateAnchorMaterial("Hand_LeftTealAccent.mat", leftTeal);
        Material rightDarkMat = GetOrCreateAnchorMaterial("Hand_RightDark.mat", rightDark);
        Material rightCyanMat = GetOrCreateAnchorMaterial("Hand_RightCyanAccent.mat", rightCyan);

        GameObject rigObject = new GameObject("HandsRig");
        rigObject.transform.SetParent(cameraTransform, false);
        HandsRig handsRig = rigObject.AddComponent<HandsRig>();

        EnsureVoxelVisualsBuilt();

        GameObject leftSlot = new GameObject("LeftHandSlot");
        leftSlot.transform.SetParent(rigObject.transform, false);
        handsRig.LeftHandSlot = leftSlot.transform;
        AttachVisualChild(leftSlot.transform, VoxelModelBuilder.LeftHandPrefabPath, "LeftHand", Vector3.zero);

        GameObject rightSlot = new GameObject("RightHandSlot");
        rightSlot.transform.SetParent(rigObject.transform, false);
        handsRig.RightHandSlot = rightSlot.transform;
        AttachVisualChild(rightSlot.transform, VoxelModelBuilder.RightHandPrefabPath, "RightHand", Vector3.zero);

        GameObject rightMuzzle = new GameObject("RightHandMuzzle");
        rightMuzzle.transform.SetParent(rightSlot.transform, false);
        rightMuzzle.transform.localPosition = new Vector3(0f, 0.02f, 0.25f);
        rightMuzzle.transform.localRotation = Quaternion.identity;
        return rightMuzzle.transform;
    }

    private static EnergyBeamData GetOrCreateEnergyBeamData()
    {
        const string dataFolder = "Assets/Data";
        const string abilitiesFolder = "Assets/Data/Abilities";
        const string assetPath = "Assets/Data/Abilities/EnergyBeam.asset";

        if (!AssetDatabase.IsValidFolder(dataFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Data");
        }
        if (!AssetDatabase.IsValidFolder(abilitiesFolder))
        {
            AssetDatabase.CreateFolder(dataFolder, "Abilities");
        }

        EnergyBeamData existing = AssetDatabase.LoadAssetAtPath<EnergyBeamData>(assetPath);
        if (existing != null)
        {
            return existing;
        }

        EnergyBeamData created = ScriptableObject.CreateInstance<EnergyBeamData>();
        AssetDatabase.CreateAsset(created, assetPath);
        return created;
    }

    private static Material GetOrCreateEnergyBeamMaterial()
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        const string matPath = "Assets/Materials/EnergyBeam.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (existing != null)
        {
            return existing;
        }

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        Material created = new Material(shader);
        if (ColorUtility.TryParseHtmlString("#4FE3D5", out Color cyan))
        {
            created.color = cyan;
        }
        AssetDatabase.CreateAsset(created, matPath);
        return created;
    }

    private static void EnsureVoxelVisualsBuilt()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(VoxelModelBuilder.EnemyGolemPrefabPath) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(VoxelModelBuilder.ExpCrystalPrefabPath) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(VoxelModelBuilder.LeftHandPrefabPath) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(VoxelModelBuilder.RightHandPrefabPath) == null)
        {
            VoxelModelBuilder.BuildAll();
        }
    }

    private static GameObject AttachVisualChild(Transform parent, string prefabPath, string childName, Vector3 localPosition)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }

        GameObject visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (visualPrefab == null)
        {
            return null;
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, parent);
        instance.name = childName;
        instance.transform.localPosition = localPosition;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
        {
            Object.DestroyImmediate(col);
        }

        return instance;
    }

    private static void CreateHandCube(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = localPos;
        cube.transform.localScale = localScale;
        Collider col = cube.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }
        cube.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void CreateGrappleTestCases()
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        Material allowedMaterial = GetOrCreateAnchorMaterial("GrappleAnchor_Allowed.mat", new Color(0.1f, 1f, 0.2f));
        Material disallowedMaterial = GetOrCreateAnchorMaterial("GrappleAnchor_Disallowed.mat", new Color(1f, 0.15f, 0.8f));

        CreateCube("Grapple_Pillar", new Vector3(-8f, 3f, 15f), new Vector3(4f, 6f, 4f)).isStatic = true;
        CreateAnchor("GrappleAnchor_HighPillar", new Vector3(-6f, 6.6f, 15f), true, allowedMaterial);
        CreateAnchor("GrappleAnchor_MediumOpen", new Vector3(0f, 2f, 12f), true, allowedMaterial);
        CreateAnchor("GrappleAnchor_OutOfRange", new Vector3(7f, 2f, 32f), true, allowedMaterial);

        CreateCube("Grapple_BlockingWall", new Vector3(-7f, 1.5f, 9f), new Vector3(5f, 3f, 1f)).isStatic = true;
        CreateAnchor("GrappleAnchor_BehindWall", new Vector3(-7f, 2f, 14f), true, allowedMaterial);
        CreateAnchor("GrappleAnchor_Disallowed", new Vector3(12f, 2f, 8f), false, disallowedMaterial);
    }

    private static GameObject CreateAnchor(string objectName, Vector3 position, bool allowGrapple, Material material)
    {
        GameObject anchorObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        anchorObject.name = objectName;
        anchorObject.transform.position = position;
        anchorObject.transform.localScale = Vector3.one * 0.8f;
        anchorObject.isStatic = true;
        anchorObject.GetComponent<Renderer>().sharedMaterial = material;
        anchorObject.AddComponent<GrappleAnchor>().ConfigureForTest(allowGrapple);
        return anchorObject;
    }

    private static Material GetOrCreateAnchorMaterial(string fileName, Color color)
    {
        string path = MaterialFolder + "/" + fileName;
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            material.name = fileName.Replace(".mat", string.Empty);
            AssetDatabase.CreateAsset(material, path);
        }

        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject CreateOrUpdateEnemyPrefab(ExpOrb expOrbPrefab)
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        EnsureVoxelVisualsBuilt();

        GameObject tempEnemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        tempEnemy.name = "EnemyPlaceholder";
        Object.DestroyImmediate(tempEnemy.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(tempEnemy.GetComponent<MeshFilter>());

        GameObject golemVisual = AttachVisualChild(tempEnemy.transform, VoxelModelBuilder.EnemyGolemPrefabPath, "EnemyGolem", new Vector3(0f, -1f, 0f));
        if (golemVisual != null)
        {
            golemVisual.AddComponent<EnemyGolemBob>();
        }

        Rigidbody rb = tempEnemy.AddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        Health health = tempEnemy.AddComponent<Health>();
        health.MaxHealth = 30f;

        tempEnemy.AddComponent<EnemyController>();
        tempEnemy.AddComponent<HitFlash>();
        EnemyExpDrop expDrop = tempEnemy.AddComponent<EnemyExpDrop>();
        expDrop.ExpOrbPrefab = expOrbPrefab;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempEnemy, EnemyPrefabPath);
        Object.DestroyImmediate(tempEnemy);
        return prefab;
    }

    private static ExpOrb CreateOrUpdateExpOrbPrefab()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        EnsureVoxelVisualsBuilt();

        GameObject tempOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        tempOrb.name = "ExpOrb";
        Object.DestroyImmediate(tempOrb.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(tempOrb.GetComponent<MeshFilter>());

        SphereCollider collider = tempOrb.GetComponent<SphereCollider>();
        if (collider != null)
        {
            collider.isTrigger = true;
            collider.radius = 0.175f;
        }

        AttachVisualChild(tempOrb.transform, VoxelModelBuilder.ExpCrystalPrefabPath, "ExpCrystal", Vector3.zero);

        tempOrb.AddComponent<ExpOrb>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempOrb, ExpOrbPrefabPath);
        Object.DestroyImmediate(tempOrb);
        return prefab.GetComponent<ExpOrb>();
    }

    private static List<UpgradeData> CreateOrUpdateTestUpgrades()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data"))
        {
            AssetDatabase.CreateFolder("Assets", "Data");
        }

        if (!AssetDatabase.IsValidFolder(UpgradeDataFolder))
        {
            AssetDatabase.CreateFolder("Assets/Data", "Upgrades");
        }

        return new List<UpgradeData>
        {
            GetOrCreateTestUpgrade("TestUpgrade_A_MaxHealth.asset", "test_max_health_a", "TEST Upgrade A (+Max Health)", "Raises max and current HP by 25 (TEST).", UpgradeEffectType.AddMaxHealth, 25f),
            GetOrCreateTestUpgrade("TestUpgrade_B_MoveSpeed.asset", "test_move_speed_b", "TEST Upgrade B (Move Speed x1.1)", "Multiplies move speed by 1.1 (TEST).", UpgradeEffectType.MultiplyMoveSpeed, 1.1f),
            GetOrCreateTestUpgrade("TestUpgrade_C_LogOnly.asset", "test_log_only_c", "TEST Upgrade C (Log Only)", "Logs selection only; no gameplay effect (TEST).", UpgradeEffectType.LogOnly, 0f),
            GetOrCreateTestUpgrade("TestUpgrade_D_MaxHealthLarge.asset", "test_max_health_d", "TEST Upgrade D (+Max Health, larger)", "Raises max and current HP by 50 (TEST).", UpgradeEffectType.AddMaxHealth, 50f)
        };
    }

    private static UpgradeData GetOrCreateTestUpgrade(string fileName, string id, string displayName, string description, UpgradeEffectType effectType, float value)
    {
        string path = UpgradeDataFolder + "/" + fileName;
        UpgradeData asset = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<UpgradeData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.id = id;
        asset.displayName = displayName;
        asset.description = description;
        asset.effectType = effectType;
        asset.value = value;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static void CreateCombatTestCases(GameObject enemyPrefab)
    {
        Material dummyMaterial = GetOrCreateAnchorMaterial("TargetDummy.mat", new Color(0.9f, 0.7f, 0.2f));

        CreateTargetDummy("TargetDummy_1", new Vector3(-2.5f, 1f, 8f), dummyMaterial);
        CreateTargetDummy("TargetDummy_2", new Vector3(2.5f, 1f, 8f), dummyMaterial);

        if (enemyPrefab != null)
        {
            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab);
            enemy.transform.position = new Vector3(0f, 1f, 18f);
        }
    }

    private static void CreateTargetDummy(string objectName, Vector3 position, Material material)
    {
        GameObject dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        dummy.name = objectName;
        dummy.transform.position = position;
        dummy.GetComponent<Renderer>().sharedMaterial = material;

        Health health = dummy.AddComponent<Health>();
        health.MaxHealth = 100f;
        dummy.AddComponent<TargetDummy>();
    }

    private static WaveConfig CreateOrUpdateTestWaveConfig(EnemyController enemyPrefab)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data"))
        {
            AssetDatabase.CreateFolder("Assets", "Data");
        }
        if (!AssetDatabase.IsValidFolder(WaveDataFolder))
        {
            AssetDatabase.CreateFolder("Assets/Data", "Waves");
        }

        WaveConfig config = AssetDatabase.LoadAssetAtPath<WaveConfig>(TestWaveConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<WaveConfig>();
            AssetDatabase.CreateAsset(config, TestWaveConfigPath);
        }

        // PROVISIONAL TEST values; GDD 8.2 leaves difficulty curve and counts TBD.
        List<WaveDefinition> waves = new List<WaveDefinition>
        {
            new WaveDefinition(
                "TEST Wave 1",
                new List<SpawnGroup> { new SpawnGroup(enemyPrefab, 5, 0f, 1.0f) },
                5f, 1.0f, 1.0f, 1.0f),
            new WaveDefinition(
                "TEST Wave 2",
                new List<SpawnGroup> { new SpawnGroup(enemyPrefab, 8, 0f, 0.9f) },
                5f, 1.1f, 1.0f, 1.0f),
            new WaveDefinition(
                "TEST Wave 3",
                new List<SpawnGroup>
                {
                    new SpawnGroup(enemyPrefab, 6, 0f, 0.8f),
                    new SpawnGroup(enemyPrefab, 6, 5f, 0.8f)
                },
                5f, 1.25f, 1.1f, 1.05f),
            new WaveDefinition(
                "TEST Wave 4",
                new List<SpawnGroup> { new SpawnGroup(enemyPrefab, 16, 0f, 0.7f) },
                5f, 1.4f, 1.2f, 1.1f),
            new WaveDefinition(
                "TEST Wave 5",
                new List<SpawnGroup> { new SpawnGroup(enemyPrefab, 20, 0f, 0.6f) },
                5f, 1.6f, 1.3f, 1.15f)
        };

        config.SetWaves(waves);
        EditorUtility.SetDirty(config);
        return config;
    }

    private static GameObject CreateCube(string objectName, Vector3 position, Vector3 scale)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = objectName;
        cube.transform.position = position;
        cube.transform.localScale = scale;
        return cube;
    }
}
