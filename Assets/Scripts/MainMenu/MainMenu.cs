using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
    }

    public void PlayGame()
    {
        Debug.Log("Play Game button clicked");
        // The title menu handles save slots and the weapon choice.
        SceneManager.LoadScene("TitleMenu");
    }

    public void QuitGame()
    {   
        Debug.Log("Quit Game button clicked");
        Application.Quit();
    }
}
