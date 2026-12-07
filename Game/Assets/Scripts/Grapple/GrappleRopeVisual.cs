using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10000)]
public sealed class GrappleRopeVisual : MonoBehaviour
{
    [SerializeField] private GrappleSystem grapple;
    private LineRenderer rope, rightRope;
    private Transform hook, rightHook, marker, rightMarker;
    private Material ropeMaterial;
    private MaterialPropertyBlock emitterBlock;
    private Renderer emitterRenderer;
    private static Mesh hookMesh, launcherMesh, emitterMesh;
    private static Material steelMaterial, cyanMaterial;
    private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        if (grapple == null) grapple = GetComponentInParent<GrappleSystem>();
        EnsureSharedModels();
        GameObject line = new GameObject("GrappleRope"); line.transform.SetParent(transform, false);
        rope = line.AddComponent<LineRenderer>(); rope.useWorldSpace = true; rope.positionCount = 2;
        rope.alignment = LineAlignment.View; rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rope.receiveShadows = false;
        ropeMaterial = new Material(steelMaterial); ropeMaterial.color = new Color32(31, 167, 168, 255); rope.sharedMaterial = ropeMaterial;

        GameObject head = new GameObject("GrapplingHookHead"); hook = head.transform; hook.SetParent(transform, false);
        head.AddComponent<MeshFilter>().sharedMesh = hookMesh;
        head.AddComponent<MeshRenderer>().sharedMaterials = new[] { steelMaterial, cyanMaterial };
        GameObject markerObject = GameObject.CreatePrimitive(PrimitiveType.Sphere); markerObject.name = "GrappleAimPointDebug";
        marker = markerObject.transform; marker.SetParent(transform, false); marker.localScale = Vector3.one * 0.12f;
        Destroy(markerObject.GetComponent<Collider>()); markerObject.GetComponent<Renderer>().sharedMaterial = cyanMaterial;
        marker.gameObject.SetActive(false);
        if (grapple != null && grapple.Muzzle != null) BuildLauncher(grapple.Muzzle);
        if (grapple != null && grapple.RightMuzzle != null) BuildLauncher(grapple.RightMuzzle);
        GameObject rightLine = new GameObject("RightGrappleRope"); rightLine.transform.SetParent(transform, false);
        rightRope = rightLine.AddComponent<LineRenderer>(); rightRope.useWorldSpace = true; rightRope.positionCount = 2; rightRope.alignment = LineAlignment.View; rightRope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rightRope.receiveShadows = false;
        rightRope.sharedMaterial = ropeMaterial;
        GameObject rightHead = new GameObject("RightGrapplingHookHead"); rightHook = rightHead.transform; rightHook.SetParent(transform, false);
        rightHead.AddComponent<MeshFilter>().sharedMesh = hookMesh; rightHead.AddComponent<MeshRenderer>().sharedMaterials = new[] { steelMaterial, cyanMaterial };
        GameObject rm = GameObject.CreatePrimitive(PrimitiveType.Sphere); rm.name = "RightGrappleAimPointDebug"; rightMarker = rm.transform; rightMarker.SetParent(transform, false); rightMarker.localScale = Vector3.one * .12f; Destroy(rm.GetComponent<Collider>()); rm.GetComponent<Renderer>().sharedMaterial = cyanMaterial; rm.SetActive(false);
        emitterBlock = new MaterialPropertyBlock();
    }

    private static void EnsureSharedModels()
    {
        if (launcherMesh != null) return;
        steelMaterial = CreateMaterial("#2A2E38", false);
        cyanMaterial = CreateMaterial("#1FA7A8", true);
        Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        if (cube == null) { GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube); cube = temp.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(temp); }
        List<CombineInstance> steel = new List<CombineInstance>(12), cyan = new List<CombineInstance>(8);
        // Local dimensions are divided by the hand slot's 2.8 scale: a 0.21 m barrel, 0.07 m wide.
        AddBox(steel, cube, new Vector3(0, 0, -0.039f), new Vector3(0.025f, 0.024f, 0.072f));
        AddBox(steel, cube, new Vector3(0, 0, -0.005f), new Vector3(0.031f, 0.030f, 0.012f));
        AddBox(steel, cube, new Vector3(0.022f, -0.002f, -0.030f), new Vector3(0.020f, 0.021f, 0.030f));
        AddBox(steel, cube, new Vector3(0.020f, -0.002f, -0.030f), new Vector3(0.014f, 0.026f, 0.020f));
        AddBox(cyan, cube, new Vector3(0.020f, 0.013f, -0.030f), new Vector3(0.005f, 0.003f, 0.018f));
        launcherMesh = CombineSubmeshes(steel, cyan, "SharedVoxelGrappleLauncher");
        cyan.Clear();
        AddBox(cyan, cube, new Vector3(0, 0.014f, 0), new Vector3(0.029f, 0.004f, 0.006f));
        AddBox(cyan, cube, new Vector3(0, -0.014f, 0), new Vector3(0.029f, 0.004f, 0.006f));
        AddBox(cyan, cube, new Vector3(-0.014f, 0, 0), new Vector3(0.004f, 0.024f, 0.006f));
        AddBox(cyan, cube, new Vector3(0.014f, 0, 0), new Vector3(0.004f, 0.024f, 0.006f));
        emitterMesh = new Mesh { name = "SharedVoxelGrappleEmitter" };
        emitterMesh.CombineMeshes(cyan.ToArray(), true, true);
        emitterMesh.RecalculateNormals(); emitterMesh.RecalculateBounds();

        steel.Clear(); cyan.Clear();
        AddBox(steel, cube, new Vector3(0, 0, 0), new Vector3(0.018f, 0.018f, 0.052f));
        AddBox(steel, cube, new Vector3(0, 0, 0.032f), new Vector3(0.030f, 0.030f, 0.010f));
        AddBox(cyan, cube, new Vector3(0, 0, -0.028f), new Vector3(0.010f, 0.010f, 0.008f));
        hookMesh = CombineSubmeshes(steel, cyan, "SharedVoxelGrappleHook");
    }

    private static void AddBox(List<CombineInstance> list, Mesh cube, Vector3 position, Vector3 size)
    {
        list.Add(new CombineInstance { mesh = cube, subMeshIndex = 0, transform = Matrix4x4.TRS(position, Quaternion.identity, size) });
    }

    private static Mesh CombineSubmeshes(List<CombineInstance> first, List<CombineInstance> second, string name)
    {
        Mesh a = new Mesh(), b = new Mesh(); a.CombineMeshes(first.ToArray(), true, true); b.CombineMeshes(second.ToArray(), true, true);
        Mesh result = new Mesh { name = name }; result.subMeshCount = 2;
        result.CombineMeshes(new[] { new CombineInstance { mesh = a, subMeshIndex = 0 }, new CombineInstance { mesh = b, subMeshIndex = 0 } }, false, false);
        result.RecalculateNormals(); result.RecalculateBounds(); Object.Destroy(a); Object.Destroy(b); return result;
    }

    private static Material CreateMaterial(string color, bool emissive)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material material = new Material(shader); ColorUtility.TryParseHtmlString(color, out Color tint); material.color = tint;
        if (emissive && material.HasProperty("_EmissionColor")) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", tint * 0.55f); }
        return material;
    }

    private void BuildLauncher(Transform muzzle)
    {
        Transform old = muzzle.Find("GrappleLauncherMount");
        if (old != null) Destroy(old.gameObject);
        GameObject mount = new GameObject("GrappleLauncherMount"); mount.transform.SetParent(muzzle, false);
        mount.transform.localPosition = new Vector3(0, 0, -0.040f);
        mount.transform.localScale = Vector3.one * (grapple != null ? grapple.LauncherScale : 1f);
        mount.AddComponent<MeshFilter>().sharedMesh = launcherMesh;
        mount.AddComponent<MeshRenderer>().sharedMaterials = new[] { steelMaterial, cyanMaterial };
        GameObject emitterObject = new GameObject("GrappleLauncherEmitter"); emitterObject.transform.SetParent(muzzle, false);
        emitterObject.transform.localPosition = Vector3.zero;
        emitterObject.transform.localScale = Vector3.one * (grapple != null ? grapple.LauncherScale : 1f);
        emitterObject.AddComponent<MeshFilter>().sharedMesh = emitterMesh;
        emitterRenderer = emitterObject.AddComponent<MeshRenderer>(); emitterRenderer.sharedMaterial = cyanMaterial;
        // Hook loads at the exact muzzle point when ready; a small side reel sits beside the barrel.
    }

    private void LateUpdate()
    {
        if (grapple == null) return;
        UpdateVisual(true, rope, hook, marker);
        UpdateVisual(false, rightRope, rightHook, rightMarker);
    }

    private void UpdateVisual(bool isLeft, LineRenderer line, Transform hookTransform, Transform aimMarker)
    {
        GrappleSystem.GrappleState state = grapple.GetState(isLeft);
        bool active = state == GrappleSystem.GrappleState.Flying || state == GrappleSystem.GrappleState.Attached || state == GrappleSystem.GrappleState.Retracting;
        line.enabled = active; line.startWidth = line.endWidth = grapple.RopeWidth;
        bool loaded = state == GrappleSystem.GrappleState.Ready;
        hookTransform.gameObject.SetActive(active || loaded);
        aimMarker.gameObject.SetActive(grapple.DebugOverlay && grapple.HasHookTarget(isLeft));
        aimMarker.position = grapple.GetHookPoint(isLeft);
        Transform hand = grapple.GetHookMuzzle(isLeft);
        Vector3 start = hand != null ? hand.position : transform.position;
        if (loaded) { hookTransform.position = start - (hand != null ? hand.forward * .018f : Vector3.forward * .018f); hookTransform.rotation = hand != null ? hand.rotation : transform.rotation; }
        else if (active)
        {
            hookTransform.position = grapple.GetHookPosition(isLeft);
            Vector3 dir = grapple.GetHookDirection(isLeft); if (dir.sqrMagnitude > .001f) hookTransform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            line.SetPosition(0, start); line.SetPosition(1, hookTransform.position - hookTransform.forward * .032f);
        }
    }

    private void OnDestroy() { if (ropeMaterial != null) Destroy(ropeMaterial); }
}
