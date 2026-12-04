
using UnityEngine;
using System.Collections.Generic;
using Roguelike;
using SER494.Gameplay.CombatIntegration.Unity;

public class RoomGenerationHandler : MonoBehaviour
{
    [Header("Regular Rooms")]
    [SerializeField] private List<GameObject> roomPrefabs = new List<GameObject>();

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
    private bool returningFromBattle = false;

    // The scene reloads after every battle, so the current room is kept here.
    private static string savedScene;
    private static int savedRoomsGenerated;
    private static int savedPrefabIndex;
    private static int savedSeed;

    private void Awake()
    {
        // Awake runs before the battle return finishes, so this is still true here.
        returningFromBattle = BattleSessionService.TryGetActive(out BattleSessionService battle)
            && battle.IsReturningToSource
            && savedScene == gameObject.scene.name;
    }

    private void Start()
    {
        if (returningFromBattle)
        {
            FindPlayer();
            roomsGenerated = savedRoomsGenerated;
            BuildRoom(savedPrefabIndex, savedSeed);
            return;
        }

        savedScene = gameObject.scene.name;
        GenerateNextRoom();
    }

    public void GenerateNextRoom()
    {
        FindPlayer();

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

        // -1 means the final room.
        int prefabIndex = -1;

        // Generate regular rooms until the limit is reached.
        if (roomsGenerated < roomsBeforeFinal)
        {
            prefabIndex = Random.Range(0, roomPrefabs.Count);
            Debug.Log("Generated regular room " + (roomsGenerated + 1) + " of " + roomsBeforeFinal);
        }
        else
        {
            Debug.Log("Generating FINAL ROOM");
        }

        roomsGenerated++;

        int seed = Random.Range(0, int.MaxValue);
        savedRoomsGenerated = roomsGenerated;
        savedPrefabIndex = prefabIndex;
        savedSeed = seed;

        BuildRoom(prefabIndex, seed);
        MovePlayerToRoom();

        isGenerating = false;
    }

    private void BuildRoom(int prefabIndex, int seed)
    {
        // Remove the previous room.
        if (currentRoom != null)
        {
            Destroy(currentRoom);
            currentRoom = null;
        }

        GameObject selectedPrefab = prefabIndex >= 0 ? roomPrefabs[prefabIndex] : finalRoomPrefab;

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

        // Same seed gives the same enemies and treasure when the room is rebuilt.
        Random.InitState(seed);

        // Generate this room's enemies and treasure.
        RoomContentSpawner contentSpawner =
            currentRoom.GetComponentInChildren<RoomContentSpawner>(true);

        if (contentSpawner != null)
            contentSpawner.GenerateRoomContents();

        // Give every enemy in this room its own id, so beating one
        // does not hide the same enemy in later rooms.
        ExplorationBattleTrigger[] enemies =
            currentRoom.GetComponentsInChildren<ExplorationBattleTrigger>(true);

        for (int i = 0; i < enemies.Length; i++)
        {
            enemies[i].SetEncounterId("room" + roomsGenerated + ".enemy" + i);
        }

        // Connect the doors in this room to this handler.
        RoomDoorTrigger[] doors =
            currentRoom.GetComponentsInChildren<RoomDoorTrigger>(true);

        foreach (RoomDoorTrigger door in doors)
        {
            door.SetGenerationHandler(this);
        }
    }

    private void FindPlayer()
    {
        // The player that carries over between floors lives in DontDestroyOnLoad.
        // The copy saved in this scene gets deleted, so it must not be moved.
        foreach (GameObject candidate in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (candidate.scene.name == "DontDestroyOnLoad")
            {
                player = candidate.transform;
                return;
            }
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }
    }

    private void MovePlayerToRoom()
    {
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

        foreach (SpawnPoint point in spawnPoints)
        {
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

                return;
            }
        }

        Debug.LogWarning(
            "No Player SpawnPoint found in " + currentRoom.name
        );
    }
}
