using Roguelike;
using SER494.Gameplay.CombatIntegration.Unity;
using SER494.Gameplay.PlayerState.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RunReset
{
    private const string MainMenuScene = "MainMenu";
    private const string TitleMenuScene = "TitleMenu";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == MainMenuScene || scene.name == TitleMenuScene)
        {
            ResetEverything();
        }
    }

    public static void ResetEverything()
    {
        PlayerPersistance.DestroyAll();
        RunFlow.ResetRun();

        if (PlayerStateService.TryGetActive(out PlayerStateService stateService))
        {
            stateService.StartNewGame();
        }
        if (PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
        {
            saveService.ResetForNewRun();
        }
        if (BattleSessionService.TryGetActive(out BattleSessionService battleService))
        {
            battleService.ResetForNewRun();
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}