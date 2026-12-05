using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SER494.Gameplay.Combat.Authoring.SoloCombo;
using SER494.Gameplay.Combat.SoloCombo;
using SER494.Gameplay.Combat.Weapons;
using SER494.Gameplay.CombatIntegration.Unity;
using SER494.Gameplay.PlayerState;
using PersistentPlayerState = SER494.Gameplay.PlayerState.PlayerState;

namespace SER494.Gameplay.CombatIntegration.Tests
{
    [Category("CombatIntegration")]
    [Category("PlayerState")]
    public sealed class ActionLearningRewardRollerTests
    {
        [Test]
        public void DefaultRoll_AlwaysLearnsOneEligibleAction()
        {
            ComboActionCatalogAsset catalog = LoadCatalog(out IReadOnlyList<ComboActionDefinition> definitions);
            string eligible = FindAction(definitions, CompatibleWeaponTypes.Greatsword);
            PersistentPlayerState state = CreateStateOwningAllExcept(
                definitions, AdventureWeaponType.Greatsword, eligible);

            bool rolled = ActionLearningRewardRoller.TryRoll(
                state, catalog, new FixedRewardRandom(0.99d),
                out string actionId, out string error);

            Assert.That(rolled, Is.True, error);
            Assert.That(actionId, Is.EqualTo(eligible));
        }

        [Test]
        public void Roll_FiltersOutActionsFromOtherWeaponTypes()
        {
            ComboActionCatalogAsset catalog = LoadCatalog(out IReadOnlyList<ComboActionDefinition> definitions);
            string greatsword = FindAction(definitions, CompatibleWeaponTypes.Greatsword);
            string swordAndShield = FindAction(definitions, CompatibleWeaponTypes.SwordAndShield);
            PersistentPlayerState state = CreateStateOwningAllExcept(
                definitions, AdventureWeaponType.Greatsword, greatsword, swordAndShield);

            ActionLearningRewardRoller.TryRoll(
                state, catalog, new FixedRewardRandom(0d),
                out string actionId, out string error);

            Assert.That(error, Is.Null);
            Assert.That(actionId, Is.EqualTo(greatsword));
        }

        [Test]
        public void CrystalPendantBonus_CanLearnSecondDistinctEligibleAction()
        {
            ComboActionCatalogAsset catalog = LoadCatalog(out IReadOnlyList<ComboActionDefinition> definitions);
            string common = FindAction(definitions, CompatibleWeaponTypes.All);
            string weapon = FindAction(definitions, CompatibleWeaponTypes.Greatsword);
            PersistentPlayerState state = CreateStateOwningAllExcept(
                definitions, AdventureWeaponType.Greatsword, common, weapon);

            bool rolled = ActionLearningRewardRoller.TryRollRewards(
                state, catalog, new FixedRewardRandom(0d), 1d,
                ActionLearningRewardRoller.CrystalPendantBonusChance,
                out IReadOnlyList<string> actionIds, out string error);

            Assert.That(rolled, Is.True, error);
            Assert.That(actionIds, Has.Count.EqualTo(2));
            CollectionAssert.AreEquivalent(new[] { common, weapon }, actionIds);
        }

        [Test]
        public void CrystalPendantBonus_FailedBonusRollLearnsOnlyBaseAction()
        {
            ComboActionCatalogAsset catalog = LoadCatalog(out IReadOnlyList<ComboActionDefinition> definitions);
            string common = FindAction(definitions, CompatibleWeaponTypes.All);
            string weapon = FindAction(definitions, CompatibleWeaponTypes.Greatsword);
            PersistentPlayerState state = CreateStateOwningAllExcept(
                definitions, AdventureWeaponType.Greatsword, common, weapon);

            ActionLearningRewardRoller.TryRollRewards(
                state, catalog, new FixedRewardRandom(0.99d), 1d,
                ActionLearningRewardRoller.CrystalPendantBonusChance,
                out IReadOnlyList<string> actionIds, out string error);

            Assert.That(error, Is.Null);
            Assert.That(actionIds, Has.Count.EqualTo(1));
        }

        [Test]
        public void AllEligibleActionsLearned_ProducesNoActionReward()
        {
            ComboActionCatalogAsset catalog = LoadCatalog(out IReadOnlyList<ComboActionDefinition> definitions);
            PersistentPlayerState state = CreateStateOwningAllExcept(
                definitions, AdventureWeaponType.Greatsword);

            bool rolled = ActionLearningRewardRoller.TryRoll(
                state, catalog, new FixedRewardRandom(0d),
                out string actionId, out string error);

            Assert.That(rolled, Is.True, error);
            Assert.That(actionId, Is.Null);
        }

        private static ComboActionCatalogAsset LoadCatalog(
            out IReadOnlyList<ComboActionDefinition> definitions)
        {
            ComboActionCatalogAsset catalog = ComboActionCatalogAsset.LoadDefault();
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryCreateAllDefinitions(out definitions, out string error),
                Is.True, error);
            return catalog;
        }

        private static string FindAction(
            IEnumerable<ComboActionDefinition> definitions,
            CompatibleWeaponTypes compatibleWeaponTypes)
        {
            return definitions.First(definition =>
                definition.CompatibleWeaponTypes == compatibleWeaponTypes).ActionId;
        }

        private static PersistentPlayerState CreateStateOwningAllExcept(
            IReadOnlyList<ComboActionDefinition> definitions,
            AdventureWeaponType weaponType,
            params string[] excludedActionIds)
        {
            var excluded = new HashSet<string>(excludedActionIds, StringComparer.Ordinal);
            var state = new PersistentPlayerState(100, 30, 80);
            state.SetAdventureWeaponType(weaponType);
            for (int index = 0; index < definitions.Count; index++)
            {
                if (!excluded.Contains(definitions[index].ActionId))
                {
                    state.ActionLibrary.Learn(definitions[index].ActionId);
                }
            }

            return state;
        }

        private sealed class FixedRewardRandom : Random
        {
            private readonly double _roll;

            public FixedRewardRandom(double roll) { _roll = roll; }

            public override double NextDouble() => _roll;

            public override int Next(int maxValue) => 0;
        }
    }
}
