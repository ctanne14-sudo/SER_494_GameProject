using UnityEditor;
using UnityEngine;

public static class MerchantMaterialFixer
{
    private const string MerchantPrefabPath = "Assets/_Project/Prefabs/MerchantRoom.prefab";
    private const string HdFolder = "/material/hd/";
    private const string UrpFolder = "/material/upr/";

    [MenuItem("Roguelike/Fix Merchant Materials")]
    private static void FixMerchantMaterials()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(MerchantPrefabPath);
        int fixedCount = 0;

        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null)
                {
                    continue;
                }

                string path = AssetDatabase.GetAssetPath(materials[i]);
                if (!path.Contains(HdFolder))
                {
                    continue;
                }

                Material urp = AssetDatabase.LoadAssetAtPath<Material>(path.Replace(HdFolder, UrpFolder));
                if (urp == null)
                {
                    Debug.LogWarning("MerchantMaterialFixer: no URP version of " + path);
                    continue;
                }

                materials[i] = urp;
                changed = true;
                fixedCount++;
            }

            if (changed)
            {
                renderer.sharedMaterials = materials;
            }
        }

        PrefabUtility.SaveAsPrefabAsset(root, MerchantPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("MerchantMaterialFixer: swapped " + fixedCount + " materials on the merchant.");
    }
}
