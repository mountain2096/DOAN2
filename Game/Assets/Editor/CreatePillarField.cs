using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

public static partial class CreateTestArena
{
    internal const string PillarFieldScenePath = "Assets/Scenes/PillarField.unity";
    private const string PillarFieldNavPath = "Assets/Scenes/PillarField/PillarFieldNavMesh.asset";
    private static PillarFieldOptions pf = new PillarFieldOptions();
    private static readonly List<Collider> pfHooks = new List<Collider>();
    private static readonly List<float> pfHeights = new List<float>();
    private static readonly int[] pfTierCounts = new int[4];
    private static readonly Stopwatch pfTimer = new Stopwatch();
    private static int pfColliders, pfPlatforms, pfArches, pfRemoved, pfChunks;
    private static float pfCoverage, pfAverageHooks;

    [MenuItem("Tools/DoAn2/Create PillarField")]
    private static void OpenPillarField() => PillarFieldGeneratorWindow.ShowWindow();

    internal static void GeneratePillarField(PillarFieldOptions options)
    {
        pf = options.Clone();
        CreateScene(3);
    }

    private static void CreatePillarFieldGeometry()
    {
        pfTimer.Restart(); pfHooks.Clear(); pfHeights.Clear(); Array.Clear(pfTierCounts, 0, pfTierCounts.Length);
        pfColliders = pfPlatforms = pfArches = pfRemoved = pfChunks = 0;
        UnityEngine.Random.InitState(pf.seed);
        Material stone = GetOrCreateRuinsMaterial(false), floor = GetOrCreateRuinsMaterial(true);
        PillarCube("PillarFieldGround", new Vector3(0, -.5f, 0), new Vector3(pf.mapSize, 1, pf.mapSize), floor, true);

        List<Vector2> positions = new List<Vector2>();
        float shareTotal = Mathf.Max(.001f, pf.lowShare + pf.midShare + pf.tallShare + pf.spireShare);
        int[] tierCounts = { Mathf.RoundToInt(pf.pillarCount * pf.lowShare / shareTotal), Mathf.RoundToInt(pf.pillarCount * pf.midShare / shareTotal), Mathf.RoundToInt(pf.pillarCount * pf.tallShare / shareTotal), 0 };
        tierCounts[3] = Mathf.Max(0, pf.pillarCount - tierCounts[0] - tierCounts[1] - tierCounts[2]);
        for (int tier = 0; tier < 4; tier++)
        for (int i = 0; i < tierCounts[tier]; i++)
        {
            if (!TryPillarPosition(positions, pf.minSpacing, out Vector2 p)) { pfRemoved++; continue; }
            positions.Add(p); AddPillar(p, tier, stone, positions.Count - 1);
        }

        // Cluster groups provide height transitions with nearby, distinct tops.
        for (int c = 0; c < 8; c++)
        {
            Vector2 center = new Vector2(UnityEngine.Random.Range(-105, 105), UnityEngine.Random.Range(-105, 105));
            if (!IsClear(center)) continue;
            for (int j = 0; j < 3; j++)
            {
                Vector2 p = center + UnityEngine.Random.insideUnitCircle * 9f;
                if (!TryPillarPosition(positions, Mathf.Min(pf.minSpacing, 7f), out p, center)) { pfRemoved++; continue; }
                positions.Add(p); AddPillar(p, 1 + (j % 3), stone, positions.Count - 1);
            }
        }

        for (int i = 0; i < pf.floatingPlatformCount; i++)
        {
            Vector2 p = positions[UnityEngine.Random.Range(0, positions.Count)];
            float y = UnityEngine.Random.Range(pf.platformMinHeight, pf.platformMaxHeight);
            float size = UnityEngine.Random.Range(pf.platformMinSize, pf.platformMaxSize);
            PillarCube("FloatingPlatform_" + i, new Vector3(p.x + UnityEngine.Random.Range(-8, 8), y, p.y + UnityEngine.Random.Range(-8, 8)), new Vector3(size, 1.3f, size), stone);
            pfPlatforms++;
        }
        for (int i = 0; i < pf.archCount; i++)
        {
            if (positions.Count < 2) break;
            Vector2 a = positions[UnityEngine.Random.Range(0, positions.Count)], b = positions[UnityEngine.Random.Range(0, positions.Count)];
            float d = Vector2.Distance(a, b); if (d < 8 || d > 24) continue;
            float y = UnityEngine.Random.Range(pf.archMinHeight, pf.archMaxHeight);
            Vector3 mid = new Vector3((a.x + b.x) * .5f, y, (a.y + b.y) * .5f);
            Vector3 delta = new Vector3(b.x-a.x, 0, b.y-a.y);
            PillarCube("Arch_" + i, mid, new Vector3(delta.magnitude, 1.4f, 2.2f), stone, false, Quaternion.LookRotation(delta)); pfArches++;
        }

        PillarCube("PerimeterNorth", new Vector3(0, 34, 149), new Vector3(300, 68, 3), stone);
        PillarCube("PerimeterSouth", new Vector3(0, 34, -149), new Vector3(300, 68, 3), stone);
        PillarCube("PerimeterEast", new Vector3(149, 34, 0), new Vector3(3, 68, 300), stone);
        PillarCube("PerimeterWest", new Vector3(-149, 34, 0), new Vector3(3, 68, 300), stone);
        foreach (var item in new[] { (new Vector3(0,90,149),new Vector3(300,100,2)), (new Vector3(0,90,-149),new Vector3(300,100,2)), (new Vector3(149,90,0),new Vector3(2,100,300)), (new Vector3(-149,90,0),new Vector3(2,100,300)) })
        {
            GameObject boundary=new GameObject("OverheadBoundary");boundary.transform.position=item.Item1;boundary.isStatic=true;boundary.AddComponent<BoxCollider>().size=item.Item2;var modifier=boundary.AddComponent<NavMeshModifier>();modifier.overrideArea=true;modifier.area=NavMesh.GetAreaFromName("Not Walkable");pfColliders++;
        }
        GameObject kill = new GameObject("KillPlane"); kill.transform.position = new Vector3(0,-25,0); kill.AddComponent<BoxCollider>().size = new Vector3(310,2,310); kill.GetComponent<BoxCollider>().isTrigger = true; kill.AddComponent<RuinedCityKillPlane>(); pfColliders++;

        Physics.SyncTransforms();
        pfCoverage = MeasurePillarCoverage(out pfAverageHooks);
        int fillIndex = 0;
        for (int pass = 0; pfCoverage < .95f && pass < 2; pass++)
        {
            for (float z=-142; z<=142 && pfCoverage<.95f; z+=12)
            for (float x=-142; x<=142 && pfCoverage<.95f; x+=12)
            {
                Vector2 candidate=new Vector2(x,z); if (!IsClear(candidate) || !TryPillarPosition(positions,70,out candidate)) continue;
                positions.Add(candidate); AddPillar(candidate,2,stone,fillIndex++, 55f); Physics.SyncTransforms();
                if (fillIndex%12==0) pfCoverage=MeasurePillarCoverage(out pfAverageHooks);
            }
            pfCoverage=MeasurePillarCoverage(out pfAverageHooks);
        }
        if (pf.optimizeForIntegratedGpu) pfChunks=CombinePillarRenderersIntoChunks();
        SceneView.RepaintAll();
    }

    private static void AddPillar(Vector2 p, int tier, Material stone, int index, float forcedHeight = -1)
    {
        float[] mins={pf.lowMin,pf.midMin,pf.tallMin,pf.spireMin}, maxs={pf.lowMax,pf.midMax,pf.tallMax,pf.spireMax};
        float h=forcedHeight>0?forcedHeight:UnityEngine.Random.Range(mins[tier],maxs[tier]); pfHeights.Add(h); pfTierCounts[tier]++;
        GameObject root=new GameObject("PillarRoot_"+index);root.transform.position=new Vector3(p.x,0,p.y);root.isStatic=true;
        float sx=UnityEngine.Random.Range(pf.thicknessMin,pf.thicknessMax), sz=UnityEngine.Random.Range(pf.thicknessMin,pf.thicknessMax);
        if(UnityEngine.Random.value<.1f){sx=8;sz=3;}
        float split=h>55?UnityEngine.Random.Range(2,4):1; float lower=h/split, y=lower/2;
        PillarCube("Pillar_"+index+"_Tier"+tier,new Vector3(p.x,y,p.y),new Vector3(sx,lower,sz),stone).transform.SetParent(root.transform,true);
        for(int s=1;s<split;s++){float section=h/split;float inset=.12f*s;PillarCube("Pillar_"+index+"_Step"+s,new Vector3(p.x,section*s+section*.5f,p.y),new Vector3(sx*(1-inset),section,sz*(1-inset)),stone).transform.SetParent(root.transform,true);}
        if(UnityEngine.Random.value<pf.ledgeChance && tier>=1){int ledges=UnityEngine.Random.Range(1,4);for(int l=0;l<ledges;l++){float ly=UnityEngine.Random.Range(5f,Mathf.Max(6,h-2));PillarCube("Pillar_"+index+"_Ledge_"+l,new Vector3(p.x+sx*.65f,ly,p.y),new Vector3(2.4f,.8f,2.4f),stone).transform.SetParent(root.transform,true);}}
        if(UnityEngine.Random.value<pf.runeDensity){Material rune=GetOrCreateAnchorRuneMaterial("GrappleAnchor_RuneAllowed.mat",true);for(int yBand=8;yBand<h;yBand+=12)PillarCube("Pillar_"+index+"_Rune_"+yBand,new Vector3(p.x+sx*.51f,yBand,p.y),new Vector3(.12f,2.5f,sz*.45f),rune).transform.SetParent(root.transform,true);}
    }

    private static bool TryPillarPosition(List<Vector2> existing,float spacing,out Vector2 p,Vector2? cluster=null)
    {
        float half=pf.mapSize*.5f-8; for(int attempt=0;attempt<60;attempt++){p=cluster.HasValue?cluster.Value+UnityEngine.Random.insideUnitCircle*10f:new Vector2(UnityEngine.Random.Range(-half,half),UnityEngine.Random.Range(-half,half));if(!IsClear(p))continue;bool ok=true;for(int i=0;i<existing.Count;i++)if(Vector2.Distance(p,existing[i])<spacing){ok=false;break;}if(ok)return true;}p=default;return false;
    }
    private static bool IsClear(Vector2 p)=> Mathf.Abs(p.x)<15&&Mathf.Abs(p.y)<15 || (Mathf.Abs(p.x-78)<13&&Mathf.Abs(p.y-78)<13)||(Mathf.Abs(p.x+78)<13&&Mathf.Abs(p.y-78)<13)||(Mathf.Abs(p.x-78)<13&&Mathf.Abs(p.y+78)<13)||(Mathf.Abs(p.x+78)<13&&Mathf.Abs(p.y+78)<13)||(Mathf.Abs(p.x)<13&&Mathf.Abs(p.y-105)<13);

    private static GameObject PillarCube(string name,Vector3 pos,Vector3 size,Material mat,bool walkable=false,Quaternion? rotation=null)
    {
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.position=pos;go.transform.localScale=size;if(rotation.HasValue)go.transform.rotation=rotation.Value;go.isStatic=true;
        if(mat!=null)go.GetComponent<Renderer>().sharedMaterial=mat;
        Collider col=go.GetComponent<BoxCollider>();pfHooks.Add(col);pfColliders++;
        if(!walkable){var mod=go.AddComponent<NavMeshModifier>();mod.overrideArea=true;mod.area=NavMesh.GetAreaFromName("Not Walkable");}
        return go;
    }
    private static int CombinePillarRenderersIntoChunks()
    {
        const float chunkSize=16f;var sources=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        var groups=new Dictionary<(int,int,Material,bool),List<MeshRenderer>>();
        foreach(var r in sources){var f=r.GetComponent<MeshFilter>();if(f==null||!r.gameObject.isStatic||r.sharedMaterial==null)continue;Vector3 p=r.bounds.center;bool detail=r.name.Contains("_Rune_")||r.name.Contains("_Ledge_");var key=(Mathf.FloorToInt(p.x/chunkSize),Mathf.FloorToInt(p.z/chunkSize),r.sharedMaterial,detail);if(!groups.TryGetValue(key,out var list))groups.Add(key,list=new List<MeshRenderer>());list.Add(r);}
        int count=0;foreach(var pair in groups){var items=pair.Value;Vector3 p=items[0].bounds.center;GameObject go=new GameObject("PillarRenderChunk_"+count);go.transform.position=new Vector3(Mathf.Floor(p.x/chunkSize)*chunkSize,0,Mathf.Floor(p.z/chunkSize)*chunkSize);go.isStatic=true;var combines=new CombineInstance[items.Count];for(int i=0;i<items.Count;i++){var f=items[i].GetComponent<MeshFilter>();combines[i]=new CombineInstance{mesh=f.sharedMesh,subMeshIndex=0,transform=go.transform.worldToLocalMatrix*f.transform.localToWorldMatrix};items[i].enabled=false;}Mesh mesh=new Mesh{name=go.name+"_Mesh",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(combines,true,true);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=items[0].sharedMaterial;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;if(pair.Key.Item4){var lod=go.AddComponent<LODGroup>();lod.fadeMode=LODFadeMode.None;lod.SetLODs(new[]{new LOD(.015f,new Renderer[]{renderer})});lod.RecalculateBounds();}count++;}return count;
    }
    private static float MeasurePillarCoverage(out float average)
    {
        int total=0,covered=0;float sum=0;
        for(float z=-142;z<=142;z+=12)for(float x=-142;x<=142;x+=12){total++;int near=0;bool found=false;var counted=new HashSet<Transform>();Vector3 origin=new Vector3(x,1.6f,z);
            foreach(Collider c in pfHooks){if(c==null||c.bounds.max.y<16.6f)continue;Bounds b=c.bounds;Vector3 target=new Vector3(Mathf.Clamp(x,b.min.x,b.max.x),Mathf.Min(b.max.y-.1f,origin.y+60),Mathf.Clamp(z,b.min.z,b.max.z));Vector3 d=target-origin;if(d.y<15||d.magnitude>GrappleSystem.DefaultMaxHookRange)continue;Transform pillar=c.transform.parent!=null&&c.transform.parent.name.StartsWith("PillarRoot_")?c.transform.parent:c.transform;if(counted.Add(pillar))near++;if(Physics.Raycast(origin,d.normalized,out RaycastHit hit,d.magnitude+.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.collider.gameObject.isStatic)found=true;}
            sum+=near;if(found)covered++;}
        average=total>0?sum/total:0;return total>0?(float)covered/total:0;
    }
    private static void CreatePillarFieldNavMesh()
    {
        GameObject go=new GameObject("PillarFieldNavMesh");var surface=go.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.All;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.agentTypeID=0;surface.overrideVoxelSize=true;surface.voxelSize=.25f;surface.tileSize=128;surface.BuildNavMesh();
        if(!AssetDatabase.IsValidFolder("Assets/Scenes/PillarField"))AssetDatabase.CreateFolder("Assets/Scenes","PillarField");NavMeshData old=AssetDatabase.LoadAssetAtPath<NavMeshData>(PillarFieldNavPath);if(old!=null)AssetDatabase.DeleteAsset(PillarFieldNavPath);if(surface.navMeshData!=null)AssetDatabase.CreateAsset(surface.navMeshData,PillarFieldNavPath);
        GameObject sp=new GameObject("PillarFieldSpawnPoints");sp.AddComponent<RuinedCitySpawnGizmos>().SpawnPositions=BuildPillarSpawns();AssetDatabase.SaveAssets();
    }
    private static List<Vector3> BuildPillarSpawns(){var list=new List<Vector3>();for(int i=0;i<36;i++){float a=i*Mathf.PI*2/36,r=38+(i%3)*16;Vector3 q=new Vector3(Mathf.Cos(a)*r,.2f,Mathf.Sin(a)*r);if(NavMesh.SamplePosition(q,out NavMeshHit hit,20,NavMesh.AllAreas)&&Vector3.Distance(hit.position,Vector3.zero)>10)list.Add(hit.position);}return list;}
    private static string PillarFieldReport(){pfTimer.Stop();float min=float.MaxValue,max=0;foreach(float h in pfHeights){min=Mathf.Min(min,h);max=Mathf.Max(max,h);}int count=pfHooks.Count;return $"PillarField generated | seed={pf.seed} | low/mid/tall/spire={pfTierCounts[0]}/{pfTierCounts[1]}/{pfTierCounts[2]}/{pfTierCounts[3]} | platforms={pfPlatforms} arches={pfArches} | chunks={pfChunks} colliders={pfColliders} estimatedTriangles={count*12} | hookCoverage={pfCoverage:P1} avgHookablesWithin{GrappleSystem.DefaultMaxHookRange:0}={pfAverageHooks:F1} | height={min:F1}-{max:F1} | overlapRemoved={pfRemoved} | generation={pfTimer.ElapsedMilliseconds}ms";}
}

[Serializable] internal sealed class PillarFieldOptions
{
    public int seed=12345,mapSize=300,pillarCount=340,minSpacing=16,floatingPlatformCount=40,archCount=25;
    public float lowShare=.30f,midShare=.40f,tallShare=.25f,spireShare=.05f,lowMin=10,lowMax=20,midMin=25,midMax=45,tallMin=50,tallMax=80,spireMin=90,spireMax=110;
    public float thicknessMin=3,thicknessMax=6,platformMinHeight=20,platformMaxHeight=60,platformMinSize=6,platformMaxSize=14,archMinHeight=20,archMaxHeight=55,runeDensity=.35f,ledgeChance=.4f;
    public bool optimizeForIntegratedGpu=true;
    public PillarFieldOptions Clone()=>(PillarFieldOptions)MemberwiseClone();
}

public sealed class PillarFieldGeneratorWindow : EditorWindow
{
    [SerializeField] private PillarFieldOptions options=new PillarFieldOptions();
    public static void ShowWindow(){var w=GetWindow<PillarFieldGeneratorWindow>("Create PillarField");w.minSize=new Vector2(420,620);w.Show();}
    private void OnGUI()
    {
        if(options==null)options=new PillarFieldOptions();
        options.seed=EditorGUILayout.IntField("Seed",options.seed);options.mapSize=EditorGUILayout.IntField("Map size",options.mapSize);options.pillarCount=EditorGUILayout.IntField("Pillar count",options.pillarCount);options.minSpacing=EditorGUILayout.IntField("Minimum spacing",options.minSpacing);
        EditorGUILayout.LabelField("Height tiers",EditorStyles.boldLabel);
        Tier("Low",ref options.lowShare,ref options.lowMin,ref options.lowMax);Tier("Mid",ref options.midShare,ref options.midMin,ref options.midMax);Tier("Tall",ref options.tallShare,ref options.tallMin,ref options.tallMax);Tier("Spires",ref options.spireShare,ref options.spireMin,ref options.spireMax);
        options.floatingPlatformCount=EditorGUILayout.IntField("Floating platforms",options.floatingPlatformCount);options.platformMinHeight=EditorGUILayout.FloatField("Platform min height",options.platformMinHeight);options.platformMaxHeight=EditorGUILayout.FloatField("Platform max height",options.platformMaxHeight);options.platformMinSize=EditorGUILayout.FloatField("Platform min size",options.platformMinSize);options.platformMaxSize=EditorGUILayout.FloatField("Platform max size",options.platformMaxSize);
        options.archCount=EditorGUILayout.IntField("Arches",options.archCount);options.archMinHeight=EditorGUILayout.FloatField("Arch min height",options.archMinHeight);options.archMaxHeight=EditorGUILayout.FloatField("Arch max height",options.archMaxHeight);options.thicknessMin=EditorGUILayout.FloatField("Thickness min",options.thicknessMin);options.thicknessMax=EditorGUILayout.FloatField("Thickness max",options.thicknessMax);options.runeDensity=EditorGUILayout.Slider("Rune density",options.runeDensity,0,1);options.ledgeChance=EditorGUILayout.Slider("Ledge chance",options.ledgeChance,0,1);options.optimizeForIntegratedGpu=EditorGUILayout.Toggle("Optimize for integrated GPU",options.optimizeForIntegratedGpu);
        EditorGUILayout.HelpBox("Builds Assets/Scenes/PillarField.unity. Generation is deterministic from the seed.",MessageType.Info);
        if(GUILayout.Button("Generate PillarField")){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;CreateTestArena.GeneratePillarField(options);}
    }
    private void Tier(string label,ref float share,ref float min,ref float max){EditorGUILayout.BeginHorizontal();EditorGUILayout.LabelField(label,GUILayout.Width(70));share=EditorGUILayout.Slider(share,0,1);min=EditorGUILayout.FloatField(min,GUILayout.Width(55));max=EditorGUILayout.FloatField(max,GUILayout.Width(55));EditorGUILayout.EndHorizontal();}
}
