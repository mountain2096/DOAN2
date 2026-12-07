using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FindMissingScripts
{
    private const string SceneFolder = "Assets/Scenes";

    [MenuItem("Tools/Cleanup/Find Missing Scripts In Open Scene")]
    private static void FindInOpenScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        List<GameObject> affected = FindAffectedObjects(scene);
        LogAffectedObjects(scene.path, affected);
        if (affected.Count > 0)
        {
            Selection.activeGameObject = affected[0];
            EditorGUIUtility.PingObject(affected[0]);
        }
    }

    [MenuItem("Tools/Cleanup/Remove Missing Scripts In Open Scene")]
    private static void RemoveInOpenScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        List<GameObject> affected = FindAffectedObjects(scene);
        int missingCount = CountMissing(affected);
        if (missingCount == 0)
        {
            Debug.Log($"Missing script cleanup: no missing MonoBehaviours found in '{scene.path}'.");
            return;
        }

        if (!EditorUtility.DisplayDialog(
                "Remove Missing Scripts",
                $"Remove {missingCount} missing MonoBehaviour(s) from {affected.Count} GameObject(s) in '{scene.name}'? This can be undone.",
                "Remove", "Cancel"))
            return;

        int removed = 0;
        foreach (GameObject go in affected)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (count == 0) continue;
            string path = GetHierarchyPath(go);
            Undo.RegisterFullObjectHierarchyUndo(go, "Remove Missing Scripts");
            int removedFromObject = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            removed += removedFromObject;
            Debug.Log($"Removed {removedFromObject} missing MonoBehaviour(s) from '{path}'.", go);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Missing script cleanup removed {removed} component(s) from {affected.Count} object(s) in '{scene.path}'.");
    }

    [MenuItem("Tools/Cleanup/Find Missing Scripts In All Scenes")]
    private static void FindInAllScenes()
    {
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { SceneFolder });
        List<string> scenePaths = new List<string>(sceneGuids.Length);
        foreach (string guid in sceneGuids)
            scenePaths.Add(AssetDatabase.GUIDToAssetPath(guid));
        scenePaths.Sort(System.StringComparer.OrdinalIgnoreCase);

        foreach (string assetPath in scenePaths)
        {
            Scene scene = default;
            bool openedHere = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if (loaded.path != assetPath) continue;
                scene = loaded;
                break;
            }
            if (!scene.IsValid())
            {
                scene = EditorSceneManager.OpenScene(assetPath, OpenSceneMode.Additive);
                openedHere = true;
            }

            List<GameObject> affected = FindAffectedObjects(scene);
            LogAffectedObjects(assetPath, affected);
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static List<GameObject> FindAffectedObjects(Scene scene)
    {
        List<GameObject> affected = new List<GameObject>();
        if (!scene.IsValid() || !scene.isLoaded) return affected;
        GameObject[] objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (GameObject go in objects)
        {
            if (go.scene == scene && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                affected.Add(go);
        }
        affected.Sort((a, b) => string.CompareOrdinal(GetHierarchyPath(a), GetHierarchyPath(b)));
        return affected;
    }

    private static void LogAffectedObjects(string scenePath, List<GameObject> affected)
    {
        int total = 0;
        foreach (GameObject go in affected)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            total += count;
            Debug.Log($"Missing MonoBehaviour(s): {GetHierarchyPath(go)} ({count})", go);
        }
        Debug.Log($"Missing script report for '{scenePath}': {total} missing component(s) on {affected.Count} GameObject(s).");
    }

    private static int CountMissing(List<GameObject> objects)
    {
        int count = 0;
        foreach (GameObject go in objects)
            count += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        return count;
    }

    private static string GetHierarchyPath(GameObject go)
    {
        string path = go.name;
        Transform parent = go.transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }
}
