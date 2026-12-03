using UnityEngine;

public class AIPathfinding : MonoBehaviour
{
    public Transform[] patrolPoints;
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float reachDistance = 0.2f;

    private int currentPoint = 0;
    private Transform player;
    private bool isChasing = false;

    void Update(){
        if (isChasing && player != null){
            MoveTowards(player.position, chaseSpeed);
        } else {
            Patrol();
        }
    }

    void Patrol(){
        if(patrolPoints.Length==0){
            return;
        }
        
        Transform target = patrolPoints[currentPoint];
        MoveTowards(target.position, patrolSpeed);

        if(Vector3.Distance(transform.position, target.position) < reachDistance){
            currentPoint = (currentPoint + 1) % patrolPoints.Length;
        }
    }

    void MoveTowards(Vector3 target, float speed){
        Vector3 direction = target - transform.position;
        direction.y = 0;

        if(direction.sqrMagnitude > 0.001f){
            transform.position += direction.normalized * speed * Time.deltaTime;
            transform.forward = direction.normalized;
        }
    }

    public void StartChasing(Transform target){
        player = target;
        isChasing = true;
    }

    public void StopChasing(){
        isChasing = false;
        player = null;
    }
}