using NUnit.Framework;
using SER494.Gameplay.Combat;
using SER494.Gameplay.Combat.Authoring.SoloCombo;
using SER494.Gameplay.Combat.Damage;
using SER494.Gameplay.Combat.SoloCombo;
using UnityEditor;

namespace SER494.Gameplay.CombatIntegration.Tests
{
    [Category("CombatIntegration")]
    [Category("AuthoredContent")]
    public sealed class DragonEncounterAssetTests
    {
        private const string AssetPath =
            "Assets/GameData/Resources/SoloCombo/Encounters/DragonEncounter.asset";

        [Test]
        public void DragonEncounter_MatchesBossStatsRewardsAndFourRoundCycle()
        {
            SoloComboEncounterDefinition definition = LoadDefinition();

            Assert.That(definition.EncounterId, Is.EqualTo("encounter.dragon"));
            Assert.That(definition.EnemyDisplayName, Is.EqualTo("Dragon"));
            Assert.That(definition.EnemyStats.MaxHealth, Is.EqualTo(250));
            Assert.That(definition.EnemyStats.Attack, Is.EqualTo(60));
            Assert.That(definition.EnemyStats.Defense, Is.EqualTo(30));
            Assert.That(definition.Rewards.Gold, Is.EqualTo(500));
            Assert.That(definition.Rewards.MaterialRollCount, Is.Zero);

            var player = new CombatantState(
                "Player",
                new CombatantStats(500, 30, 100, 50, 20));
            var enemy = new CombatantState("Dragon", definition.EnemyStats);
            AssertSequence(definition, player, enemy, 1, 7, 4, 1);
            AssertSequence(definition, player, enemy, 2, 2, 6, 3);
            AssertSequence(definition, player, enemy, 3, 1, 7, 5);
            AssertSequence(definition, player, enemy, 4, 2, 8, 6);
        }

        [Test]
        public void DragonEncounter_AuthorsStaggerClashArmorAndDamageBuff()
        {
            SoloComboEncounterDefinition definition = LoadDefinition();
            var player = new CombatantState(
                "Player",
                new CombatantStats(500, 30, 100, 50, 20));
            var enemy = new CombatantState("Dragon", definition.EnemyStats);

            EnemyActionSequence round1 = definition.EnemyBehavior.SelectSequence(
                player, enemy, null, 0d);
            EnemyActionDefinition action7 = round1.Actions[0];
            EnemyActionDefinition action1 = round1.Actions[2];
            Assert.That(action1.ActiveWindows, Has.Count.EqualTo(1));
            Assert.That(action1.ActiveWindows[0].StartOffset, Is.EqualTo(1));
            Assert.That(action1.ActiveWindows[0].EndOffset, Is.EqualTo(10));
            Assert.That(action1.ActiveWindows[0].SuperArmorLevel, Is.EqualTo(5));
            Assert.That(action7.ResolutionEvents[0].StatusEffect.Duration, Is.EqualTo(50));
            Assert.That(action7.ResolutionEvents[0].StatusEffect.Modifier.Amount,
                Is.EqualTo(0.2d).Within(0.0001d));

            EnemyActionSequence round2 = definition.EnemyBehavior.SelectSequence(
                player, enemy, round1.SequenceId, 0d);
            EnemyActionDefinition action2 = round2.Actions[0];
            Assert.That(action2.ActiveWindows[0].StartOffset, Is.EqualTo(4));
            Assert.That(action2.ActiveWindows[0].EndOffset, Is.EqualTo(5));
            Assert.That(action2.ActiveWindows[0].SuperArmorLevel, Is.EqualTo(3));
            Assert.That(action2.ResolutionEvents[0].OnHitDisruption.Duration, Is.EqualTo(2));

            definition.EnemyBehavior.SelectSequence(player, enemy, round2.SequenceId, 0d);
            EnemyActionSequence round4 = definition.EnemyBehavior.SelectSequence(
                player, enemy, null, 0d);
            Assert.That(round4.Actions[1].ResolutionEvents[0].DamageEffect.Components[0].Type,
                Is.EqualTo(DamageType.Slashing));

            // Cycle once more to reach Round 3 and inspect the clash action.
            EnemyActionSequence nextRound1 = definition.EnemyBehavior.SelectSequence(
                player, enemy, null, 0d);
            definition.EnemyBehavior.SelectSequence(player, enemy, nextRound1.SequenceId, 0d);
            EnemyActionSequence round3 = definition.EnemyBehavior.SelectSequence(
                player, enemy, null, 0d);
            EnemyActionDefinition action5 = round3.Actions[2];
            Assert.That(action5.ResolutionEvents[1].Clash, Is.Not.Null);
            Assert.That(action5.ResolutionEvents[1].Clash.DamageReduction,
                Is.EqualTo(0.7d).Within(0.0001d));
            Assert.That(action5.ResolutionEvents[1].Clash.SuperArmorLevel, Is.EqualTo(5));
        }

        private static SoloComboEncounterDefinition LoadDefinition()
        {
            SoloComboEncounterDefinitionAsset asset =
                AssetDatabase.LoadAssetAtPath<SoloComboEncounterDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.TryCreateDefinition(
                out SoloComboEncounterDefinition definition,
                out string error), Is.True, error);
            return definition;
        }

        private static void AssertSequence(
            SoloComboEncounterDefinition definition,
            CombatantState player,
            CombatantState enemy,
            int round,
            params int[] expectedActions)
        {
            EnemyActionSequence sequence = definition.EnemyBehavior.SelectSequence(
                player, enemy, null, 0d);
            Assert.That(sequence.SequenceId, Is.EqualTo($"enemy.dragon.round-{round}"));
            Assert.That(sequence.Actions, Has.Count.EqualTo(expectedActions.Length));
            for (int index = 0; index < expectedActions.Length; index++)
            {
                Assert.That(sequence.Actions[index].ActionId,
                    Is.EqualTo($"enemy.dragon.action-{expectedActions[index]}"));
            }
        }
    }
}
