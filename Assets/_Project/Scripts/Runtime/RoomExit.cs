using UnityEngine;
using System.Collections.Generic;
using SER494.Gameplay.CombatIntegration.Unity;

namespace Roguelike
{
    [RequireComponent(typeof(Collider))]
    public class RoomExit : MonoBehaviour
    {
        public bool locked = true;

        [Header("Required Encounters")]
        [SerializeField]
        private List<string> requiredEncounterIds = new List<string>();

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Start()
        {
            CheckEncounters();
        }

        private void Update()
        {
            if (locked)
            {
                CheckEncounters();
            }
        }

        private void CheckEncounters()
        {
            if (!BattleSessionService.TryGetActive(
                out BattleSessionService service))
            {
                locked = true;
                return;
            }

            if (requiredEncounterIds.Count == 0)
            {
                locked = true;
                return;
            }

            foreach (string encounterId in requiredEncounterIds)
            {
                if (!service.IsEncounterDefeated(
                    gameObject.scene.name,
                    encounterId))
                {
                    locked = true;
                    return;
                }
            }
            locked = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (locked || !other.CompareTag("Player"))
            {
                return;
            }

            if (!AdventureRoomFlow.TryLeaveCurrentRoom())
            {
                RunFlow.LoadNextFloor();
            }
        }
    }
}
