using UnityEngine;

[DisallowMultipleComponent]
public sealed class AdventureSavePointAnchor : MonoBehaviour
{
    private const float MarkerSize = 0.65f;
    private const float ArrowLength = 1.6f;

    private void OnDrawGizmos()
    {
        Vector3 position = transform.position;
        Vector3 forward = transform.forward;
        Vector3 arrowEnd = position + forward * ArrowLength;
        Vector3 arrowRight = Quaternion.Euler(0f, 150f, 0f) * forward * 0.45f;
        Vector3 arrowLeft = Quaternion.Euler(0f, -150f, 0f) * forward * 0.45f;

        Gizmos.color = new Color(0.25f, 0.8f, 1f, 1f);
        Gizmos.DrawWireCube(position, Vector3.one * MarkerSize);
        Gizmos.DrawLine(position, arrowEnd);
        Gizmos.DrawLine(arrowEnd, arrowEnd + arrowRight);
        Gizmos.DrawLine(arrowEnd, arrowEnd + arrowLeft);
    }
}
