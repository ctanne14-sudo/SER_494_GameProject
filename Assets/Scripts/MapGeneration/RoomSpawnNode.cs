
using UnityEngine;

public enum RoomContentType
{
    Treasure,
    Enemy
}

public class RoomSpawnNode : MonoBehaviour
{
    public RoomContentType spawnType;
    public bool canSpawn = true;
}
