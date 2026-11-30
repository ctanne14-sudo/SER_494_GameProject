using System;
using System.Collections.Generic;
using SER494.Gameplay.Combat.Damage;

namespace SER494.Gameplay.Combat.SoloCombo
{
    public static class InitialTimelineScheduleBuilder
    {
        public const int AbsoluteTimelineLimit = 100;

        public static InitialTimelineSchedule Build(
            ComboConfiguration playerCombo,
            EnemyActionSequence enemySequence)
        {
            if (playerCombo == null)
            {
                throw new ArgumentNullException(nameof(playerCombo));
            }

            if (playerCombo.MainAction == null)
            {
                throw new ArgumentException(
                    "The player Combo must contain a Main Action.",
                    nameof(playerCombo));
            }

            if (enemySequence == null)
            {
                throw new ArgumentNullException(nameof(enemySequence));
            }

            var actions = new List<ScheduledTimelineAction>(
                playerCombo.GetAssignedActions().Count + enemySequence.Actions.Count);

            int playerCompletionTime = SchedulePlayerActions(playerCombo, actions);
            int enemyCompletionTime = ScheduleEnemyActions(enemySequence.Actions, actions);

            return CreateSchedule(
                actions,
                Math.Max(playerCompletionTime, enemyCompletionTime));
        }

        public static InitialTimelineSchedule BuildEnemyOnly(
            EnemyActionSequence enemySequence)
        {
            if (enemySequence == null)
            {
                throw new ArgumentNullException(nameof(enemySequence));
            }

            var actions = new List<ScheduledTimelineAction>(enemySequence.Actions.Count);
            int completionTime = ScheduleEnemyActions(enemySequence.Actions, actions);
            return CreateSchedule(actions, completionTime);
        }

        public static InitialTimelineSchedule BuildRestTurn(
            EnemyActionSequence enemySequence,
            int maximumStamina)
        {
            if (enemySequence == null)
            {
                throw new ArgumentNullException(nameof(enemySequence));
            }

            if (maximumStamina < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumStamina));
            }

            var actions = new List<ScheduledTimelineAction>(
                enemySequence.Actions.Count + 1);
            int enemyCompletionTime = ScheduleEnemyActions(enemySequence.Actions, actions);
            var resolutions = new[]
            {
                new ScheduledResolutionEvent(
                    30,
                    null,
                    ActionResolutionEffect.RestoreStamina,
                    DamageResolutionTag.None,
                    null,
                    ActionStatusTarget.Self,
                    null,
                    null,
                    null,
                    null,
                    staminaRecovery: maximumStamina),
                new ScheduledResolutionEvent(
                    30,
                    null,
                    ActionResolutionEffect.Heal,
                    DamageResolutionTag.None,
                    null,
                    ActionStatusTarget.Self,
                    null,
                    null,
                    null,
                    null,
                    healing: ActionHealingDefinition.MaximumHealthPercentage(0.20d))
            };
            var uninterruptibleRest = new[]
            {
                new DisruptionResponseSegmentDefinition(
                    1,
                    30,
                    ActionDisruptionResponse.Continue,
                    ActionDisruptionResponse.Continue,
                    ActionDisruptionResponse.Continue)
            };
            actions.Add(new ScheduledTimelineAction(
                TimelineActorSide.Player,
                0,
                "special.rest",
                "Rest",
                0,
                30,
                30,
                null,
                ActionResolutionEffect.RestoreStamina,
                DamageResolutionTag.None,
                null,
                ActionStatusTarget.Self,
                disruptionResponseSegments: uninterruptibleRest,
                resolutionEvents: resolutions));

            return CreateSchedule(actions, Math.Max(30, enemyCompletionTime));
        }

        public static InitialTimelineSchedule SelectResolutionTime(
            InitialTimelineSchedule schedule,
            TimelineActorSide side,
            int sequenceIndex,
            int selectedTime)
        {
            ScheduledTimelineAction action = FindAction(schedule, side, sequenceIndex);
            int resolutionEventIndex = FindFirstResolutionWindowIndex(action);
            return SelectResolutionTime(
                schedule,
                side,
                sequenceIndex,
                resolutionEventIndex,
                selectedTime);
        }

        public static InitialTimelineSchedule SelectResolutionTime(
            InitialTimelineSchedule schedule,
            TimelineActorSide side,
            int sequenceIndex,
            int resolutionEventIndex,
            int selectedTime)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            var actions = new List<ScheduledTimelineAction>(schedule.Actions.Count);
            bool replaced = false;
            for (int index = 0; index < schedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = schedule.Actions[index];
                if (action.Side == side && action.SequenceIndex == sequenceIndex)
                {
                    if (resolutionEventIndex < 0
                        || resolutionEventIndex >= action.ResolutionEvents.Count)
                    {
                        throw new ArgumentOutOfRangeException(nameof(resolutionEventIndex));
                    }

                    ScheduledResolutionEvent selectedEvent =
                        action.ResolutionEvents[resolutionEventIndex];
                    if (!selectedEvent.HasResolutionWindow
                        || selectedTime < selectedEvent.ResolutionWindowStartTime.Value
                        || selectedTime > selectedEvent.ResolutionWindowEndTime.Value)
                    {
                        throw new ArgumentOutOfRangeException(nameof(selectedTime));
                    }

                    action = new ScheduledTimelineAction(
                        action.Side,
                        action.SequenceIndex,
                        action.ActionId,
                        action.DisplayName,
                        action.StartTime,
                        action.EndTime,
                        selectedTime,
                        action.DamageEffect,
                        action.ResolutionEffect,
                        action.DamageTags,
                        action.StatusEffect,
                        action.StatusTarget,
                        resolutionWindowStartTime: null,
                        resolutionWindowEndTime: null,
                        chargeLevels: action.ChargeLevels,
                        activeWindows: action.ActiveWindows,
                        onHitDisruption: action.OnHitDisruption,
                        disruptionResponseSegments: action.DisruptionResponseSegments,
                        accumulatedPauseDuration: action.AccumulatedPauseDuration,
                        disruptionPauses: action.DisruptionPauses,
                        restarts: action.Restarts,
                        requiredCompletedSequenceIndex: action.RequiredCompletedSequenceIndex,
                        cancellation: action.Cancellation,
                        onGuardedDisruption: action.OnGuardedDisruption,
                        clash: action.Clash,
                        onEvadedDisruption: action.OnEvadedDisruption,
                        resolutionEvents: TransformResolutionEvents(
                            action.ResolutionEvents,
                            (time, index) => index == resolutionEventIndex
                                ? selectedTime
                                : time,
                            damageScale: 1d,
                            clearResolutionWindowIndex: resolutionEventIndex));
                    replaced = true;
                }

                actions.Add(action);
            }

            if (!replaced)
            {
                throw new ArgumentException("The requested Resolution Window was not found.");
            }

            return CreateSchedule(actions, schedule.CompletionTime);
        }

        private static ScheduledTimelineAction FindAction(
            InitialTimelineSchedule schedule,
            TimelineActorSide side,
            int sequenceIndex)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            for (int index = 0; index < schedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = schedule.Actions[index];
                if (action.Side == side && action.SequenceIndex == sequenceIndex)
                {
                    return action;
                }
            }

            throw new ArgumentException("The requested scheduled Action was not found.");
        }

        private static int FindFirstResolutionWindowIndex(ScheduledTimelineAction action)
        {
            for (int index = 0; index < action.ResolutionEvents.Count; index++)
            {
                if (action.ResolutionEvents[index].HasResolutionWindow)
                {
                    return index;
                }
            }

            throw new ArgumentException("The requested Resolution Window was not found.");
        }

        public static InitialTimelineSchedule ApplyChargeLevel(
            InitialTimelineSchedule schedule,
            TimelineActorSide side,
            int sequenceIndex,
            int chargeLevel)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            ScheduledTimelineAction selectedAction = null;
            for (int index = 0; index < schedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = schedule.Actions[index];
                if (action.Side == side && action.SequenceIndex == sequenceIndex)
                {
                    selectedAction = action;
                    break;
                }
            }

            if (selectedAction == null || !selectedAction.IsChargeable)
            {
                throw new ArgumentException("The requested chargeable Action was not found.");
            }

            if (chargeLevel < 0 || chargeLevel > selectedAction.ChargeLevels.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(chargeLevel));
            }

            int additionalTimelineCost = chargeLevel == 0
                ? 0
                : selectedAction.ChargeLevels[chargeLevel - 1].AdditionalTimelineCost;
            double damageScale = chargeLevel == 0
                ? 1d
                : selectedAction.ChargeLevels[chargeLevel - 1].DamageMultiplierScale;
            var actions = new List<ScheduledTimelineAction>(schedule.Actions.Count);
            int completionTime = 0;

            for (int index = 0; index < schedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = schedule.Actions[index];
                int shift = action.Side == side && action.SequenceIndex > sequenceIndex
                    ? additionalTimelineCost
                    : 0;

                if (action == selectedAction)
                {
                    action = CopyScheduledAction(
                        action,
                        startShift: 0,
                        endShift: additionalTimelineCost,
                        resolutionShift: additionalTimelineCost,
                        damageScale,
                        keepChargeLevels: false);
                }
                else if (shift > 0)
                {
                    action = CopyScheduledAction(
                        action,
                        startShift: shift,
                        endShift: shift,
                        resolutionShift: shift,
                        damageScale: 1d,
                        keepChargeLevels: true);
                }

                actions.Add(action);
                completionTime = Math.Max(completionTime, action.EndTime);
            }

            if (completionTime > AbsoluteTimelineLimit)
            {
                throw new InvalidOperationException(
                    $"Charge Level {chargeLevel} would extend the Timeline beyond "
                    + $"the absolute limit of {AbsoluteTimelineLimit}.");
            }

            return CreateSchedule(actions, completionTime);
        }

        public static InitialTimelineSchedule ApplyPauseAndResume(
            InitialTimelineSchedule schedule,
            TimelineActorSide side,
            int sequenceIndex,
            int disruptionTime,
            int duration,
            ActionDisruptionType disruptionType)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            if (duration <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }

            var actions = new List<ScheduledTimelineAction>(schedule.Actions.Count);
            bool found = false;
            int completionTime = 0;
            for (int index = 0; index < schedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = schedule.Actions[index];
                if (action.Side == side && action.SequenceIndex == sequenceIndex)
                {
                    found = true;
                    action = PauseScheduledAction(
                        action,
                        disruptionTime,
                        duration,
                        disruptionType);
                }
                else if (action.Side == side && action.SequenceIndex > sequenceIndex)
                {
                    action = CopyScheduledAction(
                        action,
                        startShift: duration,
                        endShift: duration,
                        resolutionShift: duration,
                        damageScale: 1d,
                        keepChargeLevels: true);
                }

                actions.Add(action);
                completionTime = Math.Max(completionTime, action.EndTime);
            }

            if (!found)
            {
                throw new ArgumentException("The Action to pause was not found.");
            }

            if (completionTime > AbsoluteTimelineLimit)
            {
                throw new InvalidOperationException(
                    $"Action Disruption would extend the Timeline beyond the absolute limit of {AbsoluteTimelineLimit}.");
            }

            return CreateSchedule(actions, completionTime);
        }

        public static InitialTimelineSchedule ApplyRestartAction(
            InitialTimelineSchedule schedule,
            TimelineActorSide side,
            int sequenceIndex,
            int disruptionTime,
            int duration,
            ActionDisruptionType disruptionType)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            if (duration <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }

            var actions = new List<ScheduledTimelineAction>(schedule.Actions.Count);
            bool found = false;
            int scheduleShift = 0;
            int completionTime = 0;
            for (int index = 0; index < schedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = schedule.Actions[index];
                if (action.Side == side && action.SequenceIndex == sequenceIndex)
                {
                    found = true;
                    int previousEndTime = action.EndTime;
                    action = RestartScheduledAction(
                        action,
                        disruptionTime,
                        duration,
                        disruptionType);
                    scheduleShift = checked(action.EndTime - previousEndTime);
                }
                else if (action.Side == side && action.SequenceIndex > sequenceIndex)
                {
                    action = CopyScheduledAction(
                        action,
                        startShift: scheduleShift,
                        endShift: scheduleShift,
                        resolutionShift: scheduleShift,
                        damageScale: 1d,
                        keepChargeLevels: true);
                }

                actions.Add(action);
                completionTime = Math.Max(completionTime, action.EndTime);
            }

            if (!found)
            {
                throw new ArgumentException("The Action to restart was not found.");
            }

            if (completionTime > AbsoluteTimelineLimit)
            {
                throw new InvalidOperationException(
                    $"Action Disruption would extend the Timeline beyond the absolute limit of {AbsoluteTimelineLimit}.");
            }

            return CreateSchedule(actions, completionTime);
        }

        public static InitialTimelineSchedule ApplyCancelAction(
            InitialTimelineSchedule schedule,
            TimelineActorSide side,
            int sequenceIndex,
            int disruptionTime,
            int duration,
            ActionDisruptionType disruptionType)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            if (duration <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }

            var actions = new List<ScheduledTimelineAction>(schedule.Actions.Count);
            bool found = false;
            int continuationTime = checked(disruptionTime + duration);
            int completionTime = 0;
            for (int index = 0; index < schedule.Actions.Count; index++)
            {
                ScheduledTimelineAction action = schedule.Actions[index];
                if (action.Side == side && action.SequenceIndex == sequenceIndex)
                {
                    found = true;
                    action = CancelScheduledAction(
                        action,
                        disruptionTime,
                        continuationTime,
                        disruptionType,
                        dependencyFailed: false);
                }
                else if (action.Side == side && action.SequenceIndex > sequenceIndex)
                {
                    if (action.RequiredCompletedSequenceIndex == sequenceIndex)
                    {
                        action = CancelScheduledAction(
                            action,
                            disruptionTime,
                            continuationTime,
                            disruptionType,
                            dependencyFailed: true);
                    }
                    else
                    {
                        int shift = checked(continuationTime - action.StartTime);
                        action = CopyScheduledAction(
                            action,
                            startShift: shift,
                            endShift: shift,
                            resolutionShift: shift,
                            damageScale: 1d,
                            keepChargeLevels: true);
                        continuationTime = action.EndTime;
                    }
                }

                actions.Add(action);
                if (!action.IsCanceled)
                {
                    completionTime = Math.Max(completionTime, action.EndTime);
                }
                else if (!action.Cancellation.DependencyFailed)
                {
                    completionTime = Math.Max(
                        completionTime,
                        action.Cancellation.RecoveryEndTime);
                }

                for (int windowIndex = 0;
                    windowIndex < action.ActiveWindows.Count;
                    windowIndex++)
                {
                    completionTime = Math.Max(
                        completionTime,
                        action.ActiveWindows[windowIndex].EffectiveEndTime);
                }
            }

            if (!found)
            {
                throw new ArgumentException("The Action to cancel was not found.");
            }

            if (completionTime > AbsoluteTimelineLimit)
            {
                throw new InvalidOperationException(
                    $"Action Disruption would extend the Timeline beyond the absolute limit of {AbsoluteTimelineLimit}.");
            }

            return CreateSchedule(actions, completionTime);
        }

        private static InitialTimelineSchedule CreateSchedule(
            List<ScheduledTimelineAction> actions,
            int completionTime)
        {
            ValidateMutuallyExclusiveResolutionEffects(actions);
            var actionsByTime = new SortedDictionary<int, List<ScheduledTimelineAction>>();
            for (int index = 0; index < actions.Count; index++)
            {
                ScheduledTimelineAction action = actions[index];
                if (action.IsCanceled)
                {
                    continue;
                }

                for (int resolutionIndex = 0;
                    resolutionIndex < action.ResolutionEvents.Count;
                    resolutionIndex++)
                {
                    ScheduledResolutionEvent resolution =
                        action.ResolutionEvents[resolutionIndex];
                    int resolutionTime = resolution.Time;
                    if (!actionsByTime.TryGetValue(
                            resolutionTime,
                            out List<ScheduledTimelineAction> sameTimeActions))
                    {
                        sameTimeActions = new List<ScheduledTimelineAction>();
                        actionsByTime.Add(resolutionTime, sameTimeActions);
                    }

                    sameTimeActions.Add(action.UsesPrimaryResolutionData(resolution)
                        ? action
                        : action.CreateResolutionView(resolution));
                }
            }

            var steps = new List<TimelineResolutionStep>(actionsByTime.Count);
            foreach (KeyValuePair<int, List<ScheduledTimelineAction>> pair in actionsByTime)
            {
                steps.Add(new TimelineResolutionStep(
                    pair.Key,
                    Array.AsReadOnly(pair.Value.ToArray())));
            }

            return new InitialTimelineSchedule(
                Array.AsReadOnly(actions.ToArray()),
                Array.AsReadOnly(steps.ToArray()),
                completionTime);
        }

        private static void ValidateMutuallyExclusiveResolutionEffects(
            IReadOnlyList<ScheduledTimelineAction> actions)
        {
            var playerOccupancy =
                new Dictionary<int, (ActionResolutionEffect Effect, int SequenceIndex)>();
            var enemyOccupancy =
                new Dictionary<int, (ActionResolutionEffect Effect, int SequenceIndex)>();

            for (int index = 0; index < actions.Count; index++)
            {
                ScheduledTimelineAction action = actions[index];
                if (action.IsCanceled)
                {
                    continue;
                }

                IDictionary<int, (ActionResolutionEffect Effect, int SequenceIndex)> occupancy =
                    action.Side == TimelineActorSide.Player
                        ? playerOccupancy
                        : enemyOccupancy;
                for (int resolutionIndex = 0;
                    resolutionIndex < action.ResolutionEvents.Count;
                    resolutionIndex++)
                {
                    ScheduledResolutionEvent resolution =
                        action.ResolutionEvents[resolutionIndex];
                    if (resolution.Effect != ActionResolutionEffect.Damage
                        && resolution.Effect != ActionResolutionEffect.Guard
                        && resolution.Effect != ActionResolutionEffect.Evade)
                    {
                        continue;
                    }

                    if (occupancy.TryGetValue(
                            resolution.Time,
                            out (ActionResolutionEffect Effect, int SequenceIndex) existing)
                        && (existing.Effect != ActionResolutionEffect.Damage
                            || resolution.Effect != ActionResolutionEffect.Damage
                            || existing.SequenceIndex != action.SequenceIndex))
                    {
                        throw new InvalidOperationException(
                            "Damage cannot overlap Guard or Evade, defensive Resolution Points "
                            + "cannot overlap, and separate Actions cannot share a Resolution "
                            + "Time for the same character.");
                    }

                    occupancy[resolution.Time] =
                        (resolution.Effect, action.SequenceIndex);
                }
            }
        }

        private static int SchedulePlayerActions(
            ComboConfiguration combo,
            ICollection<ScheduledTimelineAction> destination)
        {
            IReadOnlyList<ComboActionDefinition> definitions = combo.BuildExecutionOrder();
            int currentTime = 0;
            for (int index = 0; index < definitions.Count; index++)
            {
                ComboActionDefinition definition = definitions[index];
                int endTime = checked(currentTime + definition.TimelineCost);
                int? requiredCompletedSequenceIndex = ReferenceEquals(
                    definition,
                    combo.LinkedAction)
                        ? (int?)(index - 1)
                        : null;
                destination.Add(new ScheduledTimelineAction(
                    TimelineActorSide.Player,
                    index,
                    definition.ActionId,
                    definition.DisplayName,
                    currentTime,
                    endTime,
                    checked(currentTime + (definition.ResolutionWindowStart
                        ?? definition.SustainedAttack?.FirstHitOffset
                        ?? definition.ResolutionOffset)),
                    definition.DamageEffect,
                    definition.ResolutionEffect,
                    definition.DamageTags,
                    definition.StatusEffect,
                    definition.StatusTarget,
                    definition.ResolutionWindowStart.HasValue
                        ? (int?)checked(currentTime + definition.ResolutionWindowStart.Value)
                        : null,
                    definition.ResolutionWindowEnd.HasValue
                        ? (int?)checked(currentTime + definition.ResolutionWindowEnd.Value)
                        : null,
                    definition.ChargeLevels,
                    ScheduleActiveWindows(definition.ActiveWindows, currentTime),
                    definition.OnHitDisruption,
                    definition.DisruptionResponseSegments,
                    requiredCompletedSequenceIndex: requiredCompletedSequenceIndex,
                    onGuardedDisruption: definition.OnGuardedDisruption,
                    clash: definition.Clash,
                    onEvadedDisruption: definition.OnEvadedDisruption,
                    resolutionTimes: ScheduleResolutionTimes(
                        definition.SustainedAttack,
                        currentTime,
                        definition.ResolutionOffset),
                    resolutionEvents: definition.SustainedAttack == null
                        ? ScheduleResolutionEvents(
                            definition.ResolutionEvents,
                            currentTime,
                            definition.ResolutionWindowStart,
                            definition.ResolutionWindowEnd)
                        : null));
                currentTime = endTime;
            }

            return currentTime;
        }

        private static int ScheduleEnemyActions(
            IReadOnlyList<EnemyActionDefinition> definitions,
            ICollection<ScheduledTimelineAction> destination)
        {
            int currentTime = 0;
            for (int index = 0; index < definitions.Count; index++)
            {
                EnemyActionDefinition definition = definitions[index];
                int endTime = checked(currentTime + definition.TimelineCost);
                destination.Add(new ScheduledTimelineAction(
                    TimelineActorSide.Enemy,
                    index,
                    definition.ActionId,
                    definition.DisplayName,
                    currentTime,
                    endTime,
                    checked(currentTime + (definition.SustainedAttack?.FirstHitOffset
                        ?? definition.ResolutionOffset)),
                    definition.DamageEffect,
                    definition.ResolutionEffect,
                    definition.DamageTags,
                    definition.StatusEffect,
                    definition.StatusTarget,
                    activeWindows: ScheduleActiveWindows(
                        definition.ActiveWindows,
                        currentTime),
                    onHitDisruption: definition.OnHitDisruption,
                    disruptionResponseSegments: definition.DisruptionResponseSegments,
                    onGuardedDisruption: definition.OnGuardedDisruption,
                    clash: definition.Clash,
                    onEvadedDisruption: definition.OnEvadedDisruption,
                    resolutionTimes: ScheduleResolutionTimes(
                        definition.SustainedAttack,
                        currentTime,
                        definition.ResolutionOffset),
                    resolutionEvents: definition.SustainedAttack == null
                        ? ScheduleResolutionEvents(
                            definition.ResolutionEvents,
                            currentTime,
                            legacyPrimaryWindowStart: null,
                            legacyPrimaryWindowEnd: null)
                        : null));
                currentTime = endTime;
            }

            return currentTime;
        }

        private static ScheduledTimelineAction CopyScheduledAction(
            ScheduledTimelineAction action,
            int startShift,
            int endShift,
            int resolutionShift,
            double damageScale,
            bool keepChargeLevels)
        {
            return new ScheduledTimelineAction(
                action.Side,
                action.SequenceIndex,
                action.ActionId,
                action.DisplayName,
                checked(action.StartTime + startShift),
                checked(action.EndTime + endShift),
                checked(action.ResolutionTime + resolutionShift),
                ScaleDamageEffect(action.DamageEffect, damageScale),
                action.ResolutionEffect,
                action.DamageTags,
                action.StatusEffect,
                action.StatusTarget,
                action.ResolutionWindowStartTime.HasValue
                    ? (int?)checked(action.ResolutionWindowStartTime.Value + resolutionShift)
                    : null,
                action.ResolutionWindowEndTime.HasValue
                    ? (int?)checked(action.ResolutionWindowEndTime.Value + resolutionShift)
                    : null,
                keepChargeLevels
                    ? action.ChargeLevels
                    : Array.Empty<ComboActionChargeLevelDefinition>(),
                TransformActiveWindowsForCharge(
                    action.ActiveWindows,
                    resolutionShift,
                    checked(endShift - startShift)),
                action.OnHitDisruption,
                ExtendDisruptionResponseSegmentsForCharge(
                    action.DisruptionResponseSegments,
                    checked(endShift - startShift)),
                action.AccumulatedPauseDuration,
                ShiftDisruptionPauses(action.DisruptionPauses, startShift),
                ShiftActionRestarts(action.Restarts, startShift),
                action.RequiredCompletedSequenceIndex,
                ShiftCancellation(action.Cancellation, startShift),
                action.OnGuardedDisruption,
                action.Clash,
                action.OnEvadedDisruption,
                ShiftResolutionTimes(action.ResolutionTimes, resolutionShift),
                TransformResolutionEvents(
                    action.ResolutionEvents,
                    time => checked(time + resolutionShift),
                    damageScale));
        }

        private static IReadOnlyList<DisruptionResponseSegmentDefinition>
            ExtendDisruptionResponseSegmentsForCharge(
                IReadOnlyList<DisruptionResponseSegmentDefinition> source,
                int additionalTimelineCost)
        {
            if (additionalTimelineCost <= 0 || source.Count == 0)
            {
                return source;
            }

            // Charge time is inserted before the authored Action timeline. It inherits
            // the response at local T1, while every later response boundary moves back.
            var extended = new DisruptionResponseSegmentDefinition[source.Count];
            for (int index = 0; index < source.Count; index++)
            {
                DisruptionResponseSegmentDefinition segment = source[index];
                int startOffset = index == 0
                    ? segment.StartOffset
                    : checked(segment.StartOffset + additionalTimelineCost);
                int endOffset = checked(segment.EndOffset + additionalTimelineCost);
                extended[index] = new DisruptionResponseSegmentDefinition(
                    startOffset,
                    endOffset,
                    segment.FlinchResponse,
                    segment.StaggerResponse,
                    segment.KnockdownResponse);
            }

            return Array.AsReadOnly(extended);
        }

        private static ScheduledTimelineAction PauseScheduledAction(
            ScheduledTimelineAction action,
            int disruptionTime,
            int duration,
            ActionDisruptionType disruptionType)
        {
            int resolutionShift = action.ResolutionTime > disruptionTime ? duration : 0;
            int? windowStart = action.ResolutionWindowStartTime;
            int? windowEnd = action.ResolutionWindowEndTime;
            if (windowStart.HasValue && windowStart.Value > disruptionTime)
            {
                windowStart = checked(windowStart.Value + duration);
                windowEnd = checked(windowEnd.Value + duration);
            }

            var pauses = new ScheduledDisruptionPause[action.DisruptionPauses.Count + 1];
            for (int index = 0; index < action.DisruptionPauses.Count; index++)
            {
                pauses[index] = action.DisruptionPauses[index];
            }

            pauses[pauses.Length - 1] = new ScheduledDisruptionPause(
                disruptionType,
                disruptionTime,
                duration);

            return new ScheduledTimelineAction(
                action.Side,
                action.SequenceIndex,
                action.ActionId,
                action.DisplayName,
                action.StartTime,
                checked(action.EndTime + duration),
                checked(action.ResolutionTime + resolutionShift),
                action.DamageEffect,
                action.ResolutionEffect,
                action.DamageTags,
                action.StatusEffect,
                action.StatusTarget,
                windowStart,
                windowEnd,
                action.ChargeLevels,
                ApplyActiveWindowInterruption(
                    action.ActiveWindows,
                    action.StartTime,
                    disruptionTime,
                    checked(disruptionTime + duration),
                    shiftFutureWindowsBy: duration,
                    replayAtTime: null,
                    cancelFutureWindows: false),
                action.OnHitDisruption,
                action.DisruptionResponseSegments,
                checked(action.AccumulatedPauseDuration + duration),
                Array.AsReadOnly(pauses),
                action.Restarts,
                action.RequiredCompletedSequenceIndex,
                action.Cancellation,
                action.OnGuardedDisruption,
                action.Clash,
                action.OnEvadedDisruption,
                PauseResolutionTimes(
                    action.ResolutionTimes,
                    disruptionTime,
                    duration),
                TransformResolutionEvents(
                    action.ResolutionEvents,
                    time => time > disruptionTime
                        ? checked(time + duration)
                        : time,
                    damageScale: 1d));
        }

        private static ScheduledTimelineAction RestartScheduledAction(
            ScheduledTimelineAction action,
            int disruptionTime,
            int duration,
            ActionDisruptionType disruptionType)
        {
            int restartTime = checked(disruptionTime + duration);
            int actionDuration = action.GetLocalTimeAt(action.EndTime);
            int resolutionOffset = action.GetLocalTimeAt(action.ResolutionTime);
            var restarts = new ScheduledActionRestart[action.Restarts.Count + 1];
            for (int index = 0; index < action.Restarts.Count; index++)
            {
                restarts[index] = action.Restarts[index];
            }

            restarts[restarts.Length - 1] = new ScheduledActionRestart(
                disruptionType,
                action.StartTime,
                disruptionTime,
                restartTime);

            return new ScheduledTimelineAction(
                action.Side,
                action.SequenceIndex,
                action.ActionId,
                action.DisplayName,
                restartTime,
                checked(restartTime + actionDuration),
                checked(restartTime + resolutionOffset),
                action.DamageEffect,
                action.ResolutionEffect,
                action.DamageTags,
                action.StatusEffect,
                action.StatusTarget,
                action.ResolutionWindowStartTime.HasValue
                    ? (int?)checked(restartTime
                        + action.GetLocalTimeAt(action.ResolutionWindowStartTime.Value))
                    : null,
                action.ResolutionWindowEndTime.HasValue
                    ? (int?)checked(restartTime
                        + action.GetLocalTimeAt(action.ResolutionWindowEndTime.Value))
                    : null,
                action.ChargeLevels,
                ApplyActiveWindowInterruption(
                    action.ActiveWindows,
                    action.StartTime,
                    disruptionTime,
                    restartTime,
                    shiftFutureWindowsBy: 0,
                    replayAtTime: restartTime,
                    cancelFutureWindows: true),
                action.OnHitDisruption,
                action.DisruptionResponseSegments,
                accumulatedPauseDuration: 0,
                disruptionPauses: Array.Empty<ScheduledDisruptionPause>(),
                restarts: Array.AsReadOnly(restarts),
                requiredCompletedSequenceIndex: action.RequiredCompletedSequenceIndex,
                onGuardedDisruption: action.OnGuardedDisruption,
                clash: action.Clash,
                onEvadedDisruption: action.OnEvadedDisruption,
                resolutionTimes: RestartResolutionTimes(
                    action,
                    restartTime),
                resolutionEvents: TransformResolutionEvents(
                    action.ResolutionEvents,
                    time => checked(restartTime + action.GetLocalTimeAt(time)),
                    damageScale: 1d));
        }

        private static ScheduledTimelineAction CancelScheduledAction(
            ScheduledTimelineAction action,
            int cancellationTime,
            int recoveryEndTime,
            ActionDisruptionType disruptionType,
            bool dependencyFailed)
        {
            return new ScheduledTimelineAction(
                action.Side,
                action.SequenceIndex,
                action.ActionId,
                action.DisplayName,
                action.StartTime,
                dependencyFailed ? action.EndTime : recoveryEndTime,
                action.ResolutionTime,
                action.DamageEffect,
                action.ResolutionEffect,
                action.DamageTags,
                action.StatusEffect,
                action.StatusTarget,
                action.ResolutionWindowStartTime,
                action.ResolutionWindowEndTime,
                action.ChargeLevels,
                ApplyActiveWindowInterruption(
                    action.ActiveWindows,
                    action.StartTime,
                    cancellationTime,
                    recoveryEndTime,
                    shiftFutureWindowsBy: 0,
                    replayAtTime: null,
                    cancelFutureWindows: true),
                action.OnHitDisruption,
                action.DisruptionResponseSegments,
                action.AccumulatedPauseDuration,
                action.DisruptionPauses,
                action.Restarts,
                action.RequiredCompletedSequenceIndex,
                new ScheduledActionCancellation(
                    disruptionType,
                    action.StartTime,
                    action.EndTime,
                    cancellationTime,
                    recoveryEndTime,
                    dependencyFailed),
                action.OnGuardedDisruption,
                action.Clash,
                action.OnEvadedDisruption,
                action.ResolutionTimes,
                action.ResolutionEvents);
        }

        private static IReadOnlyList<int> ScheduleResolutionTimes(
            SustainedAttackDefinition sustainedAttack,
            int actionStartTime,
            int fallbackResolutionOffset)
        {
            if (sustainedAttack == null)
            {
                return new[] { checked(actionStartTime + fallbackResolutionOffset) };
            }

            IReadOnlyList<int> offsets = sustainedAttack.BuildHitOffsets();
            var times = new int[offsets.Count];
            for (int index = 0; index < offsets.Count; index++)
            {
                times[index] = checked(actionStartTime + offsets[index]);
            }

            return Array.AsReadOnly(times);
        }

        private static IReadOnlyList<ScheduledResolutionEvent> ScheduleResolutionEvents(
            IReadOnlyList<ActionResolutionDefinition> definitions,
            int actionStartTime,
            int? legacyPrimaryWindowStart = null,
            int? legacyPrimaryWindowEnd = null)
        {
            var scheduled = new ScheduledResolutionEvent[definitions.Count];
            for (int index = 0; index < definitions.Count; index++)
            {
                ActionResolutionDefinition definition = definitions[index];
                int? eventWindowStart = definition.ResolutionWindowStart.HasValue
                    ? (int?)checked(actionStartTime + definition.ResolutionWindowStart.Value)
                    : index == 0 && legacyPrimaryWindowStart.HasValue
                        ? (int?)checked(actionStartTime + legacyPrimaryWindowStart.Value)
                        : null;
                int? eventWindowEnd = definition.ResolutionWindowEnd.HasValue
                    ? (int?)checked(actionStartTime + definition.ResolutionWindowEnd.Value)
                    : index == 0 && legacyPrimaryWindowEnd.HasValue
                        ? (int?)checked(actionStartTime + legacyPrimaryWindowEnd.Value)
                        : null;
                scheduled[index] = new ScheduledResolutionEvent(
                    checked(actionStartTime + definition.Offset),
                    definition.DamageEffect,
                    definition.Effect,
                    definition.DamageTags,
                    definition.StatusEffect,
                    definition.StatusTarget,
                    definition.OnHitDisruption,
                    definition.OnGuardedDisruption,
                    definition.Clash,
                    definition.OnEvadedDisruption,
                    healingAmount: 0,
                    itemCost: definition.ItemCost,
                    healing: definition.Healing,
                    staminaRecovery: definition.StaminaRecovery,
                    resolutionWindowStartTime: eventWindowStart,
                    resolutionWindowEndTime: eventWindowEnd);
            }

            return Array.AsReadOnly(scheduled);
        }

        private static IReadOnlyList<int> ShiftResolutionTimes(
            IReadOnlyList<int> source,
            int shift)
        {
            var shifted = new int[source.Count];
            for (int index = 0; index < source.Count; index++)
            {
                shifted[index] = checked(source[index] + shift);
            }

            return Array.AsReadOnly(shifted);
        }

        private static IReadOnlyList<ScheduledResolutionEvent> TransformResolutionEvents(
            IReadOnlyList<ScheduledResolutionEvent> source,
            Func<int, int> transformTime,
            double damageScale)
        {
            return TransformResolutionEvents(
                source,
                (time, _) => transformTime(time),
                damageScale);
        }

        private static IReadOnlyList<ScheduledResolutionEvent> TransformResolutionEvents(
            IReadOnlyList<ScheduledResolutionEvent> source,
            Func<int, int, int> transformTime,
            double damageScale,
            int? clearResolutionWindowIndex = null)
        {
            var transformed = new ScheduledResolutionEvent[source.Count];
            for (int index = 0; index < source.Count; index++)
            {
                ScheduledResolutionEvent resolution = source[index];
                int? eventWindowStart = clearResolutionWindowIndex == index
                    ? (int?)null
                    : resolution.ResolutionWindowStartTime.HasValue
                        ? (int?)transformTime(
                            resolution.ResolutionWindowStartTime.Value,
                            index)
                        : null;
                int? eventWindowEnd = clearResolutionWindowIndex == index
                    ? (int?)null
                    : resolution.ResolutionWindowEndTime.HasValue
                        ? (int?)transformTime(
                            resolution.ResolutionWindowEndTime.Value,
                            index)
                        : null;
                transformed[index] = new ScheduledResolutionEvent(
                    transformTime(resolution.Time, index),
                    ScaleDamageEffect(resolution.DamageEffect, damageScale),
                    resolution.Effect,
                    resolution.DamageTags,
                    resolution.StatusEffect,
                    resolution.StatusTarget,
                    resolution.OnHitDisruption,
                    resolution.OnGuardedDisruption,
                    resolution.Clash,
                    resolution.OnEvadedDisruption,
                    healingAmount: 0,
                    itemCost: resolution.ItemCost,
                    healing: resolution.Healing,
                    staminaRecovery: resolution.StaminaRecovery,
                    resolutionWindowStartTime: eventWindowStart,
                    resolutionWindowEndTime: eventWindowEnd);
            }

            return Array.AsReadOnly(transformed);
        }

        private static IReadOnlyList<int> PauseResolutionTimes(
            IReadOnlyList<int> source,
            int disruptionTime,
            int duration)
        {
            var shifted = new int[source.Count];
            for (int index = 0; index < source.Count; index++)
            {
                shifted[index] = source[index] > disruptionTime
                    ? checked(source[index] + duration)
                    : source[index];
            }

            return Array.AsReadOnly(shifted);
        }

        private static IReadOnlyList<int> RestartResolutionTimes(
            ScheduledTimelineAction action,
            int restartTime)
        {
            var restarted = new int[action.ResolutionTimes.Count];
            for (int index = 0; index < action.ResolutionTimes.Count; index++)
            {
                restarted[index] = checked(
                    restartTime + action.GetLocalTimeAt(action.ResolutionTimes[index]));
            }

            return Array.AsReadOnly(restarted);
        }

        private static DamageEffectDefinition ScaleDamageEffect(
            DamageEffectDefinition damageEffect,
            double scale)
        {
            if (damageEffect == null || Math.Abs(scale - 1d) < double.Epsilon)
            {
                return damageEffect;
            }

            var components = new DamageComponentDefinition[damageEffect.Components.Count];
            for (int index = 0; index < components.Length; index++)
            {
                DamageComponentDefinition component = damageEffect.Components[index];
                components[index] = new DamageComponentDefinition(
                    component.Type,
                    checked(component.ActionMultiplier * scale));
            }

            return new DamageEffectDefinition(components);
        }

        private static IReadOnlyList<ScheduledActiveWindow> ScheduleActiveWindows(
            IReadOnlyList<ActionActiveWindowDefinition> definitions,
            int actionStartTime)
        {
            if (definitions.Count == 0)
            {
                return Array.Empty<ScheduledActiveWindow>();
            }

            var windows = new ScheduledActiveWindow[definitions.Count];
            for (int index = 0; index < definitions.Count; index++)
            {
                ActionActiveWindowDefinition definition = definitions[index];
                windows[index] = new ScheduledActiveWindow(
                    definition.WindowId,
                    definition.DisplayName,
                    checked(actionStartTime + definition.StartOffset),
                    checked(actionStartTime + definition.EndOffset),
                    definition.Effect,
                    definition.DamageReduction,
                    definition.DisruptionPolicy,
                    actionStartTime,
                    definition.StartOffset,
                    definition.EndOffset,
                    superArmorLevel: definition.SuperArmorLevel,
                    extendsThroughCharge: definition.ExtendsThroughCharge);
            }

            return Array.AsReadOnly(windows);
        }

        private static IReadOnlyList<ScheduledActiveWindow> ShiftActiveWindows(
            IReadOnlyList<ScheduledActiveWindow> windows,
            int shift)
        {
            if (windows.Count == 0 || shift == 0)
            {
                return windows;
            }

            var shifted = new ScheduledActiveWindow[windows.Count];
            for (int index = 0; index < windows.Count; index++)
            {
                ScheduledActiveWindow window = windows[index];
                shifted[index] = new ScheduledActiveWindow(
                    window.WindowId,
                    window.DisplayName,
                    checked(window.StartTime + shift),
                    checked(window.EndTime + shift),
                    window.Effect,
                    window.DamageReduction,
                    window.DisruptionPolicy,
                    checked(window.SourceActionStartTime + shift),
                    window.LocalStartOffset,
                    window.LocalEndOffset,
                    window.BreakTime.HasValue
                        ? (int?)checked(window.BreakTime.Value + shift)
                        : null,
                    ShiftSuppressions(window.Suppressions, shift),
                    window.SuperArmorLevel,
                    window.ExtendsThroughCharge);
            }

            return Array.AsReadOnly(shifted);
        }

        private static IReadOnlyList<ScheduledActiveWindow> TransformActiveWindowsForCharge(
            IReadOnlyList<ScheduledActiveWindow> windows,
            int resolutionShift,
            int additionalTimelineCost)
        {
            if (additionalTimelineCost <= 0)
            {
                return ShiftActiveWindows(windows, resolutionShift);
            }

            var transformed = new ScheduledActiveWindow[windows.Count];
            for (int index = 0; index < windows.Count; index++)
            {
                ScheduledActiveWindow window = windows[index];
                if (!window.ExtendsThroughCharge)
                {
                    transformed[index] = ShiftActiveWindows(
                        new[] { window },
                        resolutionShift)[0];
                    continue;
                }

                transformed[index] = new ScheduledActiveWindow(
                    window.WindowId,
                    window.DisplayName,
                    window.StartTime,
                    checked(window.EndTime + additionalTimelineCost),
                    window.Effect,
                    window.DamageReduction,
                    window.DisruptionPolicy,
                    window.SourceActionStartTime,
                    window.LocalStartOffset,
                    checked(window.LocalEndOffset + additionalTimelineCost),
                    window.BreakTime,
                    window.Suppressions,
                    window.SuperArmorLevel,
                    extendsThroughCharge: true);
            }

            return Array.AsReadOnly(transformed);
        }

        private static IReadOnlyList<ScheduledActiveWindow> ApplyActiveWindowInterruption(
            IReadOnlyList<ScheduledActiveWindow> windows,
            int currentActionStartTime,
            int disruptionTime,
            int disruptionEndTime,
            int shiftFutureWindowsBy,
            int? replayAtTime,
            bool cancelFutureWindows)
        {
            if (windows.Count == 0)
            {
                return windows;
            }

            var updated = new List<ScheduledActiveWindow>(
                windows.Count + (replayAtTime.HasValue ? windows.Count : 0));
            for (int index = 0; index < windows.Count; index++)
            {
                ScheduledActiveWindow window = windows[index];
                if (window.SourceActionStartTime != currentActionStartTime
                    || window.EndTime < disruptionTime)
                {
                    updated.Add(window);
                    continue;
                }

                if (window.StartTime > disruptionTime)
                {
                    if (!cancelFutureWindows)
                    {
                        updated.Add(ShiftSingleActiveWindow(
                            window,
                            shiftFutureWindowsBy,
                            shiftSourceActionStartTime: false));
                    }

                    continue;
                }

                updated.Add(ApplyPolicyToActiveWindow(
                    window,
                    disruptionTime,
                    disruptionEndTime));
            }

            if (replayAtTime.HasValue)
            {
                var replayedIds = new HashSet<string>(StringComparer.Ordinal);
                for (int index = 0; index < windows.Count; index++)
                {
                    ScheduledActiveWindow template = windows[index];
                    if (template.SourceActionStartTime != currentActionStartTime
                        || !replayedIds.Add(template.WindowId))
                    {
                        continue;
                    }

                    updated.Add(new ScheduledActiveWindow(
                        template.WindowId,
                        template.DisplayName,
                        checked(replayAtTime.Value + template.LocalStartOffset),
                        checked(replayAtTime.Value + template.LocalEndOffset),
                        template.Effect,
                        template.DamageReduction,
                        template.DisruptionPolicy,
                        replayAtTime.Value,
                        template.LocalStartOffset,
                        template.LocalEndOffset,
                        superArmorLevel: template.SuperArmorLevel,
                        extendsThroughCharge: template.ExtendsThroughCharge));
                }
            }

            return Array.AsReadOnly(updated.ToArray());
        }

        private static IReadOnlyList<ScheduledDisruptionPause> ShiftDisruptionPauses(
            IReadOnlyList<ScheduledDisruptionPause> pauses,
            int shift)
        {
            if (pauses.Count == 0 || shift == 0)
            {
                return pauses;
            }

            var shifted = new ScheduledDisruptionPause[pauses.Count];
            for (int index = 0; index < pauses.Count; index++)
            {
                ScheduledDisruptionPause pause = pauses[index];
                shifted[index] = new ScheduledDisruptionPause(
                    pause.Type,
                    checked(pause.StartTime + shift),
                    pause.Duration);
            }

            return Array.AsReadOnly(shifted);
        }

        private static ScheduledActiveWindow ApplyPolicyToActiveWindow(
            ScheduledActiveWindow window,
            int disruptionTime,
            int disruptionEndTime)
        {
            switch (window.DisruptionPolicy)
            {
                case ActiveWindowDisruptionPolicy.BreakOnDisruption:
                    return new ScheduledActiveWindow(
                        window.WindowId,
                        window.DisplayName,
                        window.StartTime,
                        window.EndTime,
                        window.Effect,
                        window.DamageReduction,
                        window.DisruptionPolicy,
                        window.SourceActionStartTime,
                        window.LocalStartOffset,
                        window.LocalEndOffset,
                        window.BreakTime.HasValue
                            ? (int?)Math.Min(window.BreakTime.Value, disruptionTime)
                            : disruptionTime,
                        window.Suppressions,
                        window.SuperArmorLevel,
                        window.ExtendsThroughCharge);
                case ActiveWindowDisruptionPolicy.SuppressDuringDisruption:
                    var suppressions = new ScheduledActiveWindowSuppression[
                        window.Suppressions.Count + 1];
                    for (int index = 0; index < window.Suppressions.Count; index++)
                    {
                        suppressions[index] = window.Suppressions[index];
                    }

                    suppressions[suppressions.Length - 1] =
                        new ScheduledActiveWindowSuppression(
                            disruptionTime,
                            disruptionEndTime);
                    return new ScheduledActiveWindow(
                        window.WindowId,
                        window.DisplayName,
                        window.StartTime,
                        window.EndTime,
                        window.Effect,
                        window.DamageReduction,
                        window.DisruptionPolicy,
                        window.SourceActionStartTime,
                        window.LocalStartOffset,
                        window.LocalEndOffset,
                        window.BreakTime,
                        Array.AsReadOnly(suppressions),
                        window.SuperArmorLevel,
                        window.ExtendsThroughCharge);
                default:
                    return window;
            }
        }

        private static ScheduledActiveWindow ShiftSingleActiveWindow(
            ScheduledActiveWindow window,
            int shift,
            bool shiftSourceActionStartTime)
        {
            if (shift == 0)
            {
                return window;
            }

            return new ScheduledActiveWindow(
                window.WindowId,
                window.DisplayName,
                checked(window.StartTime + shift),
                checked(window.EndTime + shift),
                window.Effect,
                window.DamageReduction,
                window.DisruptionPolicy,
                checked(window.SourceActionStartTime
                    + (shiftSourceActionStartTime ? shift : 0)),
                window.LocalStartOffset,
                window.LocalEndOffset,
                window.BreakTime.HasValue
                    ? (int?)checked(window.BreakTime.Value + shift)
                    : null,
                ShiftSuppressions(window.Suppressions, shift),
                window.SuperArmorLevel,
                window.ExtendsThroughCharge);
        }

        private static IReadOnlyList<ScheduledActiveWindowSuppression> ShiftSuppressions(
            IReadOnlyList<ScheduledActiveWindowSuppression> suppressions,
            int shift)
        {
            if (suppressions.Count == 0 || shift == 0)
            {
                return suppressions;
            }

            var shifted = new ScheduledActiveWindowSuppression[suppressions.Count];
            for (int index = 0; index < suppressions.Count; index++)
            {
                ScheduledActiveWindowSuppression suppression = suppressions[index];
                shifted[index] = new ScheduledActiveWindowSuppression(
                    checked(suppression.StartTime + shift),
                    checked(suppression.EndTime + shift));
            }

            return Array.AsReadOnly(shifted);
        }

        private static IReadOnlyList<ScheduledActionRestart> ShiftActionRestarts(
            IReadOnlyList<ScheduledActionRestart> restarts,
            int shift)
        {
            if (restarts.Count == 0 || shift == 0)
            {
                return restarts;
            }

            var shifted = new ScheduledActionRestart[restarts.Count];
            for (int index = 0; index < restarts.Count; index++)
            {
                ScheduledActionRestart restart = restarts[index];
                shifted[index] = new ScheduledActionRestart(
                    restart.Type,
                    checked(restart.PreviousStartTime + shift),
                    checked(restart.DisruptionTime + shift),
                    checked(restart.RestartTime + shift));
            }

            return Array.AsReadOnly(shifted);
        }

        private static ScheduledActionCancellation ShiftCancellation(
            ScheduledActionCancellation cancellation,
            int shift)
        {
            if (cancellation == null || shift == 0)
            {
                return cancellation;
            }

            return new ScheduledActionCancellation(
                cancellation.Type,
                checked(cancellation.OriginalStartTime + shift),
                checked(cancellation.OriginalEndTime + shift),
                checked(cancellation.CancellationTime + shift),
                checked(cancellation.RecoveryEndTime + shift),
                cancellation.DependencyFailed);
        }
    }
}
