using UnityEngine;
using System.Collections.Generic;

public class RoomContentSpawner : MonoBehaviour
{
    [Header("Spawnable Objects")]

    public GameObject chestPrefab;
    public GameObject enemyPrefab;
    public GameObject merchantPrefab;

    private void Start()
    {
        GenerateRoomContents();
    }

    public void GenerateRoomContents()
    {
        RoomSpawnNode[] spawnNodes =
            GetComponentsInChildren<RoomSpawnNode>();

        foreach (RoomSpawnNode node in spawnNodes)
        {
            if (!node.canSpawn)
                continue;

            GameObject prefabToSpawn = null;

            switch (node.spawnType)
            {
                case SpawnType.Chest:
                    prefabToSpawn = chestPrefab;
                    break;

                case SpawnType.Enemy:
                    prefabToSpawn = enemyPrefab;
                    break;

                case SpawnType.Loot:
                    prefabToSpawn = merchantPrefab;
                    break;
            }

            if (prefabToSpawn != null)
            {
                Instantiate(
                    prefabToSpawn,
                    node.transform.position,
                    node.transform.rotation,
                    transform
                );
            }
        }
    }
}