using System;
using System.Collections.Generic;
using SER494.Gameplay.Combat.Authoring.SoloCombo;
using SER494.Gameplay.Combat.SoloCombo;
using SER494.Gameplay.Combat.Weapons;
using SER494.Gameplay.PlayerState;
using PersistentPlayerState = SER494.Gameplay.PlayerState.PlayerState;

namespace SER494.Gameplay.CombatIntegration.Unity
{
    public static class ActionLearningRewardRoller
    {
        public const double LearnChance = 1d;
        public const double CrystalPendantBonusChance = 0.25d;

        public static bool TryRoll(
            PersistentPlayerState playerState,
            ComboActionCatalogAsset catalog,
            Random random,
            out string actionId,
            out string validationError)
        {
            bool succeeded = TryRollRewards(
                playerState,
                catalog,
                random,
                LearnChance,
                0d,
                out IReadOnlyList<string> actionIds,
                out validationError);
            actionId = succeeded && actionIds.Count > 0 ? actionIds[0] : null;
            return succeeded;
        }

        public static bool TryRoll(
            PersistentPlayerState playerState,
            ComboActionCatalogAsset catalog,
            Random random,
            double learnChance,
            out string actionId,
            out string validationError)
        {
            bool succeeded = TryRollRewards(
                playerState,
                catalog,
                random,
                learnChance,
                0d,
                out IReadOnlyList<string> actionIds,
                out validationError);
            actionId = succeeded && actionIds.Count > 0 ? actionIds[0] : null;
            return succeeded;
        }

        public static bool TryRollRewards(
            PersistentPlayerState playerState,
            ComboActionCatalogAsset catalog,
            Random random,
            double learnChance,
            double bonusLearnChance,
            out IReadOnlyList<string> actionIds,
            out string validationError)
        {
            actionIds = Array.Empty<string>();
            if (playerState == null)
            {
                validationError = "Player State is required to roll a learned Action reward.";
                return false;
            }

            if (catalog == null)
            {
                validationError =
                    $"Action Catalog is missing from Resources/{ComboActionCatalogAsset.DefaultResourcesPath}.asset.";
                return false;
            }

            if (random == null)
            {
                validationError = "A reward random source is required.";
                return false;
            }

            if (learnChance < 0d || learnChance > 1d
                || double.IsNaN(learnChance) || double.IsInfinity(learnChance))
            {
                validationError = "Action learning chance must be between zero and one.";
                return false;
            }

            if (bonusLearnChance < 0d || bonusLearnChance > 1d
                || double.IsNaN(bonusLearnChance)
                || double.IsInfinity(bonusLearnChance))
            {
                validationError = "Bonus Action learning chance must be between zero and one.";
                return false;
            }

            if (!catalog.TryCreateAllDefinitions(
                    out IReadOnlyList<ComboActionDefinition> definitions,
                    out validationError))
            {
                return false;
            }

            var eligibleActionIds = new List<string>(definitions.Count);
            CompatibleWeaponTypes selectedWeapon = GetCompatibilityFlag(
                playerState.AdventureWeaponType);
            for (int index = 0; index < definitions.Count; index++)
            {
                ComboActionDefinition definition = definitions[index];
                string candidateId = definition.ActionId;
                bool matchesSelectedWeapon =
                    definition.CompatibleWeaponTypes == CompatibleWeaponTypes.All
                    || (definition.CompatibleWeaponTypes & selectedWeapon) != 0;
                if (matchesSelectedWeapon
                    && !playerState.ActionLibrary.Owns(candidateId))
                {
                    eligibleActionIds.Add(candidateId);
                }
            }

            if (eligibleActionIds.Count == 0 || random.NextDouble() >= learnChance)
            {
                validationError = null;
                return true;
            }

            var selectedActionIds = new List<string>(2);
            SelectAndRemove(eligibleActionIds, random, selectedActionIds);
            if (eligibleActionIds.Count > 0
                && bonusLearnChance > 0d
                && random.NextDouble() < bonusLearnChance)
            {
                SelectAndRemove(eligibleActionIds, random, selectedActionIds);
            }

            actionIds = selectedActionIds.AsReadOnly();
            validationError = null;
            return true;
        }

        private static void SelectAndRemove(
            List<string> eligibleActionIds,
            Random random,
            ICollection<string> selectedActionIds)
        {
            int selectedIndex = random.Next(eligibleActionIds.Count);
            selectedActionIds.Add(eligibleActionIds[selectedIndex]);
            eligibleActionIds.RemoveAt(selectedIndex);
        }

        private static CompatibleWeaponTypes GetCompatibilityFlag(
            AdventureWeaponType weaponType)
        {
            switch (weaponType)
            {
                case AdventureWeaponType.Greatsword:
                    return CompatibleWeaponTypes.Greatsword;
                case AdventureWeaponType.SwordAndShield:
                    return CompatibleWeaponTypes.SwordAndShield;
                case AdventureWeaponType.GlaiveAndShield:
                    return CompatibleWeaponTypes.GlaiveAndShield;
                default:
                    throw new ArgumentOutOfRangeException(nameof(weaponType));
            }
        }
    }
}
