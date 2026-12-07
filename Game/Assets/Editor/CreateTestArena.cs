using System.Collections.Generic;
using System.IO;
using DoAn2.Visual;
using DoAn2.Visual.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine.AI;

public static partial class CreateTestArena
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
    private static void Create() => CreateScene(0);

    [MenuItem("Tools/DoAn2/Create SwingArena")]
    private static void CreateSwingArena() => CreateScene(1);

    private static void CreateScene(int sceneType)
    {
        bool swingArena = sceneType == 1;
        bool ruinedCity = sceneType == 2;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        string previousScenePath = SceneManager.GetActiveScene().path;
        string outputPath = ruinedCity ? RuinedCityScenePath : swingArena ? "Assets/Scenes/SwingArena.unity" : ScenePath;
        try
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            if (ruinedCity) CreateRuinedCityGeometry();
            else if (swingArena) CreateSwingArenaGeometry();
            else
            {
                CreateCube("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), true).isStatic = true;
                CreateCube("Obstacle_Low", new Vector3(3f, 0.5f, 4f), new Vector3(2f, 1f, 2f)).isStatic = true;
                CreateCube("Obstacle_Tall", new Vector3(-4f, 1f, 7f), new Vector3(2f, 2f, 2f)).isStatic = true;
                CreateCube("Obstacle_Wall", new Vector3(6f, 1f, 10f), new Vector3(4f, 2f, 1f)).isStatic = true;
                CreateCube("Jump_Step", new Vector3(-2f, 0.25f, 4f), new Vector3(2f, 0.5f, 2f)).isStatic = true;
                CreateCube("Jump_Step_Top", new Vector3(-2f, 0.75f, 6f), new Vector3(2f, 0.5f, 2f)).isStatic = true;
                CreateGrappleTestCases();
            }

            GameObject lightObject = new GameObject("Directional Light", typeof(Light));
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = Hex("#D9C9A3");
            light.intensity = 1.1f;
            if (ruinedCity) light.shadows = LightShadows.None;
            lightObject.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Hex("#727889") * 0.45f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#727889") * 0.4f;
            RenderSettings.ambientEquatorColor = Hex("#4A5060") * 0.35f;
            RenderSettings.ambientGroundColor = Hex("#2A2E38") * 0.3f;
            RenderSettings.fog = false;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex("#4A5060");
            RenderSettings.fogStartDistance = 12f;
            RenderSettings.fogEndDistance = 45f;

            if (swingArena) CreateSwingNavMesh();
            if (ruinedCity) CreateRuinedCityNavMesh();

            GameObject player = new GameObject("Player", typeof(CharacterController), typeof(KeyboardMouseInput), typeof(PlayerMovement));
            player.transform.position = ruinedCity || swingArena ? new Vector3(0f, 0.1f, -22f) : new Vector3(0f, 1f, 0f);

            CharacterController characterController = player.GetComponent<CharacterController>();
            characterController.height = 1.8f;
            characterController.radius = 0.4f;
            characterController.center = new Vector3(0f, 0.9f, 0f);

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera mainCam = cameraObject.GetComponent<Camera>();
            mainCam.farClipPlane = 650f;
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = Hex("#4A5060");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            cameraObject.transform.localRotation = Quaternion.identity;
            CameraController cameraController = cameraObject.AddComponent<CameraController>();
            cameraController.PlayerBody = player.transform;
            player.GetComponent<PlayerMovement>().MovementCamera = cameraObject.transform;
            cameraObject.AddComponent<PixelRenderController>();
            Transform rightHandMuzzle = CreateHandsRig(cameraObject.transform);
            Transform leftHandMuzzle = cameraObject.transform.Find("HandsRig/LeftHandSlot/LeftHand/LeftWristHookAnchor");
            GrappleSystem grappleSystem = player.AddComponent<GrappleSystem>();
            grappleSystem.PlayerCamera = cameraObject.GetComponent<Camera>();
            grappleSystem.Muzzle = leftHandMuzzle;
            GrappleRopeVisual ropeVisual = player.AddComponent<GrappleRopeVisual>();
            SerializedObject ropeSerialized = new SerializedObject(ropeVisual);
            ropeSerialized.FindProperty("grapple").objectReferenceValue = grappleSystem;
            ropeSerialized.FindProperty("muzzle").objectReferenceValue = leftHandMuzzle;
            ropeSerialized.ApplyModifiedPropertiesWithoutUndo();
            cameraObject.AddComponent<SpeedFovEffect>();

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
            if (ruinedCity) waveManager.SetSpawnDistanceBand(35f, 70f);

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
            hud.AbilitySystemRef = abilitySystem;

            GameObject spawnMarker = new GameObject("PlayerSpawnPoint");
            spawnMarker.transform.position = player.transform.position;
            debugCombat.SpawnPoint = spawnMarker.transform;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, outputPath);
            AssetDatabase.SaveAssets();
            if (ruinedCity)
            {
                EnsureBuildSettingsScene(outputPath);
                EnsureBuildSettingsScene("Assets/Scenes/SwingArena.unity");
                cityTimer.Stop();
                Debug.Log($"RuinedCity generated | seed={citySeed} | buildings={cityBuildingCount} | estimatedRenderBatches={cityRenderBatches} | shadows=off | lights=1 directional, 0 per-building | colliders={cityColliderCount} | hookCoverage={cityCoverage:P1} | generation={cityTimer.ElapsedMilliseconds}ms");
            }
            EditorSceneManager.OpenScene(outputPath, OpenSceneMode.Single);
        }
        catch
        {
            string recoveryPath = !string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath) ? previousScenePath : outputPath;
            if (File.Exists(recoveryPath)) EditorSceneManager.OpenScene(recoveryPath, OpenSceneMode.Single);
            throw;
        }
    }

    private static void EnsureBuildSettingsScene(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path != scenePath) continue;
            if (!scenes[i].enabled)
            {
                scenes[i].enabled = true;
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            return;
        }
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void CreateSwingArenaGeometry()
    {
        CreateCube("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(140f, 1f, 140f), true).isStatic = true;
        CreateCube("NorthWall", new Vector3(0f, 17.5f, 68f), new Vector3(140f, 35f, 4f)).isStatic = true;
        CreateCube("SouthWall", new Vector3(0f, 17.5f, -68f), new Vector3(140f, 35f, 4f)).isStatic = true;
        CreateCube("EastWall", new Vector3(68f, 17.5f, 0f), new Vector3(4f, 35f, 140f)).isStatic = true;
        CreateCube("WestWall", new Vector3(-68f, 17.5f, 0f), new Vector3(4f, 35f, 140f)).isStatic = true;
        CreateBoundary("BoundaryNorth", new Vector3(0f, 60f, 70f), new Vector3(140f, 120f, 4f));
        CreateBoundary("BoundarySouth", new Vector3(0f, 60f, -70f), new Vector3(140f, 120f, 4f));
        CreateBoundary("BoundaryEast", new Vector3(70f, 60f, 0f), new Vector3(4f, 120f, 140f));
        CreateBoundary("BoundaryWest", new Vector3(-70f, 60f, 0f), new Vector3(4f, 120f, 140f));
        int[] towers = {28,40,34,45,28,40,34,45};
        Vector3[] towerPos = new Vector3[8];
        for (int i=0;i<8;i++) { float a=i*Mathf.PI/4f; Vector3 p=new Vector3(Mathf.Cos(a)*48f,0f,Mathf.Sin(a)*48f); towerPos[i]=p;
            CreateCube("Tower_"+i,p+Vector3.up*(towers[i]*0.5f),new Vector3(8f,towers[i],8f)).isStatic=true;
            CreateCube("TowerTop_"+i,p+Vector3.up*(towers[i]+0.75f),new Vector3(10f,1.5f,10f)).isStatic=true;
            for(int h=10;h<towers[i];h+=10)
            {
                CreateCube("TowerLedge_"+i+"_"+h+"_N",p+new Vector3(0f,h+0.5f,4.5f),new Vector3(10f,1f,1f)).isStatic=true;
                CreateCube("TowerLedge_"+i+"_"+h+"_S",p+new Vector3(0f,h+0.5f,-4.5f),new Vector3(10f,1f,1f)).isStatic=true;
                CreateCube("TowerLedge_"+i+"_"+h+"_E",p+new Vector3(4.5f,h+0.5f,0f),new Vector3(1f,1f,10f)).isStatic=true;
                CreateCube("TowerLedge_"+i+"_"+h+"_W",p+new Vector3(-4.5f,h+0.5f,0f),new Vector3(1f,1f,10f)).isStatic=true;
            }
        }
        int[] beamHeights={24,30,26,32};
        for(int pair=0;pair<4;pair++){Vector3 a=towerPos[pair*2],b=towerPos[pair*2+1]; Vector3 mid=(a+b)*0.5f; float len=Vector3.Distance(a,b)+8f; GameObject beam=CreateCube("ArchBeam_"+pair,mid+Vector3.up*beamHeights[pair],new Vector3(6f,3f,len)); beam.transform.rotation=Quaternion.LookRotation(b-a); beam.isStatic=true;}
        CreateCube("TempleTier1",new Vector3(0f,2f,0f),new Vector3(34f,4f,34f)).isStatic=true;
        CreateCube("TempleTier2",new Vector3(0f,6f,0f),new Vector3(24f,4f,24f)).isStatic=true;
        CreateCube("TempleTier3",new Vector3(0f,10f,0f),new Vector3(14f,4f,14f)).isStatic=true;
        CreateCube("TempleSpire",new Vector3(0f,25f,0f),new Vector3(3f,26f,3f)).isStatic=true;
        for(int i=0;i<4;i++){Vector3 p=new Vector3((i%2==0?-1:1)*14.5f,11f,(i<2?-1:1)*14.5f);CreateCube("Obelisk_"+i,p,new Vector3(3f,22f,3f)).isStatic=true;}
        for(int side=0;side<4;side++) for(float h=0.175f;h<12f;h+=0.35f){float offset=(h/0.35f)*0.8f; Vector3 p=side==0?new Vector3(0f,h, -19f+offset):side==1?new Vector3(0f,h,19f-offset):side==2?new Vector3(-19f+offset,h,0f):new Vector3(19f-offset,h,0f); GameObject step=CreateCube("TempleStep_"+side+"_"+(int)(h*100),p,new Vector3(8f,0.35f,0.8f)); if(side>=2)step.transform.rotation=Quaternion.Euler(0f,90f,0f); step.isStatic=true;}
        int[] pillars={12,18,22,14,20,16,22,12,18,14,20,16};
        for(int i=0;i<12;i++){float a=(i*30f+15f)*Mathf.Deg2Rad;Vector3 p=new Vector3(Mathf.Cos(a)*28f,0f,Mathf.Sin(a)*28f);CreateCube("Pillar_"+i,p+Vector3.up*(pillars[i]*0.5f),new Vector3(2.5f,pillars[i],2.5f)).isStatic=true;CreateCube("PillarCap_"+i,p+Vector3.up*(pillars[i]+0.5f),new Vector3(4f,1f,4f)).isStatic=true;}
        Physics.SyncTransforms();
        Random.InitState(12345);
        int coverCount=0;
        for(int attempt=0;attempt<400 && coverCount<20;attempt++)
        {
            float angle=Random.Range(0f,Mathf.PI*2f),r=Random.Range(12f,42f),w=Random.Range(2f,5f),d=Random.Range(2f,5f),h=Random.Range(1.2f,2.5f);
            Vector3 p=new Vector3(Mathf.Cos(angle)*r,h*0.5f,Mathf.Sin(angle)*r);
            if(Physics.CheckBox(p,new Vector3(w*0.5f+0.75f,h*0.5f,d*0.5f+0.75f))) continue;
            CreateCube("Cover_"+coverCount,p,new Vector3(w,h,d)).isStatic=true; coverCount++;
        }
        RenderSettings.fogColor=Hex("#727889"); RenderSettings.fogStartDistance=70f; RenderSettings.fogEndDistance=220f;
    }
    private static void CreateSwingNavMesh()
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            string n = go.name;
            if (n.StartsWith("Tower") || n.StartsWith("Pillar") || n.StartsWith("ArchBeam") || n.StartsWith("NorthWall") || n.StartsWith("SouthWall") || n.StartsWith("EastWall") || n.StartsWith("WestWall") || n.StartsWith("Boundary") || n.StartsWith("Obelisk") || n.StartsWith("Cover_") || n == "TempleSpire")
            {
                NavMeshModifier modifier = go.GetComponent<NavMeshModifier>();
                if (modifier == null) modifier = go.AddComponent<NavMeshModifier>();
                modifier.ignoreFromBuild = true;
            }
        }
        GameObject surfaceObject = new GameObject("SwingArenaNavMesh");
        NavMeshSurface surface = surfaceObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.agentTypeID = 0;
        surface.BuildNavMesh();
        string folder = "Assets/Scenes/SwingArena";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Scenes", "SwingArena");
        string path = folder + "/SwingArenaNavMesh.asset";
        NavMeshData old = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if (old != null) AssetDatabase.DeleteAsset(path);
        NavMeshData data = surface.navMeshData;
        if (data != null) AssetDatabase.CreateAsset(data, path);
    }

    private static void CreateBoundary(string name, Vector3 center, Vector3 size) { GameObject go=new GameObject(name); go.transform.position=center; go.AddComponent<BoxCollider>().size=size; }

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

        GameObject leftMuzzle = new GameObject("LeftWristHookAnchor");
        Transform leftHandMesh = leftSlot.transform.Find("LeftHand");
        leftMuzzle.transform.SetParent(leftHandMesh != null ? leftHandMesh : leftSlot.transform, false);
        leftMuzzle.transform.localPosition = new Vector3(0f, 0.035f, 0.045f);
        leftMuzzle.transform.localRotation = Quaternion.identity;

        GameObject rightMuzzle = new GameObject("RightWristHookAnchor");
        Transform rightHandMesh = rightSlot.transform.Find("RightHand");
        rightMuzzle.transform.SetParent(rightHandMesh != null ? rightHandMesh : rightSlot.transform, false);
        rightMuzzle.transform.localPosition = new Vector3(0f, 0.035f, 0.045f);
        rightMuzzle.transform.localRotation = Quaternion.identity;
        GameObject rightBeamMuzzle = new GameObject("RightHandMuzzle");
        rightBeamMuzzle.transform.SetParent(rightHandMesh != null ? rightHandMesh : rightSlot.transform, false);
        rightBeamMuzzle.transform.localPosition = new Vector3(0f, 0.02f, 0.25f);
        rightBeamMuzzle.transform.localRotation = Quaternion.identity;
        return rightBeamMuzzle.transform;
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
        CreateCube("Grapple_Pillar", new Vector3(-8f, 3f, 15f), new Vector3(4f, 6f, 4f)).isStatic = true;
        CreateCube("Grapple_BlockingWall", new Vector3(-7f, 1.5f, 9f), new Vector3(5f, 3f, 1f)).isStatic = true;
    }

    private static GameObject CreateAnchor(string objectName, Vector3 position, bool allowGrapple, Material runeMaterial)
    {
        GameObject anchorObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        anchorObject.name = objectName;
        anchorObject.transform.position = position;
        anchorObject.transform.localScale = Vector3.one * 0.7f;
        anchorObject.isStatic = true;
        anchorObject.GetComponent<Renderer>().sharedMaterial = GetOrCreateRuinsMaterial(false);
        anchorObject.AddComponent<GrappleAnchor>().ConfigureForTest(allowGrapple);

        Material capMat = GetOrCreateAnchorMaterial("GrappleAnchor_Cap.mat", Hex("#727889"), Color.black);
        CreateHandCube("AnchorCap", anchorObject.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.06f, 0.14f, 1.06f), capMat);

        const float faceOffset = 0.505f;
        const float runeSize = 0.65f;
        const float runeDepth = 0.02f;
        CreateHandCube("Rune_Front", anchorObject.transform, new Vector3(0f, 0f, faceOffset), new Vector3(runeSize, runeSize, runeDepth), runeMaterial);
        CreateHandCube("Rune_Back", anchorObject.transform, new Vector3(0f, 0f, -faceOffset), new Vector3(runeSize, runeSize, runeDepth), runeMaterial);
        CreateHandCube("Rune_Right", anchorObject.transform, new Vector3(faceOffset, 0f, 0f), new Vector3(runeDepth, runeSize, runeSize), runeMaterial);
        CreateHandCube("Rune_Left", anchorObject.transform, new Vector3(-faceOffset, 0f, 0f), new Vector3(runeDepth, runeSize, runeSize), runeMaterial);

        return anchorObject;
    }

    private static Material GetOrCreateAnchorRuneMaterial(string fileName, bool isAllowed)
    {
        string texPath = MaterialFolder + "/" + (isAllowed ? "GrappleAnchor_RuneAllowed.asset" : "GrappleAnchor_RuneDisallowed.asset");
        Texture2D generated = BuildAnchorRuneTexture(isAllowed);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            tex = generated;
            AssetDatabase.CreateAsset(tex, texPath);
        }
        else
        {
            EditorUtility.CopySerialized(generated, tex);
            EditorUtility.SetDirty(tex);
            Object.DestroyImmediate(generated);
        }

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

        material.color = Color.white;
        material.mainTexture = tex;
        if (isAllowed)
        {
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", tex);
            material.SetColor("_EmissionColor", Color.white * 1.6f);
        }
        else
        {
            material.DisableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", null);
            material.SetColor("_EmissionColor", Color.black);
        }
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D BuildAnchorRuneTexture(bool isAllowed)
    {
        const int size = 9;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color bg = Hex("#2A2E38");
        Color outer = isAllowed ? Hex("#4FE3D5") : Hex("#727889");
        Color center = isAllowed ? Hex("#C8FFF4") : Hex("#727889");

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color col = bg;
                int dx = Mathf.Abs(x - 4);
                int dy = Mathf.Abs(y - 4);
                if (dx <= 2 && dy <= 2)
                {
                    // 5x5 diamond/cross glyph
                    if (dx == 0 && dy == 0)
                    {
                        col = center;
                    }
                    else if (dx + dy == 2 || dx == 0 || dy == 0)
                    {
                        col = outer;
                    }
                }
                tex.SetPixel(x, y, col);
            }
        }

        tex.Apply(false, false);
        return tex;
    }

    private static Material GetOrCreateAnchorMaterial(string fileName, Color color, Color emissionColor = default)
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
        if (emissionColor != default && emissionColor != Color.black)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emissionColor);
        }
        else
        {
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
        }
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
        Object.DestroyImmediate(dummy.GetComponent<MeshRenderer>());

        Material stoneMat = GetOrCreateRuinsMaterial(false);
        CreateDummyPart(dummy.transform, "Post", new Vector3(0f, -0.55f, 0f), new Vector3(0.25f, 0.9f, 0.25f), stoneMat);
        CreateDummyPart(dummy.transform, "Torso", new Vector3(0f, 0.1f, 0f), new Vector3(0.75f, 0.7f, 0.45f), stoneMat);
        CreateDummyPart(dummy.transform, "Head", new Vector3(0f, 0.65f, 0f), new Vector3(0.45f, 0.45f, 0.45f), stoneMat);

        Health health = dummy.AddComponent<Health>();
        health.MaxHealth = 100f;
        dummy.AddComponent<TargetDummy>();
    }

    private static void CreateDummyPart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.GetComponent<Renderer>().sharedMaterial = mat;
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

    private static GameObject CreateCube(string objectName, Vector3 position, Vector3 scale, bool isFloor = false)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = objectName;
        cube.transform.position = position;
        cube.transform.localScale = scale;

        Renderer rend = cube.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.sharedMaterial = GetOrCreateRuinsMaterial(isFloor);
        }

        MeshFilter mf = cube.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            Mesh mesh = Object.Instantiate(mf.sharedMesh);
            mesh.name = objectName + "_Mesh";
            Vector3[] verts = mesh.vertices;
            Vector3[] norms = mesh.normals;
            Vector2[] uvs = new Vector2[verts.Length];
            float uvScale = isFloor ? 0.25f : 0.5f;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = new Vector3(verts[i].x * scale.x, verts[i].y * scale.y, verts[i].z * scale.z);
                Vector3 n = norms[i];
                if (Mathf.Abs(n.y) > 0.5f)
                {
                    uvs[i] = new Vector2(v.x, v.z) * uvScale;
                }
                else if (Mathf.Abs(n.x) > 0.5f)
                {
                    uvs[i] = new Vector2(v.z, v.y) * uvScale;
                }
                else
                {
                    uvs[i] = new Vector2(v.x, v.y) * uvScale;
                }
            }
            mesh.uv = uvs;
            mf.sharedMesh = mesh;
        }

        return cube;
    }

    private static Material GetOrCreateRuinsMaterial(bool isFloor)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        string matPath = isFloor ? MaterialFolder + "/RuinsFloor.mat" : MaterialFolder + "/RuinsStone.mat";
        string texPath = isFloor ? MaterialFolder + "/RuinsFloorTile.asset" : MaterialFolder + "/RuinsStoneTile.asset";

        Texture2D generated = BuildRuinsTileTexture(isFloor);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            tex = generated;
            AssetDatabase.CreateAsset(tex, texPath);
        }
        else
        {
            EditorUtility.CopySerialized(generated, tex);
            EditorUtility.SetDirty(tex);
            Object.DestroyImmediate(generated);
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = isFloor ? "RuinsFloor" : "RuinsStone";
            AssetDatabase.CreateAsset(mat, matPath);
        }

        mat.mainTexture = tex;
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D BuildRuinsTileTexture(bool isFloor)
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;

        Color dark = Hex("#2A2E38");

        if (isFloor)
        {
            Color baseSand = Hex("#6B5A4A");
            Color speckle = Hex("#A8916F");
            const int slabSize = 32; // 2x2 world units when tile covers 4x4 world units

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool seam = (x % slabSize == 0) || (y % slabSize == 0);
                    if (seam)
                    {
                        tex.SetPixel(x, y, dark);
                        continue;
                    }

                    int hash = ((x * 73856093) ^ (y * 19349663)) & 0x7fffffff;
                    bool isSpeckle = (hash % 13) == 0; // ~7.7% <= 10%
                    tex.SetPixel(x, y, isSpeckle ? speckle : baseSand);
                }
            }
        }
        else
        {
            Color stoneBase = Hex("#4A5060");
            Color stoneLight = Hex("#727889");
            Color stoneEdge = Hex("#A3A8B5");
            Color runeTeal = Hex("#0E5A66");

            const int brickW = 32; // 1.0 world unit
            const int brickH = 16; // 0.5 world unit

            for (int y = 0; y < size; y++)
            {
                int row = y / brickH;
                int localY = y % brickH;
                int xOffset = (row % 2 == 1) ? (brickW / 2) : 0;

                for (int x = 0; x < size; x++)
                {
                    int shiftedX = (x + xOffset) % size;
                    int col = shiftedX / brickW;
                    int localX = shiftedX % brickW;

                    bool mortar = (localY == 0) || (localX == 0);
                    if (mortar)
                    {
                        tex.SetPixel(x, y, dark);
                        continue;
                    }

                    int brickId = row * 2 + col;
                    Color brickCol = stoneBase;
                    if (brickId == 1 || brickId == 4 || brickId == 6)
                    {
                        brickCol = stoneLight;
                    }
                    else if (brickId == 3)
                    {
                        brickCol = dark;
                    }

                    // Tiny 1-2 texel highlights at brick top edges
                    if (localY == brickH - 1 && brickCol != dark && (localX == 4 || localX == 5 || localX == 20))
                    {
                        brickCol = stoneEdge;
                    }

                    // Dim teal rune glyph on 1 brick out of 8 (~1 in 6)
                    if (brickId == 2 &&
                        ((localX == 14 && localY >= 6 && localY <= 8) ||
                         (localY == 7 && localX >= 13 && localX <= 15)))
                    {
                        brickCol = runeTeal;
                    }

                    tex.SetPixel(x, y, brickCol);
                }
            }
        }

        tex.Apply(false, false);
        return tex;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
