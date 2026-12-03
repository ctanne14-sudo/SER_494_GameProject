using System;

namespace SER494.Gameplay.PlayerState
{
    public enum ExplorationConsumableFailure
    {
        None,
        UnsupportedItem,
        ItemUnavailable,
        ResourceAlreadyFull
    }

    public static class ExplorationConsumableService
    {
        public const string FullHealingPotionId = "full-healing-potion";
        public const string FullStaminaTonicId = "full-stamina-tonic";

        public static bool IsSupported(string itemId)
        {
            return string.Equals(itemId, FullHealingPotionId, StringComparison.Ordinal)
                || string.Equals(itemId, FullStaminaTonicId, StringComparison.Ordinal);
        }

        public static bool TryUse(
            PlayerState playerState,
            string itemId,
            out ExplorationConsumableFailure failure)
        {
            if (playerState == null)
            {
                throw new ArgumentNullException(nameof(playerState));
            }

            bool restoresHealth = string.Equals(
                itemId,
                FullHealingPotionId,
                StringComparison.Ordinal);
            bool restoresStamina = string.Equals(
                itemId,
                FullStaminaTonicId,
                StringComparison.Ordinal);
            if (!restoresHealth && !restoresStamina)
            {
                failure = ExplorationConsumableFailure.UnsupportedItem;
                return false;
            }

            if (playerState.Inventory.GetCount(itemId) <= 0)
            {
                failure = ExplorationConsumableFailure.ItemUnavailable;
                return false;
            }

            if ((restoresHealth && playerState.CurrentHealth >= playerState.MaximumHealth)
                || (restoresStamina
                    && playerState.CurrentCombatStamina >= playerState.MaximumCombatStamina))
            {
                failure = ExplorationConsumableFailure.ResourceAlreadyFull;
                return false;
            }

            if (!playerState.Inventory.TryConsume(itemId, 1))
            {
                failure = ExplorationConsumableFailure.ItemUnavailable;
                return false;
            }

            if (restoresHealth)
            {
                playerState.RestoreHealthToMaximum();
            }
            else
            {
                playerState.RestoreCombatStaminaToMaximum();
            }

            failure = ExplorationConsumableFailure.None;
            return true;
        }
    }
}
