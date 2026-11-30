using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AdventureEnemySpawnAnchorBuilder
{
    private const string AnchorName = "EnemySpawn";
    private const float DefaultProgressFromSpawn = 0.36f;

    private static readonly string[] ScenePaths =
    {
        "Assets/_Project/Scenes/Exploration/Floor1_Cell_A.unity",
        "Assets/_Project/Scenes/Exploration/Floor2_Lobby_A.unity",
        "Assets/_Project/Scenes/Exploration/Floor3_Boss_A.unity"
    };

    [MenuItem("SER494/Adventure/Add Missing Enemy Spawn Anchors")]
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
        Debug.Log("EnemySpawn anchors are available in all Adventure floor scenes.");
    }

    private static void AddAnchor(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (FindComponentInScene<AdventureEnemySpawnAnchor>(scene) != null)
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

        var anchorObject = new GameObject(AnchorName);
        SceneManager.MoveGameObjectToScene(anchorObject, scene);
        anchorObject.AddComponent<AdventureEnemySpawnAnchor>();

        Vector3 horizontalExit = new Vector3(
            exit.position.x,
            spawn.position.y,
            exit.position.z);
        anchorObject.transform.position = Vector3.Lerp(
            spawn.position,
            horizontalExit,
            DefaultProgressFromSpawn);

        Vector3 towardSpawn = spawn.position - anchorObject.transform.position;
        towardSpawn.y = 0f;
        if (towardSpawn.sqrMagnitude > 0.01f)
        {
            anchorObject.transform.rotation = Quaternion.LookRotation(
                towardSpawn.normalized,
                Vector3.up);
        }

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
