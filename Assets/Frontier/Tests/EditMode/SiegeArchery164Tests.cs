using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SiegeArchery164Tests
    {
        [Test]
        public void RangersShipmentConvertsTheRosterWithoutLosingOrdersOrInFlightArrows()
        {
            var rules = Catalog.Load();
            var world = new World(rules, 42, "coast", "ottoman", 5);
            var player = world.Players[0];
            player.age = 3;
            player.resources = new Cost(5000, 3000, 4000);
            player.deck.Clear();
            player.deck.AddRange(DeckLibrary.Preset(rules, "coast", "military"));
            CollectionAssert.Contains(DeckLibrary.Preset(rules, "coast", "technology"), World.BritishRangersCard);
            Assert.IsFalse(DeckLibrary.CardAllowed(rules, "ottoman", rules.Card(World.BritishRangersCard)));
            if (!player.deck.Contains("reserve_longbow"))
            {
                player.deck.RemoveAt(player.deck.Count - 1);
                player.deck.Add("reserve_longbow");
            }
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var barracks = world.Spawn("barracks", 0, new Vector2(29, 34));
            var secondBarracks = world.Spawn("barracks", 0, new Vector2(18, 32));
            foreach (var point in new[] { new Vector2(20, 25), new Vector2(32, 25) })
                world.Spawn("house", 0, point);
            world.AwardXp(0, 1900, town.id, "Controlled shipment setup");
            var transition = new GameCommand { player = 0, kind = CommandKind.Ship, item = World.BritishRangersCard };
            StringAssert.Contains("requires age", world.Issue(transition).reason);
            Accept(world, new GameCommand { player = 0, kind = CommandKind.Train, item = "longbow",
                actors = new[] { barracks.id }, count = 1 });
            Accept(world, new GameCommand { player = 0, kind = CommandKind.AdvanceAge, actors = new[] { town.id },
                choice = rules.ageChoices.First(a => a.age == 4 && a.civilization == "coast").id });
            Accept(world, new GameCommand { player = 0, kind = CommandKind.Ship, item = World.SiegeArcheryCard });
            Accept(world, new GameCommand { player = 0, kind = CommandKind.Ship, item = "card_coast_yeomen" });
            Until(world, () => player.age == 4 && player.shipments.Count == 0, 140);
            Assert.IsFalse(world.EntityAvailable(0, rules.Entity(World.BritishRanger)));
            var archer = world.Get(world.Events.First(e => e.kind == "UnitTrained" && e.entity == barracks.id).target);
            var scout = world.Entities.Single(e => e.owner == 0 && e.def.id == "explorer");
            var staging = new Vector2(40, 31);
            Order(world, scout, OrderKind.Move, new Vector2(52, 31));
            Order(world, archer, OrderKind.Move, staging);
            Until(world, () => Vector2.Distance(scout.position, new Vector2(52, 31)) < .25f &&
                Vector2.Distance(archer.position, staging) < .25f, 40);
            Assert.AreEqual(25, world.WeaponRange(archer));
            float fraction = .6f;
            archer.hp = world.MaxHp(archer) * fraction;

            Accept(world, transition);
            Accept(world, new GameCommand { player = 0, kind = CommandKind.Ship, item = "reserve_longbow" });
            var ship = player.shipments.First();
            Until(world, () => ship.elapsed >= 28, 30);
            Accept(world, new GameCommand { player = 0, kind = CommandKind.Train, item = "longbow",
                actors = new[] { barracks.id }, count = 2 });
            Accept(world, new GameCommand { player = 0, kind = CommandKind.Research, item = "veteran_longbow",
                actors = new[] { secondBarracks.id } });
            var queued = barracks.queue.Single();
            var preConversionTreasury = player.resources;
            Until(world, () => ship.elapsed >= 34, 7);
            Assert.AreEqual("longbow", archer.def.id);
            var house = world.Spawn("house", 1, new Vector2(67, 31));
            Assert.IsTrue(world.IsVisible(0, house));
            Order(world, archer, OrderKind.Attack, house.position, house.id);
            Until(world, () => world.Projectiles.Any(p => p.source == archer.id && p.incendiary), .8f);
            var move = archer.position - Vector2.right * 12;
            Order(world, archer, OrderKind.Move, move);
            var tracker = new LanQueueTracker();
            var before = LanProjection.Full(world, "british-rangers", "test", 1, 0, tracker.Capture(world));
            long paidTrainingId = tracker.QueueId(world, barracks.id, 0);
            var client = new LanReplica(rules);
            client.Install(before);

            Until(world, () => world.HasBritishRangers(0), 2);
            Assert.AreEqual(World.BritishRanger, archer.def.id);
            Assert.AreEqual(fraction, archer.hp / world.MaxHp(archer), .001f);
            Assert.AreEqual(198, world.MaxHp(archer), .001f);
            Assert.AreEqual(22, world.WeaponRange(archer));
            Assert.AreEqual(18, world.WeaponRange(archer, house));
            Assert.AreEqual(move, archer.orders.Peek().point);
            Assert.IsTrue(player.technologies.Contains("guard_longbow"));
            Assert.IsEmpty(secondBarracks.queue);
            Assert.GreaterOrEqual(player.resources.coin - preConversionTreasury.coin, 100);
            Assert.AreSame(queued, barracks.queue.Single());
            Assert.AreEqual(2, player.reservedPopulation);
            Assert.IsNotEmpty(world.ProductionReason(0, barracks, "longbow"));
            Assert.AreEqual("", world.ProductionReason(0, barracks, World.BritishRanger));
            Assert.AreEqual("Baker Rifles", world.ShipmentName(0, rules.Card("card_coast_yeomen")));
            Assert.AreEqual("Ranger Combat", world.ShipmentName(0, rules.Card(World.SiegeArcheryCard)));
            Assert.IsTrue(world.Projectiles.Any(p => p.source == archer.id && p.target == house.id && p.incendiary));
            var after = LanProjection.Full(world, "british-rangers", "test", 2, 1, tracker.Capture(world));
            Assert.AreEqual(paidTrainingId, tracker.QueueId(world, barracks.id, 0));
            Assert.IsTrue(client.Apply(LanProjection.Delta(before, after, world.Events)), client.Error);
            Assert.AreEqual(World.BritishRanger, client.World.Get(archer.id).def.id);

            world = RestoreFromDisk(world);
            player = world.Players[0];
            archer = world.Get(archer.id);
            barracks = world.Get(barracks.id);
            Until(world, () => world.BurningArrows.Any(burn => burn.source == archer.id && burn.target == house.id), 3);
            var newOrderTreasury = player.resources;
            Accept(world, new GameCommand { player = 0, kind = CommandKind.Train, item = World.BritishRanger,
                actors = new[] { barracks.id }, count = 1 });
            Assert.AreEqual(60, newOrderTreasury.food - player.resources.food);
            Assert.AreEqual(60, newOrderTreasury.coin - player.resources.coin);
            Assert.AreEqual(newOrderTreasury.wood, player.resources.wood);
            Until(world, () => barracks.queue.Count == 0 && player.shipments.Count == 0, 65);
            Assert.IsFalse(world.Entities.Any(e => e.Alive && e.owner == 0 && e.def.id == "longbow"));
            Assert.IsTrue(world.Events.Any(e => e.kind == "ShipmentArrived" && e.message == "6 Rangers arrived"));
            var infantry = world.Spawn("janissary", 1, archer.position + Vector2.right * 14);
            Order(world, archer, OrderKind.Attack, infantry.position, infantry.id);
            Until(world, () => world.Events.Any(e => e.kind == "Damage" && e.entity == archer.id && e.target == infantry.id), 6);
            var hit = world.Events.First(e => e.kind == "Damage" && e.entity == archer.id && e.target == infantry.id);
            Assert.AreEqual(19 * 1.65f * 2.25f, hit.amount, .002f);
        }

        [Test]
        public void DeliveredFireArrowsStackAndResumeWithOneArrowInFlight()
        {
            var rules = Catalog.Load();
            var world = new World(rules, 42, "coast", "ottoman", 5);
            var player = world.Players[0];
            player.age = 2;
            player.resources = new Cost(2600, 900, 2000);
            player.deck.Clear();
            player.deck.AddRange(DeckLibrary.Preset(rules, "coast", "military"));
            CollectionAssert.Contains(player.deck, World.SiegeArcheryCard);
            CollectionAssert.Contains(DeckLibrary.Preset(rules, "coast", "technology"), World.SiegeArcheryCard);
            Assert.IsFalse(DeckLibrary.CardAllowed(rules, "ottoman", rules.Card(World.SiegeArcheryCard)));
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var worker = world.Entities.First(e => e.owner == 0 && e.Worker);
            world.AwardXp(0, 750, town.id, "Controlled shipment setup");
            var shipment = new GameCommand { player = 0, kind = CommandKind.Ship, item = World.SiegeArcheryCard };
            StringAssert.Contains("requires age", world.Issue(shipment).reason);

            var site = new[] { new Vector2(29, 34), new Vector2(18, 32), new Vector2(22, 23) }
                .First(point => world.CanBuild(0, "barracks", point) == "");
            Accept(world, new GameCommand { player = 0, kind = CommandKind.Build, item = "barracks",
                point = site, actors = new[] { worker.id } });
            var barracks = world.Entities.Single(e => e.owner == 0 && e.def.id == "barracks");
            Until(world, () => barracks.Complete, 100);
            var treasury = player.resources;
            Accept(world, new GameCommand { player = 0, kind = CommandKind.Train, item = "longbow",
                actors = new[] { barracks.id }, count = 1 });
            Assert.AreEqual(60, treasury.food - player.resources.food);
            Assert.AreEqual(45, treasury.wood - player.resources.wood);
            Until(world, () => world.Events.Any(e => e.kind == "UnitTrained" && e.entity == barracks.id), 45);
            var archer = world.Get(world.Events.Single(e => e.kind == "UnitTrained" && e.entity == barracks.id).target);
            var fortress = rules.ageChoices.First(a => a.civilization == "coast" && a.age == 3);
            Accept(world, new GameCommand { player = 0, kind = CommandKind.AdvanceAge,
                actors = new[] { town.id }, choice = fortress.id });
            Until(world, () => player.age == 3, 140);

            var staging = new Vector2(40, 31);
            var target = world.Spawn("house", 1, new Vector2(67, 31));
            var scout = world.Entities.Single(e => e.owner == 0 && e.def.id == "explorer");
            Order(world, scout, OrderKind.Move, new Vector2(51, 31));
            Order(world, archer, OrderKind.Move, staging);
            Until(world, () => world.IsVisible(0, target) && Vector2.Distance(archer.position, staging) < .25f, 40);
            Order(world, scout, OrderKind.Hold);
            Order(world, archer, OrderKind.Hold);
            Vector2 origin = archer.position;
            Assert.That(world.EdgeDistance(archer, target), Is.InRange(24.5f, 25.8f));
            float hp = target.hp;
            Assert.AreEqual(21, world.WeaponRange(archer, target));
            Accept(world, shipment);
            Until(world, () => player.shipments.Single().elapsed >= 17, 19);
            Assert.AreEqual(21, world.WeaponRange(archer, target));
            Assert.IsEmpty(world.BurningArrows);
            Until(world, () => world.HasSiegeArchery(archer), 21);
            Assert.AreEqual(22, world.WeaponRange(archer, target));
            Assert.AreEqual(hp, target.hp);
            Assert.IsFalse(world.Issue(shipment).accepted);

            Accept(world, new GameCommand { player = 0, kind = CommandKind.Ship, item = "card_coast_yeomen" });
            Until(world, () => world.WeaponRange(archer, target) == 26, 36);
            Assert.AreEqual(25, world.WeaponRange(archer));
            Order(world, archer, OrderKind.Attack, target.position, target.id);
            Until(world, () => world.Events.Count(e => e.kind == "Fire" && e.entity == archer.id && e.target == target.id) == 2, 6);
            Assert.AreEqual(origin, archer.position);
            Assert.AreEqual(1, world.BurningArrows.Count);
            Assert.IsTrue(world.Projectiles.Single(p => p.target == target.id).incendiary);
            Order(world, archer, OrderKind.Move, origin - Vector2.right * 11);
            int targetId = target.id, archerId = archer.id;

            world = RestoreFromDisk(world);
            target = world.Get(targetId);
            Assert.AreEqual(1, world.BurningArrows.Count);
            Assert.IsTrue(world.Projectiles.Single(p => p.target == targetId).incendiary);
            var client = new LanReplica(rules);
            var opening = LanProjection.Full(world, "siege-archery", "burning", 1, 0);
            client.Install(opening);
            Until(world, () => world.BurningArrows.Count == 2, 3);
            var doubleBurn = LanProjection.Full(world, "siege-archery", "burning", 2, 1);
            var delta = LanProjection.Delta(opening, doubleBurn, world.Events);
            Assert.IsTrue(client.Apply(delta), client.Error);
            Assert.AreEqual(2, client.World.BurningArrows.Count);
            Assert.IsTrue(client.World.IsSiegeBurning(client.World.Get(targetId)));

            Until(world, () => world.BurningArrows.Count == 0, 11);
            var hits = world.Events.Where(e => e.kind == "Damage" && e.entity == archerId && e.target == targetId).ToArray();
            Assert.AreEqual(2, hits.Count(e => Mathf.Abs(e.amount - 10) < .001f));
            Assert.AreEqual(20, hits.Count(e => Mathf.Abs(e.amount - 1) < .001f));
            Assert.AreEqual(40, hp - target.hp, .001f);
            Assert.IsFalse(world.IsSiegeBurning(target));
        }

        [Test]
        public void CeasefireCancelsExistingBuildingFiresAndPendingArrows()
        {
            var world = new World(Catalog.Load(), 42, "coast", World.Indian, 5);
            var archer = world.Spawn("longbow", 0, new Vector2(40, 31));
            var house = world.Spawn("house", 1, new Vector2(53, 31));
            var taj = world.Spawn(World.TajMahal, 1, new Vector2(94, 91));
            world.ApplyTechnology(0, World.SiegeArcheryTechnology);
            Order(world, archer, OrderKind.Attack, house.position, house.id);
            Until(world, () => world.BurningArrows.Count == 1 &&
                world.Projectiles.Any(p => p.target == house.id && p.incendiary), 7);
            float hp = house.hp;
            Accept(world, new GameCommand { player = 1, kind = CommandKind.IndianCeasefire, actors = new[] { taj.id } });
            Assert.IsEmpty(world.BurningArrows);
            Assert.IsFalse(world.Projectiles.Any(p => p.target == house.id));
            for (int i = 0; i < 110; i++) world.Tick(.1f);
            Assert.AreEqual(hp, house.hp);
            Assert.IsTrue(World.Restore(world.Rules, world.CaptureState()).CeasefireActive);
        }

        static void Accept(World world, GameCommand command)
        {
            var result = world.Issue(command);
            Assert.IsTrue(result.accepted, result.reason);
        }

        static void Order(World world, EntityState actor, OrderKind order, Vector2 point = default, int target = 0) =>
            Accept(world, new GameCommand { player = actor.owner, kind = CommandKind.Order, order = order,
                actors = new[] { actor.id }, point = point, target = target });

        static void Until(World world, Func<bool> condition, float seconds)
        {
            float until = world.Time + seconds;
            while (!condition() && world.Time < until) world.Tick(.1f);
            Assert.IsTrue(condition(), "Condition not reached by " + world.Time);
        }

        static World RestoreFromDisk(World world)
        {
            string file = Path.Combine(Path.GetTempPath(), "frontier-siege-archery-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                MatchSaveStore.Write(file, new SavedMatch { matchId = "siege-archery", appVersion = Application.version,
                    world = world.CaptureState(), simulation = new MatchSimulation(world).CaptureState() });
                return World.Restore(world.Rules, MatchSaveStore.Read(file, Application.version).world);
            }
            finally { File.Delete(file); }
        }
    }
}
