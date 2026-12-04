using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TextureAutoTiling
{
    private const float WallMetersPerTile = 2f;
    private const float FloorMetersPerTile = 3f;
    private const string FloorMaterialName = "FloorStone";

    private static readonly HashSet<string> TiledMaterials = new HashSet<string>
    {
        "Stone", "DarkStone", "Marble", "Wood", "Carpet", "Metal", "Gold", "FloorStone"
    };

    private static readonly HashSet<string> FloorSwapMaterials = new HashSet<string>
    {
        "Stone", "DarkStone"
    };

    private static Material floorMaterial;
    private static bool warnedAboutBatching;
    private static readonly HashSet<int> Processed = new HashSet<int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Register()
    {
        floorMaterial = null;
        warnedAboutBatching = false;
        Processed.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplyToOpenScenes()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded)
            {
                OnSceneLoaded(scene, LoadSceneMode.Additive);
            }
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (floorMaterial == null)
        {
            floorMaterial = Resources.Load<Material>(FloorMaterialName);
        }

        int tiled = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!Processed.Add(renderer.GetInstanceID()))
                {
                    continue;
                }

                if (Apply(renderer))
                {
                    tiled++;
                }
            }
        }
        Debug.Log("TextureAutoTiling: tiled " + tiled + " surfaces in " + scene.name);
    }

    private static bool Apply(MeshRenderer renderer)
    {
        Material material = renderer.sharedMaterial;
        if (material == null || !TiledMaterials.Contains(material.name))
        {
            return false;
        }

        if (renderer.GetComponent<BoxCollider>() == null)
        {
            return false;
        }

        if (renderer.isPartOfStaticBatch)
        {
            if (!warnedAboutBatching)
            {
                warnedAboutBatching = true;
                Debug.LogWarning("TextureAutoTiling: turn off Static Batching in Project Settings > Player so walls can be tiled.");
            }
            return false;
        }

        MeshFilter filter = renderer.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
        {
            return false;
        }

        Vector3 scale = renderer.transform.lossyScale;
        Vector3 size = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        bool isFloor = size.y <= size.x && size.y <= size.z;

        if (isFloor && floorMaterial != null && FloorSwapMaterials.Contains(material.name))
        {
            renderer.sharedMaterial = floorMaterial;
        }

        float metersPerTile = isFloor ? FloorMetersPerTile : WallMetersPerTile;

        Mesh mesh = Object.Instantiate(filter.sharedMesh);
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        Vector2[] uvs = new Vector2[vertices.Length];

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 p = Vector3.Scale(vertices[i], size);
            Vector3 n = normals[i];
            float ax = Mathf.Abs(n.x);
            float ay = Mathf.Abs(n.y);
            float az = Mathf.Abs(n.z);

            Vector2 uv;
            if (ax >= ay && ax >= az)
            {
                uv = new Vector2(p.z, p.y);
            }
            else if (ay >= az)
            {
                uv = new Vector2(p.x, p.z);
            }
            else
            {
                uv = new Vector2(p.x, p.y);
            }
            uvs[i] = uv / metersPerTile;
        }

        mesh.uv = uvs;
        filter.sharedMesh = mesh;
        return true;
    }
}
