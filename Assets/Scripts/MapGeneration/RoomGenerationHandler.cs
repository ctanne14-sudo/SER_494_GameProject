
using UnityEngine;
using System.Collections.Generic;
using Roguelike;

public class RoomGenerationHandler : MonoBehaviour
{
    [Header("Regular Rooms")]
    [SerializeField] private List<GameObject> roomPrefabs = new List<GameObject>();
    private bool hasGeneratedStart = false;

    [SerializeField] private int roomsBeforeFinal = 5;

    [Header("Final Room")]
    [SerializeField] private GameObject finalRoomPrefab;

    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Room Position")]
    [SerializeField] private Transform roomSpawnPoint;

    [Header("Current Room")]
    [SerializeField] private GameObject currentRoom;

    private int roomsGenerated = 0;
    private bool isGenerating = false;

    private void Start()
    {
        Debug.Log("Player reference at Start: " +
            (player == null ? "NULL" : player.name));

        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }
        if(!hasGeneratedStart){
            GenerateNextRoom();
            hasGeneratedStart = true;
        }

    }

    public void GenerateNextRoom()
    {
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }
        
        if (isGenerating)
            return;

        if (roomPrefabs == null || roomPrefabs.Count == 0)
        {
            Debug.LogError("RoomGenerationHandler: No regular room prefabs assigned!");
            return;
        }

        if (finalRoomPrefab == null)
        {
            Debug.LogError("RoomGenerationHandler: No final room prefab assigned!");
            return;
        }

        isGenerating = true;

        // Remove the previous room.
        if (currentRoom != null)
        {
            Destroy(currentRoom);
            currentRoom = null;
        }

        GameObject selectedPrefab;

        // Generate regular rooms until the limit is reached.
        if (roomsGenerated < roomsBeforeFinal)
        {
            selectedPrefab = roomPrefabs[
                Random.Range(0, roomPrefabs.Count)
            ];

            roomsGenerated++;

            Debug.Log("Generated regular room " +
                    roomsGenerated + " of " + roomsBeforeFinal);
        }
        else
        {
            selectedPrefab = finalRoomPrefab;

            Debug.Log("Generating FINAL ROOM");
        }

        Vector3 spawnPosition = roomSpawnPoint != null
            ? roomSpawnPoint.position
            : Vector3.zero;

        Quaternion spawnRotation = roomSpawnPoint != null
            ? roomSpawnPoint.rotation
            : Quaternion.identity;

        currentRoom = Instantiate(
            selectedPrefab,
            spawnPosition,
            spawnRotation
        );

        // Generate this room's enemies and treasure.
        RoomContentSpawner contentSpawner =
            currentRoom.GetComponentInChildren<RoomContentSpawner>(true);

        if (contentSpawner != null)
            contentSpawner.GenerateRoomContents();

        // Connect the doors in this room to this handler.
        RoomDoorTrigger[] doors =
            currentRoom.GetComponentsInChildren<RoomDoorTrigger>(true);

        foreach (RoomDoorTrigger door in doors)
        {
            door.SetGenerationHandler(this);
        }

        // Move the player to this room's Player SpawnPoint.
        Debug.Log("Player reference before teleport: " +
        (player == null ? "NULL" : player.name));

        MovePlayerToRoom();

        isGenerating = false;
    }

    
    private void MovePlayerToRoom()
    {
        Debug.Log("Player reference inside teleport: " +
        (player == null ? "NULL" : player.name));

        if (player == null)
        {
            Debug.LogWarning("Player reference is missing!");
            return;
        }

        if (currentRoom == null)
        {
            Debug.LogWarning("Current room is missing!");
            return;
        }

        SpawnPoint[] spawnPoints =
            currentRoom.GetComponentsInChildren<SpawnPoint>(true);

        Debug.Log("Found " + spawnPoints.Length + " SpawnPoints.");

        foreach (SpawnPoint point in spawnPoints)
        {
            Debug.Log("SpawnPoint found: " + point.name +
                    " | Type: " + point.type +
                    " | Position: " + point.transform.position);

            if (point.type == Roguelike.SpawnType.Player)
            {
                CharacterController controller =
                    player.GetComponent<CharacterController>();

                if (controller != null)
                    controller.enabled = false;

                player.SetPositionAndRotation(
                    point.transform.position,
                    point.transform.rotation
                );

                if (controller != null)
                    controller.enabled = true;

                Rigidbody rb = player.GetComponent<Rigidbody>();

                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }

                Debug.Log("PLAYER TELEPORTED TO: " +
                        point.transform.position);

                return;
            }
        }

        Debug.LogWarning(
            "No Player SpawnPoint found in " + currentRoom.name
        );
    }



}
