using System;
using System.Collections.Generic;
using SER494.Gameplay.Combat.Authoring.SoloCombo;
using SER494.Gameplay.CombatIntegration.Unity;
using SER494.Gameplay.ExplorationMenu.Unity;
using SER494.Gameplay.PlayerState;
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
    private CompletedAdventureSnapshot _completionSummary;
    private bool _interactionPaused;
    private float _previousTimeScale;
    private CursorLockMode _previousCursorLockMode;
    private bool _previousCursorVisible;
    private bool _previousInputGate;

    private const string PrologueTitle = "The Prisoner Awakens";
    private const string PrologueBody =
        "Cold stone. Rusted bars. No memory of how you arrived.\n\n"
        + "Beyond the cell lies the only path forward. Prepare yourself, "
        + "then find the exit.";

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
            if (!saveService.CompleteActiveAdventure(
                    out CompletedAdventureSnapshot completion,
                    out error))
            {
                _active?.ShowMessage(error);
                return true;
            }

            if (_active != null)
            {
                _active.ShowAdventureCompletion(completion);
            }
            else
            {
                SceneManager.LoadScene(TitleMenuBootstrap.TitleSceneName);
            }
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
        bool showingCompletion = _completionSummary != null;
        bool showingPrologue = ShouldShowPrologue();
        IReadOnlyList<AdventureRoomSnapshot> choices = GetChoices();
        if ((choices.Count == 0 && !showingPrologue && !showingCompletion)
            || _selectionInProgress)
        {
            RestoreInteraction();
            return;
        }

        PauseInteraction();

        bool confirm = Keyboard.current != null
                && (Keyboard.current.enterKey.wasPressedThisFrame
                    || Keyboard.current.fKey.wasPressedThisFrame)
            || Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
        if (showingCompletion)
        {
            if (confirm)
            {
                ReturnToTitle();
            }
            return;
        }

        if (showingPrologue)
        {
            if (confirm)
            {
                DismissPrologue();
            }
            return;
        }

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

        if (confirm)
        {
            SelectChoice(_selectedChoice);
        }
    }

    private void OnGUI()
    {
        int previousDepth = GUI.depth;
        GUI.depth = -1000;
        bool showingCompletion = _completionSummary != null;
        bool showingPrologue = ShouldShowPrologue();
        IReadOnlyList<AdventureRoomSnapshot> choices = GetChoices();
        if ((showingCompletion || showingPrologue || choices.Count > 0)
            && !_selectionInProgress)
        {
            DrawFullScreenBackdrop();
        }

        if (showingCompletion && !_selectionInProgress)
        {
            DrawAdventureCompletion();
        }
        else if (showingPrologue && !_selectionInProgress)
        {
            DrawPrologue();
        }
        else if (choices.Count > 0 && !_selectionInProgress)
        {
            float width = Mathf.Min(1180f, Screen.width - 80f);
            float height = Mathf.Min(620f, Screen.height - 80f);
            Rect frame = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height);
            DrawPanel(frame);
            GUI.Label(new Rect(frame.x + 40f, frame.y + 50f, width - 80f, 52f),
                $"Choose Room {choices[0].FloorNumber}-{choices[0].RoomNumber}",
                CreateStyle(ScaleFont(38), TextAnchor.MiddleCenter));
            GUI.Label(new Rect(frame.x + 40f, frame.y + 110f, width - 80f, 34f),
                "Choose the next destination for this Adventure.",
                CreateStyle(ScaleFont(20), TextAnchor.MiddleCenter));

            float buttonsWidth = width - 100f;
            float gap = 16f;
            float buttonWidth = (buttonsWidth - gap * (choices.Count - 1)) / choices.Count;
            for (int index = 0; index < choices.Count; index++)
            {
                AdventureRoomSnapshot choice = choices[index];
                Rect button = new Rect(
                    frame.x + 50f + index * (buttonWidth + gap),
                    frame.y + 190f,
                    buttonWidth,
                    230f);
                Color previousColor = GUI.backgroundColor;
                GUI.backgroundColor = index == _selectedChoice
                    ? new Color(0.66f, 0.48f, 0.23f)
                    : new Color(0.20f, 0.18f, 0.16f);
                if (GUI.Button(
                    button,
                    $"{RoomTypeLabel(choice.RoomType)}\n\n{choice.DisplayName}",
                    CreateButtonStyle(ScaleFont(24))))
                {
                    SelectChoice(index);
                }
                GUI.backgroundColor = previousColor;
            }

            GUI.Label(new Rect(frame.x + 30f, frame.yMax - 70f, width - 60f, 34f),
                "A / D or Left / Right: Select     Enter / F / A: Confirm",
                CreateStyle(ScaleFont(17), TextAnchor.MiddleCenter));
        }

        if (!string.IsNullOrWhiteSpace(_message) && Time.unscaledTime < _messageUntil)
        {
            Rect message = new Rect((Screen.width - 620f) * 0.5f, Screen.height - 110f, 620f, 54f);
            GUI.Box(message, _message);
        }

        GUI.depth = previousDepth;
    }

    private void DrawAdventureCompletion()
    {
        float width = Mathf.Min(940f, Screen.width - 80f);
        float height = Mathf.Min(700f, Screen.height - 80f);
        Rect frame = new Rect(
            (Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f,
            width,
            height);
        DrawPanel(frame);

        GUI.Label(new Rect(frame.x + 60f, frame.y + 55f, width - 120f, 60f),
            "Adventure Complete",
            CreateStyle(ScaleFont(42), TextAnchor.MiddleCenter));
        GUI.Label(new Rect(frame.x + 60f, frame.y + 120f, width - 120f, 36f),
            "The Dragon has fallen.",
            CreateStyle(ScaleFont(22), TextAnchor.MiddleCenter));

        string summary =
            $"Weapon          {WeaponTypeLabel(_completionSummary.WeaponType)}\n\n"
            + $"Rooms Cleared          {_completionSummary.RoomsCleared}\n"
            + $"Enemies Defeated       {_completionSummary.EnemiesDefeated}\n"
            + $"Actions Learned         {_completionSummary.LearnedActionCount}";
        GUI.Label(new Rect(frame.x + 125f, frame.y + 205f, width - 250f, 220f),
            summary,
            CreateStyle(ScaleFont(23), TextAnchor.UpperLeft));

        GUI.Label(new Rect(frame.x + 90f, frame.y + 430f, width - 180f, 48f),
            $"Permanent Reward: +{_completionSummary.AwardedSkillPoints} Skill Point",
            CreateStyle(ScaleFont(26), TextAnchor.MiddleCenter));

        Rect continueButton = new Rect(
            frame.center.x - 180f,
            frame.yMax - 135f,
            360f,
            64f);
        Color previousColor = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.66f, 0.48f, 0.23f);
        if (GUI.Button(
                continueButton,
                "Return to Title",
                CreateButtonStyle(ScaleFont(22))))
        {
            ReturnToTitle();
        }
        GUI.backgroundColor = previousColor;
        GUI.Label(new Rect(frame.x + 40f, frame.yMax - 58f, width - 80f, 28f),
            "Enter / F / A: Return to Title",
            CreateStyle(ScaleFont(15), TextAnchor.MiddleCenter));
    }

    private void DrawPrologue()
    {
        float width = Mathf.Min(900f, Screen.width - 80f);
        float height = Mathf.Min(560f, Screen.height - 80f);
        Rect frame = new Rect(
            (Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f,
            width,
            height);
        DrawPanel(frame);
        GUI.Label(new Rect(frame.x + 60f, frame.y + 70f, width - 120f, 60f),
            PrologueTitle,
            CreateStyle(38, TextAnchor.MiddleCenter));
        GUI.Label(new Rect(frame.x + 90f, frame.y + 165f, width - 180f, 190f),
            PrologueBody,
            CreateStyle(22, TextAnchor.UpperCenter));

        Rect continueButton = new Rect(frame.center.x - 150f, frame.yMax - 120f, 300f, 58f);
        Color previousColor = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.66f, 0.48f, 0.23f);
        if (GUI.Button(continueButton, "Continue"))
        {
            DismissPrologue();
        }
        GUI.backgroundColor = previousColor;
        GUI.Label(new Rect(frame.x + 40f, frame.yMax - 52f, width - 80f, 28f),
            "Enter / F / A: Continue",
            CreateStyle(14, TextAnchor.MiddleCenter));
    }

    private static void DrawFullScreenBackdrop()
    {
        Color previousColor = GUI.color;
        GUI.color = new Color(0.025f, 0.025f, 0.035f, 1f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private static void DrawPanel(Rect frame)
    {
        Color previousColor = GUI.color;
        GUI.color = new Color(0.08f, 0.07f, 0.06f, 1f);
        GUI.DrawTexture(frame, Texture2D.whiteTexture);
        GUI.color = new Color(0.66f, 0.48f, 0.23f, 1f);
        const float border = 4f;
        GUI.DrawTexture(new Rect(frame.x, frame.y, frame.width, border), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(frame.x, frame.yMax - border, frame.width, border), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(frame.x, frame.y, border, frame.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(frame.xMax - border, frame.y, border, frame.height), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private bool ShouldShowPrologue()
    {
        if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
        {
            return false;
        }

        AdventureRouteSnapshot route = saveService.Exploration.AdventureRoute;
        return route?.CurrentRoom?.RoomType == AdventureRoomType.Prologue
            && !route.PrologueViewed;
    }

    private void DismissPrologue()
    {
        string error = "The active Adventure save is unavailable.";
        if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService)
            || !saveService.TryMarkAdventurePrologueViewed(out error))
        {
            ShowMessage(error);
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

    private void ShowAdventureCompletion(CompletedAdventureSnapshot completion)
    {
        if (completion == null)
        {
            throw new ArgumentNullException(nameof(completion));
        }

        _completionSummary = completion.Clone();
        _selectedChoice = 0;
        _selectionInProgress = false;
    }

    private void ReturnToTitle()
    {
        if (_selectionInProgress)
        {
            return;
        }

        _selectionInProgress = true;
        RestoreInteraction();
        SceneManager.LoadScene(TitleMenuBootstrap.TitleSceneName);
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
        _previousInputGate = ExplorationMenuInputGate.IsOpen;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ExplorationMenuInputGate.SetModalOpen(true);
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
        ExplorationMenuInputGate.SetModalOpen(_previousInputGate);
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

    private static GUIStyle CreateButtonStyle(int fontSize)
    {
        return new GUIStyle(GUI.skin.button)
        {
            fontSize = fontSize,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            padding = new RectOffset(18, 18, 18, 18),
            normal = { textColor = new Color(0.95f, 0.87f, 0.66f) },
            hover = { textColor = Color.white },
            active = { textColor = Color.white },
            focused = { textColor = Color.white }
        };
    }

    private static int ScaleFont(int baseSize)
    {
        float scale = Mathf.Clamp(Screen.height / 1080f, 1f, 1.35f);
        return Mathf.RoundToInt(baseSize * scale);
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
            case AdventureRoomType.Prologue: return "Prologue";
            default: return roomType.ToString();
        }
    }

    private static string WeaponTypeLabel(int weaponType)
    {
        switch ((AdventureWeaponType)weaponType)
        {
            case AdventureWeaponType.Greatsword: return "Greatsword";
            case AdventureWeaponType.SwordAndShield: return "Sword & Shield";
            case AdventureWeaponType.GlaiveAndShield: return "Glaive & Shield";
            default: return "Unknown";
        }
    }

    internal static string GetRoomTypeLabel(AdventureRoomType roomType)
    {
        return RoomTypeLabel(roomType);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadedCallback()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureController(scene.name);
        AdventureRoomRuntimeBootstrap.ConfigureCurrentRoom(scene.name);
    }

    private static void EnsureController(string sceneName)
    {
        if (IsAdventureScene(sceneName)
            && UnityEngine.Object.FindAnyObjectByType<AdventureRoomFlow>() == null
            && PlayerSaveService.TryGetActive(out PlayerSaveService saveService)
            && saveService.Exploration.AdventureRoute != null)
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

public sealed class AdventureRoomExitAction : Action
{
    private AdventureRoomSnapshot _room;
    private Renderer[] _gateRenderers = Array.Empty<Renderer>();
    private bool _showPrompt;
    private bool _lastUnlocked;

    public void Configure(AdventureRoomSnapshot room, Renderer[] gateRenderers)
    {
        _room = room;
        _gateRenderers = gateRenderers ?? Array.Empty<Renderer>();
        RefreshAppearance(true);
    }

    public override void action(PlayerInteractor interactor)
    {
        AdventureRoomFlow.TryLeaveCurrentRoom();
    }

    public override void showUI(bool show)
    {
        _showPrompt = show;
    }

    private void Update()
    {
        RefreshAppearance(false);
    }

    private void OnGUI()
    {
        if (!_showPrompt || ExplorationMenuInputGate.IsOpen || _room == null)
        {
            return;
        }

        bool unlocked = IsUnlocked();
        string prompt = unlocked
            ? "E / A  Choose Next Room"
            : "Defeat the enemy to unlock the exit";
        Rect frame = new Rect((Screen.width - 500f) * 0.5f, Screen.height - 125f, 500f, 50f);
        GUI.Box(frame, prompt);
    }

    private void RefreshAppearance(bool force)
    {
        bool unlocked = IsUnlocked();
        if (!force && unlocked == _lastUnlocked)
        {
            return;
        }

        _lastUnlocked = unlocked;
        Color color = unlocked
            ? new Color(0.72f, 0.52f, 0.19f)
            : new Color(0.31f, 0.12f, 0.09f);
        for (int index = 0; index < _gateRenderers.Length; index++)
        {
            if (_gateRenderers[index] != null)
            {
                _gateRenderers[index].material.color = color;
            }
        }
    }

    private bool IsUnlocked()
    {
        if (_room == null || !IsBattleRoom(_room.RoomType))
        {
            return true;
        }

        return PlayerSaveService.TryGetActive(out PlayerSaveService saveService)
            && saveService.IsEncounterDefeated(
                SceneManager.GetActiveScene().name,
                _room.RoomId);
    }

    private static bool IsBattleRoom(AdventureRoomType roomType)
    {
        return roomType == AdventureRoomType.NormalBattle
            || roomType == AdventureRoomType.EliteBattle
            || roomType == AdventureRoomType.BossBattle;
    }
}

public sealed class AdventureRoomPresentation : MonoBehaviour
{
    private AdventureRoomSnapshot _room;
    private float _visibleUntil;

    public void Configure(AdventureRoomSnapshot room)
    {
        _room = room;
        _visibleUntil = Time.unscaledTime + 6f;
    }

    private void OnGUI()
    {
        if (_room == null || Time.unscaledTime >= _visibleUntil)
        {
            return;
        }

        Rect frame = new Rect((Screen.width - 620f) * 0.5f, 25f, 620f, 70f);
        GUI.Box(frame, GUIContent.none);
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 20,
            wordWrap = true,
            normal = { textColor = new Color(0.95f, 0.87f, 0.66f) }
        };
        GUI.Label(
            frame,
            $"Room {_room.FloorNumber}-{_room.RoomNumber}  |  "
                + $"{AdventureRoomFlow.GetRoomTypeLabel(_room.RoomType)}\n{_room.DisplayName}",
            style);
    }
}

public static class AdventureRoomRuntimeBootstrap
{
    private const string BattleSceneName = "CombatSandbox";
    private const string RuntimeRootName = "Adventure Room Runtime";
    private const float EncounterProgressFromSpawn = 0.36f;
    private const string ContentCatalogResourcePath =
        "AdventureRooms/AdventureRoomContentCatalog";

    private readonly struct RoomAnchors
    {
        public RoomAnchors(
            Vector3 origin,
            Vector3 exit,
            AdventureEnemySpawnAnchor enemySpawnAnchor,
            AdventureSavePointAnchor savePointAnchor,
            AdventureProcessingShopAnchor processingShopAnchor)
        {
            Vector3 horizontalExit = new Vector3(exit.x, origin.y, exit.z);
            Vector3 forward = horizontalExit - origin;
            if (forward.sqrMagnitude < 0.01f)
            {
                forward = Vector3.forward;
                horizontalExit = origin + forward * 9f;
            }
            else
            {
                forward.Normalize();
            }

            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Origin = origin;
            Rotation = Quaternion.LookRotation(forward, Vector3.up);
            EncounterRotation = enemySpawnAnchor != null
                ? enemySpawnAnchor.transform.rotation
                : Quaternion.LookRotation(-forward, Vector3.up);
            Encounter = enemySpawnAnchor != null
                ? enemySpawnAnchor.transform.position
                : Vector3.Lerp(
                    origin,
                    horizontalExit,
                    EncounterProgressFromSpawn);
            SavePointRotation = savePointAnchor != null
                ? savePointAnchor.transform.rotation
                : Rotation;
            SavePoint = savePointAnchor != null
                ? savePointAnchor.transform.position
                : origin + forward * 4f - right * 2.25f;
            ProcessingShopRotation = processingShopAnchor != null
                ? processingShopAnchor.transform.rotation
                : Quaternion.LookRotation(-right, Vector3.up);
            ProcessingShop = processingShopAnchor != null
                ? processingShopAnchor.transform.position
                : origin + forward * 4f + right * 2.25f;
            Exit = horizontalExit;
        }

        public Vector3 Origin { get; }
        public Quaternion Rotation { get; }
        public Quaternion EncounterRotation { get; }
        public Vector3 Encounter { get; }
        public Quaternion SavePointRotation { get; }
        public Vector3 SavePoint { get; }
        public Quaternion ProcessingShopRotation { get; }
        public Vector3 ProcessingShop { get; }
        public Vector3 Exit { get; }
    }

    internal static void ConfigureCurrentRoom(string sceneName)
    {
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
        if (saveService.Exploration.AdventureRoute == null)
        {
            // Opening an exploration scene directly is still supported for the
            // authored-scene smoke tests and for editor iteration. Adventure
            // content should only replace those authored objects when a run has
            // actually created a route.
            return;
        }

        RemoveExistingRuntimeContent();
        if (room == null)
        {
            SetAuthoredRoomObjectsActive(false, false, false);
            return;
        }

        GameObject runtimeRoot = new GameObject(RuntimeRootName);
        RoomAnchors anchors = CreateAnchors();
        runtimeRoot.AddComponent<AdventureRoomPresentation>().Configure(room);

        bool battle = room.RoomType == AdventureRoomType.NormalBattle
            || room.RoomType == AdventureRoomType.EliteBattle
            || room.RoomType == AdventureRoomType.BossBattle;
        bool savePoint = room.RoomType == AdventureRoomType.SavePoint
            || room.RoomType == AdventureRoomType.SavePointProcessingShop;
        bool shop = room.RoomType == AdventureRoomType.ProcessingShop
            || room.RoomType == AdventureRoomType.SavePointProcessingShop;
        SetAuthoredRoomObjectsActive(false, false, false);

        AdventureRoomContent content = InstantiateRoomContent(room, runtimeRoot.transform, anchors);
        if (content != null)
        {
            CreateExitGate(runtimeRoot.transform, anchors, room);
            ConfigureInstantiatedContent(room, content, anchors, battle, savePoint, shop);
            return;
        }

        Debug.LogWarning(
            $"Adventure room content is unavailable for '{room.DisplayName}'. "
            + "Using the runtime fallback presentation.");
        CreateExitGate(runtimeRoot.transform, anchors, room);
        if (battle)
        {
            ConfigureBattleFallback(room, runtimeRoot.transform, anchors);
        }
        if (savePoint)
        {
            SavePointAction savePointAction = FindCurrentSceneObject<SavePointAction>();
            if (savePointAction == null)
            {
                savePointAction = CreateStation<SavePointAction>(
                    "Adventure Save Point",
                    runtimeRoot.transform);
            }
            PlaceObject(savePointAction.transform, anchors.SavePoint, anchors.SavePointRotation);
        }
        if (shop)
        {
            ProcessingShopAction shopAction = FindCurrentSceneObject<ProcessingShopAction>();
            if (shopAction == null)
            {
                shopAction = CreateStation<ProcessingShopAction>(
                    "Adventure Processing Shop",
                    runtimeRoot.transform);
            }
            PlaceObject(
                shopAction.transform,
                anchors.ProcessingShop,
                anchors.ProcessingShopRotation);
        }
    }

    private static void RemoveExistingRuntimeContent()
    {
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (int index = 0; index < roots.Length; index++)
        {
            if (string.Equals(roots[index].name, RuntimeRootName, StringComparison.Ordinal))
            {
                UnityEngine.Object.Destroy(roots[index]);
            }
        }
    }

    private static AdventureRoomContent InstantiateRoomContent(
        AdventureRoomSnapshot room,
        Transform runtimeRoot,
        RoomAnchors anchors)
    {
        AdventureRoomContentCatalog catalog =
            Resources.Load<AdventureRoomContentCatalog>(ContentCatalogResourcePath);
        GameObject prefab = catalog != null ? catalog.FindPrefab(room) : null;
        if (prefab == null)
        {
            return null;
        }

        GameObject instance = UnityEngine.Object.Instantiate(
            prefab,
            anchors.Origin,
            anchors.Rotation,
            runtimeRoot);
        instance.name = $"{room.DisplayName} Room Content";
        return instance.GetComponent<AdventureRoomContent>();
    }

    private static void ConfigureInstantiatedContent(
        AdventureRoomSnapshot room,
        AdventureRoomContent content,
        RoomAnchors anchors,
        bool battle,
        bool savePoint,
        bool shop)
    {
        ExplorationBattleTrigger trigger =
            content.GetComponentInChildren<ExplorationBattleTrigger>(true);
        SavePointAction savePointAction = content.GetComponentInChildren<SavePointAction>(true);
        ProcessingShopAction shopAction =
            content.GetComponentInChildren<ProcessingShopAction>(true);

        if (trigger != null)
        {
            trigger.gameObject.SetActive(battle);
        }
        if (savePointAction != null)
        {
            savePointAction.gameObject.SetActive(savePoint);
            if (savePoint)
            {
                PlaceObject(
                    savePointAction.transform,
                    anchors.SavePoint,
                    anchors.SavePointRotation);
            }
        }
        if (shopAction != null)
        {
            shopAction.gameObject.SetActive(shop);
            if (shop)
            {
                PlaceObject(
                    shopAction.transform,
                    anchors.ProcessingShop,
                    anchors.ProcessingShopRotation);
            }
        }

        if (!battle)
        {
            return;
        }

        if (trigger != null)
        {
            PlaceObject(trigger.transform, anchors.Encounter, anchors.EncounterRotation);
        }

        SoloComboEncounterDefinitionAsset encounter = FindEncounter(room.EncounterId);
        if (encounter == null || trigger == null)
        {
            Debug.LogError(
                $"Adventure room content for '{room.DisplayName}' is missing its "
                + "Encounter definition or battle trigger.");
            return;
        }

        var loadout = ScriptableObject.CreateInstance<SoloComboLoadoutSession>();
        trigger.Configure(encounter, loadout, room.RoomId, BattleSceneName);
    }

    private static void ConfigureBattleFallback(
        AdventureRoomSnapshot room,
        Transform runtimeRoot,
        RoomAnchors anchors)
    {
        SoloComboEncounterDefinitionAsset encounter = FindEncounter(room.EncounterId);
        if (encounter == null)
        {
            Debug.LogError($"Adventure room could not find Encounter '{room.EncounterId}'.");
            return;
        }

        ExplorationBattleTrigger[] triggers = Resources.FindObjectsOfTypeAll<ExplorationBattleTrigger>();
        ExplorationBattleTrigger selected = null;
        string expectedTriggerName = $"{room.DisplayName} Encounter";
        for (int index = 0; index < triggers.Length; index++)
        {
            if (triggers[index].gameObject.scene != SceneManager.GetActiveScene())
            {
                continue;
            }

            if (string.Equals(
                    triggers[index].gameObject.name,
                    expectedTriggerName,
                    StringComparison.OrdinalIgnoreCase))
            {
                selected = triggers[index];
            }
        }

        for (int index = 0; index < triggers.Length; index++)
        {
            if (triggers[index].gameObject.scene == SceneManager.GetActiveScene()
                && !ReferenceEquals(triggers[index], selected))
            {
                triggers[index].gameObject.SetActive(false);
            }
        }

        if (selected == null)
        {
            selected = CreateBattleTrigger(room, runtimeRoot);
        }

        selected.gameObject.SetActive(true);
        PlaceObject(selected.transform, anchors.Encounter, anchors.EncounterRotation);
        var loadout = ScriptableObject.CreateInstance<SoloComboLoadoutSession>();
        selected.Configure(encounter, loadout, room.RoomId, BattleSceneName);
    }

    private static ExplorationBattleTrigger CreateBattleTrigger(
        AdventureRoomSnapshot room,
        Transform parent)
    {
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = $"{room.DisplayName} (Adventure Encounter)";
        enemy.transform.SetParent(parent, true);
        Collider collider = enemy.GetComponent<Collider>();
        collider.isTrigger = true;
        Renderer renderer = enemy.GetComponent<Renderer>();
        if (room.RoomType == AdventureRoomType.BossBattle)
        {
            enemy.transform.localScale = new Vector3(2.4f, 2.4f, 2.4f);
            renderer.material.color = new Color(0.52f, 0.07f, 0.05f);
        }
        else if (room.RoomType == AdventureRoomType.EliteBattle)
        {
            enemy.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
            renderer.material.color = new Color(0.32f, 0.13f, 0.42f);
        }
        else
        {
            renderer.material.color = new Color(0.42f, 0.18f, 0.12f);
        }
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

    private static T CreateStation<T>(string name, Transform parent) where T : Component
    {
        var station = GameObject.CreatePrimitive(PrimitiveType.Cube);
        station.name = name;
        station.transform.SetParent(parent, true);
        station.layer = GetInteractableLayer();
        station.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        station.GetComponent<Renderer>().material.color = new Color(0.5f, 0.36f, 0.17f);
        return station.AddComponent<T>();
    }

    private static RoomAnchors CreateAnchors()
    {
        Transform spawn = FindCurrentSceneTransform("Spawn_Player");
        Transform exit = FindCurrentSceneTransform("ExitTrigger");
        AdventureEnemySpawnAnchor enemySpawnAnchor =
            UnityEngine.Object.FindAnyObjectByType<AdventureEnemySpawnAnchor>();
        AdventureSavePointAnchor savePointAnchor =
            UnityEngine.Object.FindAnyObjectByType<AdventureSavePointAnchor>();
        AdventureProcessingShopAnchor processingShopAnchor =
            UnityEngine.Object.FindAnyObjectByType<AdventureProcessingShopAnchor>();
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        Vector3 origin = spawn != null
            ? spawn.position
            : player != null
                ? player.transform.position
                : Vector3.zero;
        Vector3 exitPosition = exit != null
            ? exit.position
            : origin + (player != null ? player.transform.forward : Vector3.forward) * 9f;
        if (enemySpawnAnchor != null
            && enemySpawnAnchor.gameObject.scene != SceneManager.GetActiveScene())
        {
            enemySpawnAnchor = null;
        }
        if (savePointAnchor != null
            && savePointAnchor.gameObject.scene != SceneManager.GetActiveScene())
        {
            savePointAnchor = null;
        }
        if (processingShopAnchor != null
            && processingShopAnchor.gameObject.scene != SceneManager.GetActiveScene())
        {
            processingShopAnchor = null;
        }
        return new RoomAnchors(
            origin,
            exitPosition,
            enemySpawnAnchor,
            savePointAnchor,
            processingShopAnchor);
    }

    private static Transform FindCurrentSceneTransform(string objectName)
    {
        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        Scene activeScene = SceneManager.GetActiveScene();
        for (int index = 0; index < transforms.Length; index++)
        {
            Transform candidate = transforms[index];
            if (candidate != null
                && candidate.gameObject.scene == activeScene
                && string.Equals(candidate.name, objectName, StringComparison.Ordinal))
            {
                return candidate;
            }
        }
        return null;
    }

    private static void CreateExitGate(
        Transform parent,
        RoomAnchors anchors,
        AdventureRoomSnapshot room)
    {
        GameObject anchor = new GameObject("Runtime Exit Anchor");
        anchor.transform.SetParent(parent, true);
        PlaceObject(anchor.transform, anchors.Exit, anchors.Rotation);
        CreateExitGate(parent, anchor.transform, room);
    }

    private static void CreateExitGate(
        Transform parent,
        Transform exitAnchor,
        AdventureRoomSnapshot room)
    {
        GameObject gate = new GameObject("Adventure Exit Gate");
        gate.transform.SetParent(parent, true);
        PlaceObject(gate.transform, exitAnchor.position, exitAnchor.rotation);
        gate.layer = GetInteractableLayer();

        BoxCollider interactionCollider = gate.AddComponent<BoxCollider>();
        interactionCollider.size = new Vector3(3.6f, 3.2f, 1.2f);
        interactionCollider.center = new Vector3(0f, 1.6f, 0f);
        interactionCollider.isTrigger = true;

        var renderers = new List<Renderer>(3)
        {
            CreateGatePart(gate.transform, "Left Pillar", new Vector3(-1.6f, 1.5f, 0f), new Vector3(0.35f, 3f, 0.45f)),
            CreateGatePart(gate.transform, "Right Pillar", new Vector3(1.6f, 1.5f, 0f), new Vector3(0.35f, 3f, 0.45f)),
            CreateGatePart(gate.transform, "Lintel", new Vector3(0f, 3f, 0f), new Vector3(3.55f, 0.35f, 0.45f))
        };
        gate.AddComponent<AdventureRoomExitAction>().Configure(room, renderers.ToArray());
    }

    private static Renderer CreateGatePart(
        Transform parent,
        string name,
        Vector3 localPosition,
        Vector3 localScale)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            UnityEngine.Object.Destroy(collider);
        }
        return part.GetComponent<Renderer>();
    }

    private static void PlaceObject(Transform target, Vector3 position, Quaternion rotation)
    {
        target.SetPositionAndRotation(position, rotation);
    }

    private static int GetInteractableLayer()
    {
        int layer = LayerMask.NameToLayer("Interactable");
        if (layer < 0)
        {
            Debug.LogError("Adventure room setup requires an 'Interactable' layer.");
            return 0;
        }
        return layer;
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
