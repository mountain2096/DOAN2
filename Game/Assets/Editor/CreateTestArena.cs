using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CreateTestArena
{
    private const string ScenePath = "Assets/Scenes/TestArena.unity";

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

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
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
