using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using SER494.Gameplay.Combat.Damage;

namespace SER494.Gameplay.Combat.SoloCombo
{
    public enum BattleComboActionSlot
    {
        Opening,
        Main,
        Closing,
        Linked
    }

    public enum BattleComboReconfigurationFailure
    {
        None,
        BattleEnded,
        TimelineResolving,
        ComboIndexOutOfRange,
        NoChargesRemaining,
        ReplacementActionMissing,
        SlotIsEmpty,
        NoChange,
        InvalidCombo,
        InvalidLoadout
    }

    public static class BattleComboReconfigurationRules
    {
        public const int BaseCharges = 1;
        public const int MithrilRingBonusCharges = 2;
    }

    public sealed class SoloComboEquipmentEffectConfiguration
    {
        public static readonly SoloComboEquipmentEffectConfiguration None =
            new SoloComboEquipmentEffectConfiguration();

        public SoloComboEquipmentEffectConfiguration(
            bool disableEnemyGuardDuringFirstRound = false,
            bool applyBrassRingDefenseCurve = false,
            bool healFromFirstPlayerDamageEachRound = false,
            bool nullifyPeriodicIncomingBluntDamage = false,
            bool preserveActivatedBattleItems = false,
            bool trackDamageResolutionsForMaterialRewards = false,
            bool applyThornBracerRoundEndHealth = false)
        {
            DisableEnemyGuardDuringFirstRound = disableEnemyGuardDuringFirstRound;
            ApplyBrassRingDefenseCurve = applyBrassRingDefenseCurve;
            HealFromFirstPlayerDamageEachRound = healFromFirstPlayerDamageEachRound;
            NullifyPeriodicIncomingBluntDamage = nullifyPeriodicIncomingBluntDamage;
            PreserveActivatedBattleItems = preserveActivatedBattleItems;
            TrackDamageResolutionsForMaterialRewards =
                trackDamageResolutionsForMaterialRewards;
            ApplyThornBracerRoundEndHealth = applyThornBracerRoundEndHealth;
        }

        public bool DisableEnemyGuardDuringFirstRound { get; }

        public bool ApplyBrassRingDefenseCurve { get; }

        public bool HealFromFirstPlayerDamageEachRound { get; }

        public bool NullifyPeriodicIncomingBluntDamage { get; }

        public bool PreserveActivatedBattleItems { get; }

        public bool TrackDamageResolutionsForMaterialRewards { get; }

        public bool ApplyThornBracerRoundEndHealth { get; }
    }

    internal sealed class SoloComboEquipmentEffectState
    {
        private const double ItemPreservationChance = 0.35d;
        private const double FirstDamageHealingFraction = 0.20d;
        private readonly SoloComboEquipmentEffectConfiguration _configuration;
        private readonly Random _random;
        private bool _firstPlayerDamageHealingUsed;
        private bool _slimeProtectionCharged;

        public SoloComboEquipmentEffectState(
            SoloComboEquipmentEffectConfiguration configuration,
            Random random)
        {
            _configuration = configuration
                ?? SoloComboEquipmentEffectConfiguration.None;
            _random = random ?? new Random();
            CurrentRound = 1;
            _slimeProtectionCharged =
                _configuration.NullifyPeriodicIncomingBluntDamage;
        }

        public int CurrentRound { get; private set; }

        public int DamageResolutionCount { get; private set; }

        public bool TracksDamageResolutionsForMaterialRewards =>
            _configuration.TrackDamageResolutionsForMaterialRewards;

        public bool DisablesEnemyGuard =>
            _configuration.DisableEnemyGuardDuringFirstRound
            && CurrentRound == 1;

        public double PlayerDefenseModifier
        {
            get
            {
                if (!_configuration.ApplyBrassRingDefenseCurve)
                {
                    return 0d;
                }

                if (CurrentRound <= 2)
                {
                    return 0.25d;
                }

                return CurrentRound <= 4 ? 0.05d : -0.15d;
            }
        }

        public bool HasThornBracer =>
            _configuration.ApplyThornBracerRoundEndHealth;

        public void CountDamageResolution()
        {
            DamageResolutionCount = checked(DamageResolutionCount + 1);
        }

        public bool TryNullifyIncomingBluntDamage(
            DamageEffectDefinition effect,
            DamageAvoidanceResult avoidance,
            int damage)
        {
            if (!_slimeProtectionCharged
                || avoidance != DamageAvoidanceResult.None
                || damage <= 0
                || !ContainsDamageType(effect, DamageType.Blunt))
            {
                return false;
            }

            _slimeProtectionCharged = false;
            return true;
        }

        public int GetFirstPlayerDamageHealing(int damage)
        {
            if (!_configuration.HealFromFirstPlayerDamageEachRound
                || _firstPlayerDamageHealingUsed
                || damage <= 0)
            {
                return 0;
            }

            _firstPlayerDamageHealingUsed = true;
            return checked((int)Math.Round(
                damage * FirstDamageHealingFraction,
                MidpointRounding.AwayFromZero));
        }

        public bool ShouldPreserveItem(string itemId)
        {
            return _configuration.PreserveActivatedBattleItems
                && IsSupportedBattleItem(itemId)
                && _random.NextDouble() < ItemPreservationChance;
        }

        public bool CompleteOngoingRound()
        {
            bool rechargedSlimeProtection = false;
            if (_configuration.NullifyPeriodicIncomingBluntDamage
                && CurrentRound % 2 == 0
                && !_slimeProtectionCharged)
            {
                _slimeProtectionCharged = true;
                rechargedSlimeProtection = true;
            }

            CurrentRound = checked(CurrentRound + 1);
            _firstPlayerDamageHealingUsed = false;
            return rechargedSlimeProtection;
        }

        private static bool ContainsDamageType(
            DamageEffectDefinition effect,
            DamageType type)
        {
            if (effect == null)
            {
                return false;
            }

            for (int index = 0; index < effect.Components.Count; index++)
            {
                if (effect.Components[index].Type == type)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSupportedBattleItem(string itemId)
        {
            return string.Equals(itemId, "healing-potion", StringComparison.Ordinal)
                || string.Equals(itemId, "greater-healing-potion", StringComparison.Ordinal)
                || string.Equals(itemId, "vitality-tonic", StringComparison.Ordinal);
        }
    }

    public enum SoloComboExecutionFailure
    {
        None,
        BattleEnded,
        ComboIndexOutOfRange,
        ComboOnCooldown,
        InsufficientMana,
        InsufficientStamina,
        InsufficientItems,
        WaitNotAvailable,
        RestNotAvailable,
        TimelineResolving
    }

    public enum SoloComboResolutionFailure
    {
        None,
        MissingItem
    }

    public enum DamageAvoidanceResult
    {
        None,
        Guarded,
        Evaded
    }

    public enum ActionDisruptionTrigger
    {
        None,
        OnHit,
        OnGuarded,
        OnEvaded
    }

    public readonly struct SoloComboActionResolution
    {
        public SoloComboActionResolution(
            TimelineActorSide side,
            string actionId,
            string displayName,
            int timeStep,
            int damageDealt,
            ActionResolutionEffect resolutionEffect,
            DamageAvoidanceResult damageAvoidance,
            DamageResolutionTag damageTags,
            string statusDisplayName,
            ActionStatusTarget statusTarget,
            bool statusApplied,
            double defensiveDamageReduction = 0d,
            ActionDisruptionDefinition appliedDisruption = null,
            ActionDisruptionResponse disruptionResponse = ActionDisruptionResponse.Continue,
            TimelineActorSide disruptedSide = TimelineActorSide.Player,
            int disruptedSequenceIndex = -1,
            ActionDisruptionDefinition attemptedDisruption = null,
            int superArmorLevel = 0,
            ActionDisruptionTrigger disruptionTrigger = ActionDisruptionTrigger.None,
            double clashDamageReduction = 0d,
            int healingDone = 0,
            SoloComboResolutionFailure resolutionFailure = SoloComboResolutionFailure.None,
            string failedRequirementDisplayName = null,
            string consumedItemDisplayName = null,
            int consumedItemAmount = 0,
            int staminaRestored = 0,
            string equipmentEffectMessage = null)
        {
            Side = side;
            ActionId = actionId ?? throw new ArgumentNullException(nameof(actionId));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            TimeStep = timeStep;
            DamageDealt = damageDealt;
            ResolutionEffect = resolutionEffect;
            DamageAvoidance = damageAvoidance;
            DamageTags = damageTags;
            StatusDisplayName = statusDisplayName;
            StatusTarget = statusTarget;
            StatusApplied = statusApplied;
            DefensiveDamageReduction = defensiveDamageReduction;
            AppliedDisruption = appliedDisruption;
            DisruptionResponse = disruptionResponse;
            DisruptedSide = disruptedSide;
            DisruptedSequenceIndex = disruptedSequenceIndex;
            AttemptedDisruption = attemptedDisruption;
            SuperArmorLevel = superArmorLevel;
            ClashDamageReduction = clashDamageReduction;
            DisruptionTrigger = Enum.IsDefined(
                typeof(ActionDisruptionTrigger),
                disruptionTrigger)
                    ? disruptionTrigger
                    : throw new ArgumentOutOfRangeException(nameof(disruptionTrigger));
            HealingDone = healingDone >= 0
                ? healingDone
                : throw new ArgumentOutOfRangeException(nameof(healingDone));
            ResolutionFailure = Enum.IsDefined(
                typeof(SoloComboResolutionFailure),
                resolutionFailure)
                    ? resolutionFailure
                    : throw new ArgumentOutOfRangeException(nameof(resolutionFailure));
            FailedRequirementDisplayName = failedRequirementDisplayName;
            ConsumedItemDisplayName = consumedItemDisplayName;
            ConsumedItemAmount = consumedItemAmount >= 0
                ? consumedItemAmount
                : throw new ArgumentOutOfRangeException(nameof(consumedItemAmount));
            StaminaRestored = staminaRestored >= 0
                ? staminaRestored
                : throw new ArgumentOutOfRangeException(nameof(staminaRestored));
            EquipmentEffectMessage = equipmentEffectMessage;
        }

        public TimelineActorSide Side { get; }

        public string ActionId { get; }

        public string DisplayName { get; }

        public int TimeStep { get; }

        public int DamageDealt { get; }

        public ActionResolutionEffect ResolutionEffect { get; }

        public DamageAvoidanceResult DamageAvoidance { get; }

        public DamageResolutionTag DamageTags { get; }

        public string StatusDisplayName { get; }

        public ActionStatusTarget StatusTarget { get; }

        public bool StatusApplied { get; }

        public double DefensiveDamageReduction { get; }

        public ActionDisruptionDefinition AppliedDisruption { get; }

        public ActionDisruptionResponse DisruptionResponse { get; }

        public TimelineActorSide DisruptedSide { get; }

        public int DisruptedSequenceIndex { get; }

        public ActionDisruptionDefinition AttemptedDisruption { get; }

        public int SuperArmorLevel { get; }

        public double ClashDamageReduction { get; }

        public ActionDisruptionTrigger DisruptionTrigger { get; }

        public int HealingDone { get; }

        public int StaminaRestored { get; }

        public SoloComboResolutionFailure ResolutionFailure { get; }

        public bool Succeeded => ResolutionFailure == SoloComboResolutionFailure.None;

        public string FailedRequirementDisplayName { get; }

        public string ConsumedItemDisplayName { get; }

        public int ConsumedItemAmount { get; }

        public string EquipmentEffectMessage { get; }
    }

    public sealed class SoloComboTurnResult
    {
        private static readonly IReadOnlyList<SoloComboActionResolution> NoActions =
            Array.Empty<SoloComboActionResolution>();

        private SoloComboTurnResult(
            SoloComboExecutionFailure failure,
            IReadOnlyList<SoloComboActionResolution> actionResolutions,
            InitialTimelineSchedule schedule,
            int manaRecovered,
            int staminaRecovered,
            BattleOutcome outcome)
        {
            Failure = failure;
            ActionResolutions = actionResolutions;
            Schedule = schedule;
            ManaRecovered = manaRecovered;
            StaminaRecovered = staminaRecovered;
            Outcome = outcome;
        }

        public SoloComboExecutionFailure Failure { get; }

        public IReadOnlyList<SoloComboActionResolution> ActionResolutions { get; }

        public InitialTimelineSchedule Schedule { get; }

        public int ManaRecovered { get; }

        public int StaminaRecovered { get; }

        public BattleOutcome Outcome { get; }

        public bool Succeeded => Failure == SoloComboExecutionFailure.None;

        public int TotalDamageDealt => SumDamage(TimelineActorSide.Player);

        public int EnemyDamageDealt => SumDamage(TimelineActorSide.Enemy);

        public int LastResolvedTimeStep
        {
            get
            {
                int completionTime = 0;
                for (int index = 0; index < ActionResolutions.Count; index++)
                {
                    completionTime = Math.Max(
                        completionTime,
                        ActionResolutions[index].TimeStep);
                }

                return completionTime;
            }
        }

        internal static SoloComboTurnResult Failed(
            SoloComboExecutionFailure failure,
            BattleOutcome outcome)
        {
            return new SoloComboTurnResult(failure, NoActions, null, 0, 0, outcome);
        }

        internal static SoloComboTurnResult Completed(
            IReadOnlyList<SoloComboActionResolution> actionResolutions,
            InitialTimelineSchedule schedule,
            int manaRecovered,
            int staminaRecovered,
            BattleOutcome outcome)
        {
            return new SoloComboTurnResult(
                SoloComboExecutionFailure.None,
                actionResolutions,
                schedule,
                manaRecovered,
                staminaRecovered,
                outcome);
        }

        private int SumDamage(TimelineActorSide side)
        {
            int total = 0;
            for (int index = 0; index < ActionResolutions.Count; index++)
            {
                SoloComboActionResolution resolution = ActionResolutions[index];
                if (resolution.Side == side)
                {
                    total += resolution.DamageDealt;
                }
            }

            return total;
        }
    }

    public sealed class SoloComboTimelineAdvanceResult
    {
        internal SoloComboTimelineAdvanceResult(
            int timeStep,
            IReadOnlyList<SoloComboActionResolution> actionResolutions,
            SoloComboTurnResult completedTurn,
            SoloComboTimingRequest timingRequest = null,
            SoloComboChargeRequest chargeRequest = null)
        {
            TimeStep = timeStep;
            ActionResolutions = actionResolutions
                ?? throw new ArgumentNullException(nameof(actionResolutions));
            CompletedTurn = completedTurn;
            TimingRequest = timingRequest;
            ChargeRequest = chargeRequest;
        }

        public int TimeStep { get; }

        public IReadOnlyList<SoloComboActionResolution> ActionResolutions { get; }

        public SoloComboTurnResult CompletedTurn { get; }

        public SoloComboTimingRequest TimingRequest { get; }

        public bool RoundCompleted => CompletedTurn != null;

        public bool RequiresTimingInput => TimingRequest != null;

        public SoloComboChargeRequest ChargeRequest { get; }

        public bool RequiresChargeInput => ChargeRequest != null;
    }

    public sealed class SoloComboChargeRequest
    {
        internal SoloComboChargeRequest(ScheduledTimelineAction action)
        {
            Side = action.Side;
            SequenceIndex = action.SequenceIndex;
            ActionId = action.ActionId;
            DisplayName = action.DisplayName;
            ChargeLevels = action.ChargeLevels;
        }

        public TimelineActorSide Side { get; }

        public int SequenceIndex { get; }

        public string ActionId { get; }

        public string DisplayName { get; }

        public IReadOnlyList<ComboActionChargeLevelDefinition> ChargeLevels { get; }

        public int MaximumChargeLevel => ChargeLevels.Count;
    }

    public sealed class SoloComboTimingRequest
    {
        internal SoloComboTimingRequest(
            ScheduledTimelineAction action,
            int resolutionEventIndex,
            ScheduledResolutionEvent resolutionEvent)
        {
            Side = action.Side;
            SequenceIndex = action.SequenceIndex;
            ActionId = action.ActionId;
            DisplayName = action.DisplayName;
            ResolutionEventIndex = resolutionEventIndex;
            MinimumTimeStep = resolutionEvent.ResolutionWindowStartTime.Value;
            MaximumTimeStep = resolutionEvent.ResolutionWindowEndTime.Value;
        }

        public TimelineActorSide Side { get; }

        public int SequenceIndex { get; }

        public string ActionId { get; }

        public string DisplayName { get; }

        public int ResolutionEventIndex { get; }

        public int MinimumTimeStep { get; }

        public int MaximumTimeStep { get; }
    }

    public sealed class SoloComboBattleState
    {
        private static readonly IReadOnlyList<SoloComboActionResolution> NoResolutions =
            Array.Empty<SoloComboActionResolution>();

        private readonly ComboConfiguration[] _combos;
        private readonly ComboConfiguration[] _initialCombos;
        private readonly int[] _cooldowns;
        private readonly EnemyBehaviorTable _enemyBehavior;
        private readonly Random _enemyRandom;
        private readonly BattleDamageConfiguration _damageConfiguration;
        private readonly int _manaRecoveryPerTurn;
        private readonly int _staminaRecoveryPerTurn;
        private readonly Dictionary<string, int> _itemCounts;
        private readonly IReadOnlyDictionary<string, int> _readOnlyItemCounts;
        private readonly SoloComboEquipmentEffectState _equipmentEffects;
        private readonly List<SoloComboActionResolution> _activeResolutions =
            new List<SoloComboActionResolution>();

        private InitialTimelineSchedule _activeSchedule;
        private int _activeResolutionStepIndex;
        private int _currentTimelineTimeStep;
        private EnemyActionSequence _currentEnemySequence;
        private string _previousEnemySequenceId;
        private SoloComboTimingRequest _pendingTimingRequest;
        private SoloComboChargeRequest _pendingChargeRequest;
        private int _comboReconfigurationChargesRemaining;

        public SoloComboBattleState(
            CombatantState player,
            CombatantState enemy,
            IReadOnlyList<ComboConfiguration> combos,
            EnemyActionSequence enemySequence,
            int manaRecoveryPerTurn,
            int staminaRecoveryPerTurn,
            BattleDamageConfiguration damageConfiguration = null,
            IReadOnlyDictionary<string, int> startingItems = null,
            SoloComboEquipmentEffectConfiguration equipmentEffects = null,
            Random equipmentEffectRandom = null,
            int comboReconfigurationCharges = 0)
            : this(
                player,
                enemy,
                combos,
                EnemyBehaviorTable.Always(enemySequence),
                manaRecoveryPerTurn,
                staminaRecoveryPerTurn,
                damageConfiguration,
                enemyRandom: null,
                startingItems: startingItems,
                equipmentEffects: equipmentEffects,
                equipmentEffectRandom: equipmentEffectRandom,
                comboReconfigurationCharges: comboReconfigurationCharges)
        {
        }

        public SoloComboBattleState(
            CombatantState player,
            CombatantState enemy,
            IReadOnlyList<ComboConfiguration> combos,
            EnemyBehaviorTable enemyBehavior,
            int manaRecoveryPerTurn,
            int staminaRecoveryPerTurn,
            BattleDamageConfiguration damageConfiguration = null,
            Random enemyRandom = null,
            IReadOnlyDictionary<string, int> startingItems = null,
            SoloComboEquipmentEffectConfiguration equipmentEffects = null,
            Random equipmentEffectRandom = null,
            int comboReconfigurationCharges = 0)
        {
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            _enemyBehavior = enemyBehavior
                ?? throw new ArgumentNullException(nameof(enemyBehavior));
            _enemyRandom = enemyRandom ?? new Random();
            _damageConfiguration = damageConfiguration
                ?? BattleDamageConfiguration.CreateMvpDefault();
            _manaRecoveryPerTurn = RequireNonNegative(
                manaRecoveryPerTurn,
                nameof(manaRecoveryPerTurn));
            _staminaRecoveryPerTurn = RequireNonNegative(
                staminaRecoveryPerTurn,
                nameof(staminaRecoveryPerTurn));
            _combos = CopyAndValidateCombos(combos);
            _initialCombos = (ComboConfiguration[])_combos.Clone();
            _cooldowns = new int[_combos.Length];
            _comboReconfigurationChargesRemaining = RequireNonNegative(
                comboReconfigurationCharges,
                nameof(comboReconfigurationCharges));
            _itemCounts = CopyAndValidateItems(startingItems);
            _readOnlyItemCounts = new ReadOnlyDictionary<string, int>(_itemCounts);
            _equipmentEffects = new SoloComboEquipmentEffectState(
                equipmentEffects,
                equipmentEffectRandom);
            Outcome = EvaluateOutcome();
            if (Outcome == BattleOutcome.Ongoing)
            {
                SelectAndLockEnemyIntent();
            }
        }

        public CombatantState Player { get; }

        public CombatantState Enemy { get; }

        public IReadOnlyList<ComboConfiguration> Combos => _combos;

        public int ComboReconfigurationChargesRemaining =>
            _comboReconfigurationChargesRemaining;

        public bool HasComboReconfigurationChanges => !ComboSetsMatch(
            _combos,
            _initialCombos);

        public EnemyActionSequence EnemySequence => _currentEnemySequence;

        public InitialTimelineSchedule EnemyIntent { get; private set; }

        public BattleOutcome Outcome { get; private set; }

        public IReadOnlyDictionary<string, int> ItemCounts => _readOnlyItemCounts;

        public bool IsTimelineResolving => _activeSchedule != null;

        public int CurrentTimelineTimeStep => _currentTimelineTimeStep;

        public int TimelineCompletionTime => _activeSchedule?.CompletionTime ?? 0;

        public int CurrentRound => _equipmentEffects.CurrentRound;

        public int DamageResolutionCount => _equipmentEffects.DamageResolutionCount;

        public bool TracksDamageResolutionsForMaterialRewards =>
            _equipmentEffects.TracksDamageResolutionsForMaterialRewards;

        public InitialTimelineSchedule ActiveTimeline => _activeSchedule;

        public bool CanWait
        {
            get
            {
                if (Outcome != BattleOutcome.Ongoing || IsTimelineResolving)
                {
                    return false;
                }

                for (int index = 0; index < _combos.Length; index++)
                {
                    if (GetExecutionFailure(index) == SoloComboExecutionFailure.None)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public bool CanRest
        {
            get
            {
                if (Outcome != BattleOutcome.Ongoing
                    || IsTimelineResolving
                    || _combos.Length == 0)
                {
                    return false;
                }

                for (int index = 0; index < _combos.Length; index++)
                {
                    if (Player.CurrentStamina >= _combos[index].TotalStaminaCost)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public int GetCooldownRemaining(int comboIndex)
        {
            ValidateComboIndex(comboIndex);
            return _cooldowns[comboIndex];
        }

        public BattleComboReconfigurationFailure TryReconfigureCombo(
            int comboIndex,
            BattleComboActionSlot slot,
            ComboActionDefinition replacementAction,
            ComboValidationLimits validationLimits,
            out ComboValidationResult validationResult)
        {
            validationResult = null;
            if (Outcome != BattleOutcome.Ongoing)
            {
                return BattleComboReconfigurationFailure.BattleEnded;
            }

            if (IsTimelineResolving)
            {
                return BattleComboReconfigurationFailure.TimelineResolving;
            }

            if (comboIndex < 0 || comboIndex >= _combos.Length)
            {
                return BattleComboReconfigurationFailure.ComboIndexOutOfRange;
            }

            if (_comboReconfigurationChargesRemaining <= 0)
            {
                return BattleComboReconfigurationFailure.NoChargesRemaining;
            }

            if (replacementAction == null)
            {
                return BattleComboReconfigurationFailure.ReplacementActionMissing;
            }

            if (validationLimits == null)
            {
                throw new ArgumentNullException(nameof(validationLimits));
            }

            ComboConfiguration current = _combos[comboIndex];
            ComboActionDefinition currentAction = GetAction(current, slot);
            if (currentAction == null)
            {
                return BattleComboReconfigurationFailure.SlotIsEmpty;
            }

            if (string.Equals(
                    currentAction.ActionId,
                    replacementAction.ActionId,
                    StringComparison.Ordinal))
            {
                return BattleComboReconfigurationFailure.NoChange;
            }

            ComboConfiguration replacement = ReplaceAction(
                current,
                slot,
                replacementAction);
            validationResult = ComboValidator.Validate(replacement, validationLimits);
            if (!validationResult.IsValid)
            {
                return BattleComboReconfigurationFailure.InvalidCombo;
            }

            var candidateLoadout = (ComboConfiguration[])_combos.Clone();
            candidateLoadout[comboIndex] = replacement;
            validationResult = ComboLoadoutValidator.Validate(
                candidateLoadout,
                validationLimits);
            if (!validationResult.IsValid)
            {
                return BattleComboReconfigurationFailure.InvalidLoadout;
            }

            _combos[comboIndex] = replacement;
            _cooldowns[comboIndex] = 0;
            _comboReconfigurationChargesRemaining--;
            return BattleComboReconfigurationFailure.None;
        }

        public int GetItemCount(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                throw new ArgumentException("An item ID is required.", nameof(itemId));
            }

            return _itemCounts.TryGetValue(itemId, out int count) ? count : 0;
        }

        public SoloComboExecutionFailure GetExecutionFailure(int comboIndex)
        {
            if (comboIndex < 0 || comboIndex >= _combos.Length)
            {
                return SoloComboExecutionFailure.ComboIndexOutOfRange;
            }

            if (Outcome != BattleOutcome.Ongoing)
            {
                return SoloComboExecutionFailure.BattleEnded;
            }

            if (IsTimelineResolving)
            {
                return SoloComboExecutionFailure.TimelineResolving;
            }

            if (_cooldowns[comboIndex] > 0)
            {
                return SoloComboExecutionFailure.ComboOnCooldown;
            }

            ComboConfiguration combo = _combos[comboIndex];
            if (Player.CurrentMana < combo.TotalManaCost)
            {
                return SoloComboExecutionFailure.InsufficientMana;
            }

            if (!HasRequiredItems(combo))
            {
                return SoloComboExecutionFailure.InsufficientItems;
            }

            return Player.CurrentStamina < combo.TotalStaminaCost
                ? SoloComboExecutionFailure.InsufficientStamina
                : SoloComboExecutionFailure.None;
        }

        public InitialTimelineSchedule PreviewCombo(int comboIndex)
        {
            SoloComboExecutionFailure failure = GetExecutionFailure(comboIndex);
            if (failure != SoloComboExecutionFailure.None)
            {
                throw new InvalidOperationException(
                    $"Combo {comboIndex} cannot be previewed: {failure}.");
            }

            return InitialTimelineScheduleBuilder.Build(
                _combos[comboIndex],
                _currentEnemySequence);
        }

        public SoloComboTurnResult ExecuteCombo(int comboIndex)
        {
            SoloComboExecutionFailure failure = BeginCombo(comboIndex);
            if (failure != SoloComboExecutionFailure.None)
            {
                return SoloComboTurnResult.Failed(failure, Outcome);
            }

            return ResolveActiveTimelineToCompletion();
        }

        public SoloComboExecutionFailure BeginCombo(int comboIndex)
        {
            SoloComboExecutionFailure failure = GetExecutionFailure(comboIndex);
            if (failure != SoloComboExecutionFailure.None)
            {
                return failure;
            }

            ComboConfiguration combo = _combos[comboIndex];
            Player.Pay(combo.TotalManaCost, combo.TotalStaminaCost);
            AdvanceExistingCooldowns();
            _cooldowns[comboIndex] = combo.TotalCooldown;

            InitialTimelineSchedule schedule = InitialTimelineScheduleBuilder.Build(
                combo,
                _currentEnemySequence);
            BeginTimeline(schedule);
            return SoloComboExecutionFailure.None;
        }

        public SoloComboTurnResult WaitTurn()
        {
            SoloComboExecutionFailure failure = BeginWaitTurn();
            if (failure != SoloComboExecutionFailure.None)
            {
                return SoloComboTurnResult.Failed(failure, Outcome);
            }

            return ResolveActiveTimelineToCompletion();
        }

        public SoloComboExecutionFailure BeginWaitTurn()
        {
            if (Outcome != BattleOutcome.Ongoing)
            {
                return SoloComboExecutionFailure.BattleEnded;
            }

            if (IsTimelineResolving)
            {
                return SoloComboExecutionFailure.TimelineResolving;
            }

            if (!CanWait)
            {
                return SoloComboExecutionFailure.WaitNotAvailable;
            }

            AdvanceExistingCooldowns();
            InitialTimelineSchedule schedule = InitialTimelineScheduleBuilder.BuildEnemyOnly(
                _currentEnemySequence);
            BeginTimeline(schedule);
            return SoloComboExecutionFailure.None;
        }

        public SoloComboTurnResult RestTurn()
        {
            SoloComboExecutionFailure failure = BeginRestTurn();
            if (failure != SoloComboExecutionFailure.None)
            {
                return SoloComboTurnResult.Failed(failure, Outcome);
            }

            return ResolveActiveTimelineToCompletion();
        }

        public SoloComboExecutionFailure BeginRestTurn()
        {
            if (Outcome != BattleOutcome.Ongoing)
            {
                return SoloComboExecutionFailure.BattleEnded;
            }

            if (IsTimelineResolving)
            {
                return SoloComboExecutionFailure.TimelineResolving;
            }

            if (!CanRest)
            {
                return SoloComboExecutionFailure.RestNotAvailable;
            }

            AdvanceExistingCooldowns();
            InitialTimelineSchedule schedule = InitialTimelineScheduleBuilder.BuildRestTurn(
                _currentEnemySequence,
                Player.Stats.MaxStamina);
            BeginTimeline(schedule);
            return SoloComboExecutionFailure.None;
        }

        public SoloComboTimelineAdvanceResult AdvanceTimeline()
        {
            if (!IsTimelineResolving)
            {
                throw new InvalidOperationException("No Solo Combo timeline is currently resolving.");
            }

            if (_pendingTimingRequest != null)
            {
                return new SoloComboTimelineAdvanceResult(
                    _currentTimelineTimeStep,
                    NoResolutions,
                    completedTurn: null,
                    timingRequest: _pendingTimingRequest);
            }

            if (_pendingChargeRequest != null)
            {
                return new SoloComboTimelineAdvanceResult(
                    _currentTimelineTimeStep,
                    NoResolutions,
                    completedTurn: null,
                    chargeRequest: _pendingChargeRequest);
            }

            ScheduledTimelineAction pendingCharge = FindChargeStartingAt(
                _currentTimelineTimeStep + 1);
            if (pendingCharge != null)
            {
                _pendingChargeRequest = new SoloComboChargeRequest(pendingCharge);
                return new SoloComboTimelineAdvanceResult(
                    _currentTimelineTimeStep,
                    NoResolutions,
                    completedTurn: null,
                    chargeRequest: _pendingChargeRequest);
            }

            SoloComboTimingRequest pendingWindow = FindWindowStartingAt(
                _currentTimelineTimeStep + 1);
            if (pendingWindow != null)
            {
                _pendingTimingRequest = pendingWindow;
                return new SoloComboTimelineAdvanceResult(
                    _currentTimelineTimeStep,
                    NoResolutions,
                    completedTurn: null,
                    timingRequest: _pendingTimingRequest);
            }

            _currentTimelineTimeStep++;
            IReadOnlyList<SoloComboActionResolution> stepResolutions = NoResolutions;

            if (_activeResolutionStepIndex < _activeSchedule.ResolutionSteps.Count)
            {
                TimelineResolutionStep nextStep =
                    _activeSchedule.ResolutionSteps[_activeResolutionStepIndex];
                if (nextStep.TimeStep == _currentTimelineTimeStep)
                {
                    stepResolutions = ResolveTimelineStep(nextStep);
                    _activeResolutions.AddRange(stepResolutions);
                    RecalculateActiveResolutionStepIndex();
                }
            }

            Outcome = EvaluateOutcome();

            SoloComboTurnResult completedTurn = null;
            if (Outcome != BattleOutcome.Ongoing
                || _currentTimelineTimeStep >= _activeSchedule.CompletionTime)
            {
                completedTurn = CompleteActiveRound();
            }

            return new SoloComboTimelineAdvanceResult(
                _currentTimelineTimeStep,
                stepResolutions,
                completedTurn);
        }

        public void SelectResolutionPoint(int selectedTimeStep)
        {
            if (_pendingTimingRequest == null)
            {
                throw new InvalidOperationException("No Resolution Timing input is pending.");
            }

            if (selectedTimeStep < _pendingTimingRequest.MinimumTimeStep
                || selectedTimeStep > _pendingTimingRequest.MaximumTimeStep)
            {
                throw new ArgumentOutOfRangeException(nameof(selectedTimeStep));
            }

            _activeSchedule = InitialTimelineScheduleBuilder.SelectResolutionTime(
                _activeSchedule,
                _pendingTimingRequest.Side,
                _pendingTimingRequest.SequenceIndex,
                _pendingTimingRequest.ResolutionEventIndex,
                selectedTimeStep);
            _activeResolutionStepIndex = 0;
            while (_activeResolutionStepIndex < _activeSchedule.ResolutionSteps.Count
                && _activeSchedule.ResolutionSteps[_activeResolutionStepIndex].TimeStep
                    <= _currentTimelineTimeStep)
            {
                _activeResolutionStepIndex++;
            }

            _pendingTimingRequest = null;
        }

        public void SelectChargeLevel(int chargeLevel)
        {
            if (_pendingChargeRequest == null)
            {
                throw new InvalidOperationException("No Charge input is pending.");
            }

            if (chargeLevel < 0 || chargeLevel > _pendingChargeRequest.MaximumChargeLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(chargeLevel));
            }

            _activeSchedule = InitialTimelineScheduleBuilder.ApplyChargeLevel(
                _activeSchedule,
                _pendingChargeRequest.Side,
                _pendingChargeRequest.SequenceIndex,
                chargeLevel);
            RecalculateActiveResolutionStepIndex();
            _pendingChargeRequest = null;
        }

        private IReadOnlyList<SoloComboActionResolution> ResolveTimelineStep(
            TimelineResolutionStep step)
        {
            var resolutions = new List<SoloComboActionResolution>(step.Actions.Count);
            int pendingPlayerDamage = 0;
            int pendingEnemyDamage = 0;
            var pendingStatuses = new List<ScheduledTimelineAction>();
            var pendingHeals = new List<ScheduledTimelineAction>();
            var pendingStaminaRecovery = new List<ScheduledTimelineAction>();
            var consumedItemAmounts = new Dictionary<ScheduledTimelineAction, int>();
            var equipmentMessages = new Dictionary<ScheduledTimelineAction, string>();
            int freshBloodHealing = 0;
            ActionResolutionEffect playerDefense = FindDefensiveResolution(
                step,
                TimelineActorSide.Player);
            ActionResolutionEffect enemyDefense = FindDefensiveResolution(
                step,
                TimelineActorSide.Enemy);

            for (int actionIndex = 0; actionIndex < step.Actions.Count; actionIndex++)
            {
                ScheduledTimelineAction action = step.Actions[actionIndex];
                CombatantState actor = action.Side == TimelineActorSide.Player
                    ? Player
                    : Enemy;
                CombatantState target = action.Side == TimelineActorSide.Player
                    ? Enemy
                    : Player;

                // Defeat at an earlier time step prevents later effects. Effects collected
                // at this same step still resolve together.
                if (actor.IsDefeated || target.IsDefeated)
                {
                    continue;
                }

                if (action.ItemCost != null
                    && GetItemCount(action.ItemCost.ItemId) < action.ItemCost.Amount)
                {
                    resolutions.Add(CreateFailedResolution(
                        action,
                        step.TimeStep,
                        SoloComboResolutionFailure.MissingItem,
                        action.ItemCost.DisplayName));
                    continue;
                }

                if (action.ItemCost != null)
                {
                    bool preserved = _equipmentEffects.ShouldPreserveItem(
                        action.ItemCost.ItemId);
                    int consumedAmount = preserved ? 0 : action.ItemCost.Amount;
                    if (consumedAmount > 0)
                    {
                        _itemCounts[action.ItemCost.ItemId] -= consumedAmount;
                    }

                    consumedItemAmounts[action] = consumedAmount;
                    if (preserved)
                    {
                        equipmentMessages[action] =
                            "Yellow Handkerchief preserved the activated battle item.";
                    }
                }

                if (action.StatusEffect != null)
                {
                    pendingStatuses.Add(action);
                    continue;
                }

                if (action.ResolutionEffect == ActionResolutionEffect.Heal)
                {
                    pendingHeals.Add(action);
                    continue;
                }

                if (action.ResolutionEffect == ActionResolutionEffect.RestoreStamina)
                {
                    pendingStaminaRecovery.Add(action);
                    continue;
                }

                ActionResolutionEffect targetDefense = action.Side == TimelineActorSide.Player
                    ? enemyDefense
                    : playerDefense;
                string equipmentEffectMessage = equipmentMessages.TryGetValue(
                    action,
                    out string existingEquipmentMessage)
                        ? existingEquipmentMessage
                        : null;
                if (action.HasDamage)
                {
                    _equipmentEffects.CountDamageResolution();
                }

                if (action.HasDamage
                    && action.Side == TimelineActorSide.Player
                    && targetDefense == ActionResolutionEffect.Guard
                    && _equipmentEffects.DisablesEnemyGuard)
                {
                    targetDefense = ActionResolutionEffect.None;
                    equipmentEffectMessage =
                        "White Copper Ring disabled the enemy Guard during Round 1.";
                }

                DamageAvoidanceResult avoidance = action.HasDamage
                    ? ResolveDamageAvoidance(targetDefense, action.DamageTags)
                    : DamageAvoidanceResult.None;
                TimelineActorSide targetSide = action.Side == TimelineActorSide.Player
                    ? TimelineActorSide.Enemy
                    : TimelineActorSide.Player;
                double defensiveDamageReduction = action.HasDamage
                    && avoidance == DamageAvoidanceResult.None
                        ? GetActiveDefensiveDamageReduction(targetSide, step.TimeStep)
                        : 0d;
                DamageClashDefinition defendingClash = action.HasDamage
                    && avoidance == DamageAvoidanceResult.None
                        ? FindActivatedClashAtStep(step, targetSide)
                        : null;
                double clashDamageReduction = defendingClash?.DamageReduction ?? 0d;
                bool attackingClashActivated = action.HasDamage
                    && avoidance == DamageAvoidanceResult.None
                    && FindActivatedClashAtStep(step, action.Side) != null;
                int damage = action.HasDamage
                    && avoidance == DamageAvoidanceResult.None
                        ? CalculateDamage(
                            actor,
                            target,
                            action.DamageEffect,
                            defensiveDamageReduction,
                            clashDamageReduction,
                            attackingClashActivated
                                ? actor.ClashDamageDealtMultiplierBonus
                                : 0d,
                            defenderIsPlayer: action.Side == TimelineActorSide.Enemy)
                        : 0;
                if (action.Side == TimelineActorSide.Enemy
                    && _equipmentEffects.TryNullifyIncomingBluntDamage(
                        action.DamageEffect,
                        avoidance,
                        damage))
                {
                    damage = 0;
                    equipmentEffectMessage =
                        "Slime Ornament nullified the incoming Blunt damage.";
                }

                if (action.Side == TimelineActorSide.Player && damage > 0)
                {
                    freshBloodHealing = checked(
                        freshBloodHealing
                        + _equipmentEffects.GetFirstPlayerDamageHealing(damage));
                }
                ScheduledTimelineAction disruptedAction = null;
                ActionDisruptionDefinition attemptedDisruption = null;
                ActionDisruptionTrigger disruptionTrigger = ActionDisruptionTrigger.None;
                TimelineActorSide disruptedSide = targetSide;
                if (action.HasDamage
                    && avoidance == DamageAvoidanceResult.None
                    && action.OnHitDisruption != null)
                {
                    disruptedAction = FindOngoingAction(targetSide, step.TimeStep);
                    if (disruptedAction != null)
                    {
                        attemptedDisruption = action.OnHitDisruption;
                        disruptionTrigger = ActionDisruptionTrigger.OnHit;
                    }
                }
                else if (action.HasDamage
                    && avoidance == DamageAvoidanceResult.Guarded
                    && action.OnGuardedDisruption != null)
                {
                    disruptedAction = action;
                    attemptedDisruption = action.OnGuardedDisruption;
                    disruptionTrigger = ActionDisruptionTrigger.OnGuarded;
                    disruptedSide = action.Side;
                }
                else if (action.HasDamage
                    && avoidance == DamageAvoidanceResult.Evaded
                    && action.OnEvadedDisruption != null)
                {
                    disruptedAction = action;
                    attemptedDisruption = action.OnEvadedDisruption;
                    disruptionTrigger = ActionDisruptionTrigger.OnEvaded;
                    disruptedSide = action.Side;
                }

                int superArmorLevel = attemptedDisruption != null
                    ? Math.Max(
                        GetActiveSuperArmorLevel(disruptedSide, step.TimeStep),
                        FindActivatedClashAtStep(step, disruptedSide)?.SuperArmorLevel ?? 0)
                    : 0;
                ActionDisruptionDefinition effectiveDisruption =
                    SuperArmorRules.Resolve(
                        attemptedDisruption,
                        superArmorLevel);
                ActionDisruptionResponse disruptionResponse = effectiveDisruption != null
                    ? disruptedAction.GetDisruptionResponse(
                        effectiveDisruption.Type,
                        step.TimeStep)
                    : ActionDisruptionResponse.Continue;
                resolutions.Add(new SoloComboActionResolution(
                    action.Side,
                    action.ActionId,
                    action.DisplayName,
                    step.TimeStep,
                    damage,
                    action.ResolutionEffect,
                    avoidance,
                    action.DamageTags,
                    statusDisplayName: null,
                    statusTarget: ActionStatusTarget.Self,
                    statusApplied: false,
                    defensiveDamageReduction,
                    appliedDisruption: effectiveDisruption,
                    disruptionResponse,
                    disruptedSide,
                    disruptedSequenceIndex: disruptedAction?.SequenceIndex ?? -1,
                    attemptedDisruption: attemptedDisruption,
                    superArmorLevel: superArmorLevel,
                    disruptionTrigger: disruptionTrigger,
                    clashDamageReduction: clashDamageReduction,
                    consumedItemDisplayName: action.ItemCost?.DisplayName,
                    consumedItemAmount: consumedItemAmounts.TryGetValue(
                        action,
                        out int damageItemAmount)
                            ? damageItemAmount
                            : 0,
                    equipmentEffectMessage: equipmentEffectMessage));

                if (action.Side == TimelineActorSide.Player)
                {
                    pendingEnemyDamage = checked(pendingEnemyDamage + damage);
                }
                else
                {
                    pendingPlayerDamage = checked(pendingPlayerDamage + damage);

                    if (avoidance == DamageAvoidanceResult.Guarded
                        && Player.GuardCounterPiercingMultiplier > 0d
                        && !Player.IsDefeated
                        && !Enemy.IsDefeated)
                    {
                        int counterDamage = CalculateDamage(
                            Player,
                            Enemy,
                            DamageEffectDefinition.Single(
                                DamageType.Piercing,
                                Player.GuardCounterPiercingMultiplier),
                            defensiveDamageReduction: 0d,
                            clashDamageReduction: 0d,
                            additionalDamageDealtModifier: 0d,
                            defenderIsPlayer: false);
                        pendingEnemyDamage = checked(pendingEnemyDamage + counterDamage);
                        _equipmentEffects.CountDamageResolution();
                        resolutions.Add(new SoloComboActionResolution(
                            TimelineActorSide.Player,
                            "equipment.thorn.guard-counter",
                            "Thorn Guard Counter",
                            step.TimeStep,
                            counterDamage,
                            ActionResolutionEffect.Damage,
                            DamageAvoidanceResult.None,
                            DamageResolutionTag.None,
                            statusDisplayName: null,
                            statusTarget: ActionStatusTarget.Self,
                            statusApplied: false));
                    }
                }
            }

            Enemy.ReceiveDamage(pendingEnemyDamage);
            Player.ReceiveDamage(pendingPlayerDamage);

            if (freshBloodHealing > 0)
            {
                int healthBeforeHealing = Player.CurrentHealth;
                Player.RestoreHealth(freshBloodHealing);
                int healingDone = Player.CurrentHealth - healthBeforeHealing;
                resolutions.Add(new SoloComboActionResolution(
                    TimelineActorSide.Player,
                    "equipment.ape-beast-fresh-blood-ornament",
                    "One-Eyed Orc Fresh Blood Ornament",
                    step.TimeStep,
                    damageDealt: 0,
                    ActionResolutionEffect.Heal,
                    DamageAvoidanceResult.None,
                    DamageResolutionTag.None,
                    statusDisplayName: null,
                    statusTarget: ActionStatusTarget.Self,
                    statusApplied: false,
                    healingDone: healingDone,
                    equipmentEffectMessage:
                        "One-Eyed Orc Fresh Blood Ornament restored HP from the first successful hit this round."));
            }

            for (int healIndex = 0; healIndex < pendingHeals.Count; healIndex++)
            {
                ScheduledTimelineAction action = pendingHeals[healIndex];
                CombatantState recipient = action.Side == TimelineActorSide.Player
                    ? Player
                    : Enemy;
                int healthBefore = recipient.CurrentHealth;
                int healingAmount = action.Healing.CalculateAmount(recipient.Stats.MaxHealth);
                if (action.Side == TimelineActorSide.Player
                    && action.ItemCost != null
                    && (string.Equals(action.ItemCost.ItemId, "healing-potion", StringComparison.Ordinal)
                        || string.Equals(action.ItemCost.ItemId, "greater-healing-potion", StringComparison.Ordinal)))
                {
                    healingAmount = (int)Math.Round(
                        healingAmount * (1d + recipient.HealingPotionMultiplierBonus),
                        MidpointRounding.AwayFromZero);
                }

                recipient.RestoreHealth(healingAmount);
                int healingDone = recipient.CurrentHealth - healthBefore;
                resolutions.Add(new SoloComboActionResolution(
                    action.Side,
                    action.ActionId,
                    action.DisplayName,
                    step.TimeStep,
                    damageDealt: 0,
                    ActionResolutionEffect.Heal,
                    DamageAvoidanceResult.None,
                    DamageResolutionTag.None,
                    statusDisplayName: null,
                    statusTarget: ActionStatusTarget.Self,
                    statusApplied: false,
                    healingDone: healingDone,
                    consumedItemDisplayName: action.ItemCost?.DisplayName,
                    consumedItemAmount: consumedItemAmounts.TryGetValue(
                        action,
                        out int healItemAmount)
                            ? healItemAmount
                            : 0,
                    equipmentEffectMessage: equipmentMessages.TryGetValue(
                        action,
                        out string healEquipmentMessage)
                            ? healEquipmentMessage
                            : null));
            }

            for (int statusIndex = 0; statusIndex < pendingStatuses.Count; statusIndex++)
            {
                ScheduledTimelineAction action = pendingStatuses[statusIndex];
                CombatantState actor = action.Side == TimelineActorSide.Player
                    ? Player
                    : Enemy;
                CombatantState opponent = action.Side == TimelineActorSide.Player
                    ? Enemy
                    : Player;
                CombatantState recipient = action.StatusTarget == ActionStatusTarget.Self
                    ? actor
                    : opponent;
                bool applied = !actor.IsDefeated && !recipient.IsDefeated;
                if (applied)
                {
                    recipient.ApplyStatus(action.StatusEffect);
                }

                resolutions.Add(new SoloComboActionResolution(
                    action.Side,
                    action.ActionId,
                    action.DisplayName,
                    step.TimeStep,
                    damageDealt: 0,
                    action.ResolutionEffect,
                    DamageAvoidanceResult.None,
                    DamageResolutionTag.None,
                    action.StatusEffect.DisplayName,
                    action.StatusTarget,
                    applied,
                    consumedItemDisplayName: action.ItemCost?.DisplayName,
                    consumedItemAmount: consumedItemAmounts.TryGetValue(
                        action,
                        out int statusItemAmount)
                            ? statusItemAmount
                            : 0,
                    equipmentEffectMessage: equipmentMessages.TryGetValue(
                        action,
                        out string statusEquipmentMessage)
                            ? statusEquipmentMessage
                            : null));
            }

            for (int recoveryIndex = 0;
                recoveryIndex < pendingStaminaRecovery.Count;
                recoveryIndex++)
            {
                ScheduledTimelineAction action = pendingStaminaRecovery[recoveryIndex];
                CombatantState recipient = action.Side == TimelineActorSide.Player
                    ? Player
                    : Enemy;
                int staminaBefore = recipient.CurrentStamina;
                recipient.RestoreStamina(action.StaminaRecovery);
                int staminaRestored = recipient.CurrentStamina - staminaBefore;
                resolutions.Add(new SoloComboActionResolution(
                    action.Side,
                    action.ActionId,
                    action.DisplayName,
                    step.TimeStep,
                    damageDealt: 0,
                    ActionResolutionEffect.RestoreStamina,
                    DamageAvoidanceResult.None,
                    DamageResolutionTag.None,
                    statusDisplayName: null,
                    statusTarget: ActionStatusTarget.Self,
                    statusApplied: false,
                    consumedItemDisplayName: action.ItemCost?.DisplayName,
                    consumedItemAmount: consumedItemAmounts.TryGetValue(
                        action,
                        out int staminaItemAmount)
                            ? staminaItemAmount
                            : 0,
                    staminaRestored: staminaRestored,
                    equipmentEffectMessage: equipmentMessages.TryGetValue(
                        action,
                        out string staminaEquipmentMessage)
                            ? staminaEquipmentMessage
                            : null));
            }

            for (int resolutionIndex = 0; resolutionIndex < resolutions.Count; resolutionIndex++)
            {
                SoloComboActionResolution resolution = resolutions[resolutionIndex];
                if (resolution.AppliedDisruption == null)
                {
                    continue;
                }

                switch (resolution.DisruptionResponse)
                {
                    case ActionDisruptionResponse.PauseAndResume:
                        _activeSchedule = InitialTimelineScheduleBuilder.ApplyPauseAndResume(
                            _activeSchedule,
                            resolution.DisruptedSide,
                            resolution.DisruptedSequenceIndex,
                            step.TimeStep,
                            resolution.AppliedDisruption.Duration,
                            resolution.AppliedDisruption.Type);
                        break;
                    case ActionDisruptionResponse.RestartAction:
                        _activeSchedule = InitialTimelineScheduleBuilder.ApplyRestartAction(
                            _activeSchedule,
                            resolution.DisruptedSide,
                            resolution.DisruptedSequenceIndex,
                            step.TimeStep,
                            resolution.AppliedDisruption.Duration,
                            resolution.AppliedDisruption.Type);
                        break;
                    case ActionDisruptionResponse.CancelAction:
                        _activeSchedule = InitialTimelineScheduleBuilder.ApplyCancelAction(
                            _activeSchedule,
                            resolution.DisruptedSide,
                            resolution.DisruptedSequenceIndex,
                            step.TimeStep,
                            resolution.AppliedDisruption.Duration,
                            resolution.AppliedDisruption.Type);
                        break;
                }
            }

            return Array.AsReadOnly(resolutions.ToArray());
        }

        private ScheduledTimelineAction FindOngoingAction(
            TimelineActorSide side,
            int timeStep)
        {
            for (int index = 0; index < _activeSchedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = _activeSchedule.Actions[index];
                if (!action.IsCanceled
                    && action.Side == side
                    && action.StartTime < timeStep
                    && action.EndTime > timeStep)
                {
                    return action;
                }
            }

            return null;
        }

        private void BeginTimeline(InitialTimelineSchedule schedule)
        {
            _activeSchedule = schedule
                ?? throw new ArgumentNullException(nameof(schedule));
            _activeResolutionStepIndex = 0;
            _currentTimelineTimeStep = 0;
            _pendingTimingRequest = null;
            _pendingChargeRequest = null;
            _activeResolutions.Clear();
        }

        private SoloComboTurnResult ResolveActiveTimelineToCompletion()
        {
            SoloComboTurnResult completedTurn = null;
            while (IsTimelineResolving)
            {
                SoloComboTimelineAdvanceResult advance = AdvanceTimeline();
                if (advance.RequiresTimingInput)
                {
                    SelectResolutionPoint(advance.TimingRequest.MinimumTimeStep);
                }
                else if (advance.RequiresChargeInput)
                {
                    SelectChargeLevel(0);
                }
                else
                {
                    completedTurn = advance.CompletedTurn;
                }
            }

            return completedTurn;
        }

        private SoloComboTurnResult CompleteActiveRound()
        {
            InitialTimelineSchedule completedSchedule = _activeSchedule;

            if (_equipmentEffects.HasThornBracer)
            {
                if (Outcome == BattleOutcome.Ongoing)
                {
                    int healthBefore = Player.CurrentHealth;
                    int healthLoss = Math.Min(10, Math.Max(0, healthBefore - 1));
                    Player.ReceiveDamage(healthLoss);
                    _activeResolutions.Add(CreateEquipmentResolution(
                        "equipment.thorn-bracer.round-end",
                        "Thorn Bracer",
                        healthLoss > 0
                            ? $"Thorn Bracer consumed {healthLoss} HP at round end (minimum 1 HP)."
                            : "Thorn Bracer could not reduce HP below 1."));
                }
                else if (Outcome == BattleOutcome.PlayerVictory
                    || Outcome == BattleOutcome.Draw)
                {
                    int healthBefore = Player.CurrentHealth;
                    Player.RestoreHealth(Player.Stats.MaxHealth);
                    int healingDone = Player.CurrentHealth - healthBefore;
                    _activeResolutions.Add(new SoloComboActionResolution(
                        TimelineActorSide.Player,
                        "equipment.thorn-bracer.battle-end",
                        "Thorn Bracer",
                        _currentTimelineTimeStep,
                        damageDealt: 0,
                        ActionResolutionEffect.Heal,
                        DamageAvoidanceResult.None,
                        DamageResolutionTag.None,
                        statusDisplayName: null,
                        statusTarget: ActionStatusTarget.Self,
                        statusApplied: false,
                        healingDone: healingDone,
                        equipmentEffectMessage:
                            "Thorn Bracer restored HP to full after the successful battle outcome."));
                }
            }

            RecoverAfterRound(out int manaRecovered, out int staminaRecovered);
            AdvanceRoundStatuses();

            if (Outcome == BattleOutcome.Ongoing
                && _equipmentEffects.CompleteOngoingRound())
            {
                _activeResolutions.Add(CreateEquipmentResolution(
                    "equipment.slime-ornament.recharge",
                    "Slime Ornament",
                    "Slime Ornament recharged after two completed rounds."));
            }

            IReadOnlyList<SoloComboActionResolution> completedResolutions =
                Array.AsReadOnly(_activeResolutions.ToArray());

            var result = SoloComboTurnResult.Completed(
                completedResolutions,
                completedSchedule,
                manaRecovered,
                staminaRecovered,
                Outcome);

            _activeSchedule = null;
            _activeResolutionStepIndex = 0;
            _pendingTimingRequest = null;
            _pendingChargeRequest = null;
            _activeResolutions.Clear();

            if (Outcome == BattleOutcome.Ongoing)
            {
                SelectAndLockEnemyIntent();
            }

            return result;
        }

        private SoloComboActionResolution CreateEquipmentResolution(
            string actionId,
            string displayName,
            string message)
        {
            return new SoloComboActionResolution(
                TimelineActorSide.Player,
                actionId,
                displayName,
                _currentTimelineTimeStep,
                damageDealt: 0,
                ActionResolutionEffect.None,
                DamageAvoidanceResult.None,
                DamageResolutionTag.None,
                statusDisplayName: null,
                statusTarget: ActionStatusTarget.Self,
                statusApplied: false,
                equipmentEffectMessage: message);
        }

        private SoloComboTimingRequest FindWindowStartingAt(int timeStep)
        {
            for (int index = 0; index < _activeSchedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = _activeSchedule.Actions[index];
                if (action.IsCanceled || action.Side != TimelineActorSide.Player)
                {
                    continue;
                }

                for (int eventIndex = 0;
                    eventIndex < action.ResolutionEvents.Count;
                    eventIndex++)
                {
                    ScheduledResolutionEvent resolutionEvent =
                        action.ResolutionEvents[eventIndex];
                    if (resolutionEvent.ResolutionWindowStartTime == timeStep)
                    {
                        return new SoloComboTimingRequest(
                            action,
                            eventIndex,
                            resolutionEvent);
                    }
                }
            }

            return null;
        }

        private ScheduledTimelineAction FindChargeStartingAt(int timeStep)
        {
            for (int index = 0; index < _activeSchedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = _activeSchedule.Actions[index];
                if (!action.IsCanceled
                    && action.Side == TimelineActorSide.Player
                    && action.IsChargeable
                    && action.ResolutionTime == timeStep)
                {
                    return action;
                }
            }

            return null;
        }

        private void RecalculateActiveResolutionStepIndex()
        {
            _activeResolutionStepIndex = 0;
            while (_activeResolutionStepIndex < _activeSchedule.ResolutionSteps.Count
                && _activeSchedule.ResolutionSteps[_activeResolutionStepIndex].TimeStep
                    <= _currentTimelineTimeStep)
            {
                _activeResolutionStepIndex++;
            }
        }

        private void SelectAndLockEnemyIntent()
        {
            _currentEnemySequence = _enemyBehavior.SelectSequence(
                Player,
                Enemy,
                _previousEnemySequenceId,
                _enemyRandom.NextDouble());
            _previousEnemySequenceId = _currentEnemySequence.SequenceId;
            EnemyIntent = InitialTimelineScheduleBuilder.BuildEnemyOnly(
                _currentEnemySequence);
        }

        private static ActionResolutionEffect FindDefensiveResolution(
            TimelineResolutionStep step,
            TimelineActorSide side)
        {
            ActionResolutionEffect defense = ActionResolutionEffect.None;

            for (int index = 0; index < step.Actions.Count; index++)
            {
                ScheduledTimelineAction action = step.Actions[index];
                if (action.Side != side
                    || (action.ResolutionEffect != ActionResolutionEffect.Guard
                        && action.ResolutionEffect != ActionResolutionEffect.Evade))
                {
                    continue;
                }

                if (defense != ActionResolutionEffect.None)
                {
                    throw new InvalidOperationException(
                        "A character cannot resolve more than one Guard or Evade point at the same Time Step.");
                }

                defense = action.ResolutionEffect;
            }

            return defense;
        }

        private static DamageAvoidanceResult ResolveDamageAvoidance(
            ActionResolutionEffect defensiveEffect,
            DamageResolutionTag damageTags)
        {
            switch (defensiveEffect)
            {
                case ActionResolutionEffect.Guard:
                    return (damageTags & (DamageResolutionTag.Unguardable
                            | DamageResolutionTag.Overcommit)) == 0
                        ? DamageAvoidanceResult.Guarded
                        : DamageAvoidanceResult.None;
                case ActionResolutionEffect.Evade:
                    return (damageTags & DamageResolutionTag.IgnoresEvade) == 0
                        ? DamageAvoidanceResult.Evaded
                        : DamageAvoidanceResult.None;
                default:
                    return DamageAvoidanceResult.None;
            }
        }

        private int CalculateDamage(
            CombatantState attacker,
            CombatantState defender,
            DamageEffectDefinition damageEffect,
            double defensiveDamageReduction,
            double clashDamageReduction,
            double additionalDamageDealtModifier = 0d,
            bool defenderIsPlayer = false)
        {
            return DamageCalculator.CalculateEffect(
                damageEffect,
                weaponAttack: attacker.Stats.Attack,
                attackModifier: 0d,
                baseDefense: defender.Stats.Defense,
                defenseModifier: defenderIsPlayer
                    ? _equipmentEffects.PlayerDefenseModifier
                    : 0d,
                damageDealtModifiers: attacker.DamageDealtModifiers,
                damageTakenModifiers: defender.DamageTakenModifiers,
                clashDamageReduction: clashDamageReduction,
                configuration: _damageConfiguration,
                additionalApplicableDamageModifier:
                    additionalDamageDealtModifier - defensiveDamageReduction).FinalDamage;
        }

        private static DamageClashDefinition FindActivatedClashAtStep(
            TimelineResolutionStep step,
            TimelineActorSide side)
        {
            bool opposingDamageExists = false;
            DamageClashDefinition clash = null;
            for (int index = 0; index < step.Actions.Count; index++)
            {
                ScheduledTimelineAction action = step.Actions[index];
                if (!action.HasDamage)
                {
                    continue;
                }

                if (action.Side == side && action.Clash != null)
                {
                    clash = action.Clash;
                }
                else if (action.Side != side)
                {
                    opposingDamageExists = true;
                }
            }

            return opposingDamageExists ? clash : null;
        }

        private double GetActiveDefensiveDamageReduction(
            TimelineActorSide defendedSide,
            int timeStep)
        {
            var appliedWindowIds = new HashSet<string>(StringComparer.Ordinal);
            double totalReduction = 0d;

            for (int actionIndex = 0; actionIndex < _activeSchedule.Actions.Count; actionIndex++)
            {
                ScheduledTimelineAction action = _activeSchedule.Actions[actionIndex];
                if (action.Side != defendedSide)
                {
                    continue;
                }

                for (int windowIndex = 0;
                    windowIndex < action.ActiveWindows.Count;
                    windowIndex++)
                {
                    ScheduledActiveWindow window = action.ActiveWindows[windowIndex];
                    if (window.Effect != ActiveWindowEffect.DefensiveState
                        || !window.IsActiveAt(timeStep)
                        || !appliedWindowIds.Add(window.WindowId))
                    {
                        continue;
                    }

                    totalReduction += window.DamageReduction;
                }
            }

            return Math.Min(1d, totalReduction);
        }

        private int GetActiveSuperArmorLevel(
            TimelineActorSide defendedSide,
            int timeStep)
        {
            int strongestLevel = 0;
            for (int actionIndex = 0; actionIndex < _activeSchedule.Actions.Count; actionIndex++)
            {
                ScheduledTimelineAction action = _activeSchedule.Actions[actionIndex];
                if (action.Side != defendedSide)
                {
                    continue;
                }

                for (int windowIndex = 0;
                    windowIndex < action.ActiveWindows.Count;
                    windowIndex++)
                {
                    ScheduledActiveWindow window = action.ActiveWindows[windowIndex];
                    if (window.Effect == ActiveWindowEffect.SuperArmor
                        && window.IsActiveAt(timeStep))
                    {
                        strongestLevel = Math.Max(
                            strongestLevel,
                            window.SuperArmorLevel);
                    }
                }
            }

            return strongestLevel;
        }

        private void AdvanceExistingCooldowns()
        {
            for (int index = 0; index < _cooldowns.Length; index++)
            {
                if (_cooldowns[index] > 0)
                {
                    _cooldowns[index]--;
                }
            }
        }

        private bool HasRequiredItems(ComboConfiguration combo)
        {
            var requiredCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            IReadOnlyList<ComboActionDefinition> actions = combo.GetAssignedActions();
            for (int actionIndex = 0; actionIndex < actions.Count; actionIndex++)
            {
                IReadOnlyList<ActionResolutionDefinition> events =
                    actions[actionIndex].ResolutionEvents;
                for (int eventIndex = 0; eventIndex < events.Count; eventIndex++)
                {
                    ActionItemCostDefinition itemCost = events[eventIndex].ItemCost;
                    if (itemCost == null)
                    {
                        continue;
                    }

                    requiredCounts.TryGetValue(itemCost.ItemId, out int required);
                    requiredCounts[itemCost.ItemId] = checked(required + itemCost.Amount);
                }
            }

            foreach (KeyValuePair<string, int> requirement in requiredCounts)
            {
                if (GetItemCount(requirement.Key) < requirement.Value)
                {
                    return false;
                }
            }

            return true;
        }

        private void RecoverAfterRound(out int manaRecovered, out int staminaRecovered)
        {
            manaRecovered = 0;
            staminaRecovered = 0;

            if (Outcome != BattleOutcome.Ongoing)
            {
                return;
            }

            int manaBeforeRecovery = Player.CurrentMana;
            int staminaBeforeRecovery = Player.CurrentStamina;
            Player.RestoreMana(_manaRecoveryPerTurn);
            int staminaRecovery = checked((int)Math.Round(
                _staminaRecoveryPerTurn * Player.GetStaminaRecoveryMultiplier(),
                MidpointRounding.AwayFromZero));
            Player.RestoreStamina(staminaRecovery);
            manaRecovered = Player.CurrentMana - manaBeforeRecovery;
            staminaRecovered = Player.CurrentStamina - staminaBeforeRecovery;
        }

        private void AdvanceRoundStatuses()
        {
            Player.AdvanceRoundStatuses();
            Enemy.AdvanceRoundStatuses();
        }

        private BattleOutcome EvaluateOutcome()
        {
            return BattleEvaluator.Evaluate(new[] { Player }, new[] { Enemy });
        }

        private void ValidateComboIndex(int comboIndex)
        {
            if (comboIndex < 0 || comboIndex >= _combos.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(comboIndex));
            }
        }

        private static ComboConfiguration[] CopyAndValidateCombos(
            IReadOnlyList<ComboConfiguration> combos)
        {
            if (combos == null)
            {
                throw new ArgumentNullException(nameof(combos));
            }

            if (combos.Count == 0)
            {
                throw new ArgumentException("A Solo Combo battle needs at least one Combo.", nameof(combos));
            }

            var copy = new ComboConfiguration[combos.Count];
            for (int index = 0; index < combos.Count; index++)
            {
                ComboConfiguration combo = combos[index];
                if (combo == null || combo.MainAction == null)
                {
                    throw new ArgumentException(
                        "Every battle Combo must exist and contain a Main Action.",
                        nameof(combos));
                }

                copy[index] = combo;
            }

            return copy;
        }

        private static ComboActionDefinition GetAction(
            ComboConfiguration combo,
            BattleComboActionSlot slot)
        {
            switch (slot)
            {
                case BattleComboActionSlot.Opening:
                    return combo.OpeningAction;
                case BattleComboActionSlot.Main:
                    return combo.MainAction;
                case BattleComboActionSlot.Closing:
                    return combo.ClosingAction;
                case BattleComboActionSlot.Linked:
                    return combo.LinkedAction;
                default:
                    throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        private static ComboConfiguration ReplaceAction(
            ComboConfiguration combo,
            BattleComboActionSlot slot,
            ComboActionDefinition replacement)
        {
            return new ComboConfiguration(
                combo.Name,
                slot == BattleComboActionSlot.Opening
                    ? replacement
                    : combo.OpeningAction,
                slot == BattleComboActionSlot.Main
                    ? replacement
                    : combo.MainAction,
                slot == BattleComboActionSlot.Closing
                    ? replacement
                    : combo.ClosingAction,
                slot == BattleComboActionSlot.Linked
                    ? replacement
                    : combo.LinkedAction,
                combo.LinkedPlacement);
        }

        private static bool ComboSetsMatch(
            IReadOnlyList<ComboConfiguration> left,
            IReadOnlyList<ComboConfiguration> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            for (int index = 0; index < left.Count; index++)
            {
                if (!CombosMatch(left[index], right[index]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool CombosMatch(
            ComboConfiguration left,
            ComboConfiguration right)
        {
            return string.Equals(left.Name, right.Name, StringComparison.Ordinal)
                && ActionIdsMatch(left.OpeningAction, right.OpeningAction)
                && ActionIdsMatch(left.MainAction, right.MainAction)
                && ActionIdsMatch(left.ClosingAction, right.ClosingAction)
                && ActionIdsMatch(left.LinkedAction, right.LinkedAction)
                && left.LinkedPlacement == right.LinkedPlacement;
        }

        private static bool ActionIdsMatch(
            ComboActionDefinition left,
            ComboActionDefinition right)
        {
            return left == null
                ? right == null
                : right != null
                    && string.Equals(
                        left.ActionId,
                        right.ActionId,
                        StringComparison.Ordinal);
        }

        private static Dictionary<string, int> CopyAndValidateItems(
            IReadOnlyDictionary<string, int> startingItems)
        {
            var copy = new Dictionary<string, int>(StringComparer.Ordinal);
            if (startingItems == null)
            {
                return copy;
            }

            foreach (KeyValuePair<string, int> item in startingItems)
            {
                if (string.IsNullOrWhiteSpace(item.Key))
                {
                    throw new ArgumentException(
                        "Starting item IDs cannot be empty.",
                        nameof(startingItems));
                }

                if (item.Value < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(startingItems),
                        "Starting item counts cannot be negative.");
                }

                copy.Add(item.Key, item.Value);
            }

            return copy;
        }

        private static SoloComboActionResolution CreateFailedResolution(
            ScheduledTimelineAction action,
            int timeStep,
            SoloComboResolutionFailure failure,
            string failedRequirementDisplayName)
        {
            return new SoloComboActionResolution(
                action.Side,
                action.ActionId,
                action.DisplayName,
                timeStep,
                damageDealt: 0,
                action.ResolutionEffect,
                DamageAvoidanceResult.None,
                action.DamageTags,
                statusDisplayName: null,
                statusTarget: action.StatusTarget,
                statusApplied: false,
                resolutionFailure: failure,
                failedRequirementDisplayName: failedRequirementDisplayName);
        }

        private static int RequireNonNegative(int value, string parameterName)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "Value cannot be negative.");
            }

            return value;
        }
    }
}
