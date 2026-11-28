using System;

namespace SER494.Gameplay.PlayerState
{
    public enum AdventureWeaponType
    {
        Greatsword = 0,
        SwordAndShield = 1,
        GlaiveAndShield = 2
    }

    public static class AdventureWeaponRules
    {
        public static bool SupportsEquipmentId(
            AdventureWeaponType weaponType,
            string equipmentId)
        {
            if (string.IsNullOrWhiteSpace(equipmentId))
            {
                return false;
            }

            switch (weaponType)
            {
                case AdventureWeaponType.Greatsword:
                    return equipmentId.StartsWith(
                        "weapon.greatsword.",
                        StringComparison.Ordinal);
                case AdventureWeaponType.SwordAndShield:
                    return string.Equals(
                            equipmentId,
                            "weapon.sword-and-shield",
                            StringComparison.Ordinal)
                        || equipmentId.StartsWith(
                            "weapon.sword-and-shield.",
                            StringComparison.Ordinal);
                case AdventureWeaponType.GlaiveAndShield:
                    return string.Equals(
                            equipmentId,
                            "weapon.glaive-and-shield",
                            StringComparison.Ordinal)
                        || equipmentId.StartsWith(
                            "weapon.glaive-and-shield.",
                            StringComparison.Ordinal);
                default:
                    throw new ArgumentOutOfRangeException(nameof(weaponType));
            }
        }

        public static AdventureWeaponType InferFromEquipmentId(string equipmentId)
        {
            if (SupportsEquipmentId(AdventureWeaponType.SwordAndShield, equipmentId))
            {
                return AdventureWeaponType.SwordAndShield;
            }

            if (SupportsEquipmentId(AdventureWeaponType.GlaiveAndShield, equipmentId))
            {
                return AdventureWeaponType.GlaiveAndShield;
            }

            return AdventureWeaponType.Greatsword;
        }
    }

    public sealed class PlayerState
    {
        public PlayerState(
            int maximumHealth,
            int maximumMana,
            int maximumCombatStamina,
            int initiallyUnlockedLoadoutSlots = 1,
            int baseStaminaRecoveryPerRound = 10,
            int permanentAttackBonus = 0,
            int permanentDefenseBonus = 0)
        {
            BaseMaximumHealth = RequirePositive(maximumHealth, nameof(maximumHealth));
            MaximumMana = RequireNonNegative(maximumMana, nameof(maximumMana));
            BaseMaximumCombatStamina = RequireNonNegative(
                maximumCombatStamina,
                nameof(maximumCombatStamina));
            BaseStaminaRecoveryPerRound = RequireNonNegative(
                baseStaminaRecoveryPerRound,
                nameof(baseStaminaRecoveryPerRound));
            PermanentAttackBonus = RequireNonNegative(
                permanentAttackBonus,
                nameof(permanentAttackBonus));
            PermanentDefenseBonus = RequireNonNegative(
                permanentDefenseBonus,
                nameof(permanentDefenseBonus));
            CurrentHealth = MaximumHealth;
            CurrentMana = MaximumMana;
            CurrentCombatStamina = MaximumCombatStamina;

            Inventory = new PlayerInventoryState();
            Currencies = new PlayerCurrencyState();
            Equipment = new PlayerEquipmentState();
            ActionLibrary = new PlayerActionLibraryState();
            ComboLoadouts = new PlayerComboLoadoutCollection(initiallyUnlockedLoadoutSlots);
            AdventureWeaponType = AdventureWeaponType.Greatsword;
        }

        public int CurrentHealth { get; private set; }

        public int BaseMaximumHealth { get; private set; }

        public int EquipmentMaximumHealthBonus { get; private set; }

        public int MaximumHealth => checked(BaseMaximumHealth + EquipmentMaximumHealthBonus);

        public int CurrentMana { get; private set; }

        public int MaximumMana { get; }

        public int BaseMaximumCombatStamina { get; }

        public int EquipmentMaximumCombatStaminaBonus { get; private set; }

        public int MaximumCombatStamina => checked(
            BaseMaximumCombatStamina + EquipmentMaximumCombatStaminaBonus);

        // Combat Stamina persists between battles. Save points restore it to its
        // maximum, while a new battle starts from this current value.
        public int CurrentCombatStamina { get; private set; }

        // Persistent base value. Equipment and battle statuses can modify the
        // actual recovery used by an individual battle without mutating this value.
        public int BaseStaminaRecoveryPerRound { get; }

        // These values are captured when an Adventure begins. They remain part of
        // that run even if the global permanent profile changes later.
        public int PermanentAttackBonus { get; }

        public int PermanentDefenseBonus { get; }

        public PlayerInventoryState Inventory { get; }

        public PlayerCurrencyState Currencies { get; }

        public PlayerEquipmentState Equipment { get; }

        public PlayerActionLibraryState ActionLibrary { get; }

        public PlayerComboLoadoutCollection ComboLoadouts { get; }

        public AdventureWeaponType AdventureWeaponType { get; private set; }

        public void SetAdventureWeaponType(AdventureWeaponType weaponType)
        {
            if (!Enum.IsDefined(typeof(AdventureWeaponType), weaponType))
            {
                throw new ArgumentOutOfRangeException(nameof(weaponType));
            }

            AdventureWeaponType = weaponType;
        }

        public void SetCurrentHealth(int value)
        {
            CurrentHealth = Clamp(value, 0, MaximumHealth);
        }

        public void TakeDamage(int amount)
        {
            RequireNonNegative(amount, nameof(amount));
            SetCurrentHealth(CurrentHealth - amount);
        }

        public void RestoreHealth(int amount)
        {
            RequireNonNegative(amount, nameof(amount));
            SetCurrentHealth(CurrentHealth + amount);
        }

        public void RestoreHealthToMaximum()
        {
            CurrentHealth = MaximumHealth;
        }

        public void IncreaseMaximumHealth(int amount)
        {
            BaseMaximumHealth = checked(
                BaseMaximumHealth + RequirePositive(amount, nameof(amount)));
        }

        public void SetEquipmentMaximumHealthBonus(int amount)
        {
            EquipmentMaximumHealthBonus = RequireNonNegative(amount, nameof(amount));
            CurrentHealth = Clamp(CurrentHealth, 0, MaximumHealth);
        }

        public void SetCurrentMana(int value)
        {
            CurrentMana = Clamp(value, 0, MaximumMana);
        }

        public bool TrySpendMana(int amount)
        {
            RequireNonNegative(amount, nameof(amount));
            if (CurrentMana < amount)
            {
                return false;
            }

            CurrentMana -= amount;
            return true;
        }

        public void RestoreMana(int amount)
        {
            RequireNonNegative(amount, nameof(amount));
            SetCurrentMana(CurrentMana + amount);
        }

        public void RestoreManaToMaximum()
        {
            CurrentMana = MaximumMana;
        }

        public void SetCurrentCombatStamina(int value)
        {
            CurrentCombatStamina = Clamp(value, 0, MaximumCombatStamina);
        }

        public void RestoreCombatStamina(int amount)
        {
            RequireNonNegative(amount, nameof(amount));
            SetCurrentCombatStamina(CurrentCombatStamina + amount);
        }

        public void RestoreCombatStaminaToMaximum()
        {
            CurrentCombatStamina = MaximumCombatStamina;
        }

        public void SetEquipmentMaximumCombatStaminaBonus(int amount)
        {
            EquipmentMaximumCombatStaminaBonus = RequireNonNegative(
                amount,
                nameof(amount));
            CurrentCombatStamina = Clamp(CurrentCombatStamina, 0, MaximumCombatStamina);
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            return value < minimum ? minimum : value > maximum ? maximum : value;
        }

        private static int RequirePositive(int value, string parameterName)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Value must be greater than zero.");
            }

            return value;
        }

        private static int RequireNonNegative(int value, string parameterName)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Value cannot be negative.");
            }

            return value;
        }
    }
}
