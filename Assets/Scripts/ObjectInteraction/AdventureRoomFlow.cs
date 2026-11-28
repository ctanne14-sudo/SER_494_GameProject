using System;
using System.Collections.Generic;
using SER494.Gameplay.Combat.Authoring.SoloCombo;
using SER494.Gameplay.CombatIntegration.Unity;
using SER494.Gameplay.PlayerState.Unity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class AdventureRoomFlow : MonoBehaviour
{
    private static readonly string[] FloorScenes =
    {
        "Floor1_Cell_A",
        "Floor2_Lobby_A",
        "Floor3_Boss_A"
    };

    private static AdventureRoomFlow _active;
    private int _selectedChoice;
    private string _message = string.Empty;
    private float _messageUntil;
    private bool _selectionInProgress;
    private bool _interactionPaused;
    private float _previousTimeScale;
    private CursorLockMode _previousCursorLockMode;
    private bool _previousCursorVisible;

    public static bool TryLeaveCurrentRoom()
    {
        if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService)
            || !saveService.HasActiveSlot
            || saveService.Exploration.AdventureRoute == null)
        {
            return false;
        }

        AdventureRouteSnapshot route = saveService.Exploration.AdventureRoute;
        if (route.CurrentRoom == null)
        {
            return true;
        }

        bool battleRoom = route.CurrentRoom.RoomType == AdventureRoomType.NormalBattle
            || route.CurrentRoom.RoomType == AdventureRoomType.EliteBattle
            || route.CurrentRoom.RoomType == AdventureRoomType.BossBattle;
        bool enemyDefeated = !battleRoom || saveService.IsEncounterDefeated(
            SceneManager.GetActiveScene().name,
            route.CurrentRoom.RoomId);
        if (!saveService.TryCompleteAdventureRoom(enemyDefeated, out string error))
        {
            _active?.ShowMessage(error);
            return true;
        }

        AdventureRouteSnapshot updatedRoute = saveService.Exploration.AdventureRoute;
        if (updatedRoute != null && updatedRoute.BossCleared)
        {
            if (!saveService.CompleteActiveAdventure(out error))
            {
                _active?.ShowMessage(error);
                return true;
            }

            SceneManager.LoadScene("TitleMenu");
            return true;
        }

        if (_active != null)
        {
            _active._selectedChoice = 0;
        }
        return true;
    }

    private void Awake()
    {
        if (_active != null && !ReferenceEquals(_active, this))
        {
            Destroy(gameObject);
            return;
        }

        _active = this;
    }

    private void OnDestroy()
    {
        RestoreInteraction();
        if (ReferenceEquals(_active, this))
        {
            _active = null;
        }
    }

    private void Update()
    {
        IReadOnlyList<AdventureRoomSnapshot> choices = GetChoices();
        if (choices.Count == 0 || _selectionInProgress)
        {
            RestoreInteraction();
            return;
        }

        PauseInteraction();

        bool previous = Keyboard.current != null
                && (Keyboard.current.aKey.wasPressedThisFrame
                    || Keyboard.current.leftArrowKey.wasPressedThisFrame)
            || Gamepad.current != null && Gamepad.current.dpad.left.wasPressedThisFrame;
        bool next = Keyboard.current != null
                && (Keyboard.current.dKey.wasPressedThisFrame
                    || Keyboard.current.rightArrowKey.wasPressedThisFrame)
            || Gamepad.current != null && Gamepad.current.dpad.right.wasPressedThisFrame;
        if (previous)
        {
            _selectedChoice = (_selectedChoice + choices.Count - 1) % choices.Count;
        }
        else if (next)
        {
            _selectedChoice = (_selectedChoice + 1) % choices.Count;
        }

        bool confirm = Keyboard.current != null
                && (Keyboard.current.enterKey.wasPressedThisFrame
                    || Keyboard.current.fKey.wasPressedThisFrame)
            || Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
        if (confirm)
        {
            SelectChoice(_selectedChoice);
        }
    }

    private void OnGUI()
    {
        IReadOnlyList<AdventureRoomSnapshot> choices = GetChoices();
        if (choices.Count > 0 && !_selectionInProgress)
        {
            float width = Mathf.Min(920f, Screen.width - 80f);
            float height = 300f;
            Rect frame = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height);
            GUI.Box(frame, GUIContent.none);
            GUI.Label(new Rect(frame.x + 30f, frame.y + 22f, width - 60f, 40f),
                $"Choose Room {choices[0].FloorNumber}-{choices[0].RoomNumber}",
                CreateStyle(26, TextAnchor.MiddleCenter));

            float buttonWidth = (width - 80f) / choices.Count;
            for (int index = 0; index < choices.Count; index++)
            {
                AdventureRoomSnapshot choice = choices[index];
                Rect button = new Rect(
                    frame.x + 30f + index * (buttonWidth + 10f),
                    frame.y + 90f,
                    buttonWidth,
                    130f);
                Color previousColor = GUI.backgroundColor;
                GUI.backgroundColor = index == _selectedChoice
                    ? new Color(0.66f, 0.48f, 0.23f)
                    : new Color(0.25f, 0.23f, 0.2f);
                if (GUI.Button(button, $"{RoomTypeLabel(choice.RoomType)}\n\n{choice.DisplayName}"))
                {
                    SelectChoice(index);
                }
                GUI.backgroundColor = previousColor;
            }

            GUI.Label(new Rect(frame.x + 20f, frame.yMax - 50f, width - 40f, 30f),
                "A / D or Left / Right: Select     Enter / F / A: Confirm",
                CreateStyle(15, TextAnchor.MiddleCenter));
        }

        if (!string.IsNullOrWhiteSpace(_message) && Time.unscaledTime < _messageUntil)
        {
            Rect message = new Rect((Screen.width - 620f) * 0.5f, Screen.height - 110f, 620f, 54f);
            GUI.Box(message, _message);
        }
    }

    private void SelectChoice(int index)
    {
        string error = null;
        if (_selectionInProgress
            || !PlayerSaveService.TryGetActive(out PlayerSaveService saveService)
            || !saveService.TryEnterAdventureRoom(index, out error))
        {
            if (!string.IsNullOrWhiteSpace(error))
            {
                ShowMessage(error);
            }
            return;
        }

        _selectionInProgress = true;
        RestoreInteraction();
        AdventureRoomSnapshot room = saveService.Exploration.AdventureRoute.CurrentRoom;
        SceneManager.LoadScene(FloorScenes[Mathf.Clamp(room.FloorNumber - 1, 0, 2)]);
    }

    private IReadOnlyList<AdventureRoomSnapshot> GetChoices()
    {
        if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
        {
            return Array.Empty<AdventureRoomSnapshot>();
        }

        AdventureRouteSnapshot route = saveService.Exploration.AdventureRoute;
        return route?.CurrentRoom == null && route?.PendingChoices != null
            ? route.PendingChoices
            : Array.Empty<AdventureRoomSnapshot>();
    }

    private void ShowMessage(string message)
    {
        _message = message ?? string.Empty;
        _messageUntil = Time.unscaledTime + 4f;
    }

    private void PauseInteraction()
    {
        if (_interactionPaused)
        {
            return;
        }

        _previousTimeScale = Time.timeScale;
        _previousCursorLockMode = Cursor.lockState;
        _previousCursorVisible = Cursor.visible;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _interactionPaused = true;
    }

    private void RestoreInteraction()
    {
        if (!_interactionPaused)
        {
            return;
        }

        Time.timeScale = _previousTimeScale;
        Cursor.lockState = _previousCursorLockMode;
        Cursor.visible = _previousCursorVisible;
        _interactionPaused = false;
    }

    private static GUIStyle CreateStyle(int fontSize, TextAnchor alignment)
    {
        return new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            alignment = alignment,
            wordWrap = true,
            normal = { textColor = new Color(0.95f, 0.87f, 0.66f) }
        };
    }

    private static string RoomTypeLabel(AdventureRoomType roomType)
    {
        switch (roomType)
        {
            case AdventureRoomType.NormalBattle: return "Normal Battle";
            case AdventureRoomType.EliteBattle: return "Elite Battle";
            case AdventureRoomType.SavePoint: return "Save Point";
            case AdventureRoomType.SavePointProcessingShop: return "Save Point + Shop";
            case AdventureRoomType.ProcessingShop: return "Processing Shop";
            case AdventureRoomType.BossBattle: return "Boss Battle";
            default: return roomType.ToString();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureController()
    {
        if (IsAdventureScene(SceneManager.GetActiveScene().name)
            && UnityEngine.Object.FindAnyObjectByType<AdventureRoomFlow>() == null
            && PlayerSaveService.TryGetActive(out PlayerSaveService saveService)
            && saveService.HasActiveSlot)
        {
            new GameObject("Adventure Room Flow").AddComponent<AdventureRoomFlow>();
        }
    }

    private static bool IsAdventureScene(string sceneName)
    {
        for (int index = 0; index < FloorScenes.Length; index++)
        {
            if (string.Equals(FloorScenes[index], sceneName, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }
}

public static class AdventureRoomRuntimeBootstrap
{
    private const string BattleSceneName = "CombatSandbox";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ConfigureCurrentRoom()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!string.Equals(sceneName, "Floor1_Cell_A", StringComparison.Ordinal)
            && !string.Equals(sceneName, "Floor2_Lobby_A", StringComparison.Ordinal)
            && !string.Equals(sceneName, "Floor3_Boss_A", StringComparison.Ordinal))
        {
            return;
        }

        if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
        {
            return;
        }

        AdventureRoomSnapshot room = saveService.Exploration.AdventureRoute?.CurrentRoom;
        if (room == null)
        {
            SetAuthoredRoomObjectsActive(false, false, false);
            return;
        }

        bool battle = room.RoomType == AdventureRoomType.NormalBattle
            || room.RoomType == AdventureRoomType.EliteBattle
            || room.RoomType == AdventureRoomType.BossBattle;
        bool savePoint = room.RoomType == AdventureRoomType.SavePoint
            || room.RoomType == AdventureRoomType.SavePointProcessingShop;
        bool shop = room.RoomType == AdventureRoomType.ProcessingShop
            || room.RoomType == AdventureRoomType.SavePointProcessingShop;
        SetAuthoredRoomObjectsActive(battle, savePoint, shop);
        if (battle)
        {
            ConfigureBattle(room);
        }
        if (savePoint && FindCurrentSceneObject<SavePointAction>() == null)
        {
            CreateStation<SavePointAction>("Adventure Save Point", new Vector3(-2f, 0f, 4f));
        }
        if (shop && FindCurrentSceneObject<ProcessingShopAction>() == null)
        {
            CreateStation<ProcessingShopAction>("Adventure Processing Shop", new Vector3(2f, 0f, 4f));
        }
    }

    private static void ConfigureBattle(AdventureRoomSnapshot room)
    {
        SoloComboEncounterDefinitionAsset encounter = FindEncounter(room.EncounterId);
        if (encounter == null)
        {
            Debug.LogError($"Adventure room could not find Encounter '{room.EncounterId}'.");
            return;
        }

        ExplorationBattleTrigger[] triggers = Resources.FindObjectsOfTypeAll<ExplorationBattleTrigger>();
        ExplorationBattleTrigger selected = null;
        for (int index = 0; index < triggers.Length; index++)
        {
            if (triggers[index].gameObject.scene != SceneManager.GetActiveScene())
            {
                continue;
            }
            if (selected == null)
            {
                selected = triggers[index];
            }
            else
            {
                triggers[index].gameObject.SetActive(false);
            }
        }

        if (selected == null)
        {
            selected = CreateBattleTrigger(room.DisplayName);
        }

        selected.gameObject.SetActive(true);
        var loadout = ScriptableObject.CreateInstance<SoloComboLoadoutSession>();
        selected.Configure(encounter, loadout, room.RoomId, BattleSceneName);
    }

    private static ExplorationBattleTrigger CreateBattleTrigger(string displayName)
    {
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = $"{displayName} (Adventure Encounter)";
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        enemy.transform.position = player != null
            ? player.transform.position + player.transform.forward * 6f
            : new Vector3(0f, 1f, 5f);
        Collider collider = enemy.GetComponent<Collider>();
        collider.isTrigger = true;
        Renderer renderer = enemy.GetComponent<Renderer>();
        renderer.material.color = new Color(0.42f, 0.18f, 0.12f);
        return enemy.AddComponent<ExplorationBattleTrigger>();
    }

    private static void SetAuthoredRoomObjectsActive(bool battle, bool savePoint, bool shop)
    {
        SetCurrentSceneObjectsActive<ExplorationBattleTrigger>(battle);
        SetCurrentSceneObjectsActive<SavePointAction>(savePoint);
        SetCurrentSceneObjectsActive<ProcessingShopAction>(shop);
    }

    private static void SetCurrentSceneObjectsActive<T>(bool active) where T : Component
    {
        T[] objects = Resources.FindObjectsOfTypeAll<T>();
        for (int index = 0; index < objects.Length; index++)
        {
            if (objects[index].gameObject.scene == SceneManager.GetActiveScene())
            {
                objects[index].gameObject.SetActive(active);
            }
        }
    }

    private static T FindCurrentSceneObject<T>() where T : Component
    {
        T[] objects = Resources.FindObjectsOfTypeAll<T>();
        for (int index = 0; index < objects.Length; index++)
        {
            if (objects[index].gameObject.scene == SceneManager.GetActiveScene()
                && objects[index].gameObject.activeInHierarchy)
            {
                return objects[index];
            }
        }
        return null;
    }

    private static T CreateStation<T>(string name, Vector3 offset) where T : Component
    {
        var station = GameObject.CreatePrimitive(PrimitiveType.Cube);
        station.name = name;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        station.transform.position = (player != null ? player.transform.position : Vector3.zero) + offset;
        station.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        station.GetComponent<Renderer>().material.color = new Color(0.5f, 0.36f, 0.17f);
        return station.AddComponent<T>();
    }

    private static SoloComboEncounterDefinitionAsset FindEncounter(string encounterId)
    {
        SoloComboEncounterDefinitionAsset[] encounters =
            Resources.LoadAll<SoloComboEncounterDefinitionAsset>("SoloCombo/Encounters");
        for (int index = 0; index < encounters.Length; index++)
        {
            if (string.Equals(encounters[index].EncounterId, encounterId, StringComparison.Ordinal))
            {
                return encounters[index];
            }
        }
        return null;
    }
}
