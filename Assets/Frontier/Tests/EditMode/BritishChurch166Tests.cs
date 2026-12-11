using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class BritishChurch166Tests
    {
        [Test]
        public void ChurchAndHomeCityModernizeThreeDifferentPartsOfTheRoster()
        {
            var world = SetUpMatch();
            var player = world.Players[0];
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var charter = new GameCommand { kind = CommandKind.Ship, item = World.GloriousRevolutionCard };
            Assert.IsFalse(world.Issue(charter).accepted);
            Advance(world, town, 2);
            var church = Construct(world, "church");
            var barracks = Construct(world, "barracks");
            var archer = world.Spawn("longbow", 0, town.position + new Vector2(6, 4));
            var musketeer = world.Spawn("musketeer", 0, town.position + new Vector2(5, 5));
            musketeer.hp *= .65f;

            StringAssert.Contains("Glorious Revolution", world.ProductionReason(0, church, World.RogersRangersTechnology, true));
            Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules, "ottoman", world.Rules.Card(World.GloriousRevolutionCard)));
            Accept(world, charter);
            Until(world, () => player.shipments.Single().elapsed >= 17, 18);
            Assert.IsFalse(world.HasBritishChurchCharter(0));
            Until(world, () => world.HasBritishChurchCharter(0), 20);
            float resourcesBefore = player.resources.food;
            Research(world, church, World.ThinRedLineTechnology);
            Until(world, () => player.technologies.Contains(World.ThinRedLineTechnology), 16);
            Assert.AreEqual(resourcesBefore, player.resources.food);
            Assert.AreEqual(240, world.MaxHp(musketeer), .001f);
            Assert.AreEqual(.65f, musketeer.hp / world.MaxHp(musketeer), .001f);
            Assert.AreEqual(3.6f, world.Speed(musketeer), .001f);
            Assert.AreEqual(100, world.MaxHp(archer), .001f);

            Research(world, church, World.RogersRangersTechnology);
            Assert.AreEqual(800, resourcesBefore - player.resources.food);
            Accept(world, new GameCommand { kind = CommandKind.CancelQueue, actors = new[] { church.id }, index = 0 });
            Assert.AreEqual(resourcesBefore, player.resources.food);
            Assert.IsFalse(player.technologies.Contains(World.RogersRangersTechnology));
            Research(world, church, World.RogersRangersTechnology);
            var position = archer.position - Vector2.right * 3;
            Accept(world, new GameCommand { kind = CommandKind.Order, order = OrderKind.Move,
                actors = new[] { archer.id }, point = position });
            Until(world, () => player.technologies.Contains(World.RogersRangersTechnology), 16);
            Assert.AreEqual(World.BritishRanger, archer.def.id);
            Assert.AreEqual(6, Count(world, World.BritishRanger));
            Assert.AreEqual("", world.ProductionReason(0, barracks, "longbow"));
            Assert.IsNotEmpty(world.ProductionReason(0, barracks, World.BritishRanger));
            Assert.AreEqual("Longbowman Reserves", world.ShipmentName(0, world.Rules.Card("reserve_longbow")));
            Advance(world, town, 3);
            Accept(world, new GameCommand { kind = CommandKind.Ship, item = "reserve_longbow" });
            Until(world, () => player.shipments.Count == 0, 36);
            Assert.AreEqual(6, Count(world, "longbow"));
            Assert.AreEqual(6, Count(world, World.BritishRanger));

            StringAssert.Contains("age 4", world.ProductionReason(0, church, World.QueensRangersTechnology, true));
            Advance(world, town, 4);
            float coinBefore = player.resources.coin;
            Research(world, church, World.QueensRangersTechnology);
            Assert.AreEqual(2000, coinBefore - player.resources.coin);
            Accept(world, new GameCommand { kind = CommandKind.Train, item = "longbow", actors = new[] { barracks.id }, count = 1 });
            Until(world, () => church.queue.Single().elapsed >= 7, 8);
            var tracker = new LanQueueTracker();
            var prior = LanProjection.Full(world, "church166", "test", 1, 0, tracker.Capture(world));
            var client = new LanReplica(world.Rules);
            client.Install(prior);
            Until(world, () => world.CanTrainBritishRangers(0), 9);
            Assert.IsFalse(world.HasBritishRangers(0));
            Assert.AreEqual("Yeomen", world.ShipmentName(0, world.Rules.Card("card_coast_yeomen")));
            Assert.AreEqual("Longbowman Reserves", world.ShipmentName(0, world.Rules.Card("reserve_longbow")));
            Assert.AreEqual(6, Count(world, "longbow"));
            Assert.AreEqual(144, world.MaxHp(archer), .001f);
            var reward = player.rewards.Single(r => r.unit == World.BritishRanger);
            Assert.AreEqual(30, reward.count);
            StringAssert.Contains("housing", reward.waiting);
            var current = LanProjection.Full(world, "church166", "test", 2, 1, tracker.Capture(world));
            Assert.IsTrue(client.Apply(LanProjection.Delta(prior, current, world.Events)), client.Error);
            Assert.IsTrue(client.World.CanTrainBritishRangers(0));
            Assert.AreEqual(30, client.World.Players[0].rewards.Single(r => r.unit == World.BritishRanger).count);

            world = Restore(world);
            player = world.Players[0];
            archer = world.Get(archer.id);
            barracks = world.Get(barracks.id);
            AddHousing(world, 6);
            Until(world, () => !player.rewards.Any(r => r.unit == World.BritishRanger) && barracks.queue.Count == 0, 20);
            Assert.AreEqual(37, Count(world, World.BritishRanger));
            Assert.AreEqual(6, Count(world, "longbow"));
            Assert.AreEqual("", world.ProductionReason(0, barracks, World.BritishRanger));
            Assert.IsNotEmpty(world.ProductionReason(0, barracks, "longbow"));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "BritishChurchReinforcementsArrived" && e.amount == 30));

            Accept(world, new GameCommand { kind = CommandKind.Ship, item = World.BritishRangersCard });
            Until(world, () => world.HasBritishRangers(0), 36);
            Assert.AreEqual(0, Count(world, "longbow"));
            Assert.AreEqual(43, Count(world, World.BritishRanger));
            Assert.AreEqual(180, world.MaxHp(archer), .001f);
            Assert.AreEqual("Baker Rifles", world.ShipmentName(0, world.Rules.Card("card_coast_yeomen")));
        }

        [Test]
        public void BlackWatchUnlocksARealTavernPaidRecruitmentAndIdleRecovery()
        {
            var world = SetUpMatch();
            var player = world.Players[0];
            player.age = 3;
            var church = Construct(world, "church");
            Assert.IsTrue(world.EntityAvailable(0, world.Rules.Entity(World.BritishTavern)));
            Assert.IsFalse(world.EntityAvailable(0, world.Rules.Entity(World.BlackWatchHighlander)));
            Accept(world, new GameCommand { kind = CommandKind.Ship, item = World.GloriousRevolutionCard });
            Until(world, () => world.HasBritishChurchCharter(0), 36);
            float food = player.resources.food;
            Research(world, church, World.BlackWatchTechnology);
            Assert.AreEqual(1000, food - player.resources.food);
            Until(world, () => Count(world, World.BlackWatchHighlander) == 8, 17);
            Assert.IsTrue(player.technologies.Contains(World.BlackWatchTechnology));
            var tavern = Construct(world, World.BritishTavern);
            StringAssert.Contains("Tavern limit", world.CanBuild(0, World.BritishTavern, tavern.position + new Vector2(8, 0)));

            float coin = player.resources.coin;
            Accept(world, new GameCommand { kind = CommandKind.Train, actors = new[] { tavern.id }, item = World.BlackWatchHighlander, count = 1 });
            Assert.AreEqual(200, coin - player.resources.coin);
            Assert.AreEqual(2, player.reservedPopulation);
            var soldier = world.Entities.First(e => e.Alive && e.owner == 0 && e.def.id == World.BlackWatchHighlander);
            Assert.AreEqual(13, world.WeaponRange(soldier));
            Assert.AreEqual(6, world.SiegeRange(soldier));
            Assert.AreEqual(19, soldier.def.vision);
            world.ApplyDamage(soldier, 80, DamageKind.Ranged, 1);
            for (int i = 0; i < 20; i++) world.Tick(.1f);
            Assert.AreEqual(320, soldier.hp, .001f);
            Until(world, () => soldier.hp > 320.3f, 4);
            Assert.That(soldier.hp, Is.InRange(320.3f, 322f));
            Until(world, () => Count(world, World.BlackWatchHighlander) == 9, 42);
            Assert.AreEqual(0, player.reservedPopulation);
            Assert.AreEqual(9, Count(Restore(world), World.BlackWatchHighlander));
        }

        static World SetUpMatch()
        {
            var rules = Catalog.Load();
            var world = new World(rules, 42, "coast", "ottoman", 5);
            var player = world.Players[0];
            player.resources = new Cost(8000, 5500, 8500);
            player.deck.Clear();
            player.deck.AddRange(DeckLibrary.Preset(rules, "coast", "military"));
            CollectionAssert.Contains(player.deck, World.GloriousRevolutionCard);
            CollectionAssert.Contains(DeckLibrary.Preset(rules, "coast", "technology"), World.GloriousRevolutionCard);
            if (!player.deck.Contains("reserve_longbow"))
            {
                player.deck.RemoveAt(player.deck.Count - 1);
                player.deck.Add("reserve_longbow");
            }
            world.Spawn("house", 0, new Vector2(16, 20));
            world.Spawn("house", 0, new Vector2(32, 23));
            world.AwardXp(0, 1750, 0, "Controlled British church setup");
            return world;
        }

        static void AddHousing(World world, int count)
        {
            for (int i = 0; i < count; i++) world.Spawn("house", 0, new Vector2(7 + 5 * i, 10));
        }

        static int Count(World world, string id) => world.Entities.Count(e => e.Alive && e.owner == 0 && e.def.id == id);

        static EntityState Construct(World world, string id)
        {
            var worker = world.Entities.First(e => e.owner == 0 && e.Worker);
            var site = Enumerable.Range(0, 100).Select(i => new Vector2(13 + i % 10 * 2, 24 + i / 10 * 2))
                .First(point => world.CanBuild(0, id, point) == "");
            Accept(world, new GameCommand { kind = CommandKind.Build, item = id, point = site, actors = new[] { worker.id } });
            var building = world.Entities.Single(e => e.owner == 0 && e.Alive && e.def.id == id);
            Until(world, () => building.Complete, 90);
            return building;
        }

        static void Advance(World world, EntityState town, int age)
        {
            Accept(world, new GameCommand { kind = CommandKind.AdvanceAge, actors = new[] { town.id },
                choice = world.AgeChoices(0, age).First(choice => string.IsNullOrEmpty(choice.unit)).id });
            Until(world, () => world.Players[0].age == age, 145);
        }

        static void Research(World world, EntityState church, string technology) =>
            Accept(world, new GameCommand { kind = CommandKind.Research, item = technology, actors = new[] { church.id } });

        static void Accept(World world, GameCommand command)
        {
            var result = world.Issue(command);
            Assert.IsTrue(result.accepted, result.reason);
        }

        static void Until(World world, Func<bool> condition, float seconds)
        {
            float until = world.Time + seconds;
            while (!condition() && world.Time < until) world.Tick(.1f);
            Assert.IsTrue(condition(), "Condition not reached by " + world.Time);
        }

        static World Restore(World world)
        {
            string file = Path.Combine(Path.GetTempPath(), "frontier-church-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                MatchSaveStore.Write(file, new SavedMatch { matchId = "british-church", appVersion = Application.version,
                    world = world.CaptureState(), simulation = new MatchSimulation(world).CaptureState() });
                return World.Restore(world.Rules, MatchSaveStore.Read(file, Application.version).world);
            }
            finally { File.Delete(file); }
        }
    }
}
