using Roguelike;
using UnityEngine;
using UnityEngine.SceneManagement;

public class IntroToStart : MonoBehaviour
{

    void Start()
    {
        Cursor.lockState = CursorLockMode.None; 
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            PlayGame();
        }
    }

    public void PlayGame()
    {
        Debug.Log("Play Game button clicked");
        RunFlow.LoadNextFloor();
    }
}
