using System;
using System.IO;
using NUnit.Framework;
using SER494.Gameplay.PlayerState.Unity;

namespace SER494.Gameplay.PlayerState.Tests
{
    [Category("PlayerState")]
    [Category("Persistence")]
    public sealed class PermanentProgressStorageTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(
                Path.GetTempPath(),
                "SER494-PermanentProgressTests",
                Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void SaveAndLoad_PreservesGlobalIrreversibleUpgradeRanks()
        {
            var state = new PermanentProgressState();
            state.AddSkillPoints(2);
            Assert.That(state.TryPurchaseUpgrade(PermanentUpgradeType.MaximumHealth), Is.True);
            Assert.That(state.TryPurchaseUpgrade(PermanentUpgradeType.Attack), Is.True);
            var storage = new PermanentProgressStorage(_directory);

            storage.Save(state);
            PermanentProgressState restored = storage.Load();

            Assert.That(restored.UnspentSkillPoints, Is.Zero);
            Assert.That(restored.MaximumHealthRank, Is.EqualTo(1));
            Assert.That(restored.AttackRank, Is.EqualTo(1));
            Assert.That(restored.MaximumStaminaRank, Is.Zero);
            Assert.That(restored.DefenseRank, Is.Zero);
            Assert.That(restored.TryPurchaseUpgrade(PermanentUpgradeType.Defense), Is.False);
        }

        [Test]
        public void UpgradeRanks_HaveRequestedBonusesAndNoDesignCap()
        {
            var state = new PermanentProgressState();
            state.AddSkillPoints(44);
            for (int index = 0; index < 11; index++)
            {
                Assert.That(state.TryPurchaseUpgrade(PermanentUpgradeType.MaximumHealth), Is.True);
                Assert.That(state.TryPurchaseUpgrade(PermanentUpgradeType.MaximumStamina), Is.True);
                Assert.That(state.TryPurchaseUpgrade(PermanentUpgradeType.Attack), Is.True);
                Assert.That(state.TryPurchaseUpgrade(PermanentUpgradeType.Defense), Is.True);
            }

            Assert.That(state.MaximumHealthRank, Is.EqualTo(11));
            Assert.That(state.MaximumHealthBonus, Is.EqualTo(55));
            Assert.That(state.MaximumStaminaBonus, Is.EqualTo(22));
            Assert.That(state.AttackBonus, Is.EqualTo(11));
            Assert.That(state.DefenseBonus, Is.EqualTo(11));
            Assert.That(state.UnspentSkillPoints, Is.Zero);
        }

        [Test]
        public void SaveAndLoad_PreservesCompletedAdventureArchive()
        {
            var state = new PermanentProgressState();
            state.RecordCompletedAdventure(new CompletedAdventureSnapshot
            {
                AdventureId = "adventure-001",
                CompletedAtUtc = DateTime.UtcNow.ToString("O"),
                WeaponType = (int)AdventureWeaponType.SwordAndShield,
                RoomsCleared = 12,
                EnemiesDefeated = 8,
                LearnedActionCount = 5,
                AwardedSkillPoints = 1
            });
            var storage = new PermanentProgressStorage(_directory);

            storage.Save(state);
            PermanentProgressState restored = storage.Load();

            Assert.That(restored.CompletedAdventures, Has.Count.EqualTo(1));
            Assert.That(restored.CompletedAdventures[0].AdventureId,
                Is.EqualTo("adventure-001"));
            Assert.That(restored.CompletedAdventures[0].WeaponType,
                Is.EqualTo((int)AdventureWeaponType.SwordAndShield));
            Assert.That(restored.CompletedAdventures[0].AwardedSkillPoints,
                Is.EqualTo(1));
        }

        [Test]
        public void LoadOrCreate_ReturnsEmptyProfileWhenNoGlobalFileExists()
        {
            var storage = new PermanentProgressStorage(_directory);

            PermanentProgressState state = storage.LoadOrCreate();

            Assert.That(state.UnspentSkillPoints, Is.Zero);
            Assert.That(state.CompletedAdventures, Is.Empty);
            Assert.That(File.Exists(storage.SavePath), Is.False);
        }
    }
}
