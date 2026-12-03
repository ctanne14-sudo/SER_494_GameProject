using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AdventureProcessingShopAnchorBuilder
{
    private const string AnchorName = "ProcessingShopAnchor";

    private static readonly string[] ScenePaths =
    {
        "Assets/_Project/Scenes/Exploration/Floor1_Cell_A.unity",
        "Assets/_Project/Scenes/Exploration/Floor2_Lobby_A.unity",
        "Assets/_Project/Scenes/Exploration/Floor3_Boss_A.unity"
    };

    [MenuItem("SER494/Adventure/Add Missing Processing Shop Anchors")]
    public static void AddMissingAnchors()
    {
        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string scenePath in ScenePaths)
            {
                AddAnchor(scenePath);
            }
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("ProcessingShopAnchor markers are available in all Adventure floor scenes.");
    }

    private static void AddAnchor(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (FindComponentInScene<AdventureProcessingShopAnchor>(scene) != null)
        {
            return;
        }

        Transform spawn = FindTransformInScene(scene, "Spawn_Player");
        Transform exit = FindTransformInScene(scene, "ExitTrigger");
        if (spawn == null || exit == null)
        {
            throw new InvalidOperationException(
                $"Scene '{scenePath}' must contain Spawn_Player and ExitTrigger.");
        }

        Vector3 horizontalExit = new Vector3(exit.position.x, spawn.position.y, exit.position.z);
        Vector3 forward = horizontalExit - spawn.position;
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = Vector3.forward;
        }
        else
        {
            forward.Normalize();
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        var anchorObject = new GameObject(AnchorName);
        SceneManager.MoveGameObjectToScene(anchorObject, scene);
        anchorObject.AddComponent<AdventureProcessingShopAnchor>();
        anchorObject.transform.position = spawn.position + forward * 4f + right * 2.25f;
        anchorObject.transform.rotation = Quaternion.LookRotation(-right, Vector3.up);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    private static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T result = root.GetComponentInChildren<T>(true);
            if (result != null)
            {
                return result;
            }
        }
        return null;
    }

    private static Transform FindTransformInScene(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform candidate in transforms)
            {
                if (string.Equals(candidate.name, objectName, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }
        }
        return null;
    }
}
