using UnityEngine;

[DisallowMultipleComponent]
public sealed class AdventureRoomContent : MonoBehaviour
{
    [SerializeField] private Transform exitAnchor;

    public Transform ExitAnchor => exitAnchor != null ? exitAnchor : transform;
}
