using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IndianWonders117Tests
    {
        [Test]
        public void FourPaidWonderRoutesSurviveRestoreAndCompletedWondersCannotBeRebuilt()
        {
            var world = Arena();
            var town = world.Entities.Single(e => e.Alive && e.owner == 0 && e.def.id == "town");
            var worker = world.Spawn(World.IndianVillager, 0, new Vector2(37, 25));
            world.Fog.Tick(world.Entities);
            var choices = new[] { World.AgraFort, World.KarniMata, World.CharminarGate, World.TowerOfVictory };
            var sites = new[] { new Vector2(42, 25), new Vector2(42, 34), new Vector2(33, 34), new Vector2(33, 25) };
            var owner = world.Players[0];
            owner.resources = new Cost(15000, 15000, 15000);
            Assert.IsTrue(world.UsesWonderAges(0));
            Assert.IsFalse(world.Issue(Advance(town, worker, "economic", sites[0])).accepted);

            for (int age = 2; age <= 5; age++)
            {
                int index = age - 2;
                var available = world.AgeChoices(0, age);
                var expected = choices.Skip(index).Take(age % 2 == 0 ? 2 : 1);
                if (age >= 3) expected = expected.Append(World.TajMahal);
                CollectionAssert.AreEquivalent(expected, available.Select(choice => choice.wonder));
                var choice = available.Single(entry => entry.wonder == choices[index]);
                var cost = world.Rules.Age(age).cost;
                var funds = owner.resources;
                Accept(world.Issue(Advance(town, worker, choice.id, sites[index])));
                var pending = world.PendingAgeWonder(0);
                Assert.IsNotNull(pending);
                Assert.AreEqual(cost, pending.paidConstruction);
                Assert.AreEqual(funds + cost * -1, owner.resources);
                Assert.AreEqual(age - 1, owner.age);
                Assert.IsEmpty(town.queue);
                if (age == 3)
                {
                    var snapshot = world.CaptureState();
                    var unpaid = SnapshotCodec.Clone(snapshot);
                    unpaid.entities.Single(entry => entry.state.id == pending.id).state.paidConstruction = new Cost();
                    Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, unpaid));
                    world = World.Restore(world.Rules, snapshot);
                    town = world.Get(town.id);
                    worker = world.Get(worker.id);
                    owner = world.Players[0];
                    pending = world.PendingAgeWonder(0);
                    Assert.AreEqual(choice.id, pending.ageWonderChoice);
                }
                Until(world, () => owner.age == age, 135);
                Assert.IsTrue(pending.Complete);
                Assert.AreEqual(1, world.Events.Count(e => e.kind == "AgeRouteChosen" && e.entity == pending.id));
                world.Tick();
                if (age != 2) continue;

                world.Remove(pending, 1);
                world = World.Restore(world.Rules, world.CaptureState());
                town = world.Get(town.id);
                worker = world.Get(worker.id);
                owner = world.Players[0];
                var reused = world.Rules.ageChoices.Single(entry => entry.civilization == World.Indian &&
                    entry.age == 3 && entry.wonder == World.AgraFort);
                Assert.IsFalse(world.Issue(Advance(town, worker, reused.id, sites[1])).accepted);
            }
            Assert.AreEqual(4, world.Events.Count(e => e.kind == "AgeAdvanced" && e.player == 0));
            Assert.DoesNotThrow(() => World.Restore(world.Rules, world.CaptureState()));
        }

        [Test]
        public void AgraFortPaysForInfantryAndCavalryAndFiresOnAnIntruder()
        {
            var world = Arena(2);
            var owner = world.Players[0];
            owner.resources = new Cost(3000, 3000, 3000);
            var fort = world.Spawn(World.AgraFort, 0, new Vector2(42, 25));
            Assert.IsFalse(world.Issue(Train(fort, World.IndianVillager)).accepted);
            Assert.IsFalse(world.Issue(Train(fort, World.SepoyMansabdar)).accepted);
            var funds = owner.resources;
            Accept(world.Issue(Train(fort, "sepoy")));
            Accept(world.Issue(Train(fort, "sowar")));
            Assert.AreEqual(funds + (world.Rules.Entity("sepoy").cost + world.Rules.Entity("sowar").cost) * -1, owner.resources);

            var enemy = world.Spawn("villager", 1, new Vector2(48, 25));
            world.Fog.Tick(world.Entities);
            Until(world, () => world.Events.Any(e => e.kind == "Damage" && e.entity == fort.id && e.target == enemy.id), 10);
            world = World.Restore(world.Rules, world.CaptureState());
            fort = world.Get(fort.id);
            Until(world, () => fort.queue.Count == 0, 75);
            Assert.IsTrue(world.Entities.Any(e => e.Alive && e.owner == 0 && e.def.id == "sepoy"));
            Assert.IsTrue(world.Entities.Any(e => e.Alive && e.owner == 0 && e.def.id == "sowar"));
        }

        [Test]
        public void KarniMataAffectsNearbyOwnGatheringOnDryLandButSkipsCrates()
        {
            var world = Arena(2, MapTopology.Tributaries);
            var shrine = world.Spawn(World.KarniMata, 0, new Vector2(20, 122));
            var near = world.Spawn(World.IndianVillager, 0, new Vector2(17, 122));
            var opposite = world.Spawn(World.IndianVillager, 0, new Vector2(31, 122));
            var enemy = world.Spawn("villager", 1, new Vector2(17, 125));
            var nearTree = world.Spawn("tree", -1, new Vector2(17, 120));
            var otherTree = world.Spawn("tree", -1, new Vector2(32, 122));
            var crate = world.Spawn("crate_wood", 0, new Vector2(18, 121));
            Assert.IsFalse(world.IsWater(shrine.position));
            Assert.IsFalse(world.IsWater(opposite.position));
            Assert.IsTrue(world.IsWater(Vector2.Lerp(shrine.position, opposite.position, .5f)));
            Assert.Less(Vector2.Distance(shrine.position, opposite.position), World.KarniGatherRadius);
            float forestry = world.GatherRate(opposite, otherTree);
            Assert.AreEqual(otherTree.def.gatherRate * 1.15f, forestry, .001f);
            Assert.AreEqual(forestry * (1 + World.KarniGatherBonus), world.GatherRate(near, nearTree), .001f);
            Assert.AreEqual(nearTree.def.gatherRate, world.GatherRate(enemy, nearTree), .001f);
            float crateRate = world.GatherRate(near, crate);
            world.Remove(shrine, 1);
            Assert.AreEqual(crateRate, world.GatherRate(near, crate), .001f);
            Assert.AreEqual(forestry, world.GatherRate(near, nearTree), .001f);
        }

        [Test]
        public void MansabdarAndInspirationChangeCombatAndPersistTheirCooldown()
        {
            var world = Arena(4);
            world.Players[0].resources = new Cost(3000, 3000, 3000);
            var tower = world.Spawn(World.TowerOfVictory, 0, new Vector2(32, 15));
            var gate = world.Spawn(World.CharminarGate, 0, new Vector2(33, 35));
            Assert.IsFalse(world.Issue(Inspire(tower)).accepted, "There are no active land troops.");
            var officer = world.Spawn(World.SepoyMansabdar, 0, new Vector2(36, 25));
            Assert.IsFalse(world.Issue(Train(gate, World.SepoyMansabdar)).accepted);
            var near = world.Spawn("sepoy", 0, new Vector2(40, 25));
            var far = world.Spawn("sepoy", 0, new Vector2(67, 50));
            var nearEnemy = world.Spawn("villager", 1, new Vector2(48, 25));
            var farEnemy = world.Spawn("villager", 1, new Vector2(75, 50));
            float baseDamage = world.Attack(far);
            float baseVillagerAttack = world.Attack(nearEnemy);
            Assert.AreEqual(baseDamage * (1 + World.MansabdarAttackBonus), world.Attack(near), .001f);
            Assert.IsFalse(world.Issue(Inspire(tower, 1)).accepted);
            Accept(world.Issue(Inspire(tower)));
            Assert.IsFalse(world.Issue(Inspire(tower)).accepted);
            Assert.AreEqual(baseVillagerAttack, world.Attack(nearEnemy), .001f);

            var saved = world.CaptureState();
            var impossible = SnapshotCodec.Clone(saved);
            impossible.entities.Single(entry => entry.state.id == tower.id).state.nextEconomyLog += 1;
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, impossible));
            world = World.Restore(world.Rules, saved);
            tower = world.Get(tower.id);
            officer = world.Get(officer.id);
            near = world.Get(near.id);
            far = world.Get(far.id);
            Assert.AreEqual(World.InspirationDuration, world.InspirationRemaining(tower), .001f);
            world.Fog.Tick(world.Entities);
            Attack(near, nearEnemy);
            Attack(far, farEnemy);
            Until(world, () => Hit(near, nearEnemy) != null && Hit(far, farEnemy) != null, 10);
            float farFactor = 1 + World.InspirationAttackBonus;
            float nearFactor = farFactor + World.MansabdarAttackBonus;
            Assert.AreEqual(Hit(far, farEnemy).amount * nearFactor / farFactor, Hit(near, nearEnemy).amount, .001f);
            Assert.AreEqual(baseDamage * farFactor, world.Attack(far), .001f);

            Until(world, () => world.InspirationRemaining(tower) == 0, 25);
            Assert.AreEqual(baseDamage, world.Attack(far), .001f);
            Assert.IsFalse(world.Issue(Inspire(tower)).accepted);
            world.Remove(officer, 1);
            Assert.AreEqual(baseDamage, world.Attack(near), .001f);
            Until(world, () => world.InspirationCooldownRemaining(tower) == 0, 155);
            Accept(world.Issue(Inspire(tower)));

            SimEvent Hit(EntityState actor, EntityState target) =>
                world.Events.FirstOrDefault(e => e.kind == "Damage" && e.entity == actor.id && e.target == target.id);
            void Attack(EntityState actor, EntityState target) =>
                Accept(world.Issue(new GameCommand { kind = CommandKind.Order, player = 0,
                    actors = new[] { actor.id }, order = OrderKind.Attack, target = target.id }));
        }

        private static World Arena(int age = 1, string map = MapTopology.Frontier)
        {
            var world = new World(Catalog.Load(), 314159, World.Indian, "france", 5, map);
            foreach (var entity in world.Entities.Where(e => e.def.id != "town")) world.Remove(entity);
            world.Players[0].age = age;
            world.Fog.Tick(world.Entities);
            return world;
        }

        private static GameCommand Advance(EntityState town, EntityState worker, string choice, Vector2 point) =>
            new GameCommand { kind = CommandKind.AdvanceAge, actors = new[] { town.id, worker.id }, choice = choice, point = point };
        private static GameCommand Train(EntityState producer, string unit) =>
            new GameCommand { kind = CommandKind.Train, actors = new[] { producer.id }, item = unit, count = 1 };
        private static GameCommand Inspire(EntityState tower, int player = 0) =>
            new GameCommand { kind = CommandKind.IndianInspiration, player = player, actors = new[] { tower.id } };
        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);
        private static void Until(World world, Func<bool> predicate, int seconds)
        {
            for (int tick = 0; tick < seconds * 10 && !predicate(); tick++) world.Tick();
            Assert.IsTrue(predicate(), "Expected simulation state within " + seconds + " seconds");
        }
    }
}
