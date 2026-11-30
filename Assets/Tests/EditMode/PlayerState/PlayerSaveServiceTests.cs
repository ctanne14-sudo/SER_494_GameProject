using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SER494.Gameplay.PlayerState.Unity;
using UnityEngine;

namespace SER494.Gameplay.PlayerState.Tests
{
    [Category("PlayerState")]
    [Category("Persistence")]
    public sealed class PlayerSaveServiceTests
    {
        private static readonly MethodInfo PlayerStateAwake =
            typeof(PlayerStateService).GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly MethodInfo PlayerSaveAwake =
            typeof(PlayerSaveService).GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo StorageField =
            typeof(PlayerSaveService).GetField(
                "_storage",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo PermanentStorageField =
            typeof(PlayerSaveService).GetField(
                "_permanentProgressStorage",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private string _saveDirectory;

        [SetUp]
        public void SetUp()
        {
            _saveDirectory = Path.Combine(
                Path.GetTempPath(),
                "SER494-PlayerSaveServiceTests",
                Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = _createdObjects.Count - 1; index >= 0; index--)
            {
                if (_createdObjects[index] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[index]);
                }
            }

            _createdObjects.Clear();
            if (Directory.Exists(_saveDirectory))
            {
                Directory.Delete(_saveDirectory, true);
            }
        }

        [Test]
        public void SaveThenLoad_ReplacesAuthoritativePlayerState()
        {
            (PlayerStateService stateService, PlayerSaveService saveService) =
                CreateServices();
            stateService.State.SetCurrentHealth(64);

            saveService.SaveSlot(1);
            stateService.State.SetCurrentHealth(12);
            PlayerState beforeLoad = stateService.State;

            LoadedPlayerSave loaded = saveService.LoadSlot(1);

            Assert.That(stateService.State, Is.SameAs(loaded.State));
            Assert.That(stateService.State, Is.Not.SameAs(beforeLoad));
            Assert.That(stateService.State.CurrentHealth, Is.EqualTo(64));
        }

        [Test]
        public void CompletedBossAdventure_AwardsOneSkillPointAndRemovesActiveSlot()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();
            PermanentStorageField.SetValue(
                saveService,
                new PermanentProgressStorage(_saveDirectory));
            saveService.BeginNewGameInSlot(1, "Floor1_Cell_A");

            Assert.That(saveService.TryCompleteAdventureRoom(
                enemyDefeated: false,
                out string prologueError), Is.True, prologueError);

            while (!saveService.Exploration.AdventureRoute.BossCleared)
            {
                Assert.That(saveService.TryEnterAdventureRoom(0, out string enterError),
                    Is.True, enterError);
                Assert.That(saveService.TryCompleteAdventureRoom(
                    enemyDefeated: true,
                    out string completionError), Is.True, completionError);
            }

            bool completed = saveService.CompleteActiveAdventure(
                out CompletedAdventureSnapshot summary,
                out string error);

            Assert.That(completed, Is.True, error);
            Assert.That(summary, Is.Not.Null);
            Assert.That(summary.AdventureId, Is.Not.Empty);
            Assert.That(summary.RoomsCleared, Is.EqualTo(15));
            Assert.That(summary.AwardedSkillPoints, Is.EqualTo(1));
            Assert.That(saveService.HasActiveSlot, Is.False);
            Assert.That(saveService.InspectSlot(1).State, Is.EqualTo(SaveSlotState.Empty));
            Assert.That(saveService.PermanentProgress.UnspentSkillPoints, Is.EqualTo(1));
            Assert.That(saveService.PermanentProgress.CompletedAdventures, Has.Count.EqualTo(1));
            Assert.That(saveService.PermanentProgress.CompletedAdventures[0].RoomsCleared,
                Is.EqualTo(15));
        }

        [Test]
        public void PrologueProgress_IsSavedBeforeFirstFormalRoom()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();
            saveService.BeginNewGameInSlot(1, "Floor1_Cell_A");

            Assert.That(saveService.TryMarkAdventurePrologueViewed(out string viewError),
                Is.True, viewError);
            Assert.That(saveService.TryCompleteAdventureRoom(
                enemyDefeated: false,
                out string exitError), Is.True, exitError);

            LoadedPlayerSave restored = saveService.LoadSlot(1);
            AdventureRouteSnapshot route = restored.Exploration.AdventureRoute;
            Assert.That(route.PrologueViewed, Is.True);
            Assert.That(route.CurrentRoom, Is.Null);
            Assert.That(route.PendingChoices, Has.Count.EqualTo(3));
            Assert.That(route.RoomsCleared, Is.Zero);
            Assert.That(route.EnemiesDefeated, Is.Zero);
        }

        [Test]
        public void PurchasePermanentUpgrade_SavesTheIrreversibleRankChange()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();
            var permanentStorage = new PermanentProgressStorage(_saveDirectory);
            PermanentStorageField.SetValue(saveService, permanentStorage);
            saveService.PermanentProgress.AddSkillPoints(1);
            saveService.SavePermanentProgress();

            bool purchased = saveService.TryPurchasePermanentUpgrade(
                PermanentUpgradeType.MaximumHealth,
                out string error);

            Assert.That(purchased, Is.True, error);
            Assert.That(saveService.PermanentProgress.UnspentSkillPoints, Is.Zero);
            Assert.That(saveService.PermanentProgress.MaximumHealthRank, Is.EqualTo(1));
            PermanentProgressState restored = permanentStorage.Load();
            Assert.That(restored.UnspentSkillPoints, Is.Zero);
            Assert.That(restored.MaximumHealthRank, Is.EqualTo(1));
        }

        [Test]
        public void FailedLoad_DoesNotReplaceAuthoritativePlayerState()
        {
            (PlayerStateService stateService, PlayerSaveService saveService) =
                CreateServices();
            PlayerState stateBeforeLoad = stateService.State;

            Directory.CreateDirectory(_saveDirectory);
            var storage = (PlayerSaveStorage)StorageField.GetValue(saveService);
            File.WriteAllText(storage.GetSavePath(1), "broken save");

            Assert.Throws<InvalidDataException>(() => saveService.LoadSlot(1));
            Assert.That(stateService.State, Is.SameAs(stateBeforeLoad));
        }

        [Test]
        public void SaveAtCheckpoint_UsesActiveSlotAndRestoresAllResources()
        {
            (PlayerStateService stateService, PlayerSaveService saveService) =
                CreateServices();
            saveService.BeginNewGameInSlot(2, "Floor1_Cell_A");
            stateService.State.SetEquipmentMaximumCombatStaminaBonus(10);
            stateService.State.SetCurrentHealth(12);
            stateService.State.SetCurrentMana(3);
            stateService.State.SetCurrentCombatStamina(7);

            saveService.SaveAtCheckpoint(new SavePointContext(
                "Floor1_Cell_A",
                "floor1-cell-a.save-point-01",
                new Vector3(4f, 1f, 2f),
                Quaternion.identity));

            Assert.That(saveService.ActiveSlotNumber, Is.EqualTo(2));
            Assert.That(stateService.State.CurrentHealth,
                Is.EqualTo(stateService.State.MaximumHealth));
            Assert.That(stateService.State.CurrentMana,
                Is.EqualTo(stateService.State.MaximumMana));
            Assert.That(stateService.State.CurrentCombatStamina,
                Is.EqualTo(stateService.State.MaximumCombatStamina));
            Assert.That(saveService.InspectSlot(1).State, Is.EqualTo(SaveSlotState.Empty));
            LoadedPlayerSave loaded = saveService.LoadSlot(2);
            Assert.That(loaded.Exploration.SavePointId,
                Is.EqualTo("floor1-cell-a.save-point-01"));
            Assert.That(loaded.State.BaseMaximumCombatStamina, Is.EqualTo(100));
            Assert.That(loaded.State.EquipmentMaximumCombatStaminaBonus, Is.EqualTo(10));
            Assert.That(loaded.State.MaximumCombatStamina, Is.EqualTo(110));
            Assert.That(loaded.State.CurrentCombatStamina, Is.EqualTo(110));
        }

        [Test]
        public void MutualDestruction_PreservesRuntimeProgressAndSetsResourcesToOne()
        {
            (PlayerStateService stateService, PlayerSaveService saveService) =
                CreateServices();
            saveService.BeginNewGameInSlot(1, "Floor1_Cell_A");
            saveService.MarkEncounterDefeated("Floor1_Cell_A", "wanderer-03");
            saveService.SetWorldObjectState(
                "Floor1_Cell_A",
                "treasure-chest-01",
                WorldObjectStateIds.Opened);

            saveService.PrepareMutualDestructionReturn();

            Assert.That(stateService.State.CurrentHealth, Is.EqualTo(1));
            Assert.That(stateService.State.CurrentMana, Is.EqualTo(1));
            Assert.That(stateService.State.CurrentCombatStamina, Is.EqualTo(1));
            Assert.That(
                saveService.IsEncounterDefeated("Floor1_Cell_A", "wanderer-03"),
                Is.True);
            Assert.That(
                saveService.TryGetWorldObjectState(
                    "Floor1_Cell_A",
                    "treasure-chest-01",
                    out string worldObjectState),
                Is.True);
            Assert.That(worldObjectState, Is.EqualTo(WorldObjectStateIds.Opened));
        }

        [Test]
        public void ReloadActiveSlot_DiscardsUnsavedProgressAndRestoresSavedResources()
        {
            (PlayerStateService stateService, PlayerSaveService saveService) =
                CreateServices();
            saveService.BeginNewGameInSlot(1, "Floor1_Cell_A");

            stateService.State.SetCurrentHealth(23);
            stateService.State.SetCurrentCombatStamina(17);
            saveService.MarkEncounterDefeated("Floor1_Cell_A", "wanderer-01");

            saveService.ReloadActiveSlot();

            Assert.That(stateService.State.CurrentHealth,
                Is.EqualTo(stateService.State.MaximumHealth));
            Assert.That(stateService.State.CurrentCombatStamina,
                Is.EqualTo(stateService.State.MaximumCombatStamina));
            Assert.That(
                saveService.IsEncounterDefeated("Floor1_Cell_A", "wanderer-01"),
                Is.False);
        }

        [Test]
        public void DefeatRecovery_RestoresEntireAdventureCheckpoint()
        {
            const string unsavedActionId = "action.unsaved-battle-reward";
            const string unsavedMaterialId = "material.unsaved-battle-reward";
            const string unsavedAccessoryId = "accessory.unsaved-battle-reward";
            (PlayerStateService stateService, PlayerSaveService saveService) =
                CreateServices();
            saveService.BeginNewGameInSlot(1, "Floor1_Cell_A");

            Assert.That(saveService.TryCompleteAdventureRoom(
                enemyDefeated: false,
                out string prologueError), Is.True, prologueError);
            CompleteSelectedRoom(saveService, 0, enemyDefeated: true);
            CompleteSelectedRoom(saveService, 0, enemyDefeated: true);
            int savePointChoice = saveService.Exploration.AdventureRoute.PendingChoices
                .Select((choice, index) => new { choice, index })
                .Single(item => item.choice.RoomType == AdventureRoomType.SavePoint)
                .index;
            Assert.That(
                saveService.TryEnterAdventureRoom(savePointChoice, out string enterError),
                Is.True,
                enterError);
            AdventureRoomSnapshot savedRoom =
                saveService.Exploration.AdventureRoute.CurrentRoom.Clone();
            saveService.SaveAtCheckpoint(new SavePointContext(
                "Floor1_Cell_A",
                "floor1-route-save-point",
                new Vector3(3f, 0f, 4f),
                Quaternion.identity));

            stateService.State.Currencies.Add(PlayerCurrencyState.GoldCurrencyId, 250);
            stateService.State.Inventory.Add(unsavedMaterialId, 3);
            stateService.State.ActionLibrary.Learn(unsavedActionId);
            stateService.State.Equipment.Grant(
                EquipmentCategory.Accessory,
                unsavedAccessoryId);
            stateService.State.SetCurrentHealth(1);
            saveService.MarkEncounterDefeated("Floor1_Cell_A", "unsaved-enemy");
            saveService.SetWorldObjectState(
                "Floor1_Cell_A",
                "unsaved-pickup",
                WorldObjectStateIds.Collected);
            Assert.That(
                saveService.TryCompleteAdventureRoom(
                    enemyDefeated: false,
                    out string completionError),
                Is.True,
                completionError);
            Assert.That(
                saveService.TryEnterAdventureRoom(0, out enterError),
                Is.True,
                enterError);

            bool restored = saveService.TryRestoreAfterDefeat(out string restoreError);

            Assert.That(restored, Is.True, restoreError);
            Assert.That(stateService.State.Currencies.Gold, Is.Zero);
            Assert.That(stateService.State.Inventory.GetCount(unsavedMaterialId), Is.Zero);
            Assert.That(stateService.State.ActionLibrary.Owns(unsavedActionId), Is.False);
            Assert.That(
                stateService.State.Equipment.Owns(
                    EquipmentCategory.Accessory,
                    unsavedAccessoryId),
                Is.False);
            Assert.That(
                stateService.State.CurrentHealth,
                Is.EqualTo(stateService.State.MaximumHealth));
            Assert.That(
                saveService.IsEncounterDefeated("Floor1_Cell_A", "unsaved-enemy"),
                Is.False);
            Assert.That(
                saveService.TryGetWorldObjectState(
                    "Floor1_Cell_A",
                    "unsaved-pickup",
                    out _),
                Is.False);
            AdventureRouteSnapshot restoredRoute = saveService.Exploration.AdventureRoute;
            Assert.That(restoredRoute.CurrentRoom, Is.Not.Null);
            Assert.That(restoredRoute.CurrentRoom.RoomId, Is.EqualTo(savedRoom.RoomId));
            Assert.That(restoredRoute.CurrentRoom.RoomType, Is.EqualTo(AdventureRoomType.SavePoint));
            Assert.That(restoredRoute.RoomsCleared, Is.EqualTo(2));
            Assert.That(restoredRoute.PendingChoices, Is.Empty);
        }

        [Test]
        public void DefeatRecovery_WithoutActiveAdventureIsRejected()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();

            bool restored = saveService.TryRestoreAfterDefeat(out string error);

            Assert.That(restored, Is.False);
            Assert.That(error, Does.Contain("active Adventure save slot"));
        }

        [Test]
        public void WorldObjectState_ReplacesByStableSceneObjectKeyAndCanBeCleared()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();

            saveService.SetWorldObjectState(
                "Floor1_Cell_A",
                "treasure-chest-01",
                WorldObjectStateIds.Opened);
            saveService.SetWorldObjectState(
                "Floor1_Cell_A",
                "treasure-chest-01",
                WorldObjectStateIds.Depleted);

            Assert.That(
                saveService.TryGetWorldObjectState(
                    "Floor1_Cell_A",
                    "treasure-chest-01",
                    out string stateId),
                Is.True);
            Assert.That(stateId, Is.EqualTo(WorldObjectStateIds.Depleted));
            Assert.That(
                saveService.ClearWorldObjectState(
                    "Floor1_Cell_A",
                    "treasure-chest-01"),
                Is.True);
            Assert.That(
                saveService.TryGetWorldObjectState(
                    "Floor1_Cell_A",
                    "treasure-chest-01",
                    out _),
                Is.False);
        }

        [Test]
        public void WorldObjectState_CheckpointPersistsAndDefeatDiscardsLaterChanges()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();
            saveService.BeginNewGameInSlot(1, "Floor1_Cell_A");
            saveService.SetWorldObjectState(
                "Floor1_Cell_A",
                "treasure-chest-01",
                WorldObjectStateIds.Opened);
            saveService.SaveAtCheckpoint(new SavePointContext(
                "Floor1_Cell_A",
                "save-point-01",
                Vector3.zero,
                Quaternion.identity));
            saveService.SetWorldObjectState(
                "Floor1_Cell_A",
                "pickup-01",
                WorldObjectStateIds.Collected);

            saveService.ReloadActiveSlot();

            Assert.That(
                saveService.TryGetWorldObjectState(
                    "Floor1_Cell_A",
                    "treasure-chest-01",
                    out string savedState),
                Is.True);
            Assert.That(savedState, Is.EqualTo(WorldObjectStateIds.Opened));
            Assert.That(
                saveService.TryGetWorldObjectState(
                    "Floor1_Cell_A",
                    "pickup-01",
                    out _),
                Is.False);
        }

        [Test]
        public void DeleteActiveSlot_RemovesSaveAndClearsActiveRuntimeSlot()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();
            saveService.BeginNewGameInSlot(2, "Floor1_Cell_A");
            saveService.MarkEncounterDefeated("Floor1_Cell_A", "wanderer-01");

            saveService.DeleteSlot(2);

            Assert.That(saveService.InspectSlot(2).State, Is.EqualTo(SaveSlotState.Empty));
            Assert.That(saveService.ActiveSlotNumber, Is.Zero);
            Assert.That(
                saveService.IsEncounterDefeated("Floor1_Cell_A", "wanderer-01"),
                Is.False);
        }

        [Test]
        public void AbandonActiveAdventure_DeletesOnlyCurrentSlotAndPreservesPermanentProgress()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();
            PermanentStorageField.SetValue(
                saveService,
                new PermanentProgressStorage(_saveDirectory));
            saveService.PermanentProgress.AddSkillPoints(3);
            saveService.SavePermanentProgress();

            saveService.BeginNewGameInSlot(1, "Floor1_Cell_A");
            saveService.BeginNewGameInSlot(2, "Floor1_Cell_A");
            saveService.BeginNewGameInSlot(3, "Floor1_Cell_A");
            saveService.LoadSlot(2);
            saveService.SaveSlot(2);
            Assert.That(File.Exists(Path.Combine(_saveDirectory, "save-slot-2.json.bak")), Is.True);

            bool abandoned = saveService.TryAbandonActiveAdventure(out string error);

            Assert.That(abandoned, Is.True, error);
            Assert.That(saveService.HasActiveSlot, Is.False);
            Assert.That(saveService.InspectSlot(1).State, Is.EqualTo(SaveSlotState.Valid));
            Assert.That(saveService.InspectSlot(2).State, Is.EqualTo(SaveSlotState.Empty));
            Assert.That(saveService.InspectSlot(3).State, Is.EqualTo(SaveSlotState.Valid));
            Assert.That(saveService.PermanentProgress.UnspentSkillPoints, Is.EqualTo(3));
            Assert.That(File.Exists(Path.Combine(_saveDirectory, "save-slot-2.json.bak")), Is.False);
        }

        [Test]
        public void AbandonAdventureWithoutActiveSlot_IsRejected()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();

            bool abandoned = saveService.TryAbandonActiveAdventure(out string error);

            Assert.That(abandoned, Is.False);
            Assert.That(error, Does.Contain("no active Adventure"));
        }

        [Test]
        public void BeginNewGame_ClearsPendingCheckpointInteractionFromPreviousRun()
        {
            (PlayerStateService _, PlayerSaveService saveService) = CreateServices();
            saveService.BeginNewGameInSlot(1, "Floor1_Cell_A");
            saveService.SaveAtCheckpoint(new SavePointContext(
                "Floor1_Cell_A",
                "old-run-save-point",
                Vector3.zero,
                Quaternion.identity));
            saveService.PrepareMutualDestructionReturn();

            saveService.BeginNewGameInSlot(2, "Floor1_Cell_A");
            saveService.SaveAtCheckpoint(new SavePointContext(
                "Floor1_Cell_A",
                "new-run-save-point",
                Vector3.one,
                Quaternion.identity));

            Assert.That(
                saveService.TryConsumeCheckpointInteractionRequest(out _),
                Is.False,
                "A new game must not inherit a checkpoint interaction request from an older run.");
        }

        private (PlayerStateService, PlayerSaveService) CreateServices()
        {
            var gameObject = new GameObject("Player State and Save Services");
            _createdObjects.Add(gameObject);

            Assert.That(PlayerStateAwake, Is.Not.Null);
            Assert.That(PlayerSaveAwake, Is.Not.Null);
            Assert.That(StorageField, Is.Not.Null);

            PlayerStateService stateService = gameObject.AddComponent<PlayerStateService>();
            PlayerStateAwake.Invoke(stateService, null);

            PlayerSaveService saveService = gameObject.AddComponent<PlayerSaveService>();
            PlayerSaveAwake.Invoke(saveService, null);

            StorageField.SetValue(saveService, new PlayerSaveStorage(_saveDirectory));
            return (stateService, saveService);
        }

        private static void CompleteSelectedRoom(
            PlayerSaveService saveService,
            int choiceIndex,
            bool enemyDefeated)
        {
            Assert.That(
                saveService.TryEnterAdventureRoom(choiceIndex, out string enterError),
                Is.True,
                enterError);
            Assert.That(
                saveService.TryCompleteAdventureRoom(
                    enemyDefeated,
                    out string completionError),
                Is.True,
                completionError);
        }
    }
}
