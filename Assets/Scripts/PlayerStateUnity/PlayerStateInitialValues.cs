using System;
using UnityEngine;

namespace SER494.Gameplay.PlayerState.Unity
{
    [Serializable]
    public sealed class PlayerStateInitialValues
    {
        public const string InitialWeaponId = "weapon.greatsword.rusted-iron-sword";
        public const string InitialSwordAndShieldId = "weapon.sword-and-shield";
        public const string InitialGlaiveAndShieldId = "weapon.glaive-and-shield";
        public const string HeadArmorSlotId = "armor.head";
        public const string UpperBodyArmorSlotId = "armor.upper-body";
        public const string LowerBodyArmorSlotId = "armor.lower-body";
        public const string LinenHeadpieceId = "armor.linen-headpiece";
        public const string LinenShirtId = "armor.linen-shirt";
        public const string LinenHoseId = "armor.linen-hose";
        public const string HealingPotionId = "healing-potion";
        public const string GreaterHealingPotionId = "greater-healing-potion";
        public const string VitalityTonicId = "vitality-tonic";
        public const string FullHealingPotionId =
            ExplorationConsumableService.FullHealingPotionId;
        public const string FullStaminaTonicId =
            ExplorationConsumableService.FullStaminaTonicId;

        private static readonly string[] InitialGreatswordActionIds =
        {
            "greatsword.opening.sweeping-slash",
            "greatsword.opening.draw-slash",
            "greatsword.opening.vertical-slash",
            "greatsword.main.charged-slash",
            "greatsword.main.clash-slash",
            "greatsword.main.rising-strong-strike",
            "greatsword.closing.empowered-sheathe",
            "greatsword.closing.sidestep-sheathe",
            "greatsword.closing.double-sweep",
            "greatsword.linked.shoulder-tackle",
            "greatsword.linked.guarding-charge",
            "greatsword.linked.vertical-slash"
        };

        private static readonly string[] InitialCommonActionIds =
        {
            "common.opening.prepare",
            "common.main.use-healing-potion",
            "common.closing.breather-1",
            "common.linked.use-vitality-tonic"
        };

        private static readonly string[] InitialSwordAndShieldActionIds =
        {
            "sword-and-shield.opening.horizontal-slash",
            "sword-and-shield.opening.advancing-slash",
            "sword-and-shield.opening.restraining-slash",
            "sword-and-shield.main.sword-shield-combo",
            "sword-and-shield.main.rising-slash",
            "sword-and-shield.main.precision-slash",
            "sword-and-shield.closing.spinning-uppercut",
            "sword-and-shield.closing.aerial-shield-bash",
            "sword-and-shield.closing.fourfold-turning-slash",
            "sword-and-shield.linked.rising-slash",
            "sword-and-shield.linked.shield-bash",
            "sword-and-shield.linked.precision-counter"
        };

        private static readonly string[] InitialGlaiveAndShieldActionIds =
        {
            "glaive-and-shield.opening.leaping-slash",
            "glaive-and-shield.opening.bash",
            "glaive-and-shield.opening.guarded-thrust",
            "glaive-and-shield.main.diagonal-slash",
            "glaive-and-shield.main.flying-round-slash",
            "glaive-and-shield.main.guarded-chain-slash",
            "glaive-and-shield.closing.turning-back-thrust",
            "glaive-and-shield.closing.empowered-double-slash",
            "glaive-and-shield.closing.evasive-slash",
            "glaive-and-shield.linked.double-slash",
            "glaive-and-shield.linked.bash",
            "glaive-and-shield.linked.counter-thrust"
        };

        [SerializeField, Min(1)]
        private int maximumHealth = 500;

        [SerializeField, Min(0)]
        private int maximumMana = 30;

        [SerializeField, Min(0)]
        private int maximumCombatStamina = 100;

        [SerializeField, Min(0)]
        private int baseStaminaRecoveryPerRound = 10;

        [SerializeField, Min(1)]
        private int initiallyUnlockedLoadoutSlots = 1;

        public PlayerStateInitialValues()
        {
        }

        public PlayerStateInitialValues(
            int maximumHealth,
            int maximumMana,
            int maximumCombatStamina,
            int initiallyUnlockedLoadoutSlots = 1,
            int baseStaminaRecoveryPerRound = 10)
        {
            this.maximumHealth = maximumHealth;
            this.maximumMana = maximumMana;
            this.maximumCombatStamina = maximumCombatStamina;
            this.initiallyUnlockedLoadoutSlots = initiallyUnlockedLoadoutSlots;
            this.baseStaminaRecoveryPerRound = baseStaminaRecoveryPerRound;
        }

        public int MaximumHealth => maximumHealth;

        public int MaximumMana => maximumMana;

        public int MaximumCombatStamina => maximumCombatStamina;

        public int InitiallyUnlockedLoadoutSlots => initiallyUnlockedLoadoutSlots;

        public int BaseStaminaRecoveryPerRound => baseStaminaRecoveryPerRound;

        public PlayerState CreateState()
        {
            return CreateState(AdventureWeaponType.Greatsword);
        }

        public PlayerState CreateState(AdventureWeaponType weaponType)
        {
            return CreateState(weaponType, 0, 0, 0, 0);
        }

        public PlayerState CreateState(
            AdventureWeaponType weaponType,
            int maximumHealthBonus,
            int maximumCombatStaminaBonus,
            int attackBonus,
            int defenseBonus)
        {
            var state = new PlayerState(
                checked(maximumHealth + maximumHealthBonus),
                maximumMana,
                checked(maximumCombatStamina + maximumCombatStaminaBonus),
                initiallyUnlockedLoadoutSlots,
                baseStaminaRecoveryPerRound,
                attackBonus,
                defenseBonus);

            state.SetAdventureWeaponType(weaponType);
            ApplyStartingEquipment(state, weaponType);
            ApplyStartingInventory(state);
            ApplyStartingActions(state, weaponType);
            return state;
        }

        private static void ApplyStartingEquipment(
            PlayerState state,
            AdventureWeaponType weaponType)
        {
            string weaponId = GetInitialWeaponId(weaponType);
            state.Equipment.Grant(EquipmentCategory.Weapon, weaponId);
            state.Equipment.EquipWeapon(weaponId);

            state.Equipment.Grant(EquipmentCategory.Armor, LinenHeadpieceId);
            state.Equipment.Grant(EquipmentCategory.Armor, LinenShirtId);
            state.Equipment.Grant(EquipmentCategory.Armor, LinenHoseId);
            state.Equipment.EquipArmor(HeadArmorSlotId, LinenHeadpieceId);
            state.Equipment.EquipArmor(UpperBodyArmorSlotId, LinenShirtId);
            state.Equipment.EquipArmor(LowerBodyArmorSlotId, LinenHoseId);
        }

        private static void ApplyStartingInventory(PlayerState state)
        {
            state.Inventory.Add(HealingPotionId, 3);
            state.Inventory.Add(GreaterHealingPotionId, 1);
            state.Inventory.Add(VitalityTonicId, 3);
        }

        private static void ApplyStartingActions(
            PlayerState state,
            AdventureWeaponType weaponType)
        {
            switch (weaponType)
            {
                case AdventureWeaponType.Greatsword:
                    LearnAll(state, InitialGreatswordActionIds);
                    break;
                case AdventureWeaponType.SwordAndShield:
                    LearnAll(state, InitialSwordAndShieldActionIds);
                    break;
                case AdventureWeaponType.GlaiveAndShield:
                    LearnAll(state, InitialGlaiveAndShieldActionIds);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(weaponType));
            }

            LearnAll(state, InitialCommonActionIds);
        }

        private static string GetInitialWeaponId(AdventureWeaponType weaponType)
        {
            switch (weaponType)
            {
                case AdventureWeaponType.Greatsword:
                    return InitialWeaponId;
                case AdventureWeaponType.SwordAndShield:
                    return InitialSwordAndShieldId;
                case AdventureWeaponType.GlaiveAndShield:
                    return InitialGlaiveAndShieldId;
                default:
                    throw new ArgumentOutOfRangeException(nameof(weaponType));
            }
        }

        private static void LearnAll(PlayerState state, string[] actionIds)
        {
            for (int index = 0; index < actionIds.Length; index++)
            {
                state.ActionLibrary.Learn(actionIds[index]);
            }
        }
    }
}
