using UnityEngine;

public enum SpawnType
{
    Chest,
    Enemy,
    Loot,
    Decoration
}

public class RoomSpawnNode : MonoBehaviour
{
    public SpawnType spawnType;

    public bool canSpawn = true;
}