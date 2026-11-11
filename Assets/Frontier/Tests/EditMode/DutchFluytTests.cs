using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class DutchFluytTests
    {
        static World Prepare(int age = 2, string map = MapTopology.River)
        {
            var world = new World(Catalog.Load(), 314159, "river", "coast", 5, map);
            world.Players[0].age = age;
            world.Players[1].age = age;
            world.Players[0].resources = new Cost(4000, 4000, 4000);
            return world;
        }

        static CommandResult Train(World world, EntityState producer, string item, int count = 1) =>
            world.Issue(new GameCommand
            {
                player = producer.owner, kind = CommandKind.Train, actors = new[] { producer.id }, item = item, count = count
            });

        static CommandResult Order(World world, EntityState actor, OrderKind order, Vector2 point = default, int target = 0) =>
            world.Issue(new GameCommand
            {
                player = actor.owner, kind = CommandKind.Order, actors = new[] { actor.id }, order = order, point = point, target = target
            });

        static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        static void Until(World world, Func<bool> ready, float seconds)
        {
            for (int step = 0; step < Mathf.CeilToInt(seconds * 10) && !ready(); step++) world.Tick(.1f);
            Assert.IsTrue(ready(), "Simulation timed out at " + world.Time);
        }

        static EntityState Moor(World world)
        {
            var ship = world.Spawn(World.Fluyt, 0, new Vector2(60, 18));
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.FindSpawnPositions(ship, 1, world.Rules.Entity("pike"), out _));
            return ship;
        }

        [Test]
        public void PaidDockQueueEnforcesCivilizationAgeLimitAndWaterExit()
        {
            var world = Prepare(1);
            var dock = world.Spawn("dock", 0, new Vector2(55, 28));
            var rival = world.Spawn("dock", 1, new Vector2(73, 28));
            var account = world.Players[0];
            var vessel = world.Rules.Entity(World.Fluyt);
            Assert.IsFalse(Train(world, dock, World.Fluyt).accepted);
            Assert.IsFalse(Train(world, rival, World.Fluyt).accepted);
            account.age = 2;
            world.Players[1].age = 2;
            Assert.IsFalse(Train(world, rival, World.Fluyt).accepted);
            var funds = account.resources;
            for (int i = 0; i < vessel.trainingLimit; i++) Accept(Train(world, dock, World.Fluyt));
            Assert.AreEqual(funds + vessel.cost * -vessel.trainingLimit, account.resources);
            Assert.AreEqual(vessel.population * vessel.trainingLimit, account.reservedPopulation);
            Assert.That(Train(world, dock, World.Fluyt).reason, Does.Contain("limit"));
            var saved = World.Restore(world.Rules, world.CaptureState());
            Assert.AreEqual(vessel.trainingLimit, saved.Get(dock.id).queue.Count);
            Until(world, () => world.Entities.Any(entity => entity.def.id == World.Fluyt), vessel.time + 2);
            var ship = world.Entities.Single(entity => entity.def.id == World.Fluyt);
            Assert.IsTrue(world.IsWater(ship.position));
            Assert.IsTrue(world.WaterNavigation.IsWalkable(ship.position, ship.def.radius));
            Assert.That(Train(world, dock, World.Fluyt).reason, Does.Contain("limit"));

            var dry = Prepare(map: MapTopology.Frontier);
            var dryDock = dry.Spawn("dock", 0, new Vector2(45, 28));
            Assert.That(Train(dry, dryDock, World.Fluyt).reason, Does.Contain("water"));
        }

        [Test]
        public void PaidInfantryAndCavalryLandAfterColdRestoreWithShipAnchored()
        {
            var world = Prepare();
            var ship = Moor(world);
            var position = ship.position;
            var account = world.Players[0];
            var funds = account.resources;
            var recruits = new[] { world.Rules.Entity("pike"), world.Rules.Entity("hussar") };
            Assert.AreEqual(2, world.MinimumTrainingAge(0, world.Rules.Entity("skirmisher"), World.Fluyt));
            Assert.IsFalse(Train(world, ship, "musketeer").accepted);
            Assert.IsFalse(Train(world, ship, "villager").accepted);
            Assert.IsFalse(Train(world, ship, "carabineer").accepted);
            Assert.IsFalse(Train(world, ship, World.Fluyt).accepted);
            Accept(Order(world, ship, OrderKind.Move, new Vector2(64, 24)));
            Assert.That(Train(world, ship, "pike").reason, Does.Contain("Stop"));
            Accept(Order(world, ship, OrderKind.Stop));

            foreach (var recruit in recruits) Accept(Train(world, ship, recruit.id));
            Assert.AreEqual(funds + (recruits[0].cost + recruits[1].cost) * -1, account.resources);
            Assert.AreEqual(3, account.reservedPopulation);
            var enemy = world.Spawn("gunboat", 1, new Vector2(65, 18));
            var ownDock = world.Spawn("dock", 0, new Vector2(55, 28));
            world.Fog.Tick(world.Entities);
            Assert.That(Order(world, ship, OrderKind.Move, new Vector2(64, 20)).reason, Does.Contain("anchored"));
            Assert.That(Order(world, ship, OrderKind.Attack, target: enemy.id).reason, Does.Contain("anchored"));
            Assert.That(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.DockRepair, actors = new[] { ship.id }, target = ownDock.id
            }).reason, Does.Contain("anchored"));
            var passenger = world.Entities.First(entity => entity.owner == 0 && entity.Worker);
            Assert.That(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Embark, actors = new[] { passenger.id }, target = ship.id
            }).reason, Does.Contain("anchored"));
            for (int i = 0; i < 40; i++) world.Tick(.1f);
            Assert.AreEqual(position, ship.position);

            var snapshot = world.CaptureState();
            var forged = SnapshotCodec.Clone(snapshot);
            forged.entities.Single(entry => entry.state.id == ship.id).queue[0].paid = default;
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, forged));
            world = World.Restore(world.Rules, snapshot);
            ship = world.Get(ship.id);
            Until(world, () => ship.queue.Count == 0, 65);
            Assert.AreEqual(position, ship.position);
            Assert.IsFalse(world.Events.Any(ev => ev.kind == "Fire" && ev.entity == ship.id));
            Assert.AreEqual(0, world.Players[0].reservedPopulation);
            foreach (var recruit in recruits)
            {
                var unit = world.Entities.Single(entity => entity.owner == 0 && entity.def.id == recruit.id);
                Assert.IsFalse(world.IsWater(unit.position));
                Assert.IsTrue(world.Navigation.IsWalkable(unit.position, unit.def.radius));
                Assert.IsTrue(world.Events.Any(ev => ev.kind == "UnitTrained" && ev.entity == ship.id && ev.target == unit.id));
            }
            Accept(Order(world, ship, OrderKind.Attack, target: enemy.id));
            Until(world, () => world.Events.Any(ev => ev.kind == "Damage" && ev.entity == ship.id && ev.target == enemy.id), 12);
        }

        [Test]
        public void DutchAiBuysFluytForAScoutedShoreTargetWithACompletedDock()
        {
            var world = Prepare();
            var dock = world.Spawn("dock", 0, new Vector2(55, 28));
            var shoreTarget = world.Spawn("house", 1, new Vector2(74, 23));
            foreach (var fish in world.Entities.Where(entity => entity.def.id == "fish").ToArray())
                world.Remove(fish);
            world.Fog.Tick(world.Entities);
            world.Fog.Reveal(0, shoreTarget.position, 5);
            var player = world.Players[0];
            var funds = player.resources;
            var ai = new AiWaterEconomy(world, 0);
            ai.Tick(new List<EntityState> { dock }, new List<EntityState>(),
                new List<EntityState> { shoreTarget }, new Cost(), false, false);
            var order = dock.queue.Single();
            Assert.AreEqual(World.Fluyt, order.item);
            Assert.AreEqual(funds + world.Rules.Entity(World.Fluyt).cost * -1, player.resources);
        }

        [Test]
        public void BlockedShoreKeepsPaidQueueAndCancellationReleasesShip()
        {
            var world = Prepare();
            var ship = Moor(world);
            var recruit = world.Rules.Entity("pike");
            var funds = world.Players[0].resources;
            var position = ship.position;
            var offshore = world.Spawn(World.Fluyt, 0, new Vector2(64, 28));
            world.Fog.Tick(world.Entities);
            Assert.That(Train(world, offshore, "pike").reason, Does.Contain("shore"));
            Accept(Train(world, ship, "pike", 2));
            var obstructions = new List<EntityState>();
            while (obstructions.Count < 24 && world.FindSpawnPositions(ship, 1, recruit, out var points))
                obstructions.Add(world.Spawn("house", 0, points[0]));
            Assert.IsFalse(world.FindSpawnPositions(ship, 1, recruit, out _));
            for (int i = 0; i < 260; i++) world.Tick(.1f);
            Assert.AreEqual(recruit.time, ship.queue.Single().elapsed);
            Assert.That(ship.status, Does.StartWith("Shore blocked"));
            Assert.AreEqual(2, world.Players[0].reservedPopulation);
            Assert.AreEqual(position, ship.position);
            var restored = World.Restore(world.Rules, world.CaptureState());
            var restoredShip = restored.Get(ship.id);
            foreach (var obstacle in obstructions) restored.Remove(restored.Get(obstacle.id));
            Until(restored, () => restoredShip.queue.Count == 0, 4);
            Assert.AreEqual(2, restored.Events.Count(ev => ev.kind == "UnitTrained" && ev.entity == ship.id));

            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.CancelQueue, actors = new[] { ship.id }, index = 0 }));
            Assert.AreEqual(0, world.Players[0].reservedPopulation);
            Assert.AreEqual(funds, world.Players[0].resources);
            Accept(Order(world, ship, OrderKind.Move, new Vector2(62, 22)));
            Until(world, () => Vector2.Distance(position, ship.position) > 1, 8);
        }
    }
}
