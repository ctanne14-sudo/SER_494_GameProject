using System;
using System.Globalization;
using SER494.Gameplay.PlayerState;
using SER494.Gameplay.PlayerState.Unity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace SER494.Gameplay.ExplorationMenu.Unity
{
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class TitleMenuController : MonoBehaviour
    {
        private const string MainSelectedClass = "title-selected";
        private const string SlotSelectedClass = "load-slot-selected";

        private enum Page
        {
            Main,
            SaveSlots,
            WeaponSelection,
            PermanentGrowth,
            UpgradeConfirmation,
            Settings,
            DeleteSlots,
            DeleteConfirmation
        }

        private readonly Button[] _mainButtons = new Button[5];
        private readonly Button[] _slotButtons = new Button[PlayerSaveStorage.SlotCount];
        private readonly Button[] _weaponButtons = new Button[3];
        private readonly Button[] _deleteSlotButtons = new Button[PlayerSaveStorage.SlotCount];
        private readonly Button[] _confirmationButtons = new Button[2];
        private readonly Button[] _upgradeButtons = new Button[4];
        private readonly Button[] _upgradeConfirmationButtons = new Button[2];
        private VisualElement _mainPage;
        private VisualElement _loadPage;
        private VisualElement _weaponSelectionPage;
        private VisualElement _settingsPage;
        private VisualElement _permanentGrowthPage;
        private VisualElement _deleteSavePage;
        private VisualElement _deleteConfirmationOverlay;
        private VisualElement _upgradeConfirmationOverlay;
        private Label _message;
        private Label _deleteMessage;
        private Label _slotPageHeading;
        private Label _deleteConfirmationTitle;
        private Label _deleteConfirmationMessage;
        private Label _unspentSkillPointsLabel;
        private Label _upgradeConfirmationMessage;
        private ScrollView _completedAdventuresScrollView;
        private Button _deleteSaveButton;
        private Page _page;
        private int _mainIndex;
        private int _slotIndex;
        private int _weaponIndex;
        private int _pendingNewAdventureSlot;
        private int _deleteSlotIndex;
        private int _confirmationIndex;
        private int _upgradeIndex;
        private int _upgradeConfirmationIndex;
        private PermanentUpgradeType _pendingUpgrade;
        private int _deleteConfirmationStage;
        private int _pendingDeleteSlot;
        private bool _startingNewGame;
        private int _overwriteConfirmationSlot = -1;
        private bool _stickLatched;
        private Vector2 _lastMousePosition;
        private bool _hasMousePosition;

        private void Awake()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _mainPage = root.Q<VisualElement>("mainMenuPage");
            _loadPage = root.Q<VisualElement>("loadGamePage");
            _weaponSelectionPage = root.Q<VisualElement>("weaponSelectionPage");
            _settingsPage = root.Q<VisualElement>("settingsPage");
            _permanentGrowthPage = root.Q<VisualElement>("permanentGrowthPage");
            _deleteSavePage = root.Q<VisualElement>("deleteSavePage");
            _deleteConfirmationOverlay = root.Q<VisualElement>("deleteConfirmationOverlay");
            _upgradeConfirmationOverlay = root.Q<VisualElement>("upgradeConfirmationOverlay");
            _message = root.Q<Label>("loadMessage");
            _deleteMessage = root.Q<Label>("deleteMessage");
            _slotPageHeading = root.Q<Label>("slotPageHeading");
            _deleteConfirmationTitle = root.Q<Label>("deleteConfirmationTitle");
            _deleteConfirmationMessage = root.Q<Label>("deleteConfirmationMessage");
            _unspentSkillPointsLabel = root.Q<Label>("unspentSkillPointsLabel");
            _upgradeConfirmationMessage = root.Q<Label>("upgradeConfirmationMessage");
            _completedAdventuresScrollView =
                root.Q<ScrollView>("completedAdventuresScrollView");
            _deleteSaveButton = root.Q<Button>("deleteSaveDataButton");

            _mainButtons[0] = root.Q<Button>("newGameButton");
            _mainButtons[1] = root.Q<Button>("loadGameButton");
            _mainButtons[2] = root.Q<Button>("permanentGrowthButton");
            _mainButtons[3] = root.Q<Button>("settingsButton");
            _mainButtons[4] = root.Q<Button>("quitGameButton");
            _weaponButtons[0] = root.Q<Button>("greatswordButton");
            _weaponButtons[1] = root.Q<Button>("swordAndShieldButton");
            _weaponButtons[2] = root.Q<Button>("glaiveAndShieldButton");

            for (int index = 0; index < PlayerSaveStorage.SlotCount; index++)
            {
                int captured = index;
                _slotButtons[index] = root.Q<Button>($"loadSlot{index + 1}");
                _slotButtons[index].clicked += () => ChooseSlot(captured);
                RegisterPointerSelection(_slotButtons[index], () => SelectSlot(captured));
                _deleteSlotButtons[index] = root.Q<Button>($"deleteSlot{index + 1}");
                _deleteSlotButtons[index].clicked += () => ChooseDeleteSlot(captured);
                RegisterPointerSelection(_deleteSlotButtons[index], () => SelectDeleteSlot(captured));
            }

            _confirmationButtons[0] = root.Q<Button>("confirmDeleteButton");
            _confirmationButtons[1] = root.Q<Button>("cancelDeleteButton");
            _upgradeButtons[0] = root.Q<Button>("maximumHealthUpgradeButton");
            _upgradeButtons[1] = root.Q<Button>("maximumStaminaUpgradeButton");
            _upgradeButtons[2] = root.Q<Button>("attackUpgradeButton");
            _upgradeButtons[3] = root.Q<Button>("defenseUpgradeButton");
            _upgradeConfirmationButtons[0] = root.Q<Button>("confirmUpgradeButton");
            _upgradeConfirmationButtons[1] = root.Q<Button>("cancelUpgradeButton");
            _mainButtons[0].clicked += ShowNewGameSlots;
            _mainButtons[1].clicked += ShowLoadPage;
            _mainButtons[2].clicked += ShowPermanentGrowthPage;
            _mainButtons[3].clicked += ShowSettingsPage;
            _mainButtons[4].clicked += QuitGame;
            root.Q<Button>("backToMainButton").clicked += ShowMainPage;
            root.Q<Button>("backFromWeaponButton").clicked += ShowNewGameSlots;
            root.Q<Button>("backFromSettingsButton").clicked += ShowMainPage;
            root.Q<Button>("backFromPermanentGrowthButton").clicked += ShowMainPage;
            root.Q<Button>("backFromDeleteButton").clicked += ShowSettingsPage;
            _deleteSaveButton.clicked += ShowDeleteSavePage;
            _confirmationButtons[0].clicked += ConfirmDeleteStage;
            _confirmationButtons[1].clicked += CloseDeleteConfirmation;
            _upgradeConfirmationButtons[0].clicked += ConfirmPermanentUpgrade;
            _upgradeConfirmationButtons[1].clicked += CloseUpgradeConfirmation;

            for (int index = 0; index < _mainButtons.Length; index++)
            {
                int captured = index;
                RegisterPointerSelection(_mainButtons[index], () => SelectMain(captured));
            }
            for (int index = 0; index < _weaponButtons.Length; index++)
            {
                int captured = index;
                _weaponButtons[index].clicked += () => StartSelectedAdventure(captured);
                RegisterPointerSelection(_weaponButtons[index], () => SelectWeapon(captured));
            }
            for (int index = 0; index < _upgradeButtons.Length; index++)
            {
                int captured = index;
                _upgradeButtons[index].clicked += () => BeginPermanentUpgrade(captured);
                RegisterPointerSelection(_upgradeButtons[index],
                    () => SelectUpgrade(captured));
            }
            RegisterPointerSelection(_deleteSaveButton, SelectSettings);
            RegisterPointerSelection(_confirmationButtons[0], () => SelectConfirmation(0));
            RegisterPointerSelection(_confirmationButtons[1], () => SelectConfirmation(1));
            RegisterPointerSelection(_upgradeConfirmationButtons[0],
                () => SelectUpgradeConfirmation(0));
            RegisterPointerSelection(_upgradeConfirmationButtons[1],
                () => SelectUpgradeConfirmation(1));

            Time.timeScale = 1f;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            ShowMainPage();
        }

        private void Update()
        {
            UpdatePointerMode();
            if (WasBackPressed())
            {
                NavigateBack();
                return;
            }

            int movement = ReadNavigation();
            if (movement != 0)
            {
                UseNavigationMode();
                MoveSelection(movement);
            }

            if (WasConfirmPressed())
            {
                UseNavigationMode();
                ActivateSelection();
            }
        }

        private void MoveSelection(int movement)
        {
            switch (_page)
            {
                case Page.Main: SelectMain(Wrap(_mainIndex + movement, _mainButtons.Length)); break;
                case Page.SaveSlots: SelectSlot(Wrap(_slotIndex + movement, _slotButtons.Length)); break;
                case Page.WeaponSelection:
                    SelectWeapon(Wrap(_weaponIndex + movement, _weaponButtons.Length));
                    break;
                case Page.PermanentGrowth:
                    SelectUpgrade(Wrap(_upgradeIndex + movement, _upgradeButtons.Length));
                    break;
                case Page.UpgradeConfirmation:
                    SelectUpgradeConfirmation(Wrap(_upgradeConfirmationIndex + movement, 2));
                    break;
                case Page.DeleteSlots: SelectDeleteSlot(Wrap(_deleteSlotIndex + movement, _deleteSlotButtons.Length)); break;
                case Page.DeleteConfirmation: SelectConfirmation(Wrap(_confirmationIndex + movement, 2)); break;
            }
        }

        private void ActivateSelection()
        {
            switch (_page)
            {
                case Page.Main: ActivateMainSelection(); break;
                case Page.SaveSlots: ChooseSlot(_slotIndex); break;
                case Page.WeaponSelection: StartSelectedAdventure(_weaponIndex); break;
                case Page.PermanentGrowth: BeginPermanentUpgrade(_upgradeIndex); break;
                case Page.UpgradeConfirmation:
                    if (_upgradeConfirmationIndex == 0) ConfirmPermanentUpgrade();
                    else CloseUpgradeConfirmation();
                    break;
                case Page.Settings: ShowDeleteSavePage(); break;
                case Page.DeleteSlots: ChooseDeleteSlot(_deleteSlotIndex); break;
                case Page.DeleteConfirmation:
                    if (_confirmationIndex == 0) ConfirmDeleteStage();
                    else CloseDeleteConfirmation();
                    break;
            }
        }

        private void NavigateBack()
        {
            switch (_page)
            {
                case Page.DeleteConfirmation: CloseDeleteConfirmation(); break;
                case Page.UpgradeConfirmation: CloseUpgradeConfirmation(); break;
                case Page.DeleteSlots: ShowSettingsPage(); break;
                case Page.Settings:
                case Page.PermanentGrowth:
                case Page.SaveSlots: ShowMainPage(); break;
                case Page.WeaponSelection: ShowNewGameSlots(); break;
            }
        }

        private void HideAllPages()
        {
            _mainPage.style.display = DisplayStyle.None;
            _loadPage.style.display = DisplayStyle.None;
            _weaponSelectionPage.style.display = DisplayStyle.None;
            _settingsPage.style.display = DisplayStyle.None;
            _permanentGrowthPage.style.display = DisplayStyle.None;
            _deleteSavePage.style.display = DisplayStyle.None;
            _deleteConfirmationOverlay.style.display = DisplayStyle.None;
            _upgradeConfirmationOverlay.style.display = DisplayStyle.None;
        }

        private void ShowMainPage()
        {
            HideAllPages();
            _page = Page.Main;
            _mainPage.style.display = DisplayStyle.Flex;
            SelectMain(0);
        }

        private void ShowSettingsPage()
        {
            HideAllPages();
            _page = Page.Settings;
            _settingsPage.style.display = DisplayStyle.Flex;
            SelectSettings();
        }

        private void ShowPermanentGrowthPage()
        {
            HideAllPages();
            _page = Page.PermanentGrowth;
            _permanentGrowthPage.style.display = DisplayStyle.Flex;
            RefreshPermanentGrowth();
            SelectUpgrade(0);
        }

        private void ShowDeleteSavePage()
        {
            HideAllPages();
            _page = Page.DeleteSlots;
            _deleteSavePage.style.display = DisplayStyle.Flex;
            _deleteMessage.text = "Choose the save data to delete.";
            RefreshSlotButtons(_deleteSlotButtons);
            SelectDeleteSlot(0);
        }

        private void ShowLoadPage() => ShowSlotPage(false);
        private void ShowNewGameSlots() => ShowSlotPage(true);

        private void ShowSlotPage(bool startingNewGame)
        {
            HideAllPages();
            _page = Page.SaveSlots;
            _startingNewGame = startingNewGame;
            _overwriteConfirmationSlot = -1;
            _loadPage.style.display = DisplayStyle.Flex;
            _slotPageHeading.text = startingNewGame
                ? "New Adventure"
                : "Continue Adventure";
            _message.text = startingNewGame
                ? "Choose an Adventure Record for this new run."
                : "Choose a valid Adventure Record. Empty or damaged records cannot be loaded.";
            RefreshSlotButtons(_slotButtons);
            SelectSlot(0);
        }

        private void ChooseSlot(int index)
        {
            SelectSlot(index);
            if (!_startingNewGame)
            {
                LoadSlot(index);
                return;
            }

            if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
            {
                _message.text = "Save service is unavailable.";
                return;
            }

            int slotNumber = index + 1;
            SaveSlotInfo info = saveService.InspectSlot(slotNumber);
            if (info.State != SaveSlotState.Empty && _overwriteConfirmationSlot != slotNumber)
            {
                _overwriteConfirmationSlot = slotNumber;
                _message.text =
                    $"Adventure Record {slotNumber} already contains progress. Confirm again to overwrite it.";
                return;
            }
            ShowWeaponSelection(slotNumber);
        }

        private void ShowWeaponSelection(int slotNumber)
        {
            HideAllPages();
            _pendingNewAdventureSlot = slotNumber;
            _page = Page.WeaponSelection;
            _weaponSelectionPage.style.display = DisplayStyle.Flex;
            SelectWeapon(0);
        }

        private void StartSelectedAdventure(int weaponIndex)
        {
            SelectWeapon(weaponIndex);
            AdventureWeaponType weaponType = (AdventureWeaponType)weaponIndex;
            StartNewGame(_pendingNewAdventureSlot, weaponType);
        }

        private void StartNewGame(
            int slotNumber,
            AdventureWeaponType weaponType)
        {
            try
            {
                if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
                    throw new InvalidOperationException("Save service is unavailable.");
                if (!PlayerStateService.TryGetActive(out PlayerStateService stateService))
                    throw new InvalidOperationException("Player state service is unavailable.");
                stateService.StartNewGame(weaponType, saveService.PermanentProgress);
                saveService.BeginNewGameInSlot(
                    slotNumber,
                    TitleMenuBootstrap.ExplorationSceneName,
                    useRoomRoute: false);
                SceneManager.LoadScene(TitleMenuBootstrap.ExplorationSceneName);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void LoadSlot(int index)
        {
            try
            {
                if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
                    throw new InvalidOperationException("Save service is unavailable.");
                SaveSlotInfo info = saveService.InspectSlot(index + 1);
                if (!info.CanLoad)
                {
                    _message.text = GetUnavailableMessage(info);
                    return;
                }
                LoadedPlayerSave loaded = saveService.LoadSlot(index + 1);
                string sceneName = string.IsNullOrWhiteSpace(loaded.Exploration.SceneName)
                    ? TitleMenuBootstrap.ExplorationSceneName
                    : loaded.Exploration.SceneName;
                SceneManager.LoadScene(sceneName);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                _message.text = $"Load failed: {exception.Message}";
                RefreshSlotButtons(_slotButtons);
            }
        }

        private void ChooseDeleteSlot(int index)
        {
            SelectDeleteSlot(index);
            if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
            {
                _deleteMessage.text = "Save service is unavailable.";
                return;
            }
            SaveSlotInfo info = saveService.InspectSlot(index + 1);
            if (info.State == SaveSlotState.Empty)
            {
                _deleteMessage.text = $"Adventure Record {index + 1} is already empty.";
                return;
            }
            _pendingDeleteSlot = index + 1;
            _deleteConfirmationStage = 1;
            _page = Page.DeleteConfirmation;
            _deleteConfirmationOverlay.style.display = DisplayStyle.Flex;
            UpdateDeleteConfirmationCopy();
            SelectConfirmation(1);
        }

        private void UpdateDeleteConfirmationCopy()
        {
            bool finalStage = _deleteConfirmationStage == 2;
            _deleteConfirmationTitle.text = finalStage ? "Final Confirmation" : "Delete Save Data?";
            _deleteConfirmationMessage.text = finalStage
                ? $"Permanently delete Adventure Record {_pendingDeleteSlot}? This cannot be undone."
                : $"Delete Adventure Record {_pendingDeleteSlot}? All saved data in this record will be removed.";
            _confirmationButtons[0].text = finalStage ? "Delete Permanently" : "Continue";
        }

        private void ConfirmDeleteStage()
        {
            if (_deleteConfirmationStage == 1)
            {
                _deleteConfirmationStage = 2;
                UpdateDeleteConfirmationCopy();
                SelectConfirmation(1);
                return;
            }
            try
            {
                if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
                    throw new InvalidOperationException("Save service is unavailable.");
                int deletedSlot = _pendingDeleteSlot;
                saveService.DeleteSlot(deletedSlot);
                CloseDeleteConfirmation();
                _deleteMessage.text = $"Adventure Record {deletedSlot} was deleted.";
                RefreshSlotButtons(_deleteSlotButtons);
                SelectDeleteSlot(deletedSlot - 1);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                CloseDeleteConfirmation();
                _deleteMessage.text = $"Delete failed: {exception.Message}";
                RefreshSlotButtons(_deleteSlotButtons);
            }
        }

        private void CloseDeleteConfirmation()
        {
            _deleteConfirmationOverlay.style.display = DisplayStyle.None;
            _page = Page.DeleteSlots;
            _deleteConfirmationStage = 0;
            _pendingDeleteSlot = 0;
            SelectDeleteSlot(_deleteSlotIndex);
        }

        private void RefreshPermanentGrowth()
        {
            _completedAdventuresScrollView.Clear();
            if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
            {
                _unspentSkillPointsLabel.text = "Skill Points: Unavailable";
                for (int index = 0; index < _upgradeButtons.Length; index++)
                    _upgradeButtons[index].SetEnabled(false);
                AddHistoryLabel("Permanent progress is unavailable.", true);
                return;
            }

            PermanentProgressState progress = saveService.PermanentProgress;
            _unspentSkillPointsLabel.text =
                $"Unspent Skill Points: {progress.UnspentSkillPoints}";
            _upgradeButtons[0].text =
                $"Maximum Health  •  Rank {progress.MaximumHealthRank}\nCurrent bonus +{progress.MaximumHealthBonus}  •  Next +{PermanentProgressState.MaximumHealthBonusPerRank}";
            _upgradeButtons[1].text =
                $"Maximum Stamina  •  Rank {progress.MaximumStaminaRank}\nCurrent bonus +{progress.MaximumStaminaBonus}  •  Next +{PermanentProgressState.MaximumStaminaBonusPerRank}";
            _upgradeButtons[2].text =
                $"Attack  •  Rank {progress.AttackRank}\nCurrent bonus +{progress.AttackBonus}  •  Next +{PermanentProgressState.AttackBonusPerRank}";
            _upgradeButtons[3].text =
                $"Defense  •  Rank {progress.DefenseRank}\nCurrent bonus +{progress.DefenseBonus}  •  Next +{PermanentProgressState.DefenseBonusPerRank}";

            bool canUpgrade = progress.UnspentSkillPoints > 0;
            for (int index = 0; index < _upgradeButtons.Length; index++)
                _upgradeButtons[index].SetEnabled(canUpgrade);

            if (progress.CompletedAdventures.Count == 0)
            {
                AddHistoryLabel(
                    "No completed Adventures yet. Defeat the Dragon to archive your first victory.",
                    true);
                return;
            }

            for (int index = progress.CompletedAdventures.Count - 1; index >= 0; index--)
            {
                CompletedAdventureSnapshot completed = progress.CompletedAdventures[index];
                DateTime completedAt = DateTime.ParseExact(
                    completed.CompletedAtUtc,
                    "O",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind).ToLocalTime();
                string weapon = GetWeaponDisplayName(
                    (AdventureWeaponType)completed.WeaponType);
                AddHistoryLabel(
                    $"{completedAt:yyyy-MM-dd  HH:mm}  •  {weapon}\n"
                    + $"Rooms {completed.RoomsCleared}  •  Enemies {completed.EnemiesDefeated}  •  Actions {completed.LearnedActionCount}  •  +{completed.AwardedSkillPoints} Skill Point",
                    false);
            }
        }

        private void AddHistoryLabel(string text, bool empty)
        {
            var label = new Label(text);
            label.AddToClassList(empty ? "growth-history-empty" : "growth-history-entry");
            _completedAdventuresScrollView.Add(label);
        }

        private void BeginPermanentUpgrade(int index)
        {
            SelectUpgrade(index);
            if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService)
                || saveService.PermanentProgress.UnspentSkillPoints <= 0)
            {
                RefreshPermanentGrowth();
                return;
            }

            _pendingUpgrade = (PermanentUpgradeType)index;
            _upgradeConfirmationMessage.text =
                $"Spend 1 Skill Point on {GetUpgradeDisplayName(_pendingUpgrade)}? This permanent choice cannot be undone.";
            _page = Page.UpgradeConfirmation;
            _upgradeConfirmationOverlay.style.display = DisplayStyle.Flex;
            SelectUpgradeConfirmation(1);
        }

        private void ConfirmPermanentUpgrade()
        {
            if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
            {
                CloseUpgradeConfirmation();
                return;
            }

            if (!saveService.TryPurchasePermanentUpgrade(
                    _pendingUpgrade,
                    out string validationError))
            {
                _upgradeConfirmationMessage.text = validationError;
                SelectUpgradeConfirmation(1);
                return;
            }

            CloseUpgradeConfirmation();
            RefreshPermanentGrowth();
        }

        private void CloseUpgradeConfirmation()
        {
            _upgradeConfirmationOverlay.style.display = DisplayStyle.None;
            _page = Page.PermanentGrowth;
            SelectUpgrade(_upgradeIndex);
        }

        private static string GetUpgradeDisplayName(PermanentUpgradeType upgradeType)
        {
            switch (upgradeType)
            {
                case PermanentUpgradeType.MaximumHealth: return "Maximum Health";
                case PermanentUpgradeType.MaximumStamina: return "Maximum Stamina";
                case PermanentUpgradeType.Attack: return "Attack";
                case PermanentUpgradeType.Defense: return "Defense";
                default: throw new ArgumentOutOfRangeException(nameof(upgradeType));
            }
        }

        private static string GetWeaponDisplayName(AdventureWeaponType weaponType)
        {
            switch (weaponType)
            {
                case AdventureWeaponType.Greatsword: return "Greatsword";
                case AdventureWeaponType.SwordAndShield: return "Sword & Shield";
                case AdventureWeaponType.GlaiveAndShield: return "Glaive & Shield";
                default: throw new ArgumentOutOfRangeException(nameof(weaponType));
            }
        }

        private static void RefreshSlotButtons(Button[] buttons)
        {
            if (!PlayerSaveService.TryGetActive(out PlayerSaveService saveService))
            {
                for (int index = 0; index < buttons.Length; index++)
                    buttons[index].text = $"Adventure Record {index + 1}\nUnavailable";
                return;
            }
            for (int index = 0; index < buttons.Length; index++)
                buttons[index].text = FormatSlot(saveService.InspectSlot(index + 1));
        }

        private static string FormatSlot(SaveSlotInfo info)
        {
            string heading = $"Adventure Record {info.SlotNumber}";
            switch (info.State)
            {
                case SaveSlotState.Empty: return heading + "\nEmpty";
                case SaveSlotState.Valid:
                    string timestamp = info.SavedAtUtc.HasValue
                        ? info.SavedAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd  HH:mm")
                        : "Unknown time";
                    return $"{heading}\n{timestamp}{(info.UsesBackup ? "  •  Recovered backup" : string.Empty)}";
                case SaveSlotState.Corrupted: return heading + "\nCorrupted save";
                case SaveSlotState.UnsupportedVersion: return heading + "\nUnsupported version";
                default: return heading + "\nUnavailable";
            }
        }

        private static string GetUnavailableMessage(SaveSlotInfo info)
        {
            switch (info.State)
            {
                case SaveSlotState.Empty: return $"Adventure Record {info.SlotNumber} is empty.";
                case SaveSlotState.Corrupted: return $"Adventure Record {info.SlotNumber} is corrupted and cannot be loaded.";
                case SaveSlotState.UnsupportedVersion: return $"Adventure Record {info.SlotNumber} was created by an unsupported save version.";
                default: return $"Adventure Record {info.SlotNumber} is unavailable.";
            }
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            Debug.Log("Quit Game is available in a player build. Play Mode remains active in the Editor.");
#else
            Application.Quit();
#endif
        }

        private void ActivateMainSelection()
        {
            switch (_mainIndex)
            {
                case 0: ShowNewGameSlots(); break;
                case 1: ShowLoadPage(); break;
                case 2: ShowPermanentGrowthPage(); break;
                case 3: ShowSettingsPage(); break;
                case 4: QuitGame(); break;
            }
        }

        private void SelectMain(int index)
        {
            _mainIndex = index;
            SelectButton(_mainButtons, index, MainSelectedClass);
        }

        private void SelectSettings()
        {
            _deleteSaveButton.EnableInClassList(MainSelectedClass, true);
        }

        private void SelectSlot(int index)
        {
            if (_slotIndex != index) _overwriteConfirmationSlot = -1;
            _slotIndex = index;
            SelectButton(_slotButtons, index, SlotSelectedClass);
        }

        private void SelectWeapon(int index)
        {
            _weaponIndex = index;
            SelectButton(_weaponButtons, index, MainSelectedClass);
        }

        private void SelectDeleteSlot(int index)
        {
            _deleteSlotIndex = index;
            SelectButton(_deleteSlotButtons, index, SlotSelectedClass);
        }

        private void SelectConfirmation(int index)
        {
            _confirmationIndex = index;
            SelectButton(_confirmationButtons, index, MainSelectedClass);
        }

        private void SelectUpgrade(int index)
        {
            _upgradeIndex = index;
            SelectButton(_upgradeButtons, index, MainSelectedClass);
        }

        private void SelectUpgradeConfirmation(int index)
        {
            _upgradeConfirmationIndex = index;
            SelectButton(_upgradeConfirmationButtons, index, MainSelectedClass);
        }

        private static void SelectButton(Button[] buttons, int index, string className)
        {
            for (int buttonIndex = 0; buttonIndex < buttons.Length; buttonIndex++)
                buttons[buttonIndex].EnableInClassList(className, buttonIndex == index);
        }

        private static void RegisterPointerSelection(Button button, Action select)
        {
            button.RegisterCallback<PointerEnterEvent>(_ => select());
        }

        private void UpdatePointerMode()
        {
            if (Mouse.current == null) return;
            Vector2 current = Mouse.current.position.ReadValue();
            if (!_hasMousePosition)
            {
                _lastMousePosition = current;
                _hasMousePosition = true;
                return;
            }
            if ((current - _lastMousePosition).sqrMagnitude > 1f) UnityEngine.Cursor.visible = true;
            _lastMousePosition = current;
        }

        private static void UseNavigationMode()
        {
            if (Gamepad.current != null) UnityEngine.Cursor.visible = false;
        }

        private int ReadNavigation()
        {
            if (Keyboard.current != null)
            {
                if (_page == Page.DeleteConfirmation || _page == Page.UpgradeConfirmation)
                {
                    if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame) return -1;
                    if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame) return 1;
                }
                if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame) return -1;
                if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame) return 1;
            }
            Gamepad gamepad = Gamepad.current;
            if (gamepad == null) return 0;
            if (_page == Page.DeleteConfirmation || _page == Page.UpgradeConfirmation)
            {
                if (gamepad.dpad.left.wasPressedThisFrame) return -1;
                if (gamepad.dpad.right.wasPressedThisFrame) return 1;
            }
            if (gamepad.dpad.up.wasPressedThisFrame) return -1;
            if (gamepad.dpad.down.wasPressedThisFrame) return 1;
            Vector2 stick = gamepad.leftStick.ReadValue();
            bool horizontalConfirmation = _page == Page.DeleteConfirmation
                || _page == Page.UpgradeConfirmation;
            float axis = horizontalConfirmation && Mathf.Abs(stick.x) > Mathf.Abs(stick.y)
                ? stick.x
                : stick.y;
            if (Mathf.Abs(axis) < 0.25f)
            {
                _stickLatched = false;
                return 0;
            }
            if (_stickLatched || Mathf.Abs(axis) < 0.65f) return 0;
            _stickLatched = true;
            if (horizontalConfirmation && Mathf.Abs(stick.x) > Mathf.Abs(stick.y))
                return axis < 0f ? -1 : 1;
            return axis > 0f ? -1 : 1;
        }

        private static bool WasConfirmPressed()
        {
            return (Keyboard.current != null
                    && (Keyboard.current.enterKey.wasPressedThisFrame
                        || Keyboard.current.numpadEnterKey.wasPressedThisFrame
                        || Keyboard.current.fKey.wasPressedThisFrame))
                || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
        }

        private static bool WasBackPressed()
        {
            return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        }

        private static int Wrap(int value, int length) => (value % length + length) % length;
    }
}
