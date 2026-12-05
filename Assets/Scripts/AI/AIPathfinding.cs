
using UnityEngine;

public class AIPathfinding : MonoBehaviour
{
    [Header("Patrol Settings")]
    public Transform[] patrolPoints;
    public float patrolSpeed = 2f;
    public float reachDistance = 0.5f;

    [Header("Chase Settings")]
    public float chaseSpeed = 4f;
    public Transform player;
    public float stopDistance = 0.5f;

    private int currentPoint = 0;
    private bool isChasing = false;
    private bool hasStopped = false;

    void Update()
    {
        if (hasStopped)
            return;

        if (isChasing && player != null)
        {
            float distance = Vector3.Distance(
                transform.position,
                player.position
            );

            // Stop when close enough to the player
            if (distance <= stopDistance)
            {
                hasStopped = true;
                isChasing = false;
                return;
            }

            ChasePlayer();
        }
        else
        {
            Patrol();
        }
    }

    void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        if (patrolPoints[currentPoint] == null)
            return;

        Transform target = patrolPoints[currentPoint];

        Vector3 currentPosition = transform.position;
        Vector3 targetPosition = target.position;

        currentPosition.y = 0;
        targetPosition.y = 0;

        float distance = Vector3.Distance(currentPosition, targetPosition);

        if (distance < reachDistance)
        {
            currentPoint = (currentPoint + 1) % patrolPoints.Length;
            return;
        }

        MoveTowards(target.position, patrolSpeed);
    }

    void ChasePlayer()
    {
        if (player == null)
            return;

        MoveTowards(player.position, chaseSpeed);
    }

    void MoveTowards(Vector3 target, float speed)
    {
        Vector3 direction = target - transform.position;
        direction.y = 0;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.position += direction.normalized * speed * Time.deltaTime;
            transform.forward = direction.normalized;
        }
    }

    public void StartChasing(Transform target)
    {
        if (target == null || hasStopped)
            return;

        player = target;
        isChasing = true;
    }

    public void StopChasing()
    {
        if (hasStopped)
            return;

        isChasing = false;
        player = null;
    }
}
