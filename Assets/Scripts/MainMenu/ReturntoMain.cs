using UnityEngine;
using UnityEngine.SceneManagement;

public class ReturntoMain : MonoBehaviour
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
        SceneManager.LoadScene("TitleMenu");
    }
}
