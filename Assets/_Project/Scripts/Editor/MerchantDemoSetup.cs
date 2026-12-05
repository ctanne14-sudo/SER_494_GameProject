using Roguelike;
using UnityEditor;
using UnityEngine;

public static class MerchantDemoSetup
{
    private const string PrefabPath = "Assets/_Project/Prefabs/MerchantRoom.prefab";
    private const string PoolPath = "Assets/_Project/Resources/MerchantOfferPool.asset";
    private const string OfferFolder = "Assets/_Project/Merchant/Offers";
    private const string MerchantModelPath = "Assets/Medieval_Assassin_Girl/prefab/hd/base_mesh_1_set_3.prefab";
    private const string MerchantName = "MerchantNPC";
    private const int InteractableLayer = 6;

    [MenuItem("Roguelike/Setup Merchant For Demo")]
    public static void Setup()
    {
        MerchantOffer[] offers =
        {
            Offer("HealingPotion", "healing-potion", "Healing Potion", "+50 HP.", 30, 3f, "Assets/PreFabs/Items/RedPotion.prefab"),
            Offer("GreaterHealingPotion", "greater-healing-potion", "Greater Healing Potion", "A stronger heal.", 75, 1.5f, "Assets/PreFabs/Items/BluePotion.prefab"),
            Offer("VitalityTonic", "vitality-tonic", "Vitality Tonic", "+40 Stamina.", 40, 2f, "Assets/PreFabs/Items/BluePotion.prefab"),
            Offer("ChestKey", "chest-key", "Chest Key", "Opens a locked chest.", 50, 1f, "Assets/PreFabs/Items/Key.prefab")
        };

        var pool = AssetDatabase.LoadAssetAtPath<MerchantOfferPool>(PoolPath);
        if (pool == null)
        {
            pool = ScriptableObject.CreateInstance<MerchantOfferPool>();
            AssetDatabase.CreateAsset(pool, PoolPath);
        }
        pool.offers = offers;
        EditorUtility.SetDirty(pool);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            SetupPedestals(root);
            SetupMerchantModel(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Merchant set up", "Updated the MerchantRoom prefab and the offer pool. Every floor that uses the prefab now has a merchant and working pedestals.", "OK");
    }

    private static MerchantOffer Offer(string fileName, string id, string displayName, string description, int price, float weight, string displayPrefabPath)
    {
        string path = OfferFolder + "/" + fileName + ".asset";
        var offer = AssetDatabase.LoadAssetAtPath<MerchantOffer>(path);
        if (offer == null)
        {
            offer = ScriptableObject.CreateInstance<MerchantOffer>();
            AssetDatabase.CreateAsset(offer, path);
        }

        offer.id = id;
        offer.displayName = displayName;
        offer.description = description;
        offer.basePrice = price;
        offer.weight = weight;
        offer.minFloor = 0;
        offer.oncePerRun = false;
        offer.displayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(displayPrefabPath);
        EditorUtility.SetDirty(offer);
        return offer;
    }

    private static void SetupPedestals(GameObject root)
    {
        foreach (MerchantPedestal pedestal in root.GetComponentsInChildren<MerchantPedestal>(true))
        {
            if (pedestal.GetComponent<MerchantPedestalAction>() == null)
            {
                pedestal.gameObject.AddComponent<MerchantPedestalAction>();
            }
            foreach (Collider collider in pedestal.GetComponentsInChildren<Collider>(true))
            {
                collider.gameObject.layer = InteractableLayer;
            }
        }
    }

    private static void SetupMerchantModel(GameObject root)
    {
        Transform existing = root.transform.Find(MerchantName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        Transform spot = null;
        foreach (SpawnPoint spawn in root.GetComponentsInChildren<SpawnPoint>(true))
        {
            if (spawn.type == SpawnType.Merchant)
            {
                spot = spawn.transform;
                break;
            }
        }

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MerchantModelPath);
        GameObject merchant = model != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform)
            : GameObject.CreatePrimitive(PrimitiveType.Capsule);

        merchant.name = MerchantName;
        merchant.transform.SetParent(root.transform, false);
        if (spot != null)
        {
            merchant.transform.localPosition = root.transform.InverseTransformPoint(spot.position);
            merchant.transform.localRotation = Quaternion.Inverse(root.transform.rotation) * spot.rotation;
        }
        if (model == null)
        {
            merchant.transform.localPosition += Vector3.up;
        }
    }
}