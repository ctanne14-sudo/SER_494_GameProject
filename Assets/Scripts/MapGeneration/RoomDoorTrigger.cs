
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class RoomDoorTrigger : MonoBehaviour
{
    private RoomGenerationHandler generationHandler;
    private bool hasTriggered = false;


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


    public void SetGenerationHandler(RoomGenerationHandler handler)
    {
        generationHandler = handler;
    }

    // Stay instead of Enter, so the door still works if the player
    // was already standing in it when the last enemy was beaten.
    private void OnTriggerStay(Collider other)
    {
        if (hasTriggered || locked)
            return;

        if (!other.CompareTag("Player"))
            return;

        if (generationHandler == null)
        {
            Debug.LogWarning("RoomDoorTrigger: No RoomGenerationHandler assigned.");
            return;
        }

        hasTriggered = true;
        generationHandler.GenerateNextRoom();
    }
}
