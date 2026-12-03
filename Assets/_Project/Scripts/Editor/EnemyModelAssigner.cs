using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class EnemyModelAssigner
{
    private const string PlaceholderName = "Armature";
    private const string ModelName = "Model";
    private const string ShopKeeperName = "ProcessingShopKeeper";
    private const string ShopKeeperModelPath = "Assets/Plugins/Banana Yellow Games/Characters/Banana Man/Banana Man.fbx";
    private const float ShopKeeperScale = 1.079f;
    private const string ConvertedMaterialsFolder = "Assets/_Project/Materials/Converted";
    private const string ExplorationScenesFolder = "Assets/_Project/Scenes/Exploration";

    private struct ModelInfo
    {
        public string PrefabPath;
        public float Scale;
        public string MaterialPath;

        public ModelInfo(string prefabPath, float scale, string materialPath = null)
        {
            PrefabPath = prefabPath;
            Scale = scale;
            MaterialPath = materialPath;
        }
    }

    private static readonly Dictionary<string, ModelInfo> Models = new Dictionary<string, ModelInfo>
    {
        { "Armored Guard Encounter", new ModelInfo("Assets/PolyNext/Low Poly Orc Warrior/Prefabs/Orc_Warrior_Combined3.prefab", 1.02f) },
        { "Dungeon Guard Encounter", new ModelInfo("Assets/PolyNext/Low Poly Orc Warrior/Prefabs/Orc_Warrior_Combined1.prefab", 1f) },
        { "Ape Beast Encounter", new ModelInfo("Assets/Garshasp/One_Eye_Monster/Perfabs/One_Eye.prefab", 0.705f) },
        { "Thorn Encounter", new ModelInfo("Assets/RPG Monster DUO PBR Polyart/Prefabs/PolyartDefault/TurtleShellPolyart.prefab", 0.93f, "Assets/GameData/Resources/AdventureRooms/ThornSlimeMaterial.mat") },
        { "Thief 1 Encounter", new ModelInfo("Assets/Medieval_Assassin_Girl/prefab/upr/base_mesh_1_set_1.prefab", 1.077f) },
        { "Encounter Royal Knight", new ModelInfo("Assets/PolyNext/Low Poly Orc Warrior/Prefabs/Orc_Warrior_Combined2.prefab", 1.02f) },
        { "Encounter Royal KnightII", new ModelInfo("Assets/PolyNext/Low Poly Orc Warrior/Prefabs/Orc_Warrior_Combined2.prefab", 1.02f) },
        { "Thief 2 Encounter", new ModelInfo("Assets/Medieval_Assassin_Girl/prefab/upr/base_mesh_1_set_5.prefab", 1.077f) }
    };

    [MenuItem("Roguelike/Enemy Models/Assign In Open Scene")]
    private static void AssignInOpenScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        int count = AssignInScene(scene);
        if (count > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }
        Debug.Log("EnemyModelAssigner: replaced " + count + " models in " + scene.name + ". Save the scene to keep them.");
    }

    [MenuItem("Roguelike/Enemy Models/Assign In All Exploration Scenes")]
    private static void AssignInAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        string startScene = SceneManager.GetActiveScene().path;
        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { ExplorationScenesFolder });
        int total = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int count = AssignInScene(scene);
            if (count > 0)
            {
                EditorSceneManager.SaveScene(scene);
                Debug.Log("EnemyModelAssigner: replaced " + count + " models in " + scene.name);
            }
            total += count;
        }

        if (!string.IsNullOrEmpty(startScene))
        {
            EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
        }
        Debug.Log("EnemyModelAssigner: done, replaced " + total + " models.");
    }

    private static int AssignInScene(Scene scene)
    {
        List<Transform> encounters = new List<Transform>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (Models.ContainsKey(t.name))
                {
                    encounters.Add(t);
                }
            }
        }

        int count = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == ShopKeeperName && ReplaceShopKeeperModel(t))
                {
                    count++;
                }
            }
        }

        foreach (Transform encounter in encounters)
        {
            if (encounter == null)
            {
                continue;
            }

            ModelInfo info = Models[encounter.name];
            if (ReplaceModel(encounter, info))
            {
                count++;
            }

            if (ApplyMaterial(encounter, info))
            {
                count++;
            }
        }
        return count;
    }

    private static bool ReplaceModel(Transform encounter, ModelInfo info)
    {
        Transform placeholder = FindChild(encounter, PlaceholderName);
        if (placeholder == null)
        {
            return false;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(info.PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("EnemyModelAssigner: could not find " + info.PrefabPath);
            return false;
        }

        GameObject outer = PrefabUtility.GetOutermostPrefabInstanceRoot(placeholder.gameObject);
        while (outer != null && outer != placeholder.gameObject)
        {
            PrefabUtility.UnpackPrefabInstance(outer, PrefabUnpackMode.OutermostRoot, InteractionMode.UserAction);
            outer = PrefabUtility.GetOutermostPrefabInstanceRoot(placeholder.gameObject);
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, encounter.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(model, "Assign Enemy Model");
        model.transform.SetParent(placeholder.parent, false);
        model.transform.localPosition = placeholder.localPosition;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * info.Scale;
        model.transform.SetSiblingIndex(placeholder.GetSiblingIndex());
        model.name = ModelName;

        Undo.DestroyObjectImmediate(placeholder.gameObject);
        return true;
    }

    private static bool ReplaceShopKeeperModel(Transform keeper)
    {
        if (keeper.Find(ModelName) != null)
        {
            return false;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShopKeeperModelPath);
        if (prefab == null)
        {
            Debug.LogWarning("EnemyModelAssigner: could not find " + ShopKeeperModelPath);
            return false;
        }

        foreach (Renderer renderer in keeper.GetComponentsInChildren<Renderer>(true))
        {
            Undo.RecordObject(renderer, "Hide Shop Keeper Placeholder");
            renderer.enabled = false;
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, keeper.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(model, "Assign Shop Keeper Model");
        model.transform.SetParent(keeper, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        float parentScale = Mathf.Max(0.0001f, Mathf.Abs(keeper.lossyScale.x));
        model.transform.localScale = Vector3.one * (ShopKeeperScale / parentScale);
        model.name = ModelName;
        ConvertMaterialsToUrp(model);
        return true;
    }

    private static void ConvertMaterialsToUrp(GameObject model)
    {
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material source = materials[i];
                if (source == null || source.shader.name.StartsWith("Universal Render Pipeline"))
                {
                    continue;
                }

                materials[i] = GetUrpVersion(source);
                changed = true;
            }

            if (changed)
            {
                renderer.sharedMaterials = materials;
            }
        }
    }

    private static Material GetUrpVersion(Material source)
    {
        if (!AssetDatabase.IsValidFolder(ConvertedMaterialsFolder))
        {
            AssetDatabase.CreateFolder("Assets/_Project/Materials", "Converted");
        }

        string path = ConvertedMaterialsFolder + "/" + source.name + "_URP.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            return existing;
        }

        Material urp = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (source.HasProperty("_MainTex"))
        {
            urp.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
        }
        if (source.HasProperty("_Color"))
        {
            urp.SetColor("_BaseColor", source.GetColor("_Color"));
        }
        urp.SetFloat("_Smoothness", 0.2f);
        AssetDatabase.CreateAsset(urp, path);
        return urp;
    }

    private static bool ApplyMaterial(Transform encounter, ModelInfo info)
    {
        if (string.IsNullOrEmpty(info.MaterialPath))
        {
            return false;
        }

        Transform model = FindChild(encounter, ModelName);
        if (model == null)
        {
            return false;
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(info.MaterialPath);
        if (material == null)
        {
            Debug.LogWarning("EnemyModelAssigner: could not find " + info.MaterialPath);
            return false;
        }

        bool changed = false;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool rendererChanged = false;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != material)
                {
                    materials[i] = material;
                    rendererChanged = true;
                }
            }

            if (rendererChanged)
            {
                Undo.RecordObject(renderer, "Assign Enemy Material");
                renderer.sharedMaterials = materials;
                changed = true;
            }
        }
        return changed;
    }

    private static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child != parent && child.name == name)
            {
                return child;
            }
        }
        return null;
    }
}
