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
        [SerializeField] private string enemyTag = "Enemy";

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
            locked = GameObject.FindWithTag(enemyTag) != null;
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
