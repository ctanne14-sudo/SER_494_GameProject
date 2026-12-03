
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class RoomDoorTrigger : MonoBehaviour
{
    private RoomGenerationHandler generationHandler;
    private bool hasTriggered = false;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    public void SetGenerationHandler(RoomGenerationHandler handler)
    {
        generationHandler = handler;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered)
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
