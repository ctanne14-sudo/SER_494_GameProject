using UnityEngine;

public class DetectionZone : MonoBehaviour
{
    private AIPathfinding enemyAI;

    void Awake(){
        enemyAI = GetComponentInParent<AIPathfinding>();
    }

    void OnTriggerEnter(Collider other){
        if(other.CompareTag("Player")){
            enemyAI.StartChasing(other.transform);
        }
    }

    void OnTriggerExit(Collider other){
        if (other.CompareTag("Player")){
            enemyAI.StopChasing();
        }
    }
}