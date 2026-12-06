using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DoAn2.Visual.Editor
{
    public static class VoxelModelBuilder
    {
        public const string PaletteTexturePath = "Assets/Materials/VoxelPalette.asset";
        public const string PaletteMaterialPath = "Assets/Materials/VoxelPalette.mat";
        public const string MeshFolder = "Assets/Models/Voxels";
        public const string VisualPrefabFolder = "Assets/Prefabs/Visuals";

        public const string EnemyGolemPrefabPath = VisualPrefabFolder + "/EnemyGolem.prefab";
        public const string ExpCrystalPrefabPath = VisualPrefabFolder + "/ExpCrystal.prefab";
        public const string LeftHandPrefabPath = VisualPrefabFolder + "/LeftHand.prefab";
        public const string RightHandPrefabPath = VisualPrefabFolder + "/RightHand.prefab";

        private static readonly Vector3[] FaceNormals =
        {
            Vector3.right,   // +X
            Vector3.left,    // -X
            Vector3.up,      // +Y
            Vector3.down,    // -Y
            Vector3.forward, // +Z
            Vector3.back     // -Z
        };

        private static readonly Vector3Int[] NeighborOffsets =
        {
            new Vector3Int( 1,  0,  0),
            new Vector3Int(-1,  0,  0),
            new Vector3Int( 0,  1,  0),
            new Vector3Int( 0, -1,  0),
            new Vector3Int( 0,  0,  1),
            new Vector3Int( 0,  0, -1)
        };

        // Quad vertices in local voxel [0,1]^3 space, wound clockwise when viewed from outside (Unity front-face).
        private static readonly Vector3[][] FaceVertices =
        {
            // +X
            new[] { new Vector3(1,0,0), new Vector3(1,1,0), new Vector3(1,1,1), new Vector3(1,0,1) },
            // -X
            new[] { new Vector3(0,0,1), new Vector3(0,1,1), new Vector3(0,1,0), new Vector3(0,0,0) },
            // +Y
            new[] { new Vector3(0,1,1), new Vector3(1,1,1), new Vector3(1,1,0), new Vector3(0,1,0) },
            // -Y
            new[] { new Vector3(0,0,0), new Vector3(1,0,0), new Vector3(1,0,1), new Vector3(0,0,1) },
            // +Z
            new[] { new Vector3(1,0,1), new Vector3(1,1,1), new Vector3(0,1,1), new Vector3(0,0,1) },
            // -Z
            new[] { new Vector3(0,0,0), new Vector3(0,1,0), new Vector3(1,1,0), new Vector3(1,0,0) }
        };

        [MenuItem("Tools/DoAn2/Build Voxel Models")]
        public static void BuildAll()
        {
            EnsureFolders();
            Texture2D paletteTex = CreateOrUpdatePaletteTexture();
            Material sharedMat = CreateOrUpdatePaletteMaterial(paletteTex);

            int golemTris = BuildModel("EnemyGolem", VoxelModelsData.EnemyGolemSlices, 2.0f / 28f, centerY: false, sharedMat);
            int crystalTris = BuildModel("ExpCrystal", VoxelModelsData.ExpCrystalSlices, 0.045f, centerY: true, sharedMat);
            int leftTris = BuildModel("LeftHand", VoxelModelsData.LeftHandSlices, 0.012f, centerY: true, sharedMat);
            int rightTris = BuildModel("RightHand", VoxelModelsData.RightHandSlices, 0.012f, centerY: true, sharedMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[VoxelModelBuilder] Built voxel models. Triangles -> EnemyGolem: {golemTris}, ExpCrystal: {crystalTris}, LeftHand: {leftTris}, RightHand: {rightTris}");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Models", "Voxels");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(VisualPrefabFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Visuals");
        }

        private static Texture2D CreateOrUpdatePaletteTexture()
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexturePath);
            bool isNew = tex == null;
            if (isNew)
            {
                tex = new Texture2D(16, 1, TextureFormat.RGBA32, mipChain: false, linear: false);
                tex.name = "VoxelPalette";
            }

            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(VoxelModelsData.PaletteColors);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);

            if (isNew)
            {
                AssetDatabase.CreateAsset(tex, PaletteTexturePath);
            }
            else
            {
                EditorUtility.SetDirty(tex);
            }

            return tex;
        }

        private static Material CreateOrUpdatePaletteMaterial(Texture2D paletteTex)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit")
                         ?? Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                mat.name = "VoxelPalette";
                AssetDatabase.CreateAsset(mat, PaletteMaterialPath);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", paletteTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", paletteTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static int BuildModel(string modelName, string[][] slices, float voxelSize, bool centerY, Material sharedMat)
        {
            int sizeY = slices.Length;
            int sizeZ = slices[0].Length;
            int sizeX = slices[0][0].Length;

            int[,,] grid = new int[sizeX, sizeY, sizeZ];
            for (int y = 0; y < sizeY; y++)
            {
                for (int z = 0; z < sizeZ; z++)
                {
                    string row = slices[y][z];
                    for (int x = 0; x < sizeX; x++)
                    {
                        grid[x, y, z] = VoxelModelsData.CharToPaletteIndex(row[x]);
                    }
                }
            }

            Vector3 pivotOffset = new Vector3(
                -sizeX * 0.5f * voxelSize,
                centerY ? -sizeY * 0.5f * voxelSize : 0f,
                -sizeZ * 0.5f * voxelSize
            );

            List<Vector3> vertices = new List<Vector3>(1024);
            List<Vector3> normals = new List<Vector3>(1024);
            List<Vector2> uvs = new List<Vector2>(1024);
            List<int> triangles = new List<int>(1536);

            for (int y = 0; y < sizeY; y++)
            {
                for (int z = 0; z < sizeZ; z++)
                {
                    for (int x = 0; x < sizeX; x++)
                    {
                        int colorIndex = grid[x, y, z];
                        if (colorIndex < 0) continue;

                        float u = (colorIndex + 0.5f) / 16f;
                        Vector2 uv = new Vector2(u, 0.5f);
                        Vector3 basePos = new Vector3(x * voxelSize, y * voxelSize, z * voxelSize) + pivotOffset;

                        for (int f = 0; f < 6; f++)
                        {
                            Vector3Int n = NeighborOffsets[f];
                            int nx = x + n.x;
                            int ny = y + n.y;
                            int nz = z + n.z;

                            bool neighborSolid = nx >= 0 && nx < sizeX &&
                                                 ny >= 0 && ny < sizeY &&
                                                 nz >= 0 && nz < sizeZ &&
                                                 grid[nx, ny, nz] >= 0;
                            if (neighborSolid) continue;

                            int vStart = vertices.Count;
                            Vector3[] fv = FaceVertices[f];
                            Vector3 normal = FaceNormals[f];

                            for (int i = 0; i < 4; i++)
                            {
                                vertices.Add(basePos + fv[i] * voxelSize);
                                normals.Add(normal);
                                uvs.Add(uv);
                            }

                            triangles.Add(vStart);
                            triangles.Add(vStart + 1);
                            triangles.Add(vStart + 2);
                            triangles.Add(vStart);
                            triangles.Add(vStart + 2);
                            triangles.Add(vStart + 3);
                        }
                    }
                }
            }

            string meshPath = $"{MeshFolder}/{modelName}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool isNewMesh = mesh == null;
            if (isNewMesh)
            {
                mesh = new Mesh { name = modelName };
            }
            else
            {
                mesh.Clear();
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            if (isNewMesh)
            {
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            string prefabPath = $"{VisualPrefabFolder}/{modelName}.prefab";
            GameObject temp = new GameObject(modelName);
            temp.AddComponent<MeshFilter>().sharedMesh = mesh;
            temp.AddComponent<MeshRenderer>().sharedMaterial = sharedMat;
            PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            Object.DestroyImmediate(temp);

            return triangles.Count / 3;
        }
    }
}
