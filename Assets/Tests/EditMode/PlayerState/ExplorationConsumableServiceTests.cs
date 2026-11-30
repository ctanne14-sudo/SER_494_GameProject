using NUnit.Framework;

namespace SER494.Gameplay.PlayerState.Tests
{
    [Category("PlayerState")]
    public sealed class ExplorationConsumableServiceTests
    {
        [Test]
        public void TryUse_FullHealingPotion_ConsumesOneAndRestoresMaximumHealth()
        {
            var state = new PlayerState(100, 0, 80);
            state.TakeDamage(75);
            state.Inventory.Add(ExplorationConsumableService.FullHealingPotionId, 2);

            bool used = ExplorationConsumableService.TryUse(
                state,
                ExplorationConsumableService.FullHealingPotionId,
                out ExplorationConsumableFailure failure);

            Assert.That(used, Is.True);
            Assert.That(failure, Is.EqualTo(ExplorationConsumableFailure.None));
            Assert.That(state.CurrentHealth, Is.EqualTo(100));
            Assert.That(
                state.Inventory.GetCount(ExplorationConsumableService.FullHealingPotionId),
                Is.EqualTo(1));
        }

        [Test]
        public void TryUse_FullStaminaTonic_ConsumesOneAndRestoresMaximumStamina()
        {
            var state = new PlayerState(100, 0, 80);
            state.SetCurrentCombatStamina(5);
            state.Inventory.Add(ExplorationConsumableService.FullStaminaTonicId, 1);

            bool used = ExplorationConsumableService.TryUse(
                state,
                ExplorationConsumableService.FullStaminaTonicId,
                out ExplorationConsumableFailure failure);

            Assert.That(used, Is.True);
            Assert.That(failure, Is.EqualTo(ExplorationConsumableFailure.None));
            Assert.That(state.CurrentCombatStamina, Is.EqualTo(80));
            Assert.That(
                state.Inventory.GetCount(ExplorationConsumableService.FullStaminaTonicId),
                Is.Zero);
        }

        [Test]
        public void TryUse_WhenResourceIsAlreadyFull_DoesNotConsumeItem()
        {
            var state = new PlayerState(100, 0, 80);
            state.Inventory.Add(ExplorationConsumableService.FullHealingPotionId, 1);

            bool used = ExplorationConsumableService.TryUse(
                state,
                ExplorationConsumableService.FullHealingPotionId,
                out ExplorationConsumableFailure failure);

            Assert.That(used, Is.False);
            Assert.That(
                failure,
                Is.EqualTo(ExplorationConsumableFailure.ResourceAlreadyFull));
            Assert.That(
                state.Inventory.GetCount(ExplorationConsumableService.FullHealingPotionId),
                Is.EqualTo(1));
        }
    }
}
