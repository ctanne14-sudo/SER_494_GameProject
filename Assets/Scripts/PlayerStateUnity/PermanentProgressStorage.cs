using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using SER494.Gameplay.PlayerState;
using UnityEngine;

namespace SER494.Gameplay.PlayerState.Unity
{
    public enum PermanentUpgradeType
    {
        MaximumHealth,
        MaximumStamina,
        Attack,
        Defense
    }

    [Serializable]
    public sealed class CompletedAdventureSnapshot
    {
        public string AdventureId;
        public string CompletedAtUtc;
        public int WeaponType;
        public int RoomsCleared;
        public int EnemiesDefeated;
        public int LearnedActionCount;
        public int AwardedSkillPoints;

        public CompletedAdventureSnapshot Clone()
        {
            return new CompletedAdventureSnapshot
            {
                AdventureId = AdventureId,
                CompletedAtUtc = CompletedAtUtc,
                WeaponType = WeaponType,
                RoomsCleared = RoomsCleared,
                EnemiesDefeated = EnemiesDefeated,
                LearnedActionCount = LearnedActionCount,
                AwardedSkillPoints = AwardedSkillPoints
            };
        }
    }

    [Serializable]
    internal sealed class PermanentProgressEnvelope
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public int UnspentSkillPoints;
        public int MaximumHealthRank;
        public int MaximumStaminaRank;
        public int AttackRank;
        public int DefenseRank;
        public List<CompletedAdventureSnapshot> CompletedAdventures =
            new List<CompletedAdventureSnapshot>();
    }

    public sealed class PermanentProgressState
    {
        public const int MaximumHealthBonusPerRank = 5;
        public const int MaximumStaminaBonusPerRank = 2;
        public const int AttackBonusPerRank = 1;
        public const int DefenseBonusPerRank = 1;

        private readonly List<CompletedAdventureSnapshot> _completedAdventures;

        internal PermanentProgressState(
            int unspentSkillPoints,
            int maximumHealthRank,
            int maximumStaminaRank,
            int attackRank,
            int defenseRank,
            IEnumerable<CompletedAdventureSnapshot> completedAdventures)
        {
            UnspentSkillPoints = RequireNonNegative(
                unspentSkillPoints,
                nameof(unspentSkillPoints));
            MaximumHealthRank = RequireNonNegative(
                maximumHealthRank,
                nameof(maximumHealthRank));
            MaximumStaminaRank = RequireNonNegative(
                maximumStaminaRank,
                nameof(maximumStaminaRank));
            AttackRank = RequireNonNegative(attackRank, nameof(attackRank));
            DefenseRank = RequireNonNegative(defenseRank, nameof(defenseRank));
            _completedAdventures = new List<CompletedAdventureSnapshot>();
            if (completedAdventures != null)
            {
                foreach (CompletedAdventureSnapshot completed in completedAdventures)
                {
                    _completedAdventures.Add(ValidateCompletedAdventure(completed).Clone());
                }
            }

            CompletedAdventures = new ReadOnlyCollection<CompletedAdventureSnapshot>(
                _completedAdventures);
        }

        public PermanentProgressState()
            : this(0, 0, 0, 0, 0, null)
        {
        }

        public int UnspentSkillPoints { get; private set; }

        public int MaximumHealthRank { get; private set; }

        public int MaximumStaminaRank { get; private set; }

        public int AttackRank { get; private set; }

        public int DefenseRank { get; private set; }

        public IReadOnlyList<CompletedAdventureSnapshot> CompletedAdventures { get; }

        public int MaximumHealthBonus => checked(
            MaximumHealthRank * MaximumHealthBonusPerRank);

        public int MaximumStaminaBonus => checked(
            MaximumStaminaRank * MaximumStaminaBonusPerRank);

        public int AttackBonus => checked(AttackRank * AttackBonusPerRank);

        public int DefenseBonus => checked(DefenseRank * DefenseBonusPerRank);

        public void AddSkillPoints(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            UnspentSkillPoints = checked(UnspentSkillPoints + amount);
        }

        public bool TryPurchaseUpgrade(PermanentUpgradeType upgradeType)
        {
            if (!Enum.IsDefined(typeof(PermanentUpgradeType), upgradeType))
            {
                throw new ArgumentOutOfRangeException(nameof(upgradeType));
            }

            if (UnspentSkillPoints <= 0)
            {
                return false;
            }

            UnspentSkillPoints--;
            switch (upgradeType)
            {
                case PermanentUpgradeType.MaximumHealth:
                    MaximumHealthRank = checked(MaximumHealthRank + 1);
                    break;
                case PermanentUpgradeType.MaximumStamina:
                    MaximumStaminaRank = checked(MaximumStaminaRank + 1);
                    break;
                case PermanentUpgradeType.Attack:
                    AttackRank = checked(AttackRank + 1);
                    break;
                case PermanentUpgradeType.Defense:
                    DefenseRank = checked(DefenseRank + 1);
                    break;
            }

            return true;
        }

        public void RecordCompletedAdventure(CompletedAdventureSnapshot completedAdventure)
        {
            CompletedAdventureSnapshot validated =
                ValidateCompletedAdventure(completedAdventure);
            for (int index = 0; index < _completedAdventures.Count; index++)
            {
                if (string.Equals(
                        _completedAdventures[index].AdventureId,
                        validated.AdventureId,
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Adventure '{validated.AdventureId}' was already recorded as complete.");
                }
            }

            _completedAdventures.Add(validated.Clone());
        }

        internal PermanentProgressEnvelope Capture()
        {
            var completed = new List<CompletedAdventureSnapshot>(
                _completedAdventures.Count);
            for (int index = 0; index < _completedAdventures.Count; index++)
            {
                completed.Add(_completedAdventures[index].Clone());
            }

            return new PermanentProgressEnvelope
            {
                UnspentSkillPoints = UnspentSkillPoints,
                MaximumHealthRank = MaximumHealthRank,
                MaximumStaminaRank = MaximumStaminaRank,
                AttackRank = AttackRank,
                DefenseRank = DefenseRank,
                CompletedAdventures = completed
            };
        }

        internal static PermanentProgressState Restore(PermanentProgressEnvelope envelope)
        {
            if (envelope == null)
            {
                throw new ArgumentNullException(nameof(envelope));
            }

            return new PermanentProgressState(
                envelope.UnspentSkillPoints,
                envelope.MaximumHealthRank,
                envelope.MaximumStaminaRank,
                envelope.AttackRank,
                envelope.DefenseRank,
                envelope.CompletedAdventures);
        }

        private static CompletedAdventureSnapshot ValidateCompletedAdventure(
            CompletedAdventureSnapshot completed)
        {
            if (completed == null
                || string.IsNullOrWhiteSpace(completed.AdventureId)
                || string.IsNullOrWhiteSpace(completed.CompletedAtUtc))
            {
                throw new ArgumentException(
                    "Completed Adventures require an ID and completion timestamp.");
            }

            if (!DateTime.TryParseExact(
                    completed.CompletedAtUtc,
                    "O",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out _)
                || !Enum.IsDefined(typeof(AdventureWeaponType), completed.WeaponType)
                || completed.RoomsCleared < 0
                || completed.EnemiesDefeated < 0
                || completed.LearnedActionCount < 0
                || completed.AwardedSkillPoints <= 0)
            {
                throw new ArgumentException("Completed Adventure data is invalid.");
            }

            completed.AdventureId = completed.AdventureId.Trim();
            return completed;
        }

        private static int RequireNonNegative(int value, string parameterName)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }

            return value;
        }
    }

    public sealed class PermanentProgressStorage
    {
        private const string FileName = "permanent-progress.json";

        private readonly string _rootDirectory;

        public PermanentProgressStorage(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
            {
                throw new ArgumentException(
                    "A permanent-progress directory is required.",
                    nameof(rootDirectory));
            }

            _rootDirectory = Path.GetFullPath(rootDirectory);
        }

        public string SavePath => Path.Combine(_rootDirectory, FileName);

        public PermanentProgressState LoadOrCreate()
        {
            return File.Exists(SavePath)
                ? Load()
                : new PermanentProgressState();
        }

        public PermanentProgressState Load()
        {
            return Read(SavePath);
        }

        public void Save(PermanentProgressState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            Directory.CreateDirectory(_rootDirectory);
            string temporaryPath = SavePath + ".tmp";
            string backupPath = SavePath + ".bak";
            string json = JsonUtility.ToJson(state.Capture(), true);
            try
            {
                File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
                Read(temporaryPath);
                if (File.Exists(SavePath))
                {
                    File.Replace(temporaryPath, SavePath, backupPath, true);
                }
                else
                {
                    File.Move(temporaryPath, SavePath);
                }
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        private static PermanentProgressState Read(string path)
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("Permanent-progress data is empty.");
            }

            PermanentProgressEnvelope envelope;
            try
            {
                envelope = JsonUtility.FromJson<PermanentProgressEnvelope>(json);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidDataException(
                    "Permanent-progress data is not valid JSON.",
                    exception);
            }

            if (envelope == null
                || envelope.Version < 1
                || envelope.Version > PermanentProgressEnvelope.CurrentVersion)
            {
                throw new NotSupportedException(
                    $"Permanent-progress version {envelope?.Version ?? 0} is not supported.");
            }

            try
            {
                return PermanentProgressState.Restore(envelope);
            }
            catch (Exception exception) when (
                exception is ArgumentException
                || exception is OverflowException)
            {
                throw new InvalidDataException(
                    "Permanent-progress data is invalid.",
                    exception);
            }
        }
    }
}
