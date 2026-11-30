using System.Collections.Generic;
using SER494.Gameplay.CombatIntegration.Unity;
using UnityEngine;

public class OpenExitDoor : MonoBehaviour
{
    public bool locked = true;
    
    [Header("Door Motion")]
    [SerializeField] private float openAngle = 130f;
    [SerializeField] private float openSpeed = 90f;

    [Header("Required Encounters")]
    [SerializeField] private string enemyTag = "Enemy";
    [SerializeField] private float startDelay = 1f;
    private float startTime;
    private Quaternion closedRotation;
    private Quaternion openRotation;

    void Awake()
    {
        closedRotation = Quaternion.Euler(0f, 0f, 0f);
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        startTime = Time.time + startDelay;
    }

    private void Update()
    {
        if (Time.time >= startTime)
        {
            CheckEncounters();
        }
        Quaternion target = locked ? closedRotation : openRotation;
        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            target,
            openSpeed * Time.deltaTime);
    }

    private void CheckEncounters()
    {
        locked = GameObject.FindWithTag(enemyTag) != null;
    }
}