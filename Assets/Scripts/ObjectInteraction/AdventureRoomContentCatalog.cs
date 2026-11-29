using System;
using System.Collections.Generic;
using SER494.Gameplay.PlayerState.Unity;
using UnityEngine;

[CreateAssetMenu(
    fileName = "AdventureRoomContentCatalog",
    menuName = "SER494/Adventure/Room Content Catalog")]
public sealed class AdventureRoomContentCatalog : ScriptableObject
{
    [Serializable]
    private sealed class Entry
    {
        [SerializeField] private AdventureRoomType roomType;
        [SerializeField] private string encounterId = string.Empty;
        [SerializeField] private GameObject roomPrefab;

        public AdventureRoomType RoomType => roomType;
        public string EncounterId => encounterId;
        public GameObject RoomPrefab => roomPrefab;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    public GameObject FindPrefab(AdventureRoomSnapshot room)
    {
        if (room == null)
        {
            return null;
        }

        for (int index = 0; index < entries.Count; index++)
        {
            Entry entry = entries[index];
            if (entry == null || entry.RoomPrefab == null)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(room.EncounterId)
                && string.Equals(entry.EncounterId, room.EncounterId, StringComparison.Ordinal))
            {
                return entry.RoomPrefab;
            }

            if (string.IsNullOrWhiteSpace(room.EncounterId)
                && string.IsNullOrWhiteSpace(entry.EncounterId)
                && entry.RoomType == room.RoomType)
            {
                return entry.RoomPrefab;
            }
        }

        return null;
    }
}
