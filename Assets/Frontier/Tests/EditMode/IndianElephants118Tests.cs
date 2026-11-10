using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IndianElephants118Tests
    {
        [Test]
        public void IndianOpeningsPlaceOneBrahminOnBothAuthoredAndSeededLand()
        {
            var rules = Catalog.Load();
            foreach (string map in new[] { MapTopology.Frontier, MapTopology.Winding, MapTopology.GeneratedRiver })
            {
                var world = new World(rules, 314159, World.Indian, "france", 5, map);
                var ownScouts = world.Entities.Where(e => e.Alive && e.owner == 0 && (e.def.tags & Tags.Explorer) != 0);
                var brahmin = ownScouts.Single();
                Assert.AreEqual(World.Brahmin, brahmin.def.id, map);
                Assert.AreEqual(1, world.Players[0].age, map);
                Assert.AreEqual(0, brahmin.def.population);
                Assert.IsFalse(world.IsWater(brahmin.position), map);
                Assert.IsTrue(world.Navigation.IsWalkable(brahmin.position, brahmin.def.radius), map);
                Assert.AreEqual("explorer", world.Entities.Single(e => e.Alive && e.owner == 1 &&
                    (e.def.tags & Tags.Explorer) != 0).def.id, map);
            }
        }

        [Test]
        public void BrahminHitsThePrimaryAtAgeOneAndOnlyStompsNearbyEnemiesAtAgeTwo()
        {
            foreach (int age in new[] { 1, 2 })
            {
                var world = Arena();
                world.Players[0].age = age;
                var brahmin = world.Spawn(World.Brahmin, 0, new Vector2(40, 25));
                var primary = world.Spawn("villager", 1, new Vector2(42, 25));
                var secondary = world.Spawn("villager", 1, new Vector2(42, 26.2f));
                var ally = world.Spawn(World.IndianVillager, 0, new Vector2(42, 23.8f));
                var distant = world.Spawn("villager", 1, new Vector2(42, 28.2f));
                world.Fog.Tick(world.Entities);
                Accept(world.Issue(Attack(new[] { brahmin.id }, primary.id)));
                Until(world, () => DamageFrom(world, brahmin.id, primary.id), 8);
                Assert.Less(primary.hp, primary.def.hp);
                Assert.AreEqual(age == 2, DamageFrom(world, brahmin.id, secondary.id));
                Assert.AreEqual(age == 2, world.Events.Any(e => e.kind == "MeleeAreaHit" && e.entity == brahmin.id));
                Assert.IsFalse(DamageFrom(world, brahmin.id, ally.id));
                Assert.IsFalse(DamageFrom(world, brahmin.id, distant.id));
            }
        }

        [Test]
        public void LostBrahminCanBePaidForOnceAndFinishesRecoveryAfterColdRestore()
        {
            var world = new World(Catalog.Load(), 314159, World.Indian, "france", 5, MapTopology.Frontier);
            var town = world.Entities.Single(e => e.Alive && e.owner == 0 && e.def.id == "town");
            var original = world.Entities.Single(e => e.Alive && e.owner == 0 && e.def.id == World.Brahmin);
            var owner = world.Players[0];
            var cost = world.Rules.Entity(World.Brahmin).cost;
            owner.resources = new Cost(1500, 1500, 1500);
            Assert.IsFalse(world.Issue(Train(town.id, World.Brahmin)).accepted, "Age I does not offer recovery.");
            owner.age = 2;
            Assert.IsFalse(world.Issue(Train(town.id, World.Brahmin)).accepted, "An active Brahmin uses the sole slot.");
            world.Remove(original, 1);
            var funds = owner.resources;
            Accept(world.Issue(Train(town.id, World.Brahmin)));
            Assert.AreEqual(funds + cost * -1, owner.resources);
            Assert.AreEqual(0, owner.reservedPopulation);
            Assert.IsFalse(world.Issue(Train(town.id, World.Brahmin)).accepted, "The pending order uses the sole slot.");
            Until(world, () => town.queue.Single().elapsed > 3, 10);

            var state = world.CaptureState();
            var invalid = SnapshotCodec.Clone(state);
            var savedTown = invalid.entities.Single(e => e.state.id == town.id);
            savedTown.queue = savedTown.queue.Append(savedTown.queue.Single()).ToArray();
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, invalid));
            int townId = town.id;
            world = World.Restore(world.Rules, state);
            town = world.Get(townId);
            Assert.AreEqual(cost, town.queue.Single().paid);
            Assert.IsFalse(world.Issue(Train(townId, World.Brahmin)).accepted);
            Until(world, () => town.queue.Count == 0, 45);
            var replacement = world.Entities.Single(e => e.Alive && e.owner == 0 && e.def.id == World.Brahmin);
            Assert.AreNotEqual(original.id, replacement.id);
            Assert.AreEqual(funds + cost * -1, world.Players[0].resources);
            Assert.IsFalse(world.Issue(Train(townId, World.Brahmin)).accepted);
        }

        [Test]
        public void CaravanseraiPaysForAllFourElephantRolesAndAgraDoesNotTrainThem()
        {
            var world = Arena();
            var owner = world.Players[0];
            var stable = world.Spawn(World.Caravanserai, 0, new Vector2(39, 33));
            var agra = world.Spawn(World.AgraFort, 0, new Vector2(39, 23));
            world.Spawn("house", 0, new Vector2(29, 33));
            world.Spawn("house", 0, new Vector2(29, 40));
            owner.resources = new Cost(6000, 6000, 6000);
            string[] roles = { World.FlailElephant, World.MahoutLancer, World.Howdah, World.SiegeElephant };
            var costs = roles.Select(id => world.Rules.Entity(id).cost).Aggregate(new Cost(), (a, b) => a + b);
            var funds = owner.resources;
            foreach (string id in roles)
                Assert.IsFalse(world.Issue(Train(stable.id, id)).accepted, id + " must wait until Age II or III.");

            owner.age = 2;
            Accept(world.Issue(Train(stable.id, roles[0])));
            foreach (string id in roles.Skip(1))
                Assert.IsFalse(world.Issue(Train(stable.id, id)).accepted, id + " must wait until Age III.");
            owner.age = 3;
            foreach (string id in roles)
                Assert.IsFalse(world.Issue(Train(agra.id, id)).accepted, id + " requires a Caravanserai.");
            foreach (string id in roles.Skip(1))
                Accept(world.Issue(Train(stable.id, id)));
            Assert.AreEqual(funds + costs * -1, owner.resources);
            Assert.AreEqual(roles.Sum(id => world.Rules.Entity(id).population), owner.reservedPopulation);
            CollectionAssert.AreEqual(roles, stable.queue.Select(j => j.item));
            Assert.IsEmpty(agra.queue);

            int producerId = stable.id;
            world = World.Restore(world.Rules, world.CaptureState());
            stable = world.Get(producerId);
            Until(world, () => stable.queue.Count == 0, 215);
            CollectionAssert.AreEquivalent(roles, world.Entities.Where(e => e.Alive && e.owner == 0 &&
                World.IsIndianWarElephant(e.def.id)).Select(e => e.def.id));
            Assert.AreEqual(0, world.Players[0].reservedPopulation);
            Assert.AreEqual(funds + costs * -1, world.Players[0].resources);
        }

        [Test]
        public void MixedElephantFormationCrossesACurvedBridgeAndHitsTheSelectedBuilding()
        {
            var world = Arena(MapTopology.Winding);
            world.Players[0].age = 3;
            var bridge = world.Layout.Bridges[0];
            float edge = bridge.HalfLength + bridge.RampLength;
            string[] types = { World.SiegeElephant, World.MahoutLancer, "sepoy" };
            var army = types.Select((id, index) => world.Spawn(id, 0, world.Navigation.NearestWalkable(
                bridge.Point(-edge - 10, (index - 1) * 3.4f), world.Rules.Entity(id).radius))).ToArray();
            Assert.AreEqual(1.02f, army[0].def.radius);
            int[] ids = army.Select(e => e.id).ToArray();
            Vector2 assembly = world.Navigation.NearestWalkable(bridge.Point(edge + 8, 0), army[0].def.radius);
            Accept(world.Issue(new GameCommand { kind = CommandKind.Order, order = OrderKind.Move, actors = ids, point = assembly }));
            var crossed = new HashSet<int>();
            for (int i = 0; i < 1100 && army.Any(e => e.orders.Count > 0); i++)
            {
                world.Tick();
                foreach (var unit in army)
                {
                    Assert.IsTrue(world.Navigation.IsWalkable(unit.position, unit.def.radius), unit.def.id + " left legal land.");
                    if (!world.IsWater(unit.position)) continue;
                    Assert.IsTrue(world.IsBridge(unit.position), unit.def.id + " entered water off the bridge.");
                    Assert.Greater(world.SurfaceHeight(unit.position), 1);
                    crossed.Add(unit.id);
                }
            }
            CollectionAssert.AreEquivalent(ids, crossed);
            Assert.IsTrue(army.All(e => e.orders.Count == 0 && bridge.Local(e.position).x > edge));

            var building = world.Rules.Entity("house");
            Vector2 targetPoint = Enumerable.Range(0, 21).Select(i => (Vector2)Vector2Int.RoundToInt(
                    bridge.Point(edge + 18 + i / 7, (i % 7 - 3) * 2)))
                .First(p => !world.IsWater(p) && !world.BridgeFootprintOverlaps(p, building.width, building.depth) &&
                    world.Navigation.IsAreaFree(p, building.width + 1, building.depth + 1));
            var target = world.Spawn("house", 1, targetPoint);
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0, target));
            Accept(world.Issue(Attack(ids, target.id)));
            Until(world, () => DamageFrom(world, army[0].id, target.id) && DamageFrom(world, army[1].id, target.id), 30);
            var siegeHit = world.Events.First(e => e.kind == "Damage" && e.entity == army[0].id && e.target == target.id);
            var mahoutHit = world.Events.First(e => e.kind == "Damage" && e.entity == army[1].id && e.target == target.id);
            Assert.Greater(siegeHit.amount, mahoutHit.amount, "Siege guns must hit structures harder than a cavalry lance.");
        }

        private static World Arena(string map = MapTopology.Frontier)
        {
            var world = new World(Catalog.Load(), 314159, World.Indian, "france", 5, map);
            foreach (var entity in world.Entities.Where(e => e.def.id != "town")) world.Remove(entity);
            return world;
        }

        private static GameCommand Train(int producer, string unit) =>
            new GameCommand { kind = CommandKind.Train, actors = new[] { producer }, item = unit, count = 1 };

        private static GameCommand Attack(int[] actors, int target) =>
            new GameCommand { kind = CommandKind.Order, order = OrderKind.Attack, actors = actors, target = target };

        private static bool DamageFrom(World world, int source, int target) =>
            world.Events.Any(e => e.kind == "Damage" && e.entity == source && e.target == target);

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Until(World world, Func<bool> predicate, int seconds)
        {
            for (int i = 0; i < seconds * 10 && !predicate(); i++) world.Tick();
            Assert.IsTrue(predicate(), "Expected simulation state within " + seconds + " seconds.");
        }
    }
}
