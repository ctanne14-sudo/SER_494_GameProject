using UnityEngine;
using System.Collections.Generic;

public class RoomGenerationHandler : MonoBehaviour
{
    [Header("Floor Settings")]

    [Min(1)]
    public int roomsPerFloor = 10;

    [Header("Available Room Prefabs")]

    public List<GameObject> roomPrefabs = new List<GameObject>();

    [Header("Generation Settings")]

    public float roomSpacing = 30f;

    [Header("Generated Rooms")]

    public List<GameObject> generatedRooms = new List<GameObject>();

    private void Start()
    {
        GenerateFloor();
    }

    public void GenerateFloor()
    {
        ClearFloor();

        // Generate rooms
        for (int i = 0; i < roomsPerFloor; i++)
        {
            // Pick a random room prefab
            GameObject selectedRoom = roomPrefabs[
                Random.Range(0, roomPrefabs.Count)
            ];

            // Calculate room position
            Vector3 spawnPosition = new Vector3(
                i * roomSpacing,
                0,
                0
            );

            GameObject newRoom = Instantiate(
                selectedRoom,
                spawnPosition,
                Quaternion.identity,
                transform
            );

            // Keep track of generated room
            generatedRooms.Add(newRoom);
        }
    }


    public void ClearFloor()
    {
        foreach (GameObject room in generatedRooms)
        {
            if (room != null)
            {
                Destroy(room);
            }
        }

        generatedRooms.Clear();
    }
}