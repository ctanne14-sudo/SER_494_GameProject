using UnityEngine;
using UnityEngine.SceneManagement;


public class BeforeFinal : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "Floor3_Boss_Fight";
    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
    }

    public void PlayGame()
    {
        SceneManager.LoadScene(targetSceneName);
    }
}