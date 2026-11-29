
using UnityEngine;
using System.Collections.Generic;

public class RoomContentSpawner : MonoBehaviour
{
    [Header("Room-Specific Prefabs")]
    [SerializeField] private List<GameObject> treasurePrefabs = new List<GameObject>();
    [SerializeField] private List<GameObject> enemyPrefabs = new List<GameObject>();

    private bool hasGenerated = false;

    public void GenerateRoomContents()
    {
        if (hasGenerated)
            return;

        hasGenerated = true;

        RoomSpawnNode[] spawnNodes =
            GetComponentsInChildren<RoomSpawnNode>(true);

        foreach (RoomSpawnNode node in spawnNodes)
        {
            if (!node.canSpawn)
                continue;

            List<GameObject> availablePrefabs = null;

            switch (node.spawnType)
            {
                case RoomContentType.Treasure:
                    availablePrefabs = treasurePrefabs;
                    break;

                case RoomContentType.Enemy:
                    availablePrefabs = enemyPrefabs;
                    break;
            }

            if (availablePrefabs == null || availablePrefabs.Count == 0)
            {
                Debug.LogWarning(
                    "No prefabs assigned for " + node.spawnType +
                    " in " + gameObject.name
                );

                continue;
            }

            GameObject prefab = availablePrefabs[
                Random.Range(0, availablePrefabs.Count)
            ];

            Instantiate(
                prefab,
                node.transform.position,
                node.transform.rotation,
                transform
            );
        }
    }
}
