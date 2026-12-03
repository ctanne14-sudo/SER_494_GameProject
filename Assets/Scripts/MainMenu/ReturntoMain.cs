using UnityEngine;
using UnityEngine.SceneManagement;

public class ReturntoMain : MonoBehaviour
{

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
    }

    public void PlayGame()
    {
        Debug.Log("Play Game button clicked");
        SceneManager.LoadScene("TitleMenu");
    }
}
