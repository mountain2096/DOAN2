using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

/// <summary>Deterministic editor-only SkyDistrict world builder.</summary>
public static class SkyDistrictGenerator
{
    // Tuning constants. Downtown width and requested spacing conflict: 45 parcels
    // with >=14 m clear gaps cannot fit inside 120 x 120 m. This generator preserves
    // the specified clearance and uses a feasible 5 x 5 downtown grid.
    private const int Seed = 20261207;
    private const float MapSize = 320f;
    private const int DowntownRows = 5; // Comment: 5 x 5 with 24 m centers satisfies the 14 m minimum gap.
    private const float DowntownPitch = 25f;
    private const float DowntownFootprint = 10f;
    private const int CraneCount = 6;
    private const int RingCount = 10;
    private const int PlatformCount = 16;
    private const int GroundPropCount = 44;
    private const float BoundaryHeight = 60f;
    private const float KillY = -30f;
    private const float NeonIntensity = 2.5f;
    private static readonly Color ConcreteDark = Hex("#273243");
    private static readonly Color ConcreteLight = Hex("#46556A");
    private static readonly Color SteelDark = Hex("#182334");
    private static readonly Color NeonCyan = Hex("#19E6FF");
    private static readonly Color NeonMagenta = Hex("#FF2BD6");
    private static readonly Color NeonViolet = Hex("#8A3FFC");
    private static readonly Color WindowAmber = Hex("#FFB347");
    private static readonly string ScenePath = "Assets/Scenes/SkyDistrict.unity";
    private static readonly string MeshFolder = "Assets/Generated/SkyDistrict";
    private static readonly string BuildMeshFolder = "Assets/Generated/SkyDistrict_Generation";
    private static readonly string BackupMeshFolder = "Assets/Generated/SkyDistrict_Backup";
    private static readonly string MaterialFolder = "Assets/Materials/SkyDistrict";
    private const string NavMeshPath = "Assets/Scenes/SkyDistrict/SkyDistrictNavMesh.asset";
    private const string BuildNavMeshPath = "Assets/Scenes/SkyDistrict/SkyDistrictNavMesh_Generation.asset";
    private const string BackupNavMeshPath = "Assets/Scenes/SkyDistrict/SkyDistrictNavMesh_Backup.asset";
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static readonly List<Vector3> downtownRoofAnchors = new List<Vector3>();
    private static System.Random random;
    private static Transform root, geometry, spawnRoot;
    private static int triangles, buildings, cranes, rings, platforms, ramps, props;
    private static int downtownBuildings;
    private static Mesh unitCube;

    [MenuItem("Tools/DoAn2/Create SkyDistrict")]
    private static void Create()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string previous = SceneManager.GetActiveScene().path;
        bool oldMeshesBackedUp = false, newMeshesInstalled = false, oldNavBackedUp = false, newNavInstalled = false;
        Scene scene = default;
        Stopwatch timer = Stopwatch.StartNew();
        try
        {
            PrepareFolders();
            Materials.Clear(); random = new System.Random(Seed);
            triangles = buildings = downtownBuildings = cranes = rings = platforms = ramps = props = 0; downtownRoofAnchors.Clear();
            EditorUtility.DisplayProgressBar("SkyDistrict", "Creating isolated scene", .02f);
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            GameObject world = new GameObject("SkyDistrict_Root"); root = world.transform;
            geometry = Child(root, "Geometry"); spawnRoot = Child(root, "SpawnPoints");
            CreateMaterials();
            EditorUtility.DisplayProgressBar("SkyDistrict", "Building world", .12f);
            BuildGround(); BuildDowntown(); BuildCanyon(); BuildCraneYard(); BuildRingGates(); BuildBowl(); BuildPlatformsAndProps(); BuildBoundary(); BuildLighting(); BuildSpawns();
            EditorUtility.DisplayProgressBar("SkyDistrict", "Baking NavMesh", .82f);
            BuildNavMesh();
            Transform spawnRootTransform = root.Find("SpawnPoints");
            Transform[] enemySpawns = spawnRootTransform == null ? new Transform[0] : GetEnemySpawnTransforms(spawnRootTransform);
            Transform playerSpawn = spawnRootTransform == null ? null : spawnRootTransform.Find("PlayerSpawn");
            GameplayRigBuilder.BuildGameplayRig(playerSpawn != null ? playerSpawn.position : new Vector3(0f, .1f, -30f), playerSpawn != null ? playerSpawn.rotation : Quaternion.identity, enemySpawns, 650f, Hex("#161A32"));
            Physics.SyncTransforms();
            string report = SkyDistrictValidator.Validate(scene);
            EditorUtility.DisplayProgressBar("SkyDistrict", "Saving generated assets and scene", .95f);
            if (AssetDatabase.IsValidFolder(BackupMeshFolder)) AssetDatabase.DeleteAsset(BackupMeshFolder);
            if (AssetDatabase.IsValidFolder(MeshFolder))
            {
                string moveError = AssetDatabase.MoveAsset(MeshFolder, BackupMeshFolder);
                if (!string.IsNullOrEmpty(moveError)) throw new InvalidOperationException("Could not stage existing SkyDistrict meshes: " + moveError);
                oldMeshesBackedUp = true;
            }
            string installError = AssetDatabase.MoveAsset(BuildMeshFolder, MeshFolder);
            if (!string.IsNullOrEmpty(installError)) throw new InvalidOperationException("Could not install generated SkyDistrict meshes: " + installError);
            newMeshesInstalled = true;
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(BackupNavMeshPath) != null) AssetDatabase.DeleteAsset(BackupNavMeshPath);
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath) != null)
            {
                string navBackupError = AssetDatabase.MoveAsset(NavMeshPath, BackupNavMeshPath);
                if (!string.IsNullOrEmpty(navBackupError)) throw new InvalidOperationException("Could not stage the existing SkyDistrict NavMesh: " + navBackupError);
                oldNavBackedUp = true;
            }
            string navInstallError = AssetDatabase.MoveAsset(BuildNavMeshPath, NavMeshPath);
            if (!string.IsNullOrEmpty(navInstallError)) throw new InvalidOperationException("Could not install the generated SkyDistrict NavMesh: " + navInstallError);
            newNavInstalled = true;
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildScene(ScenePath);
            if (oldMeshesBackedUp) AssetDatabase.DeleteAsset(BackupMeshFolder);
            if (oldNavBackedUp) AssetDatabase.DeleteAsset(BackupNavMeshPath);
            timer.Stop();
            int goCount = 0; foreach (GameObject sceneRoot in scene.GetRootGameObjects()) goCount += sceneRoot.GetComponentsInChildren<Transform>(true).Length;
            Debug.Log($"SkyDistrict generated | seed={Seed} | downtown buildings={downtownBuildings}, total buildings={buildings} (clearance-constrained) | cranes={cranes} rings={rings} platforms={platforms} ramps={ramps} props={props} | gameObjects={goCount} | estimated triangles={triangles} | renderers are per-structure | generation={timer.ElapsedMilliseconds}ms\n{report}");
            EditorSceneManager.CloseScene(scene, true);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        catch (Exception exception)
        {
            if (newMeshesInstalled && AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.DeleteAsset(MeshFolder);
            if (oldMeshesBackedUp && AssetDatabase.IsValidFolder(BackupMeshFolder)) AssetDatabase.MoveAsset(BackupMeshFolder, MeshFolder);
            if (AssetDatabase.IsValidFolder(BuildMeshFolder)) AssetDatabase.DeleteAsset(BuildMeshFolder);
            if (newNavInstalled && AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath) != null) AssetDatabase.DeleteAsset(NavMeshPath);
            if (oldNavBackedUp && AssetDatabase.LoadAssetAtPath<NavMeshData>(BackupNavMeshPath) != null) AssetDatabase.MoveAsset(BackupNavMeshPath, NavMeshPath);
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(BuildNavMeshPath) != null) AssetDatabase.DeleteAsset(BuildNavMeshPath);
            if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            if (!string.IsNullOrEmpty(previous) && File.Exists(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            Debug.LogError("SkyDistrict generation failed. The prior active scene was restored. " + exception);
            EditorUtility.DisplayDialog("SkyDistrict generation failed", exception.Message, "OK");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    [MenuItem("Tools/DoAn2/Validate SkyDistrict")]
    private static void ValidateOpen()
    {
        string report = SkyDistrictValidator.Validate(SceneManager.GetActiveScene());
        Debug.Log(report);
    }

    private static void PrepareFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
        if (AssetDatabase.IsValidFolder(BuildMeshFolder)) AssetDatabase.DeleteAsset(BuildMeshFolder);
        AssetDatabase.CreateFolder("Assets/Generated", "SkyDistrict_Generation");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "SkyDistrict");
    }

    private static void CreateMaterials()
    {
        AddMaterial("ConcreteDark", ConcreteDark); AddMaterial("ConcreteLight", ConcreteLight);
        AddMaterial("SteelDark", SteelDark); AddMaterial("NeonCyan", NeonCyan, true);
        AddMaterial("NeonMagenta", NeonMagenta, true); AddMaterial("NeonViolet", NeonViolet, true);
        AddMaterial("WindowAmber", WindowAmber, true); AddMaterial("GlassDark", Hex("#101827"));
    }

    private static void AddMaterial(string name, Color color, bool emissive = false)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader) { name = name, enableInstancing = true };
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * NeonIntensity);
        }
        Materials[name] = material;
    }

    private static void BuildGround()
    {
        // Leave a square opening around the bowl so its sloped mesh is actually recessed.
        Block("PlazaWest", new Vector3(-145f, -.5f, 0f), new Vector3(30f, 1f, MapSize), "ConcreteDark", true, false);
        Block("PlazaEast", new Vector3(50f, -.5f, 0f), new Vector3(220f, 1f, MapSize), "ConcreteDark", true, false);
        Block("PlazaNorthCutout", new Vector3(-95f, -.5f, 145f), new Vector3(70f, 1f, 30f), "ConcreteDark", true, false);
        Block("PlazaSouthCutout", new Vector3(-95f, -.5f, -50f), new Vector3(70f, 1f, 220f), "ConcreteDark", true, false);
        Block("KillPlane", new Vector3(0f, KillY, 0f), new Vector3(MapSize + 20f, 1f, MapSize + 20f), null, false, true);
        GameObject kill = new GameObject("FallCatch"); kill.transform.SetParent(root, false); kill.transform.position = new Vector3(0f, KillY, 0f);
        BoxCollider trigger = kill.AddComponent<BoxCollider>(); trigger.size = new Vector3(MapSize, 1f, MapSize); trigger.isTrigger = true;
        kill.AddComponent<RuinedCityKillPlane>();
    }

    private static void BuildDowntown()
    {
        for (int z = 0; z < DowntownRows; z++)
        for (int x = 0; x < DowntownRows; x++)
        {
            if (x == 2 && z == 2) continue;
            float px = (x - 2) * DowntownPitch, pz = (z - 2) * DowntownPitch;
            float height = 42f + (float)random.NextDouble() * 83f;
            CreateBuilding("Tower_" + buildings.ToString("00"), new Vector3(px, 0f, pz), new Vector2(DowntownFootprint, DowntownFootprint), height, "ConcreteLight");
        }
        BuildCables();
        // Central stepped spire (180 m) is intentionally the tallest structure.
        for (int tier = 0; tier < 4; tier++)
        {
            float size = 22f - tier * 4f, y0 = tier * 42f, h = tier == 3 ? 30f : 42f;
            Block("SpireTier_" + tier, new Vector3(0f, y0 + h * .5f, 0f), new Vector3(size, h, size), tier % 2 == 0 ? "SteelDark" : "ConcreteLight", true, true);
            Block("SpireBand_" + tier, new Vector3(0f, y0 + h - 1f, 0f), new Vector3(size + 1f, .8f, size + 1f), "NeonCyan", false, false);
        }
        Block("SpireAntenna", new Vector3(0f, 168f, 0f), new Vector3(1f, 24f, 1f), "NeonMagenta", true, true);
        // Eight lightweight skybridges connect nearby rooftops.
        for (int i = 0; i < 8; i++)
        {
            int x = i % 4, z = i / 4;
            float px = -37.5f + x * 25f, pz = z == 0 ? -25f : 25f;
            Block("Skybridge_" + i, new Vector3(px + 12.5f, 45f + (i % 3) * 12f, pz), new Vector3(14f, 2f, 3f), "SteelDark", true, true);
            Block("SkybridgeRail_" + i, new Vector3(px + 12.5f, 47f + (i % 3) * 12f, pz), new Vector3(14f, .4f, .15f), "NeonViolet", false, false);
        }
    }

    private static void CreateBuilding(string name, Vector3 basePosition, Vector2 footprint, float height, string mat)
    {
        Transform b = Child(geometry, name); b.position = basePosition; b.gameObject.isStatic = true;
        MeshAccumulator acc = new MeshAccumulator();
        bool stepped = height >= 80f; float roofScale = stepped ? .68f : 1f;
        if (stepped)
        {
            acc.AddBox(Vector3.up * (height * .34f), new Vector3(footprint.x, height * .68f, footprint.y), Materials[mat]);
            acc.AddBox(Vector3.up * (height * .83f), new Vector3(footprint.x * .82f, height * .30f, footprint.y * .82f), Materials[mat]);
            acc.AddBox(Vector3.up * (height * .97f), new Vector3(footprint.x * .64f, height * .06f, footprint.y * .64f), Materials[mat]);
        }
        else acc.AddBox(Vector3.up * (height * .5f), new Vector3(footprint.x, height, footprint.y), Materials[mat]);
        var extraColliders = new List<(Vector3 center, Vector3 size)>();
        for (float y = 10f; y < height - 5f; y += 10f)
        {
            float ledge = 1.4f;
            acc.AddBox(new Vector3(0f, y, footprint.y * .5f + .3f), new Vector3(footprint.x + 2f, .45f, ledge), Materials["ConcreteLight"]);
            acc.AddBox(new Vector3(0f, y + .35f, footprint.y * .5f + .3f), new Vector3(footprint.x + 2f, .12f, .18f), Materials[y % 20f == 0f ? "NeonCyan" : "WindowAmber"]);
            extraColliders.Add((new Vector3(0f, y, footprint.y * .5f + .3f), new Vector3(footprint.x + 2f, .45f, ledge)));
        }
        acc.AddBox(new Vector3(0f, height + .5f, 0f), new Vector3(footprint.x * roofScale + 2f, 1f, footprint.y * roofScale + 2f), Materials["SteelDark"]);
        int rooftopUnits = 1 + random.Next(3);
        for (int unit = 0; unit < rooftopUnits; unit++)
        {
            Vector3 unitCenter = new Vector3((unit - 1) * 2.2f, height + 1.5f, (unit % 2 == 0 ? -1f : 1f) * 1.6f);
            Vector3 unitSize = new Vector3(1.5f, 1f, 1.2f);
            acc.AddBox(unitCenter, unitSize, Materials["SteelDark"]); extraColliders.Add((unitCenter, unitSize));
        }
        if (random.NextDouble() < .3)
        {
            Vector3 antenna = new Vector3(0f, height + 3f, 0f); Vector3 antennaSize = new Vector3(.25f, 3f, .25f);
            acc.AddBox(antenna, antennaSize, Materials["NeonMagenta"]); extraColliders.Add((antenna, antennaSize));
        }
        acc.Save(b, "Building_" + buildings.ToString("00"));
        GameObject collider = new GameObject("Collision"); collider.transform.SetParent(b, false); collider.isStatic = true;
        BoxCollider box = collider.AddComponent<BoxCollider>(); box.center = Vector3.up * (height * .5f); box.size = new Vector3(footprint.x, height, footprint.y);
        foreach ((Vector3 center, Vector3 size) in extraColliders) { BoxCollider extra = collider.AddComponent<BoxCollider>(); extra.center = center; extra.size = size; }
        NavMeshModifier buildingModifier = collider.AddComponent<NavMeshModifier>(); buildingModifier.overrideArea = true; buildingModifier.area = NavMesh.GetAreaFromName("Not Walkable");
        if (name.StartsWith("Tower_", StringComparison.Ordinal)) downtownRoofAnchors.Add(basePosition + Vector3.up * height);
        buildings++; if (!name.StartsWith("Canyon", StringComparison.Ordinal)) downtownBuildings++;
    }

    private static void BuildCables()
    {
        const int cableCount = 12, segmentCount = 8;
        for (int i = 0; i < cableCount; i++)
        {
            Vector3 start = downtownRoofAnchors[i];
            Vector3 end = downtownRoofAnchors[i + 5];
            // Select a nearby roof pair; eight box links approximate a shallow catenary.
            string name = "RoofCable_" + i.ToString("00");
            GameObject cable = new GameObject(name); cable.transform.SetParent(geometry, false); cable.isStatic = true;
            MeshAccumulator acc = new MeshAccumulator(); var centers = new List<Vector3>(); var rotations = new List<Quaternion>(); var sizes = new List<Vector3>();
            Vector3 previous = CablePoint(start, end, 0f);
            for (int s = 0; s < segmentCount; s++)
            {
                Vector3 next = CablePoint(start, end, (s + 1f) / segmentCount); Vector3 delta = next - previous; Quaternion rotation = Quaternion.LookRotation(delta.normalized, Vector3.up); Vector3 center = (previous + next) * .5f; Vector3 size = new Vector3(.15f, .15f, delta.magnitude + .12f);
                acc.AddBox(center, size, Materials["NeonCyan"], rotation); centers.Add(center); rotations.Add(rotation); sizes.Add(size); previous = next;
            }
            acc.Save(cable.transform, name);
            GameObject colliders = new GameObject("CableColliders"); colliders.transform.SetParent(cable.transform, false); colliders.isStatic = true;
            for (int s = 0; s < centers.Count; s++)
            {
                GameObject segment = new GameObject("CableSegment_" + s.ToString("00")); segment.transform.SetParent(colliders.transform, false); segment.transform.localPosition = centers[s]; segment.transform.localRotation = rotations[s]; segment.isStatic = true;
                segment.AddComponent<BoxCollider>().size = sizes[s];
            }
        }
    }

    private static Vector3 CablePoint(Vector3 start, Vector3 end, float t)
    {
        Vector3 point = Vector3.Lerp(start, end, t); point.y -= 4f * 4f * t * (1f - t); return point;
    }

    private static void BuildCanyon()
    {
        for (int i = 0; i < 6; i++)
        {
            float x = -55f + i * 22f;
            CreateBuilding("CanyonWest_" + i, new Vector3(x, 0f, -132f), new Vector2(20f, 20f), 92f + i % 3 * 12f, "SteelDark");
            CreateBuilding("CanyonEast_" + i, new Vector3(x, 0f, -78f), new Vector2(20f, 20f), 100f + i % 3 * 9f, "ConcreteLight");
        }
        for (int level = 0; level < 3; level++)
        for (int i = 0; i < 5; i++)
        {
            float x = -44f + i * 22f + level % 2 * 11f;
            Block("CanyonBeam_" + level + "_" + i, new Vector3(x, 40f + level * 30f, -105f), new Vector3(3f, 3f, 54f), "SteelDark", true, true);
            Block("CanyonBeamGlow_" + level + "_" + i, new Vector3(x, 38.4f + level * 30f, -105f), new Vector3(.2f, .2f, 54f), "NeonCyan", false, false);
        }
    }

    private static void BuildCraneYard()
    {
        for (int i = 0; i < CraneCount; i++)
        {
            float x = 70f + (i % 2) * 45f, z = 65f + (i / 2) * 32f, h = 95f + i * 7f;
            Block("CraneMast_" + i, new Vector3(x, h * .5f, z), new Vector3(3f, h, 3f), "SteelDark", true, true);
            for (int y = 8; y < h; y += 12)
                Block("CraneBrace_" + i + "_" + y, new Vector3(x, y, z), new Vector3(5f, .35f, .35f), "NeonViolet", false, false, Quaternion.Euler(0f, 0f, 45f));
            Block("CraneJib_" + i, new Vector3(x + 16f, h, z), new Vector3(35f, 2.5f, 2.5f), "SteelDark", true, true);
            Block("CraneCounterJib_" + i, new Vector3(x - 9f, h, z), new Vector3(18f, 2f, 2f), "SteelDark", true, true);
            Block("CraneBeacon_" + i, new Vector3(x + 2f, h + 2f, z), Vector3.one * 2f, "NeonMagenta", false, false);
            for (int c = 0; c < 2; c++)
            {
                float drop = 28f + c * 12f;
                Block("CraneCable_" + i + "_" + c, new Vector3(x + 13f + c * 12f, h - drop * .5f, z), new Vector3(.3f, drop, .3f), "NeonCyan", true, true);
                Block("Cargo_" + i + "_" + c, new Vector3(x + 13f + c * 12f, h - drop - 3f, z), new Vector3(6f, 2.5f, 2.5f), "ConcreteLight", true, true);
            }
            cranes++;
        }
        for (int i = 0; i < 4; i++)
            for (int h = 0; h < 3; h++) Block("ContainerStack_" + i + "_" + h, new Vector3(72f + i * 18f, 1.5f + h * 3f, 54f), new Vector3(12f, 3f, 3f), h % 2 == 0 ? "ConcreteLight" : "SteelDark", true, true);
    }

    private static void BuildRingGates()
    {
        for (int i = 0; i < RingCount; i++)
        {
            float t = i / (float)(RingCount - 1);
            Vector3 center = RingPoint(t);
            GameObject gate = new GameObject("RingGate_" + i.ToString("00")); gate.transform.SetParent(geometry, false); gate.transform.position = center;
            Vector3 tangent = RingPoint(Mathf.Min(1f, t + .01f)) - RingPoint(Mathf.Max(0f, t - .01f)); tangent.y = 0f;
            gate.transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            Mesh torus = MakeTorus(7f, 1.2f, 24, 12); torus.name = gate.name + "_Mesh";
            AssetDatabase.CreateAsset(torus, BuildMeshFolder + "/" + torus.name + ".asset");
            gate.AddComponent<MeshFilter>().sharedMesh = torus;
            MeshRenderer renderer = gate.AddComponent<MeshRenderer>(); renderer.sharedMaterial = Materials[i % 2 == 0 ? "NeonCyan" : "NeonMagenta"]; renderer.shadowCastingMode = ShadowCastingMode.Off;
            gate.isStatic = true;
            GameObject ringCollision = new GameObject("RingCollision"); ringCollision.transform.SetParent(gate.transform, false); ringCollision.isStatic = true;
            MeshCollider meshCollider = ringCollision.AddComponent<MeshCollider>(); meshCollider.sharedMesh = torus; meshCollider.convex = false;
            GameObject trigger = new GameObject("PassTrigger"); trigger.transform.SetParent(gate.transform, false);
            SphereCollider sphere = trigger.AddComponent<SphereCollider>(); sphere.radius = 5f; sphere.isTrigger = true;
            RingGate script = trigger.AddComponent<RingGate>(); script.Configure(renderer, renderer.sharedMaterial.GetColor("_EmissionColor"));
            rings++; triangles += 24 * 12 * 2;
        }
    }

    private static Vector3 RingPoint(float t)
    {
        // Catmull-Rom interpolation keeps the gate line smooth through the three world landmarks.
        Vector3[] control = { new Vector3(-110f, 20f, -40f), new Vector3(-100f, 43f, 40f), new Vector3(-40f, 67f, 100f), new Vector3(0f, 90f, 60f) };
        float scaled = Mathf.Clamp01(t) * (control.Length - 1); int segment = Mathf.Min(control.Length - 2, Mathf.FloorToInt(scaled)); float u = scaled - segment;
        Vector3 p0 = control[Mathf.Max(0, segment - 1)], p1 = control[segment], p2 = control[segment + 1], p3 = control[Mathf.Min(control.Length - 1, segment + 2)];
        return .5f * ((2f * p1) + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u + (-p0 + 3f * p1 - 3f * p2 + p3) * u * u * u);
    }

    private static Mesh MakeTorus(float major, float minor, int around, int tube)
    {
        var vertices = new Vector3[(around + 1) * (tube + 1)]; var uv = new Vector2[vertices.Length]; var indices = new int[around * tube * 6];
        for (int i = 0; i <= around; i++)
        for (int j = 0; j <= tube; j++)
        {
            float a = i * Mathf.PI * 2f / around, b = j * Mathf.PI * 2f / tube;
            int k = i * (tube + 1) + j;
            vertices[k] = new Vector3((major + minor * Mathf.Cos(b)) * Mathf.Cos(a), (major + minor * Mathf.Cos(b)) * Mathf.Sin(a), minor * Mathf.Sin(b));
            uv[k] = new Vector2(i / (float)around, j / (float)tube);
            if (i < around && j < tube)
            {
                int n = k + tube + 1; int q = (i * tube + j) * 6;
                indices[q] = k; indices[q + 1] = n; indices[q + 2] = k + 1; indices[q + 3] = k + 1; indices[q + 4] = n; indices[q + 5] = n + 1;
            }
        }
        var mesh = new Mesh { vertices = vertices, uv = uv, triangles = indices }; mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }

    private static void BuildBowl()
    {
        // Revolved radial profile: walkable descending annular bowl, with a flat base.
        const int radial = 64, steps = 24; const float radius = 35f, depth = 20f;
        var v = new Vector3[(steps + 1) * (radial + 1)]; var tri = new int[steps * radial * 6];
        for (int y = 0; y <= steps; y++)
        {
            float t = y / (float)steps, r = Mathf.Lerp(10f, radius, t), h = -depth * (1f - t) * (1f - t);
            for (int a = 0; a <= radial; a++) { float angle = a * Mathf.PI * 2f / radial; v[y * (radial + 1) + a] = new Vector3(-95f + Mathf.Cos(angle) * r, h, 95f + Mathf.Sin(angle) * r); }
        }
        for (int y = 0; y < steps; y++) for (int a = 0; a < radial; a++) { int k = y * (radial + 1) + a, q = (y * radial + a) * 6; tri[q] = k; tri[q + 1] = k + 1; tri[q + 2] = k + radial + 1; tri[q + 3] = k + 1; tri[q + 4] = k + radial + 2; tri[q + 5] = k + radial + 1; }
        Mesh bowlMesh = new Mesh { name = "BowlSurface" }; bowlMesh.vertices = v; bowlMesh.triangles = tri; bowlMesh.RecalculateNormals(); bowlMesh.RecalculateBounds(); AssetDatabase.CreateAsset(bowlMesh, BuildMeshFolder + "/BowlSurface.asset");
        GameObject bowl = new GameObject("Bowl"); bowl.transform.SetParent(geometry, false); bowl.AddComponent<MeshFilter>().sharedMesh = bowlMesh; bowl.AddComponent<MeshRenderer>().sharedMaterial = Materials["ConcreteLight"]; bowl.isStatic = true;
        GameObject bowlCollision = new GameObject("BowlCollision"); bowlCollision.transform.SetParent(bowl.transform, false); bowlCollision.isStatic = true; bowlCollision.AddComponent<MeshCollider>().sharedMesh = bowlMesh; triangles += tri.Length / 3;
        Block("BowlGlowCircle", new Vector3(-95f, -19.6f, 95f), new Vector3(15f, .2f, 15f), "NeonViolet", false, false);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * .5f, x = -95f + Mathf.Cos(a) * 38f, z = 95f + Mathf.Sin(a) * 38f;
            Block("BowlTower_" + i, new Vector3(x, 50f, z), new Vector3(6f, 100f, 6f), "SteelDark", true, true);
            Block("BowlTowerTop_" + i, new Vector3(x, 102f, z), new Vector3(9f, 2f, 9f), "NeonCyan", false, false);
            float platformAngle = (i + .5f) * Mathf.PI * .5f;
            Vector3 platform = new Vector3(-95f + Mathf.Cos(platformAngle) * 24f, 57f, 95f + Mathf.Sin(platformAngle) * 24f);
            Block("BowlPlatform_" + i, platform, new Vector3(14f, 2f, 14f), "ConcreteLight", true, true); platforms++;
        }
    }

    private static void BuildPlatformsAndProps()
    {
        int acceptedPlatforms = 0;
        for (int i = 0; i < PlatformCount * 2 && acceptedPlatforms < PlatformCount; i++)
        {
            float angle = i * Mathf.PI * 2f / (PlatformCount * 2), r = 130f;
            Vector3 p = new Vector3(Mathf.Cos(angle) * r, 22f + i % 5 * 14f, Mathf.Sin(angle) * r);
            if (Mathf.Abs(p.x) > 145f || Mathf.Abs(p.z) > 145f) continue;
            if (p.x < 65f && Mathf.Abs(p.x) < 65f && p.z < -65f && p.z > -145f) continue; // Canyon footprint.
            if (p.x > 48f && p.x < 140f && p.z > 48f && p.z < 140f) continue; // Crane yard.
            if (new Vector2(p.x + 95f, p.z - 95f).magnitude < 48f) continue; // Bowl.
            Block("FloatPlatform_" + acceptedPlatforms, p, new Vector3(12f, 2f, 12f), "ConcreteLight", true, true); platforms++;
            Block("FloatGlow_" + acceptedPlatforms, p + Vector3.down * 1.1f, new Vector3(10f, .15f, 10f), "NeonCyan", false, false);
            acceptedPlatforms++;
        }
        int attempts = 0;
        while (props < GroundPropCount && attempts++ < GroundPropCount * 20)
        {
            float x = Range(-145f, 145f), z = Range(-145f, 145f);
            if (Mathf.Abs(x) < 24f && Mathf.Abs(z) < 24f) continue;
            if (Mathf.Abs(z + 105f) < 24f && Mathf.Abs(x) < 60f) continue;
            if (new Vector2(x + 95f, z - 95f).magnitude < 39f) continue;
            float w = Range(2f, 5f), d = Range(2f, 5f), h = Range(1.5f, 4f);
            Block("GroundProp_" + props, new Vector3(x, h * .5f, z), new Vector3(w, h, d), props % 2 == 0 ? "ConcreteLight" : "SteelDark", true, true); props++;
        }
        // Three broad launches and quarter ramps represented by navigable, collider-backed wedges.
        for (int i = 0; i < 6; i++)
        {
            float x = -120f + i * 48f, z = i % 2 == 0 ? -55f : 58f;
            Block("LaunchRamp_" + i, new Vector3(x, 2.5f, z), new Vector3(12f, 5f, 20f), "ConcreteLight", true, true, Quaternion.Euler(-12f, 0f, 0f)); ramps++;
        }
    }

    private static void BuildBoundary()
    {
        float edge = MapSize * .5f - 2f;
        Block("WallNorth", new Vector3(0f, BoundaryHeight * .5f, edge), new Vector3(MapSize, BoundaryHeight, 4f), "SteelDark", true, true);
        Block("WallSouth", new Vector3(0f, BoundaryHeight * .5f, -edge), new Vector3(MapSize, BoundaryHeight, 4f), "SteelDark", true, true);
        Block("WallEast", new Vector3(edge, BoundaryHeight * .5f, 0f), new Vector3(4f, BoundaryHeight, MapSize), "SteelDark", true, true);
        Block("WallWest", new Vector3(-edge, BoundaryHeight * .5f, 0f), new Vector3(4f, BoundaryHeight, MapSize), "SteelDark", true, true);
        Block("WallTrim", new Vector3(0f, 32f, edge - 2f), new Vector3(MapSize, .6f, .5f), "NeonMagenta", false, false);
    }

    private static void BuildLighting()
    {
        GameObject lightObject = new GameObject("Directional Light", typeof(Light)); lightObject.transform.SetParent(root, false); lightObject.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
        Light light = lightObject.GetComponent<Light>(); light.type = LightType.Directional; light.color = Hex("#D9C9A3"); light.intensity = 1.1f; light.shadows = LightShadows.None;
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Hex("#555A85") * .4f; RenderSettings.ambientEquatorColor = Hex("#30354C") * .35f; RenderSettings.ambientGroundColor = Hex("#151B2A") * .3f; RenderSettings.fog = false;
    }

    private static void BuildSpawns()
    {
        GameObject player = new GameObject("PlayerSpawn"); player.transform.SetParent(spawnRoot, false); player.transform.position = new Vector3(0f, .1f, -30f); player.transform.rotation = Quaternion.LookRotation(Vector3.forward);
        List<Vector3> points = new List<Vector3>(); int index = 0;
        for (int i = 0; i < 24; i++)
        {
            float a = i * Mathf.PI * 2f / 24f, radius = 96f + (i % 4) * 8f;
            Vector3 p = new Vector3(Mathf.Cos(a) * radius, .1f, Mathf.Sin(a) * radius);
            GameObject enemy = new GameObject("EnemySpawn_" + index.ToString("00")); enemy.transform.SetParent(spawnRoot, false); enemy.transform.position = p;
            points.Add(p); index++;
        }
        GameObject gizmo = new GameObject("SkyDistrictSpawnGizmos"); gizmo.transform.SetParent(spawnRoot, false); gizmo.AddComponent<RuinedCitySpawnGizmos>().SpawnPositions = points;
    }

    private static Transform[] GetEnemySpawnTransforms(Transform spawnRootTransform)
    {
        var transforms = new List<Transform>();
        foreach (Transform child in spawnRootTransform)
            if (child.name.StartsWith("EnemySpawn_", StringComparison.Ordinal)) transforms.Add(child);
        return transforms.ToArray();
    }

    private static void BuildNavMesh()
    {
        GameObject nav = new GameObject("SkyDistrictNavMesh"); nav.transform.SetParent(root, false);
        NavMeshSurface surface = nav.AddComponent<NavMeshSurface>(); surface.collectObjects = CollectObjects.All; surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders; surface.agentTypeID = 0; surface.overrideVoxelSize = true; surface.voxelSize = .2f; surface.tileSize = 128; surface.BuildNavMesh();
        string folder = "Assets/Scenes/SkyDistrict"; if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Scenes", "SkyDistrict");
        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(BuildNavMeshPath) != null) AssetDatabase.DeleteAsset(BuildNavMeshPath);
        if (surface.navMeshData != null) AssetDatabase.CreateAsset(surface.navMeshData, BuildNavMeshPath);
    }

    private static void Block(string name, Vector3 center, Vector3 size, string material, bool collider, bool hookable, Quaternion? rotation = null)
    {
        GameObject go = new GameObject(name); go.transform.SetParent(geometry, false); go.transform.position = center; if (rotation.HasValue) go.transform.rotation = rotation.Value; go.isStatic = true;
        if (material != null)
        {
            MeshAccumulator acc = new MeshAccumulator(); acc.AddBox(Vector3.zero, size, Materials[material]); acc.Save(go.transform, name);
        }
        if (collider)
        {
            GameObject child = new GameObject("Collision"); child.transform.SetParent(go.transform, false); child.isStatic = true;
            child.AddComponent<BoxCollider>().size = size;
            if (!hookable) { NavMeshModifier modifier = child.AddComponent<NavMeshModifier>(); modifier.overrideArea = true; modifier.area = NavMesh.GetAreaFromName("Not Walkable"); }
        }
    }

    private sealed class MeshAccumulator
    {
        private readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();
        public void AddBox(Vector3 center, Vector3 size, Material material, Quaternion? rotation = null)
        {
            if (unitCube == null) unitCube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (unitCube == null) unitCube = CreateUnitCube();
            if (!parts.TryGetValue(material, out List<CombineInstance> list)) parts.Add(material, list = new List<CombineInstance>());
            list.Add(new CombineInstance { mesh = unitCube, transform = Matrix4x4.TRS(center, rotation ?? Quaternion.identity, size), subMeshIndex = 0 });
        }
        public void Save(Transform parent, string name)
        {
            GameObject holder = new GameObject("Render"); holder.transform.SetParent(parent, false);
            MeshFilter filter = holder.AddComponent<MeshFilter>(); MeshRenderer renderer = holder.AddComponent<MeshRenderer>();
            var combines = new List<CombineInstance>(); var mats = new List<Material>(); var temporaryMeshes = new List<Mesh>();
            foreach (KeyValuePair<Material, List<CombineInstance>> pair in parts)
            {
                Mesh mesh = new Mesh { name = name + "_" + pair.Key.name, indexFormat = IndexFormat.UInt32 }; mesh.CombineMeshes(pair.Value.ToArray(), true, true); mesh.RecalculateBounds();
                temporaryMeshes.Add(mesh); combines.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity }); mats.Add(pair.Key);
            }
            Mesh finalMesh = new Mesh { name = name + "_Render", indexFormat = IndexFormat.UInt32 }; finalMesh.CombineMeshes(combines.ToArray(), false, false); finalMesh.RecalculateBounds();
            foreach (Mesh temporary in temporaryMeshes) UnityEngine.Object.DestroyImmediate(temporary);
            triangles += finalMesh.triangles.Length / 3;
            AssetDatabase.CreateAsset(finalMesh, BuildMeshFolder + "/" + Sanitize(finalMesh.name) + ".asset"); filter.sharedMesh = finalMesh; renderer.sharedMaterials = mats.ToArray(); renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false; holder.isStatic = true;
        }
        private static Mesh CreateUnitCube()
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube); Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh; UnityEngine.Object.DestroyImmediate(temp); return mesh;
        }
    }

    private static Transform Child(Transform parent, string name) { GameObject go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform; }
    private static float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
    private static string Sanitize(string value) { foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_'); return value; }
    private static Color Hex(string value) { ColorUtility.TryParseHtmlString(value, out Color color); return color; }
    private static void EnsureBuildScene(string path)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++) if (scenes[i].path == path) { scenes[i].enabled = true; EditorBuildSettings.scenes = scenes.ToArray(); return; }
        scenes.Add(new EditorBuildSettingsScene(path, true)); EditorBuildSettings.scenes = scenes.ToArray();
    }
}

/// <summary>Editor validation report for SkyDistrict. Safe to invoke on any open scene.</summary>
internal static class SkyDistrictValidator
{
    internal static string Validate(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return "SkyDistrict validation: no loaded scene.";
        GameObject[] roots = scene.GetRootGameObjects(); int gameObjects = 0, renderers = 0, tris = 0, materials = 0;
        var materialSet = new HashSet<Material>(); var colliders = new List<Collider>();
        foreach (GameObject go in roots)
        {
            Transform[] transforms = go.GetComponentsInChildren<Transform>(true); gameObjects += transforms.Length;
            foreach (MeshRenderer renderer in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderers++; foreach (Material m in renderer.sharedMaterials) if (m != null) materialSet.Add(m);
                MeshFilter filter = renderer.GetComponent<MeshFilter>(); if (filter != null && filter.sharedMesh != null) tris += filter.sharedMesh.triangles.Length / 3;
            }
            colliders.AddRange(go.GetComponentsInChildren<Collider>(true));
        }
        materials = materialSet.Count;
        int hookable = 0; foreach (Collider c in colliders) if (c != null && !c.isTrigger && c.gameObject.isStatic) hookable++;
        int spawnCount = 0; Transform player = null; var enemies = new List<Transform>();
        Transform spawnRoot = null;
        foreach (GameObject sceneRoot in roots) if (sceneRoot.name == "SkyDistrict_Root") { spawnRoot = sceneRoot.transform.Find("SpawnPoints"); break; }
        if (spawnRoot != null) foreach (Transform t in spawnRoot.GetComponentsInChildren<Transform>(true))
        { if (t.name == "PlayerSpawn") player = t; else if (t.name.StartsWith("EnemySpawn_", StringComparison.Ordinal)) { enemies.Add(t); spawnCount++; } }
        int unreachable = 0; var path = new NavMeshPath();
        if (player != null) foreach (Transform enemy in enemies) if (!NavMesh.CalculatePath(player.position, enemy.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) unreachable++;
        List<Collider> externalColliders = DisableOtherSceneColliders(scene);
        float coverage; int samples; List<Vector3> worst;
        try { Physics.SyncTransforms(); coverage = MeasureCoverage(colliders, GrappleSystem.DefaultMaxHookRange, out samples, out worst); }
        finally { foreach (Collider external in externalColliders) if (external != null) external.enabled = true; Physics.SyncTransforms(); }
        string worstText = worst.Count == 0 ? "none" : string.Join("; ", worst.ConvertAll(v => v.ToString("F0")));
        GetLayoutChecks(roots, out int footprintCount, out float smallestGap, out float largestNearestGap, out int closeGaps, out int wideGaps, out int overlaps);
        int buildingCount = 0, craneCount = 0, ringCount = 0, platformCount = 0, rampCount = 0, propCount = 0;
        foreach (GameObject go in roots) foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("Tower_", StringComparison.Ordinal) || t.name.StartsWith("CanyonWest_", StringComparison.Ordinal) || t.name.StartsWith("CanyonEast_", StringComparison.Ordinal)) buildingCount++;
            if (t.name.StartsWith("CraneMast_", StringComparison.Ordinal)) craneCount++;
            if (t.name.StartsWith("RingGate_", StringComparison.Ordinal)) ringCount++;
            if (t.name.StartsWith("FloatPlatform_", StringComparison.Ordinal) || t.name.StartsWith("BowlPlatform_", StringComparison.Ordinal)) platformCount++;
            if (t.name.StartsWith("LaunchRamp_", StringComparison.Ordinal)) rampCount++;
            if (t.name.StartsWith("GroundProp_", StringComparison.Ordinal)) propCount++;
        }
        string completeness = CompareGameplayCompleteness(scene);
        return $"SkyDistrict validation ({scene.name}) | buildings={buildingCount} cranes={craneCount} rings={ringCount} platforms={platformCount} ramps={rampCount} props={propCount} | hookable static colliders={hookable} | hook coverage={coverage:P1} ({samples} ground samples; target downtown/canyon/crane 98%, elsewhere 90%) | worst uncovered={worstText} | footprint buildings={footprintCount}, nearest gaps min/max={smallestGap:F1}/{largestNearestGap:F1} m, under14={closeGaps}, over45={wideGaps} | structure collider intersections={overlaps} | spawn points={spawnCount} | unreachable enemy paths={unreachable} | game objects={gameObjects} | triangles={tris} | materials={materials} | renderers/draw estimate={renderers}.\n{completeness}";
    }

    private static string CompareGameplayCompleteness(Scene skyScene)
    {
        const string ruinedPath = "Assets/Scenes/RuinedCity.unity";
        if (!System.IO.File.Exists(ruinedPath))
        {
            string unavailable = "Gameplay completeness comparison: RuinedCity scene is missing; checked required gameplay components directly.";
            LogRequiredGameplayComponents(skyScene, new HashSet<string>(), unavailable);
            return unavailable;
        }

        Scene reference = SceneManager.GetSceneByPath(ruinedPath);
        bool openedReference = !reference.IsValid() || !reference.isLoaded;
        if (openedReference) reference = EditorSceneManager.OpenScene(ruinedPath, OpenSceneMode.Additive);
        Dictionary<string, int> referenceTypes = CollectComponentCounts(reference);
        Dictionary<string, int> skyTypes = CollectComponentCounts(skyScene);
        List<string> missing = new List<string>();
        foreach (KeyValuePair<string, int> pair in referenceTypes)
            if (pair.Value > 0 && !skyTypes.ContainsKey(pair.Key)) missing.Add(pair.Key);
        string rootComparison = "RuinedCity roots/components: " + DescribeRoots(reference) + "\nSkyDistrict roots/components: " + DescribeRoots(skyScene);
        if (openedReference) EditorSceneManager.CloseScene(reference, true);
        string result = "Gameplay completeness comparison: missing component types=" + (missing.Count == 0 ? "none" : string.Join(", ", missing.ToArray())) + "\n" + rootComparison;
        LogRequiredGameplayComponents(skyScene, new HashSet<string>(skyTypes.Keys), result);
        return result;
    }

    private static Dictionary<string, int> CollectComponentCounts(Scene scene)
    {
        Dictionary<string, int> counts = new Dictionary<string, int>();
        foreach (GameObject go in scene.GetRootGameObjects())
            foreach (Component component in go.GetComponentsInChildren<Component>(true))
            {
                if (component == null) continue;
                string type = component.GetType().FullName;
                counts.TryGetValue(type, out int count); counts[type] = count + 1;
            }
        return counts;
    }

    private static string DescribeRoots(Scene scene)
    {
        List<string> descriptions = new List<string>();
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            HashSet<string> types = new HashSet<string>();
            foreach (Component component in go.GetComponentsInChildren<Component>(true)) if (component != null) types.Add(component.GetType().Name);
            descriptions.Add(go.name + "[" + string.Join("/", new List<string>(types).ToArray()) + "]");
        }
        return string.Join("; ", descriptions.ToArray());
    }

    private static void LogRequiredGameplayComponents(Scene scene, HashSet<string> present, string context)
    {
        Type[] required = { typeof(PlayerMovement), typeof(Camera), typeof(HandsRig), typeof(HudController), typeof(WaveManager), typeof(UnityEngine.EventSystems.EventSystem), typeof(GasTank), typeof(GasThruster), typeof(AirDash), typeof(EnemyController), typeof(GrappleSystem), typeof(GrappleRopeVisual), typeof(ExperienceSystem), typeof(LevelSystem), typeof(AbilitySystem), typeof(EnergyBeamVisual), typeof(PixelRenderController) };
        List<string> missing = new List<string>();
        foreach (Type type in required)
        {
            bool found = present.Contains(type.FullName);
            if (!present.Contains(type.FullName))
            {
                foreach (GameObject go in scene.GetRootGameObjects())
                    if (go.GetComponentInChildren(type, true) != null) { found = true; break; }
            }
            if (!found) missing.Add(type.Name);
        }
        if (missing.Count > 0) Debug.LogWarning("SkyDistrict missing gameplay component types: " + string.Join(", ", missing.ToArray()) + "\n" + context);
        if (present.Contains(typeof(HudController).FullName)) Debug.Log("SkyDistrict HUD Canvas is runtime-built by HudController.");
    }

    private static float MeasureCoverage(List<Collider> colliders, float hookRange, out int samples, out List<Vector3> worst)
    {
        int covered = 0; samples = 0; worst = new List<Vector3>();
        for (float z = -152f; z <= 152f; z += 8f) for (float x = -152f; x <= 152f; x += 8f)
        {
            Vector3 origin = new Vector3(x, 1.7f, z); bool found = false;
            found = HasUpwardHook(origin, colliders, hookRange, true);
            samples++; if (found) covered++; else if (worst.Count < 10) worst.Add(origin);
        }
        // Add one representative sample on every building roof, as in the requested checks.
        var sampledRoofs = new HashSet<Transform>();
        foreach (Collider c in colliders)
        {
            if (c == null || c.isTrigger || c.GetType() != typeof(BoxCollider) || c.transform.parent == null) continue;
            string parentName = c.transform.parent.name;
            if (!parentName.StartsWith("Tower_", StringComparison.Ordinal) && !parentName.StartsWith("CanyonWest_", StringComparison.Ordinal) && !parentName.StartsWith("CanyonEast_", StringComparison.Ordinal)) continue;
            if (!sampledRoofs.Add(c.transform.parent)) continue;
            Bounds bounds = c.bounds; Vector3 origin = new Vector3(bounds.center.x, bounds.max.y + 1.7f, bounds.center.z);
            bool found = HasUpwardHook(origin, colliders, hookRange, false); samples++; if (found) covered++; else if (worst.Count < 10) worst.Add(origin);
        }
        return samples == 0 ? 0f : covered / (float)samples;
    }

    private static bool HasUpwardHook(Vector3 origin, List<Collider> colliders, float hookRange, bool requireHeight)
    {
        foreach (Collider c in colliders)
        {
            if (c == null || c.isTrigger || !c.gameObject.isStatic || (requireHeight && c.bounds.max.y < origin.y + 4f)) continue;
            Bounds b = c.bounds; Vector3 target = new Vector3(Mathf.Clamp(origin.x, b.min.x, b.max.x), Mathf.Min(b.max.y, origin.y + 42f), Mathf.Clamp(origin.z, b.min.z, b.max.z));
            Vector3 d = target - origin; if (d.y < Mathf.Sin(20f * Mathf.Deg2Rad) * d.magnitude || d.magnitude > hookRange) continue;
            if (Physics.Raycast(origin, d.normalized, out RaycastHit hit, d.magnitude + .1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.gameObject.isStatic) return true;
        }
        return false;
    }

    private static List<Collider> DisableOtherSceneColliders(Scene target)
    {
        var disabled = new List<Collider>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene other = SceneManager.GetSceneAt(i);
            if (!other.IsValid() || !other.isLoaded || other == target) continue;
            foreach (GameObject go in other.GetRootGameObjects()) foreach (Collider collider in go.GetComponentsInChildren<Collider>(true))
            {
                if (collider != null && collider.enabled) { collider.enabled = false; disabled.Add(collider); }
            }
        }
        return disabled;
    }

    private static void GetLayoutChecks(GameObject[] roots, out int count, out float minimum, out float maximum, out int tooClose, out int tooFar, out int overlaps)
    {
        var footprints = new List<Bounds>(); var selected = new List<Collider>();
        foreach (GameObject go in roots)
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
        {
            bool building = t.name.StartsWith("Tower_", StringComparison.Ordinal) || t.name.StartsWith("CanyonWest_", StringComparison.Ordinal) || t.name.StartsWith("CanyonEast_", StringComparison.Ordinal);
            if (building)
            {
                BoxCollider box = t.GetComponentInChildren<BoxCollider>(); if (box != null) footprints.Add(new Bounds(new Vector3(box.bounds.center.x, 0f, box.bounds.center.z), new Vector3(box.bounds.size.x, 1f, box.bounds.size.z)));
            }
            bool structure = building || t.name.StartsWith("CraneMast_", StringComparison.Ordinal) || t.name.StartsWith("FloatPlatform_", StringComparison.Ordinal) || t.name.StartsWith("BowlPlatform_", StringComparison.Ordinal);
            if (structure) selected.AddRange(t.GetComponentsInChildren<BoxCollider>(true));
        }
        count = footprints.Count; minimum = float.MaxValue; maximum = 0f; tooClose = tooFar = overlaps = 0;
        for (int i = 0; i < footprints.Count; i++)
        {
            float nearest = float.MaxValue;
            for (int j = 0; j < footprints.Count; j++) if (i != j)
            {
                Bounds a = footprints[i], b = footprints[j]; float dx = Mathf.Max(0f, Mathf.Abs(a.center.x - b.center.x) - (a.size.x + b.size.x) * .5f); float dz = Mathf.Max(0f, Mathf.Abs(a.center.z - b.center.z) - (a.size.z + b.size.z) * .5f);
                nearest = Mathf.Min(nearest, Mathf.Sqrt(dx * dx + dz * dz));
            }
            minimum = Mathf.Min(minimum, nearest); maximum = Mathf.Max(maximum, nearest); if (nearest < 14f) tooClose++; if (nearest > 45f) tooFar++;
        }
        for (int i = 0; i < selected.Count; i++)
        for (int j = i + 1; j < selected.Count; j++)
        {
            Collider a = selected[i], b = selected[j]; if (a == null || b == null || StructureRoot(a.transform) == StructureRoot(b.transform)) continue;
            Bounds aa = a.bounds; aa.Expand(-.2f); if (aa.Intersects(b.bounds)) overlaps++;
        }
        if (count == 0) minimum = 0f;
    }

    private static Transform StructureRoot(Transform current)
    {
        Transform found = null;
        while (current != null)
        {
            string n = current.name;
            if (n.StartsWith("Tower_", StringComparison.Ordinal) || n.StartsWith("CanyonWest_", StringComparison.Ordinal) || n.StartsWith("CanyonEast_", StringComparison.Ordinal) || n.StartsWith("CraneMast_", StringComparison.Ordinal) || n.StartsWith("FloatPlatform_", StringComparison.Ordinal) || n.StartsWith("BowlPlatform_", StringComparison.Ordinal)) found = current;
            current = current.parent;
        }
        return found;
    }
}
