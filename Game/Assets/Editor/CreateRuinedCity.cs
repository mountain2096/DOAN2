using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

public static partial class CreateTestArena
{
    private const string RuinedCityScenePath = "Assets/Scenes/RuinedCity.unity";
    private const string RuinedCityNavPath = "Assets/Scenes/RuinedCity/RuinedCityNavMesh.asset";
    private static int citySeed = 12345;
    private static readonly List<Collider> cityHookColliders = new List<Collider>();
    private static int cityBuildingCount;
    private static int cityColliderCount;
    private static Material cachedCityStone;
    private static Material cachedCityFloor;
    private static Stopwatch cityTimer;
    private static float cityCoverage;
    private static int cityRenderBatches;
    private static bool cityOptimizeForIntegratedGpu = true;

    [MenuItem("Tools/DoAn2/Create RuinedCity")]
    private static void OpenRuinedCityGenerator() => RuinedCityGeneratorWindow.ShowWindow();

    internal static void GenerateRuinedCity(int seed)
    {
        citySeed = seed;
        CreateScene(2);
    }

    internal static void SetCityGpuOptimization(bool enabled) => cityOptimizeForIntegratedGpu = enabled;

    private static void CreateRuinedCityGeometry()
    {
        cityTimer = Stopwatch.StartNew();
        UnityEngine.Random.InitState(citySeed);
        cityHookColliders.Clear();
        cityBuildingCount = 0;
        cityColliderCount = 0;
        cityRenderBatches = 0;
        cachedCityStone = null;
        cachedCityFloor = null;

        CreateCityCube("StreetGround", new Vector3(0f, -0.5f, 0f), new Vector3(256f, 1f, 256f), true);
        // A 6 by 6 irregular block grid; broad gaps between block parcels form streets and plazas.
        for (int iz = 0; iz < 6; iz++)
        for (int ix = 0; ix < 6; ix++)
        {
            if ((ix == 2 && iz == 2) || (ix == 3 && iz == 3) || (ix == 1 && iz == 4)) continue;
            float cx = -105f + ix * 42f + UnityEngine.Random.Range(-2.5f, 2.5f);
            float cz = -105f + iz * 42f + UnityEngine.Random.Range(-2.5f, 2.5f);
            int count = UnityEngine.Random.Range(4, 7);
            for (int b = 0; b < count; b++)
            {
                float angle = b * (Mathf.PI * 2f / count) + UnityEngine.Random.Range(-0.18f, 0.18f);
                float radius = UnityEngine.Random.Range(4f, 10f);
                float width = UnityEngine.Random.Range(5.5f, 10f);
                float depth = UnityEngine.Random.Range(5.5f, 10f);
                float roll = UnityEngine.Random.value;
                float height = roll < 0.43f ? UnityEngine.Random.Range(8f, 20f) : roll < 0.86f ? UnityEngine.Random.Range(25f, 50f) : UnityEngine.Random.Range(60f, 90f);
                Vector3 basePos = new Vector3(cx + Mathf.Cos(angle) * radius, 0f, cz + Mathf.Sin(angle) * radius);
                CreateCityBuilding(basePos, new Vector3(width, height, depth), cityBuildingCount++);
            }
        }

        CreateCityBuilding(Vector3.zero, new Vector3(24f, 18f, 24f), cityBuildingCount++, true);
        CreateCityCube("CentralLandmarkSpire", new Vector3(0f, 61f, 0f), new Vector3(7f, 122f, 7f), false);
        Material rune = GetOrCreateAnchorRuneMaterial("GrappleAnchor_RuneAllowed.mat", true);
        if (rune != null)
        {
            for (int h = 16; h <= 112; h += 12)
            for (int side = 0; side < 4; side++)
            {
                Vector3 p = new Vector3((side == 0 ? -1f : side == 1 ? 1f : 0f) * 3.56f, h, (side == 2 ? -1f : side == 3 ? 1f : 0f) * 3.56f);
                CreateCityCube("SpireRune_" + h + "_" + side, p, new Vector3(0.12f, 3.5f, 0.12f), false, rune);
            }
        }

        // Elevated connectors between adjacent neighborhoods, plus broken floating anchors.
        int bridgeIndex = 0;
        for (int z = 0; z < 6; z++)
        for (int x = 0; x < 5; x++)
        {
            if ((x + z) % 2 != 0) continue;
            float y = UnityEngine.Random.Range(25f, 45f);
            float px = -105f + x * 42f + 21f;
            float pz = -105f + z * 42f + UnityEngine.Random.Range(-3f, 3f);
            CreateCityCube("Skybridge_" + bridgeIndex++, new Vector3(px, y, pz), new Vector3(18f, 2f, 4f));
        }
        for (int i = 0; i < 30; i++)
        {
            float x = UnityEngine.Random.Range(-112f, 112f);
            float z = UnityEngine.Random.Range(-112f, 112f);
            float y = UnityEngine.Random.Range(20f, 40f);
            if (Mathf.Abs(x) < 18f && Mathf.Abs(z) < 18f) continue;
            CreateCityCube("FloatingArchAnchor_" + i, new Vector3(x, y, z), new Vector3(UnityEngine.Random.Range(5f, 10f), 2f, UnityEngine.Random.Range(3f, 6f)));
        }

        // Perimeter wall and overhead containment; no orange/red accents on city geometry.
        CreateCityCube("PerimeterNorth", new Vector3(0f, 36f, 126f), new Vector3(256f, 72f, 4f));
        CreateCityCube("PerimeterSouth", new Vector3(0f, 36f, -126f), new Vector3(256f, 72f, 4f));
        CreateCityCube("PerimeterEast", new Vector3(126f, 36f, 0f), new Vector3(4f, 72f, 256f));
        CreateCityCube("PerimeterWest", new Vector3(-126f, 36f, 0f), new Vector3(4f, 72f, 256f));
        CreateInvisibleBoundary("OverheadBoundaryNorth", new Vector3(0f, 100f, 126f), new Vector3(256f, 100f, 2f));
        CreateInvisibleBoundary("OverheadBoundarySouth", new Vector3(0f, 100f, -126f), new Vector3(256f, 100f, 2f));
        CreateInvisibleBoundary("OverheadBoundaryEast", new Vector3(126f, 100f, 0f), new Vector3(2f, 100f, 256f));
        CreateInvisibleBoundary("OverheadBoundaryWest", new Vector3(-126f, 100f, 0f), new Vector3(2f, 100f, 256f));

        GameObject killPlane = new GameObject("KillPlane");
        killPlane.transform.position = new Vector3(0f, -25f, 0f);
        BoxCollider killCollider = killPlane.AddComponent<BoxCollider>();
        killCollider.isTrigger = true;
        killCollider.size = new Vector3(270f, 2f, 270f);
        killPlane.AddComponent<RuinedCityKillPlane>();
        cityColliderCount++;
        Physics.SyncTransforms();
        float coverage = MeasureHookCoverage();
        if (coverage < 0.9f)
        {
            int fill = 0;
            for (float z = -112f; z <= 112f; z += 24f)
            for (float x = -112f; x <= 112f; x += 24f)
            {
                if (Mathf.Abs(x) > 116f || Mathf.Abs(z) > 116f) continue;
                CreateCityCube("HookCoveragePillar_" + fill++, new Vector3(x, 12f, z), new Vector3(3f, 24f, 3f));
            }
            Physics.SyncTransforms();
            coverage = MeasureHookCoverage();
        }

        cityCoverage = coverage;
        if (cityOptimizeForIntegratedGpu) cityRenderBatches = CombineCityRenderersIntoChunks();
    }

    private static int CombineCityRenderersIntoChunks()
    {
        const float chunkSize = 16f;
        Renderer[] sources = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
            .Where(r => r.GetComponent<MeshFilter>() != null && r.gameObject.isStatic && r.sharedMaterial != null)
            .ToArray();
        var groups = new Dictionary<(int chunkX, int chunkZ, Material material, bool detail), List<Renderer>>();
        foreach (Renderer renderer in sources)
        {
            Vector3 p = renderer.bounds.center;
            int cx = Mathf.FloorToInt(p.x / chunkSize), cz = Mathf.FloorToInt(p.z / chunkSize);
            bool detail = renderer.name.StartsWith("SpireRune_") || renderer.name.Contains("_Ledge");
            var key = (cx, cz, renderer.sharedMaterial, detail);
            if (!groups.TryGetValue(key, out List<Renderer> list)) groups.Add(key, list = new List<Renderer>());
            list.Add(renderer);
        }

        int batchCount = 0;
        foreach (List<Renderer> group in groups.Values)
        {
            Renderer first = group[0];
            Vector3 p = first.bounds.center;
            GameObject chunk = new GameObject("CityRenderChunk_" + Mathf.FloorToInt(p.x / chunkSize) + "_" + Mathf.FloorToInt(p.z / chunkSize) + "_" + batchCount);
            chunk.transform.position = new Vector3(Mathf.Floor(p.x / chunkSize) * chunkSize, 0f, Mathf.Floor(p.z / chunkSize) * chunkSize);
            chunk.isStatic = true;
            Matrix4x4 toChunk = chunk.transform.worldToLocalMatrix;
            var combines = new CombineInstance[group.Count];
            for (int i = 0; i < group.Count; i++)
            {
                MeshFilter filter = group[i].GetComponent<MeshFilter>();
                combines[i] = new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = 0, transform = toChunk * filter.transform.localToWorldMatrix };
                group[i].enabled = false;
            }
            Mesh mesh = new Mesh { name = chunk.name + "_Mesh", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(combines, true, true);
            mesh.RecalculateBounds();
            chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer combined = chunk.AddComponent<MeshRenderer>();
            combined.sharedMaterial = first.sharedMaterial;
            combined.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            combined.receiveShadows = false;
            if (first.name.StartsWith("SpireRune_") || first.name.Contains("_Ledge"))
            {
                LODGroup lod = chunk.AddComponent<LODGroup>();
                lod.fadeMode = LODFadeMode.None;
                lod.SetLODs(new[] { new LOD(0.015f, new Renderer[] { combined }) });
                lod.RecalculateBounds();
            }
            batchCount++;
        }
        return batchCount;
    }

    private static void CreateCityBuilding(Vector3 basePos, Vector3 size, int index, bool landmarkBase = false)
    {
        float h = size.y;
        CreateCityCube("Building_" + index, basePos + Vector3.up * (h * 0.5f), size);
        if (landmarkBase)
        {
            CreateCityCube("LandmarkTier2", new Vector3(0f, 20f, 0f), new Vector3(18f, 5f, 18f));
            CreateCityCube("LandmarkTier3", new Vector3(0f, 24.5f, 0f), new Vector3(12f, 4f, 12f));
            return;
        }
        float inset = UnityEngine.Random.Range(0.55f, 0.8f);
        float capHeight = UnityEngine.Random.Range(2f, 5f);
        CreateCityCube("Building_" + index + "_BrokenCap", basePos + Vector3.up * (h + capHeight * 0.5f), new Vector3(size.x * inset, capHeight, size.z * inset));
        if (UnityEngine.Random.value < 0.5f)
        {
            float ledgeY = Mathf.Clamp(h * UnityEngine.Random.Range(0.35f, 0.75f), 5f, h - 1f);
            CreateCityCube("Building_" + index + "_Ledge", basePos + Vector3.up * ledgeY + Vector3.forward * (size.z * 0.58f), new Vector3(size.x * 1.2f, 1.2f, 1.8f));
        }
    }

    private static GameObject CreateCityCube(string name, Vector3 position, Vector3 size, bool ground = false, Material overrideMaterial = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = size;
        go.isStatic = true;
        Renderer renderer = go.GetComponent<Renderer>();
        if (overrideMaterial != null) renderer.sharedMaterial = overrideMaterial;
        else
        {
            if (ground && cachedCityFloor == null) cachedCityFloor = GetOrCreateRuinsMaterial(true);
            if (!ground && cachedCityStone == null) cachedCityStone = GetOrCreateRuinsMaterial(false);
            renderer.sharedMaterial = ground ? cachedCityFloor : cachedCityStone;
        }
        Collider collider = go.GetComponent<Collider>();
        cityHookColliders.Add(collider);
        cityColliderCount++;
        if (name.StartsWith("Building_") || name.StartsWith("CentralLandmark"))
        {
            NavMeshModifier modifier = go.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = NavMesh.GetAreaFromName("Not Walkable");
        }
        else if (!ground)
        {
            NavMeshModifier modifier = go.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = NavMesh.GetAreaFromName("Not Walkable");
        }
        return go;
    }

    private static void CreateInvisibleBoundary(string name, Vector3 center, Vector3 size)
    {
        GameObject go = new GameObject(name);
        go.transform.position = center;
        go.isStatic = true;
        go.AddComponent<BoxCollider>().size = size;
        cityColliderCount++;
        NavMeshModifier modifier = go.AddComponent<NavMeshModifier>();
        modifier.overrideArea = true;
        modifier.area = NavMesh.GetAreaFromName("Not Walkable");
    }

    private static float MeasureHookCoverage()
    {
        int total = 0, covered = 0;
        for (float z = -112f; z <= 112f; z += 16f)
        for (float x = -112f; x <= 112f; x += 16f)
        {
            total++;
            Vector3 origin = new Vector3(x, 1.6f, z);
            bool found = false;
            for (int i = 0; i < cityHookColliders.Count && !found; i++)
            {
                Collider c = cityHookColliders[i];
                if (c == null || c.bounds.max.y < 16.6f) continue;
                Bounds b = c.bounds;
                Vector3 target = new Vector3(Mathf.Clamp(x, b.min.x, b.max.x), Mathf.Min(b.max.y - 0.1f, origin.y + 60f), Mathf.Clamp(z, b.min.z, b.max.z));
                Vector3 delta = target - origin;
                if (delta.y < 15f || delta.magnitude > GrappleSystem.DefaultMaxHookRange) continue;
                if (Physics.Raycast(origin, delta.normalized, out RaycastHit hit, delta.magnitude + 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.gameObject.isStatic)
                    found = true;
            }
            if (found) covered++;
        }
        return total == 0 ? 0f : (float)covered / total;
    }

    private static List<Vector3> BuildSpawnPoints()
    {
        List<Vector3> positions = new List<Vector3>();
        for (int i = 0; i < 36; i++)
        {
            float angle = i * Mathf.PI * 2f / 36f;
            float radius = 35f + (i % 3) * 17f;
            Vector3 query = new Vector3(Mathf.Cos(angle) * radius, 0.2f, -22f + Mathf.Sin(angle) * radius);
            if (NavMesh.SamplePosition(query, out NavMeshHit hit, 20f, NavMesh.AllAreas)) positions.Add(hit.position);
        }
        return positions;
    }

    private static void CreateRuinedCityNavMesh()
    {
        GameObject surfaceGo = new GameObject("RuinedCityNavMesh");
        NavMeshSurface surface = surfaceGo.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.agentTypeID = 0;
        surface.overrideVoxelSize = true;
        surface.voxelSize = 0.2f;
        surface.tileSize = 128;
        surface.BuildNavMesh();
        if (!AssetDatabase.IsValidFolder("Assets/Scenes/RuinedCity")) AssetDatabase.CreateFolder("Assets/Scenes", "RuinedCity");
        NavMeshData old = AssetDatabase.LoadAssetAtPath<NavMeshData>(RuinedCityNavPath);
        if (old != null) AssetDatabase.DeleteAsset(RuinedCityNavPath);
        if (surface.navMeshData != null) AssetDatabase.CreateAsset(surface.navMeshData, RuinedCityNavPath);
        GameObject spawnObject = new GameObject("RuinedCitySpawnPoints");
        spawnObject.AddComponent<RuinedCitySpawnGizmos>().SpawnPositions = BuildSpawnPoints();
    }

}

public sealed class RuinedCityGeneratorWindow : EditorWindow
{
    private int seed = 12345;
    private bool optimizeForIntegratedGpu = true;
    public static void ShowWindow()
    {
        RuinedCityGeneratorWindow window = GetWindow<RuinedCityGeneratorWindow>("Create RuinedCity");
        window.minSize = new Vector2(350f, 120f);
        window.Show();
    }
    private void OnGUI()
    {
        seed = EditorGUILayout.IntField("Seed", seed);
        optimizeForIntegratedGpu = EditorGUILayout.Toggle("Optimize for integrated GPU", optimizeForIntegratedGpu);
        EditorGUILayout.HelpBox("Builds or rebuilds Assets/Scenes/RuinedCity.unity. Keep the same seed to reproduce the same city.", MessageType.Info);
        if (GUILayout.Button("Generate RuinedCity"))
        {
            CreateTestArena.SetCityGpuOptimization(optimizeForIntegratedGpu);
            CreateTestArena.GenerateRuinedCity(seed);
        }
    }
}

