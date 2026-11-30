using System.Linq;
using NUnit.Framework;
using SER494.Gameplay.PlayerState.Unity;

namespace SER494.Gameplay.PlayerState.Tests
{
    [Category("PlayerState")]
    [Category("AdventureRoute")]
    public sealed class AdventureRouteRulesTests
    {
        [Test]
        public void NewAdventure_StartsInUncountedPrologueBeforeFirstChoices()
        {
            AdventureRouteSnapshot route = AdventureRouteRules.CreateNew("adventure-1", 42);

            Assert.That(route.CurrentRoom, Is.Not.Null);
            Assert.That(route.CurrentRoom.RoomType, Is.EqualTo(AdventureRoomType.Prologue));
            Assert.That(route.CurrentRoom.FloorNumber, Is.EqualTo(1));
            Assert.That(route.CurrentRoom.RoomNumber, Is.Zero);
            Assert.That(route.PendingChoices, Is.Empty);

            Assert.That(AdventureRouteRules.TryCompleteCurrentRoom(
                route,
                enemyDefeated: false,
                out string error), Is.True, error);
            Assert.That(route.PendingChoices, Has.Count.EqualTo(3));
            Assert.That(route.PendingChoices.All(
                choice => choice.RoomType == AdventureRoomType.NormalBattle), Is.True);
            Assert.That(
                route.PendingChoices.Select(choice => choice.EncounterId).Distinct().Count(),
                Is.EqualTo(3));
            Assert.That(route.RoomsCleared, Is.Zero);
            Assert.That(route.EnemiesDefeated, Is.Zero);
        }

        [Test]
        public void FixedNodesAlwaysContainTheirRequiredRoom()
        {
            AdventureRouteSnapshot route = AdventureRouteRules.CreateNew("adventure-2", 91);

            AdvanceTo(route, 1, 3);
            Assert.That(route.PendingChoices.Any(
                choice => choice.RoomType == AdventureRoomType.SavePoint), Is.True);

            AdvanceTo(route, 2, 3);
            Assert.That(route.PendingChoices.Any(
                choice => choice.RoomType == AdventureRoomType.SavePointProcessingShop), Is.True);

            AdvanceTo(route, 3, 3);
            Assert.That(route.PendingChoices.Any(
                choice => choice.RoomType == AdventureRoomType.SavePointProcessingShop), Is.True);
        }

        [Test]
        public void FinalNodeIsTheDragonBoss()
        {
            AdventureRouteSnapshot route = AdventureRouteRules.CreateNew("adventure-3", 17);

            AdvanceTo(route, 3, 5);

            Assert.That(route.PendingChoices, Has.Count.EqualTo(1));
            Assert.That(route.PendingChoices[0].RoomType,
                Is.EqualTo(AdventureRoomType.BossBattle));
            Assert.That(route.PendingChoices[0].EncounterId,
                Is.EqualTo(AdventureRouteRules.DragonEncounterId));
        }

        [Test]
        public void SameSeedProducesTheSamePersistableChoices()
        {
            AdventureRouteSnapshot first = AdventureRouteRules.CreateNew("first", 1234);
            AdventureRouteSnapshot second = AdventureRouteRules.CreateNew("second", 1234);
            CompletePrologue(first);
            CompletePrologue(second);

            Assert.That(
                first.PendingChoices.Select(choice => choice.EncounterId),
                Is.EqualTo(second.PendingChoices.Select(choice => choice.EncounterId)));
        }

        [Test]
        public void BattleRoomCannotCompleteUntilEnemyIsDefeated()
        {
            AdventureRouteSnapshot route = AdventureRouteRules.CreateNew("adventure-4", 8);
            CompletePrologue(route);
            Assert.That(AdventureRouteRules.TryEnterChoice(route, 0, out _), Is.True);

            bool completed = AdventureRouteRules.TryCompleteCurrentRoom(
                route,
                enemyDefeated: false,
                out string error);

            Assert.That(completed, Is.False);
            Assert.That(error, Does.Contain("enemy"));
            Assert.That(route.CurrentRoom, Is.Not.Null);
        }

        private static void AdvanceTo(
            AdventureRouteSnapshot route,
            int targetFloor,
            int targetRoom)
        {
            CompletePrologue(route);
            while (route.PendingChoices[0].FloorNumber != targetFloor
                || route.PendingChoices[0].RoomNumber != targetRoom)
            {
                Assert.That(AdventureRouteRules.TryEnterChoice(route, 0, out _), Is.True);
                Assert.That(AdventureRouteRules.TryCompleteCurrentRoom(
                    route,
                    enemyDefeated: true,
                    out _), Is.True);
            }
        }

        private static void CompletePrologue(AdventureRouteSnapshot route)
        {
            if (route.CurrentRoom?.RoomType != AdventureRoomType.Prologue)
            {
                return;
            }

            Assert.That(AdventureRouteRules.TryCompleteCurrentRoom(
                route,
                enemyDefeated: false,
                out string error), Is.True, error);
        }
    }
}
