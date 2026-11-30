using System;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace SER494.Gameplay.ExplorationMenu.Unity
{
    public static class HotbarBridge
    {
        private static object _owner;
        private static int _slotCount;
        private static Func<int, string> _getItem;
        private static Func<int, string, bool> _equip;
        private static Func<int, bool> _clear;
        public static bool IsAvailable =>
            _owner != null && _getItem != null && _equip != null && _clear != null;

        public static int SlotCount => IsAvailable ? _slotCount : 0;

        public static void Register(
            object owner,
            int slotCount,
            Func<int, string> getItem,
            Func<int, string, bool> equip,
            Func<int, bool> clear)
        {
            _owner = owner;
            _slotCount = slotCount;
            _getItem = getItem;
            _equip = equip;
            _clear = clear;
        }

        public static void Unregister(object owner)
        {
            if (!ReferenceEquals(_owner, owner))
            {
                return;
            }

            _owner = null;
            _slotCount = 0;
            _getItem = null;
            _equip = null;
        }

        public static string GetItem(int slot)
        {
            return IsAvailable && slot >= 0 && slot < _slotCount ? _getItem(slot) : null;
        }

        public static bool TryEquip(int slot, string itemId)
        {
            return IsAvailable
                && slot >= 0
                && slot < _slotCount
                && !string.IsNullOrWhiteSpace(itemId)
                && _equip(slot, itemId);
        }

        public static bool TryClear(int slot)
        {
            return IsAvailable && slot >= 0 && slot < _slotCount && _clear(slot);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _owner = null;
            _slotCount = 0;
            _getItem = null;
            _equip = null;
        }
    }
}