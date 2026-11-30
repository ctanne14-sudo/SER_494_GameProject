using System;
using System.Collections.Generic;
using SER494.Gameplay.CombatIntegration.Unity;
using SER494.Gameplay.PlayerState.Unity;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class AdventureRoomContentBuilder
{
    private const string OutputFolder = "Assets/GameData/Resources/AdventureRooms";
    private const string CatalogPath = OutputFolder + "/AdventureRoomContentCatalog.asset";
    private const string ThornSlimeEncounterId = "encounter.thorn-slime";
    private const string ThornSlimeAlbedoPath =
        "Assets/RPG Monster DUO PBR Polyart/Textures/Albedo.png";
    private const string ThornSlimeEmissionPath =
        "Assets/RPG Monster DUO PBR Polyart/Textures/Emission.png";
    private const string OreMonsterEncounterId = "encounter.ore-monster";
    private const string EliteOreMonsterEncounterId = "encounter.elite-ore-monster";
    private const string OreMonsterNormalPath =
        "Assets/RockGolemHumanoid/Textures/T_rg_humanoid_Normal.png";
    private const string OreMonsterMetallicPath =
        "Assets/RockGolemHumanoid/Textures/T_rg_humanoid_MetallicSmoothness.png";
    private const string OreMonsterEmissionPath =
        "Assets/RockGolemHumanoid/Textures/T_rg_humanoid_Emission.png";
    private const string OreMonsterAlbedoPath =
        "Assets/RockGolemHumanoid/Textures/T_rg_humanoid_v1_Albedo.png";
    private const string EliteOreMonsterAlbedoPath =
        "Assets/RockGolemHumanoid/Textures/T_rg_humanoid_v5_Albedo.png";
    private const string ProcessingShopModelPath =
        "Assets/Plugins/Banana Yellow Games/Characters/Banana Man/Banana Man.fbx";

    private sealed class RoomSpec
    {
        public string FileName;
        public AdventureRoomType RoomType;
        public string EncounterId;
        public string ModelPath;
        public float ModelHeight;
        public bool SavePoint;
        public bool ProcessingShop;
    }

    private static readonly RoomSpec[] Rooms =
    {
        Utility("Prologue", AdventureRoomType.Prologue, false, false),
        Battle("Normal_DungeonGuard", "encounter.dungeon-guard",
            "Assets/PolyNext/Low Poly Orc Warrior/Prefabs/Orc_Warrior_Combined1.prefab", 2.2f),
        Battle("Normal_ArmoredGuard", "encounter.armored-guard",
            "Assets/PolyNext/Low Poly Orc Warrior/Prefabs/Orc_Warrior_Combined3.prefab", 2.3f),
        Battle("Normal_OneEyedOrc", "encounter.ape-beast",
            "Assets/Garshasp/One_Eye_Monster/Perfabs/One_Eye.prefab", 2.5f),
        Battle("Normal_ThornSlime", "encounter.thorn-slime",
            "Assets/RPG Monster DUO PBR Polyart/Prefabs/PolyartDefault/TurtleShellPolyart.prefab", 1.5f),
        Battle("Normal_OreMonster", "encounter.ore-monster",
            "Assets/RockGolemHumanoid/Prefabs/SK_GolemHumanoid_v1.prefab", 2.5f),
        Battle("Normal_DungeonThiefI", "encounter.dungeon-thief-1",
            "Assets/Medieval_Assassin_Girl/prefab/upr/base_mesh_1_set_1.prefab", 2.0f),
        Battle("Normal_DungeonThiefII", "encounter.dungeon-thief-2",
            "Assets/Medieval_Assassin_Girl/prefab/upr/base_mesh_1_set_5.prefab", 2.0f),
        Battle("Elite_OreMonster", "encounter.elite-ore-monster",
            "Assets/RockGolemHumanoid/Prefabs/SK_GolemHumanoid_v5.prefab", 3.1f,
            AdventureRoomType.EliteBattle),
        Utility("SavePoint", AdventureRoomType.SavePoint, true, false),
        Utility("SavePointProcessingShop", AdventureRoomType.SavePointProcessingShop, true, true),
        Utility("ProcessingShop", AdventureRoomType.ProcessingShop, false, true),
        Battle("Boss_Dragon", "encounter.dragon",
            "Assets/Fellbeast/Assets/Prefabs/Fellbeast.prefab", 4.5f,
            AdventureRoomType.BossBattle)
    };

    static AdventureRoomContentBuilder()
    {
        EditorApplication.delayCall += BuildMissingCatalog;
    }

    [MenuItem("SER494/Adventure/Build Room Content Prefabs")]
    public static void Build()
    {
        EnsureFolder("Assets/GameData/Resources", "AdventureRooms");
        Material saveMaterial = GetOrCreateMaterial(
            "SavePointMaterial",
            new Color(0.12f, 0.48f, 0.82f));
        Material thornSlimeMaterial = GetOrCreateThornSlimeMaterial();
        Material oreMonsterMaterial = GetOrCreateOreMonsterMaterial(
            "OreMonsterMaterial",
            OreMonsterAlbedoPath,
            new Color(0f, 0.13f, 1f));
        Material eliteOreMonsterMaterial = GetOrCreateOreMonsterMaterial(
            "EliteOreMonsterMaterial",
            EliteOreMonsterAlbedoPath,
            new Color(1f, 0f, 0f));

        var prefabPaths = new List<string>(Rooms.Length);
        for (int index = 0; index < Rooms.Length; index++)
        {
            prefabPaths.Add(BuildRoom(
                Rooms[index],
                saveMaterial,
                thornSlimeMaterial,
                oreMonsterMaterial,
                eliteOreMonsterMaterial));
        }

        BuildCatalog(prefabPaths);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Built {Rooms.Length} Adventure room content Prefabs and their catalog.");
    }

    private static void BuildMissingCatalog()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode
            || AssetDatabase.LoadAssetAtPath<AdventureRoomContentCatalog>(CatalogPath) != null)
        {
            return;
        }

        for (int index = 0; index < Rooms.Length; index++)
        {
            string modelPath = Rooms[index].ModelPath;
            if (!string.IsNullOrWhiteSpace(modelPath)
                && AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) == null)
            {
                return;
            }
        }

        Build();
    }

    private static string BuildRoom(
        RoomSpec spec,
        Material saveMaterial,
        Material thornSlimeMaterial,
        Material oreMonsterMaterial,
        Material eliteOreMonsterMaterial)
    {
        var root = new GameObject(spec.FileName);
        AdventureRoomContent content = root.AddComponent<AdventureRoomContent>();

        if (!string.IsNullOrWhiteSpace(spec.ModelPath))
        {
            CreateEncounter(
                root.transform,
                spec,
                thornSlimeMaterial,
                oreMonsterMaterial,
                eliteOreMonsterMaterial);
        }
        if (spec.SavePoint)
        {
            CreateSavePoint(root.transform, saveMaterial);
        }
        if (spec.ProcessingShop)
        {
            CreateProcessingShop(root.transform);
        }

        var exitAnchor = new GameObject("Exit Anchor");
        exitAnchor.transform.SetParent(root.transform, false);
        exitAnchor.transform.localPosition = new Vector3(0f, 0f, 9f);
        var contentObject = new SerializedObject(content);
        contentObject.FindProperty("exitAnchor").objectReferenceValue = exitAnchor.transform;
        contentObject.ApplyModifiedPropertiesWithoutUndo();

        string path = $"{OutputFolder}/{spec.FileName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return path;
    }

    private static void CreateEncounter(
        Transform parent,
        RoomSpec spec,
        Material thornSlimeMaterial,
        Material oreMonsterMaterial,
        Material eliteOreMonsterMaterial)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.ModelPath);
        if (source == null)
        {
            throw new InvalidOperationException($"Missing room model at '{spec.ModelPath}'.");
        }

        var encounter = new GameObject("Encounter");
        encounter.transform.SetParent(parent, false);
        encounter.transform.localPosition = new Vector3(0f, 0f, 6f);
        BoxCollider triggerCollider = encounter.AddComponent<BoxCollider>();
        triggerCollider.isTrigger = true;
        triggerCollider.size = new Vector3(
            Mathf.Max(1.5f, spec.ModelHeight * 0.8f),
            spec.ModelHeight,
            Mathf.Max(1.5f, spec.ModelHeight * 0.8f));
        triggerCollider.center = new Vector3(0f, spec.ModelHeight * 0.5f, 0f);
        encounter.AddComponent<ExplorationBattleTrigger>();

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, encounter.transform);
        model.name = "Enemy Model";
        if (string.Equals(spec.EncounterId, ThornSlimeEncounterId, StringComparison.Ordinal))
        {
            ApplySharedMaterial(model, thornSlimeMaterial);
        }
        else if (string.Equals(spec.EncounterId, OreMonsterEncounterId, StringComparison.Ordinal))
        {
            ApplySharedMaterial(model, oreMonsterMaterial);
        }
        else if (string.Equals(
                     spec.EncounterId,
                     EliteOreMonsterEncounterId,
                     StringComparison.Ordinal))
        {
            ApplySharedMaterial(model, eliteOreMonsterMaterial);
        }
        DisableModelColliders(model);
        NormalizeModel(model, encounter.transform.position, spec.ModelHeight);
    }

    private static void ApplySharedMaterial(GameObject model, Material material)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
        {
            Material[] materials = renderers[rendererIndex].sharedMaterials;
            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                materials[materialIndex] = material;
            }
            renderers[rendererIndex].sharedMaterials = materials;
        }
    }

    private static void CreateSavePoint(Transform parent, Material material)
    {
        GameObject savePoint = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        savePoint.name = "Save Point";
        savePoint.transform.SetParent(parent, false);
        savePoint.transform.localPosition = new Vector3(-2.25f, 0.75f, 4f);
        savePoint.transform.localScale = new Vector3(0.6f, 0.75f, 0.6f);
        savePoint.layer = InteractableLayer();
        savePoint.GetComponent<Renderer>().sharedMaterial = material;
        savePoint.AddComponent<SavePointAction>();

        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "Save Point Orb";
        orb.transform.SetParent(savePoint.transform, false);
        orb.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        orb.transform.localScale = Vector3.one * 0.65f;
        orb.layer = InteractableLayer();
        orb.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(orb.GetComponent<Collider>());

        var lightObject = new GameObject("Save Point Light");
        lightObject.transform.SetParent(savePoint.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.45f, 0.8f, 1f);
        light.range = 4f;
        light.intensity = 1.5f;
    }

    private static void CreateProcessingShop(Transform parent)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ProcessingShopModelPath);
        if (source == null)
        {
            throw new InvalidOperationException(
                $"Banana Man model is missing at '{ProcessingShopModelPath}'.");
        }

        var shop = new GameObject("Processing Shop");
        shop.transform.SetParent(parent, false);
        shop.layer = InteractableLayer();
        shop.AddComponent<ProcessingShopAction>();
        var interactionCollider = shop.AddComponent<CapsuleCollider>();
        interactionCollider.center = new Vector3(0f, 1f, 0f);
        interactionCollider.height = 2.2f;
        interactionCollider.radius = 0.65f;

        GameObject model = PrefabUtility.InstantiatePrefab(source, shop.transform) as GameObject;
        if (model == null)
        {
            throw new InvalidOperationException("Unable to instantiate the Banana Man model.");
        }

        model.name = "Banana Man Visual";
        DisableModelColliders(model);
        NormalizeModel(model, Vector3.zero, 2.1f);
    }

    private static void DisableModelColliders(GameObject model)
    {
        Collider[] colliders = model.GetComponentsInChildren<Collider>(true);
        for (int index = 0; index < colliders.Length; index++)
        {
            colliders[index].enabled = false;
        }

        Rigidbody[] rigidbodies = model.GetComponentsInChildren<Rigidbody>(true);
        for (int index = 0; index < rigidbodies.Length; index++)
        {
            rigidbodies[index].useGravity = false;
            rigidbodies[index].isKinematic = true;
        }
    }

    private static void NormalizeModel(GameObject model, Vector3 encounterPosition, float height)
    {
        if (!TryGetBounds(model, out Bounds bounds) || bounds.size.y <= 0.001f)
        {
            return;
        }

        float scale = height / bounds.size.y;
        model.transform.localScale *= scale;
        if (!TryGetBounds(model, out bounds))
        {
            return;
        }

        model.transform.position += new Vector3(
            encounterPosition.x - bounds.center.x,
            -bounds.min.y,
            encounterPosition.z - bounds.center.z);
    }

    private static bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }

        bounds = renderers[0].bounds;
        for (int index = 1; index < renderers.Length; index++)
        {
            bounds.Encapsulate(renderers[index].bounds);
        }
        return true;
    }

    private static void BuildCatalog(IReadOnlyList<string> prefabPaths)
    {
        AdventureRoomContentCatalog catalog =
            AssetDatabase.LoadAssetAtPath<AdventureRoomContentCatalog>(CatalogPath);
        if (catalog != null && MonoScript.FromScriptableObject(catalog) == null)
        {
            AssetDatabase.DeleteAsset(CatalogPath);
            catalog = null;
        }

        if (catalog == null)
        {
            if (AssetDatabase.LoadMainAssetAtPath(CatalogPath) != null)
            {
                AssetDatabase.DeleteAsset(CatalogPath);
            }
            catalog = ScriptableObject.CreateInstance<AdventureRoomContentCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        var serializedCatalog = new SerializedObject(catalog);
        SerializedProperty entries = serializedCatalog.FindProperty("entries");
        entries.arraySize = Rooms.Length;
        for (int index = 0; index < Rooms.Length; index++)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("roomType").enumValueIndex = (int)Rooms[index].RoomType;
            entry.FindPropertyRelative("encounterId").stringValue = Rooms[index].EncounterId ?? string.Empty;
            entry.FindPropertyRelative("roomPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(prefabPaths[index]);
        }
        serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
    }

    private static Material GetOrCreateMaterial(string name, Color color)
    {
        string path = $"{OutputFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }

        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material GetOrCreateOreMonsterMaterial(
        string name,
        string albedoPath,
        Color emissionColor)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            throw new InvalidOperationException("The URP Lit shader is unavailable.");
        }

        Material material = GetOrCreateMaterial(name, Color.white);
        material.shader = shader;
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(OreMonsterNormalPath);
        Texture2D metallic = AssetDatabase.LoadAssetAtPath<Texture2D>(OreMonsterMetallicPath);
        Texture2D emission = AssetDatabase.LoadAssetAtPath<Texture2D>(OreMonsterEmissionPath);
        if (albedo == null || normal == null || metallic == null || emission == null)
        {
            throw new InvalidOperationException(
                $"Ore Monster textures are incomplete for material '{name}'.");
        }

        material.SetTexture("_BaseMap", albedo);
        material.SetTexture("_BumpMap", normal);
        material.SetTexture("_MetallicGlossMap", metallic);
        material.SetTexture("_EmissionMap", emission);
        material.SetColor("_BaseColor", Color.white);
        material.SetColor("_EmissionColor", emissionColor);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material GetOrCreateThornSlimeMaterial()
    {
        const string materialName = "ThornSlimeMaterial";
        string path = $"{OutputFolder}/{materialName}.mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            throw new InvalidOperationException("The URP Lit shader is unavailable.");
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = materialName };
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = shader;
        }

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(ThornSlimeAlbedoPath);
        Texture2D emission = AssetDatabase.LoadAssetAtPath<Texture2D>(ThornSlimeEmissionPath);
        if (albedo == null || emission == null)
        {
            throw new InvalidOperationException("The Thorn Slime textures are unavailable.");
        }

        material.SetTexture("_BaseMap", albedo);
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_EmissionMap", emission);
        material.SetColor("_EmissionColor", Color.white);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static int InteractableLayer()
    {
        int layer = LayerMask.NameToLayer("Interactable");
        return layer >= 0 ? layer : 0;
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = $"{parent}/{child}";
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    private static RoomSpec Battle(
        string fileName,
        string encounterId,
        string modelPath,
        float modelHeight,
        AdventureRoomType roomType = AdventureRoomType.NormalBattle)
    {
        return new RoomSpec
        {
            FileName = fileName,
            RoomType = roomType,
            EncounterId = encounterId,
            ModelPath = modelPath,
            ModelHeight = modelHeight
        };
    }

    private static RoomSpec Utility(
        string fileName,
        AdventureRoomType roomType,
        bool savePoint,
        bool processingShop)
    {
        return new RoomSpec
        {
            FileName = fileName,
            RoomType = roomType,
            SavePoint = savePoint,
            ProcessingShop = processingShop
        };
    }
}
