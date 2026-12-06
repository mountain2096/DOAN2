using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CreateTestArena
{
    private const string ScenePath = "Assets/Scenes/TestArena.unity";
    private const string MaterialFolder = "Assets/Materials";
    private const string PrefabFolder = "Assets/Prefabs";
    private const string EnemyPrefabPath = PrefabFolder + "/EnemyPlaceholder.prefab";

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
        GrappleSystem grappleSystem = player.AddComponent<GrappleSystem>();
        grappleSystem.PlayerCamera = cameraObject.GetComponent<Camera>();

        Health playerHealth = player.AddComponent<Health>();
        playerHealth.MaxHealth = 100f;

        GameObject enemyPrefab = CreateOrUpdateEnemyPrefab();
        CreateCombatTestCases(enemyPrefab);

        DebugCombatTools debugCombat = player.AddComponent<DebugCombatTools>();
        debugCombat.PlayerCamera = cameraObject.GetComponent<Camera>();
        debugCombat.EnemyPrefab = enemyPrefab;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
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

    private static GameObject CreateOrUpdateEnemyPrefab()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        Material enemyMaterial = GetOrCreateAnchorMaterial("EnemyPlaceholder.mat", new Color(0.85f, 0.2f, 0.2f));

        GameObject tempEnemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        tempEnemy.name = "EnemyPlaceholder";
        tempEnemy.GetComponent<Renderer>().sharedMaterial = enemyMaterial;

        Rigidbody rb = tempEnemy.AddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        Health health = tempEnemy.AddComponent<Health>();
        health.MaxHealth = 30f;

        tempEnemy.AddComponent<EnemyController>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempEnemy, EnemyPrefabPath);
        Object.DestroyImmediate(tempEnemy);
        return prefab;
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

    private static GameObject CreateCube(string objectName, Vector3 position, Vector3 scale)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = objectName;
        cube.transform.position = position;
        cube.transform.localScale = scale;
        return cube;
    }
}
