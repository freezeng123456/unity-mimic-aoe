using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PortugueseGalleonTests
    {
        private const string Crossbow = World.PortugueseCrossbowman;
        private const string Rifle = World.PortugueseOrdinanceRifleman;

        [Test]
        public void CommerceDockPaysForLimitedGalleonsAndLaunchesIntoNavigableWater()
        {
            var world = Opening();
            var dock = world.Spawn("dock", 0, new Vector2(55, 28));
            var rivalDock = world.Spawn("dock", 1, new Vector2(73, 28));
            var owner = world.Players[0];
            owner.age = 1;
            Assert.That(Train(world, dock, World.PortugueseGalleon).reason, Does.Contain("age 2"));
            Assert.That(Train(world, rivalDock, World.PortugueseGalleon).reason, Does.Contain("Civilization"));
            owner.age = 2;
            var funds = owner.resources;
            for (int i = 0; i < 3; i++) Accept(Train(world, dock, World.PortugueseGalleon));
            Assert.AreEqual(funds + new Cost(0, -900, -900), owner.resources);
            Assert.AreEqual(12, owner.reservedPopulation);
            Assert.That(Train(world, dock, World.PortugueseGalleon).reason, Does.Contain("limit"));
            world = Reload(world);
            Advance(world, () => world.Entities.Any(e => e.def.id == World.PortugueseGalleon), 56);
            var ship = world.Entities.Single(e => e.def.id == World.PortugueseGalleon);
            Assert.IsTrue(world.IsWater(ship.position) && world.WaterNavigation.IsWalkable(ship.position, ship.def.radius));
            Assert.AreEqual(24, ship.def.transportCapacity);
            TestContext.WriteLine("GALLEON_DOCK age=2 paid=300w300c cap=3 cargo=24 launch=water");
        }

        [Test]
        public void ATrackedCrossbowOrderBecomesARifleAfterTreatyAndReformAboard()
        {
            var world = Opening();
            var ship = Moor(world);
            Assert.AreEqual(2, world.MinimumTrainingAge(0, world.Rules.Entity(Crossbow), World.PortugueseGalleon));
            Assert.That(Train(world, ship, "cassador").reason, Does.Contain("age 3"));
            Assert.IsFalse(Train(world, ship, "villager").accepted);
            Assert.IsFalse(Train(world, ship, "consulate_besteiro").accepted);
            Assert.IsFalse(Train(world, ship, Rifle).accepted);
            var owner = world.Players[0];
            owner.age = 4;
            Assert.IsFalse(Train(world, ship, Rifle).accepted);
            if (!owner.deck.Contains(World.PortugueseTordesillasCard))
            {
                owner.deck.RemoveAt(owner.deck.Count - 1);
                owner.deck.Add(World.PortugueseTordesillasCard);
            }
            world.AwardXp(0, world.ShipmentXpThreshold(0), 0, "Portuguese Galleon fixture");
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Ship, item = World.PortugueseTordesillasCard }));
            world.Tick(36);
            Assert.IsTrue(world.HasPortugueseTordesillas(0));
            var church = world.Spawn("church", 0, world.OpeningTownPosition(0) + new Vector2(7, -6));
            Accept(Train(world, ship, Crossbow));
            Accept(Issue(world, church, CommandKind.Research, World.PortugueseOrdenanca));
            var cargo = world.Entities.First(e => e.owner == 0 && e.Worker);
            var enemyShip = world.Spawn("gunboat", 1, new Vector2(65, 18));
            enemyShip.attackReadyAt = 1000;
            world.Fog.Tick(world.Entities);
            Assert.That(Issue(world, cargo, CommandKind.Embark, target: ship.id).reason, Does.Contain("anchored"));
            Assert.That(Issue(world, ship, CommandKind.Order, order: OrderKind.Move, point: new Vector2(64, 20)).reason, Does.Contain("anchored"));
            Assert.That(Issue(world, ship, CommandKind.Order, order: OrderKind.Attack, target: enemyShip.id).reason, Does.Contain("anchored"));

            Advance(world, () => world.HasPortugueseOrdenanca(0), 16);
            Assert.AreEqual(Crossbow, ship.queue.Single().item);
            Assert.AreEqual(new Cost(40, 40, 0), ship.queue.Single().paid);
            Assert.IsFalse(Train(world, ship, Crossbow).accepted);
            Accept(Train(world, ship, Rifle));
            Assert.AreEqual(18.9f, world.TrainingSeconds(0, world.Rules.Entity(Rifle), ship.queue[1].duration), .001f);
            var bad = SnapshotCodec.Clone(world.CaptureState());
            bad.entities.Single(e => e.state.id == ship.id).queue[0].paid = default;
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, bad));

            var mooring = ship.position;
            world = Reload(world);
            ship = world.Get(ship.id);
            Advance(world, () => ship.queue.Count == 0, 36);
            Assert.AreEqual(mooring, ship.position);
            Assert.IsFalse(world.Events.Any(e => e.kind == "Fire" && e.entity == ship.id));
            Assert.AreEqual(0, world.Players[0].reservedPopulation);
            Assert.AreEqual(0, world.Entities.Count(e => e.owner == 0 && e.def.id == Crossbow));
            var riflemen = world.Entities.Where(e => e.owner == 0 && e.def.id == Rifle).ToArray();
            Assert.AreEqual(2, riflemen.Length);
            Assert.IsTrue(riflemen.All(e => !world.IsWater(e.position)));
            TestContext.WriteLine("GALLEON_REFORM preordered_crossbow=rifle new_order=rifle time=18.9s forged_receipt=rejected");
        }

        [Test]
        public void RecruitsWaitAtBlockedShoreAndCancelRestoresResourcesAndMobility()
        {
            var world = Opening();
            var ship = Moor(world);
            var funds = world.Players[0].resources;
            var offshore = world.Spawn(World.PortugueseGalleon, 0, new Vector2(64, 28));
            world.Fog.Tick(world.Entities);
            Assert.That(Train(world, offshore, Crossbow).reason, Does.Contain("shore"));
            Accept(Train(world, ship, Crossbow));
            var recruit = world.Rules.Entity(Crossbow);
            for (int i = 0; i < 24 && world.FindSpawnPositions(ship, 1, recruit, out var shore); i++)
                world.Spawn("house", 0, shore[0]);
            Assert.IsFalse(world.FindSpawnPositions(ship, 1, recruit, out _));
            Advance(world, () => ship.queue[0].elapsed >= recruit.time, 29);
            Assert.That(ship.status, Does.StartWith("Shore blocked"));
            Assert.AreEqual(1, world.Players[0].reservedPopulation);
            var mooring = ship.position;
            world = Reload(world);
            ship = world.Get(ship.id);
            Accept(Issue(world, ship, CommandKind.CancelQueue));
            Assert.IsEmpty(ship.queue);
            Assert.AreEqual(0, world.Players[0].reservedPopulation);
            Assert.AreEqual(funds, world.Players[0].resources);
            Accept(Issue(world, ship, CommandKind.Order, order: OrderKind.Move, point: new Vector2(62, 22)));
            Advance(world, () => Vector2.Distance(mooring, ship.position) > 1, 9);
            TestContext.WriteLine("GALLEON_LANDING offshore=refused blocked=queue_held reload=valid cancel=refunded");
        }

        [Test]
        public void ObservedShorePromptsAiToBuyGalleonAndCandidate282RemainsLoadable()
        {
            var world = Opening();
            var dock = world.Spawn("dock", 0, new Vector2(55, 28));
            var target = world.Spawn("house", 1, new Vector2(74, 23));
            foreach (var fish in world.Entities.Where(e => e.def.id == "fish").ToArray()) world.Remove(fish);
            world.Fog.Tick(world.Entities);
            world.Fog.Reveal(0, target.position, 5);
            var funds = world.Players[0].resources;
            new AiWaterEconomy(world, 0).Tick(new List<EntityState> { dock }, new List<EntityState>(),
                new List<EntityState> { target }, new Cost(), false, false);
            Assert.AreEqual(World.PortugueseGalleon, dock.queue.Single().item);
            Assert.AreEqual(funds + new Cost(0, -300, -300), world.Players[0].resources);

            var old = new World(CatalogBeforeGalleon(world.Rules), 314159, World.Portuguese, "france", 5, MapTopology.River);
            var restored = World.Restore(world.Rules, SnapshotCodec.Clone(old.CaptureState()));
            CollectionAssert.AreEqual(old.Players[0].deck, restored.Players[0].deck);
            Assert.IsNotNull(restored.Rules.Entity(World.PortugueseGalleon));
            TestContext.WriteLine("GALLEON_AI paid=300w300c observed_shore=true previous_catalog=282_loaded");
        }

        internal static RuleCatalog CatalogBeforeGalleon(RuleCatalog rules)
        {
            var old = SharedGalleonTests.CatalogBeforeSharedGalleon(rules);
            old.entities = old.entities.Where(e => e.id != World.PortugueseGalleon).ToArray();
            return old;
        }

        private static World Opening()
        {
            var world = new World(Catalog.Load(), 314159, World.Portuguese, "france", 5, MapTopology.River);
            world.Players[0].age = world.Players[1].age = 2;
            world.Players[0].resources = new Cost(6000, 6000, 6000);
            world.Spawn("house", 0, world.OpeningTownPosition(0) + new Vector2(-6, 6));
            world.Spawn("house", 0, world.OpeningTownPosition(0) + new Vector2(-6, -6));
            return world;
        }

        private static EntityState Moor(World world)
        {
            var ship = world.Spawn(World.PortugueseGalleon, 0, new Vector2(60, 18));
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.FindSpawnPositions(ship, 1, world.Rules.Entity(Crossbow), out _));
            return ship;
        }

        private static CommandResult Train(World world, EntityState producer, string item) =>
            Issue(world, producer, CommandKind.Train, item);

        private static CommandResult Issue(World world, EntityState actor, CommandKind kind, string item = "",
            OrderKind order = default, Vector2 point = default, int target = 0) => world.Issue(new GameCommand
            {
                player = actor.owner, kind = kind, actors = new[] { actor.id }, item = item, count = 1,
                order = order, point = point, target = target
            });

        private static World Reload(World world) => World.Restore(world.Rules, SnapshotCodec.Clone(world.CaptureState()));
        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Advance(World world, Func<bool> ready, int seconds)
        {
            for (int step = 0; step < seconds * 10 && !ready(); step++) world.Tick(.1f);
            Assert.IsTrue(ready(), "Simulation timed out at " + world.Time);
        }
    }
}
