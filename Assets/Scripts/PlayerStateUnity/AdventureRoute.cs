using System;
using System.Collections.Generic;

namespace SER494.Gameplay.PlayerState.Unity
{
    public enum AdventureRoomType
    {
        NormalBattle = 0,
        EliteBattle = 1,
        SavePoint = 2,
        SavePointProcessingShop = 3,
        ProcessingShop = 4,
        BossBattle = 5,
        Prologue = 6
    }

    [Serializable]
    public sealed class AdventureRoomSnapshot
    {
        public string RoomId;
        public int FloorNumber;
        public int RoomNumber;
        public AdventureRoomType RoomType;
        public string EncounterId;
        public string DisplayName;

        public AdventureRoomSnapshot Clone()
        {
            return new AdventureRoomSnapshot
            {
                RoomId = RoomId,
                FloorNumber = FloorNumber,
                RoomNumber = RoomNumber,
                RoomType = RoomType,
                EncounterId = EncounterId,
                DisplayName = DisplayName
            };
        }
    }

    [Serializable]
    public sealed class AdventureRouteSnapshot
    {
        public string AdventureId;
        public int Seed;
        public int CurrentFloor = 1;
        public int CurrentRoomNumber;
        public AdventureRoomSnapshot CurrentRoom;
        public List<AdventureRoomSnapshot> PendingChoices =
            new List<AdventureRoomSnapshot>();
        public int RoomsCleared;
        public int EnemiesDefeated;
        public bool BossCleared;
        public bool PrologueViewed;

        public AdventureRouteSnapshot Clone()
        {
            var choices = new List<AdventureRoomSnapshot>();
            if (PendingChoices != null)
            {
                for (int index = 0; index < PendingChoices.Count; index++)
                {
                    choices.Add(PendingChoices[index]?.Clone());
                }
            }

            return new AdventureRouteSnapshot
            {
                AdventureId = AdventureId,
                Seed = Seed,
                CurrentFloor = CurrentFloor,
                CurrentRoomNumber = CurrentRoomNumber,
                CurrentRoom = CurrentRoom?.Clone(),
                PendingChoices = choices,
                RoomsCleared = RoomsCleared,
                EnemiesDefeated = EnemiesDefeated,
                BossCleared = BossCleared,
                PrologueViewed = PrologueViewed
            };
        }
    }

    public static class AdventureRouteRules
    {
        public const int FloorCount = 3;
        public const int RoomsPerFloor = 5;
        public const string DragonEncounterId = "encounter.dragon";

        private static readonly AdventureRoomSnapshot[] NormalRooms =
        {
            Battle("encounter.dungeon-guard", "Dungeon Guard"),
            Battle("encounter.armored-guard", "Armored Guard"),
            Battle("encounter.ape-beast", "One-Eyed Orc"),
            Battle("encounter.thorn-slime", "Thorn Slime"),
            Battle("encounter.ore-monster", "Ore Monster"),
            Battle("encounter.dungeon-thief-1", "Dungeon Thief I"),
            Battle("encounter.dungeon-thief-2", "Dungeon Thief II")
        };

        private static readonly AdventureRoomSnapshot[] RandomRooms =
        {
            NormalRooms[0], NormalRooms[1], NormalRooms[2], NormalRooms[3],
            NormalRooms[4], NormalRooms[5], NormalRooms[6],
            new AdventureRoomSnapshot
            {
                RoomType = AdventureRoomType.EliteBattle,
                EncounterId = "encounter.elite-ore-monster",
                DisplayName = "Elite Ore Monster"
            },
            new AdventureRoomSnapshot
            {
                RoomType = AdventureRoomType.ProcessingShop,
                DisplayName = "Processing Shop"
            }
        };

        public static AdventureRouteSnapshot CreateNew(string adventureId, int seed)
        {
            if (string.IsNullOrWhiteSpace(adventureId))
            {
                throw new ArgumentException("An Adventure ID is required.", nameof(adventureId));
            }

            var route = new AdventureRouteSnapshot
            {
                AdventureId = adventureId.Trim(),
                Seed = seed,
                CurrentFloor = 1,
                CurrentRoomNumber = 0,
                CurrentRoom = new AdventureRoomSnapshot
                {
                    RoomId = "room.1-0.prologue",
                    FloorNumber = 1,
                    RoomNumber = 0,
                    RoomType = AdventureRoomType.Prologue,
                    DisplayName = "The Prisoner's Awakening"
                }
            };
            return route;
        }

        public static bool TryEnterChoice(
            AdventureRouteSnapshot route,
            int choiceIndex,
            out string validationError)
        {
            if (route == null)
            {
                validationError = "An active Adventure route is required.";
                return false;
            }

            if (route.CurrentRoom != null)
            {
                validationError = "The current room must be completed before choosing another.";
                return false;
            }

            if (route.PendingChoices == null
                || choiceIndex < 0
                || choiceIndex >= route.PendingChoices.Count)
            {
                validationError = "The selected room choice is not available.";
                return false;
            }

            route.CurrentRoom = route.PendingChoices[choiceIndex].Clone();
            route.CurrentFloor = route.CurrentRoom.FloorNumber;
            route.CurrentRoomNumber = route.CurrentRoom.RoomNumber;
            route.PendingChoices.Clear();
            validationError = null;
            return true;
        }

        public static bool TryCompleteCurrentRoom(
            AdventureRouteSnapshot route,
            bool enemyDefeated,
            out string validationError)
        {
            if (route?.CurrentRoom == null)
            {
                validationError = "There is no active room to complete.";
                return false;
            }

            AdventureRoomSnapshot completed = route.CurrentRoom;
            if (completed.RoomType == AdventureRoomType.Prologue)
            {
                route.CurrentRoom = null;
                route.CurrentFloor = 1;
                route.CurrentRoomNumber = 0;
                route.PendingChoices = CreateChoices(route, 1, 1);
                validationError = null;
                return true;
            }

            bool battleRoom = completed.RoomType == AdventureRoomType.NormalBattle
                || completed.RoomType == AdventureRoomType.EliteBattle
                || completed.RoomType == AdventureRoomType.BossBattle;
            if (battleRoom && !enemyDefeated)
            {
                validationError = "The room enemy must be defeated before leaving.";
                return false;
            }

            route.RoomsCleared++;
            if (battleRoom)
            {
                route.EnemiesDefeated++;
            }

            route.CurrentRoom = null;
            if (completed.FloorNumber == FloorCount
                && completed.RoomNumber == RoomsPerFloor)
            {
                route.BossCleared = true;
                route.PendingChoices.Clear();
                validationError = null;
                return true;
            }

            int nextFloor = completed.FloorNumber;
            int nextRoom = completed.RoomNumber + 1;
            if (nextRoom > RoomsPerFloor)
            {
                nextFloor++;
                nextRoom = 1;
            }

            route.CurrentFloor = nextFloor;
            route.CurrentRoomNumber = nextRoom - 1;
            route.PendingChoices = CreateChoices(route, nextFloor, nextRoom);
            validationError = null;
            return true;
        }

        public static bool IsBossRoom(AdventureRouteSnapshot route)
        {
            return route?.CurrentRoom?.RoomType == AdventureRoomType.BossBattle;
        }

        private static List<AdventureRoomSnapshot> CreateChoices(
            AdventureRouteSnapshot route,
            int floor,
            int room)
        {
            if (floor == 3 && room == 5)
            {
                return new List<AdventureRoomSnapshot>
                {
                    Stamp(new AdventureRoomSnapshot
                    {
                        RoomType = AdventureRoomType.BossBattle,
                        EncounterId = DragonEncounterId,
                        DisplayName = "Dragon"
                    }, floor, room, 0)
                };
            }

            int nodeSeed = unchecked(route.Seed * 397 ^ floor * 31 ^ room * 7919);
            var random = new Random(nodeSeed);
            var choices = new List<AdventureRoomSnapshot>(3);
            if (floor == 1 && room == 1)
            {
                AddRandomDistinct(choices, NormalRooms, random, floor, room, 3);
                return choices;
            }

            if (floor == 1 && room == 3)
            {
                choices.Add(Stamp(new AdventureRoomSnapshot
                {
                    RoomType = AdventureRoomType.SavePoint,
                    DisplayName = "Save Point"
                }, floor, room, 0));
            }
            else if ((floor == 2 || floor == 3) && room == 3)
            {
                choices.Add(Stamp(new AdventureRoomSnapshot
                {
                    RoomType = AdventureRoomType.SavePointProcessingShop,
                    DisplayName = "Save Point + Processing Shop"
                }, floor, room, 0));
            }

            AddRandomDistinct(choices, RandomRooms, random, floor, room, 3);
            return choices;
        }

        private static void AddRandomDistinct(
            List<AdventureRoomSnapshot> choices,
            AdventureRoomSnapshot[] pool,
            Random random,
            int floor,
            int room,
            int targetCount)
        {
            var indices = new List<int>(pool.Length);
            for (int index = 0; index < pool.Length; index++)
            {
                indices.Add(index);
            }

            while (choices.Count < targetCount && indices.Count > 0)
            {
                int pick = random.Next(indices.Count);
                AdventureRoomSnapshot candidate = pool[indices[pick]];
                indices.RemoveAt(pick);
                if (ContainsEquivalent(choices, candidate))
                {
                    continue;
                }

                choices.Add(Stamp(candidate, floor, room, choices.Count));
            }
        }

        private static bool ContainsEquivalent(
            List<AdventureRoomSnapshot> choices,
            AdventureRoomSnapshot candidate)
        {
            for (int index = 0; index < choices.Count; index++)
            {
                AdventureRoomSnapshot existing = choices[index];
                if (existing.RoomType == candidate.RoomType
                    && string.Equals(existing.EncounterId, candidate.EncounterId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static AdventureRoomSnapshot Stamp(
            AdventureRoomSnapshot template,
            int floor,
            int room,
            int choice)
        {
            AdventureRoomSnapshot result = template.Clone();
            result.FloorNumber = floor;
            result.RoomNumber = room;
            result.RoomId = $"room.{floor}-{room}.choice-{choice + 1}";
            return result;
        }

        private static AdventureRoomSnapshot Battle(string encounterId, string displayName)
        {
            return new AdventureRoomSnapshot
            {
                RoomType = AdventureRoomType.NormalBattle,
                EncounterId = encounterId,
                DisplayName = displayName
            };
        }
    }
}
