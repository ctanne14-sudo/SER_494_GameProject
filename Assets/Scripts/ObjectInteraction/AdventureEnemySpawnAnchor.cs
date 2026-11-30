using UnityEngine;

[DisallowMultipleComponent]
public sealed class AdventureEnemySpawnAnchor : MonoBehaviour
{
    private const float MarkerRadius = 0.45f;
    private const float ArrowLength = 2f;

    private void OnDrawGizmos()
    {
        Vector3 position = transform.position;
        Vector3 forward = transform.forward;
        Vector3 arrowEnd = position + forward * ArrowLength;
        Vector3 arrowRight = Quaternion.Euler(0f, 150f, 0f) * forward * 0.55f;
        Vector3 arrowLeft = Quaternion.Euler(0f, -150f, 0f) * forward * 0.55f;

        Gizmos.color = new Color(1f, 0.72f, 0.18f, 1f);
        Gizmos.DrawWireSphere(position, MarkerRadius);
        Gizmos.DrawLine(position, arrowEnd);
        Gizmos.DrawLine(arrowEnd, arrowEnd + arrowRight);
        Gizmos.DrawLine(arrowEnd, arrowEnd + arrowLeft);
    }
}
