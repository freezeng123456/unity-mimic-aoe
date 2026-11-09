using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ChineseWonders113Tests
    {
        private static readonly Vector2 Site = new Vector2(42, 25);

        [Test]
        public void FourPaidChineseWondersAreDistinctEvenAfterDestructionAndRestore()
        {
            var world = Arena(out var town);
            var worker = world.Spawn("villager", 0, Site - new Vector2(5, 0));
            int townId = town.id, workerId = worker.id;
            world.Fog.Tick(world.Entities);
            var choices = new[] { World.SummerPalace, World.PorcelainTower, World.ConfucianAcademy, World.TempleOfHeaven };
            var sites = new[] { Site, Site + new Vector2(0, 9), Site + new Vector2(-9, 9), Site + new Vector2(-9, 0) };
            var owner = world.Players[0];
            owner.resources = new Cost(15000, 15000, 15000);

            Assert.IsTrue(world.UsesWonderAges(0));
            Assert.IsFalse(world.Issue(Advance(town, worker, "economic", Site)).accepted);
            for (int age = 2; age <= 5; age++)
            {
                var available = world.AgeChoices(0, age);
                CollectionAssert.AreEquivalent(choices.Skip(age - 2), available.Select(choice => choice.wonder));
                var choice = available.Single(entry => entry.wonder == choices[age - 2]);
                var paid = world.Rules.Age(age).cost;
                var funds = owner.resources;
                Accept(world.Issue(Advance(town, worker, choice.id, sites[age - 2])));
                var pending = world.PendingAgeWonder(0);
                Assert.IsNotNull(pending);
                Assert.AreEqual(paid, pending.paidConstruction);
                Assert.AreEqual(funds + paid * -1, owner.resources);
                Assert.AreEqual(age - 1, owner.age);
                Assert.IsEmpty(town.queue);
                if (age == 3)
                {
                    var snapshot = world.CaptureState();
                    var unpaid = SnapshotCodec.Clone(snapshot);
                    unpaid.entities.Single(entry => entry.state.id == pending.id).state.paidConstruction = new Cost();
                    Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, unpaid));
                    world = World.Restore(world.Rules, snapshot);
                    town = world.Get(townId);
                    worker = world.Get(workerId);
                    owner = world.Players[0];
                    pending = world.PendingAgeWonder(0);
                    Assert.AreEqual(choice.id, pending.ageWonderChoice);
                    Assert.AreEqual(paid, pending.paidConstruction);
                }
                Until(world, () => owner.age == age, 120);
                Assert.IsTrue(pending.Complete);
                Assert.AreEqual(1, world.Events.Count(e => e.kind == "AgeRouteChosen" && e.entity == pending.id));
                world.Tick();
                if (age == 3)
                {
                    var duplicate = world.CaptureState();
                    var copied = duplicate.entities.Single(entry => entry.state.id == pending.id);
                    copied.definition = World.SummerPalace;
                    copied.state.ageWonderChoice = "chinese_summer_palace_3";
                    var rejection = Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, duplicate));
                    StringAssert.Contains("duplicate Chinese age wonder", rejection.Message);
                }
                if (age != 2) continue;

                world.Remove(pending, 1);
                world = World.Restore(world.Rules, world.CaptureState());
                town = world.Get(townId);
                worker = world.Get(workerId);
                owner = world.Players[0];
                var reused = world.Rules.ageChoices.Single(entry => entry.civilization == World.Chinese &&
                    entry.age == 3 && entry.wonder == choices[0]);
                Assert.IsFalse(world.Issue(Advance(town, worker, reused.id, sites[1])).accepted);
            }

            Assert.AreEqual(4, world.Events.Count(e => e.kind == "AgeAdvanced" && e.player == 0));
            Assert.DoesNotThrow(() => World.Restore(world.Rules, world.CaptureState()));
        }

        [Test]
        public void PorcelainTowerChangesItsRealOutputAndPersistsTheSelectedResource()
        {
            var world = Arena(out var town, 2);
            var tower = world.Spawn(World.PorcelainTower, 0, Site);
            var initial = world.PorcelainOutput(tower);
            Assert.Greater(initial.food, 0);
            Assert.Greater(initial.wood, 0);
            Assert.Greater(initial.coin, 0);
            Assert.IsFalse(world.Issue(Mode(tower, ResourceKind.Food, 1)).accepted);
            Assert.IsFalse(world.Issue(Mode(tower, ResourceKind.Food, actor: town.id)).accepted);
            Assert.IsFalse(world.Issue(Mode(tower, (ResourceKind)99)).accepted);

            foreach (ResourceKind kind in new[] { ResourceKind.Food, ResourceKind.Wood, ResourceKind.Coin, ResourceKind.None })
            {
                Accept(world.Issue(Mode(tower, kind)));
                var rates = world.PorcelainOutput(tower);
                Assert.AreEqual(kind == ResourceKind.Food || kind == ResourceKind.None, rates.food > 0);
                Assert.AreEqual(kind == ResourceKind.Wood || kind == ResourceKind.None, rates.wood > 0);
                Assert.AreEqual(kind == ResourceKind.Coin || kind == ResourceKind.None, rates.coin > 0);
                var funds = world.Players[0].resources;
                AdvanceTime(world, 2);
                var next = world.Players[0].resources;
                Assert.AreEqual(rates.food > 0, next.food > funds.food);
                Assert.AreEqual(rates.wood > 0, next.wood > funds.wood);
                Assert.AreEqual(rates.coin > 0, next.coin > funds.coin);
            }
            Accept(world.Issue(Mode(tower, ResourceKind.Coin)));
            var restored = World.Restore(world.Rules, world.CaptureState());
            Assert.AreEqual(world.PorcelainOutput(tower), restored.PorcelainOutput(restored.Get(tower.id)));
        }

        [Test]
        public void ConfucianCrowWaitsForHousingAndResumesAfterColdRestore()
        {
            var world = Arena(out _, 3);
            var academy = world.Spawn(World.ConfucianAcademy, 0, Site);
            var owner = world.Players[0];
            var crow = world.Rules.Entity("flying_crow");
            for (int i = 0; i < owner.populationCap - crow.population + 1; i++)
                world.Spawn("villager", 0, Site + new Vector2(-15 + i % 5, 7 + i / 5));
            var funds = owner.resources;

            Assert.Greater(world.ConfucianCrowRemaining(academy), 0);
            AdvanceTime(world, World.ConfucianCrowSeconds - 1);
            Assert.AreEqual(0, Alive(world, crow.id));
            AdvanceTime(world, 2);
            Assert.AreEqual(0, Alive(world, crow.id));
            Assert.LessOrEqual(world.ConfucianCrowRemaining(academy), .1f);
            Assert.AreEqual(0, owner.reservedPopulation);

            var snapshot = world.CaptureState();
            var invalid = SnapshotCodec.Clone(snapshot);
            invalid.entities.Single(entry => entry.state.id == academy.id).state.nextEconomyLog = world.Time + World.ConfucianCrowSeconds + 1;
            var rejection = Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, invalid));
            StringAssert.Contains("Chinese wonder mode or clock", rejection.Message);
            world = World.Restore(world.Rules, snapshot);
            academy = world.Get(academy.id);
            world.Remove(world.Entities.First(e => e.Alive && e.def.id == "villager" && e.owner == 0));
            Until(world, () => Alive(world, crow.id) == 1, 2);
            Assert.Greater(world.ConfucianCrowRemaining(academy), World.ConfucianCrowSeconds - 2);
            Assert.AreEqual(funds, world.Players[0].resources);
        }

        [Test]
        public void TranscendenceHealsWoundedOwnLandMilitaryAndItsCooldownSurvivesRestore()
        {
            var world = Arena(out _, 2);
            var temple = world.Spawn(World.TempleOfHeaven, 0, Site);
            var ironFlail = world.Spawn("iron_flail", 0, Site + new Vector2(6, 0));
            var crossbow = world.Spawn("chu_ko_nu", 0, Site + new Vector2(6, 2));
            var worker = world.Spawn("villager", 0, Site + new Vector2(6, 4));
            var enemy = world.Spawn("pike", 1, new Vector2(96, 80));
            var ship = world.Spawn("gunboat", 0, Site + new Vector2(8, 5));
            ironFlail.hp = 25;
            crossbow.hp = world.MaxHp(crossbow) - 12;
            worker.hp = 15;
            enemy.hp = 15;
            ship.hp = 15;

            Assert.IsFalse(world.Issue(Transcendence(temple, 1)).accepted);
            Assert.AreEqual("", world.TempleTranscendenceReason(0, temple));
            Accept(world.Issue(Transcendence(temple)));
            Assert.AreEqual(125, ironFlail.hp);
            Assert.AreEqual(world.MaxHp(crossbow), crossbow.hp);
            Assert.AreEqual(15, worker.hp);
            Assert.AreEqual(15, enemy.hp);
            Assert.AreEqual(15, ship.hp);

            int templeId = temple.id, flailId = ironFlail.id;
            world = World.Restore(world.Rules, world.CaptureState());
            temple = world.Get(templeId);
            ironFlail = world.Get(flailId);
            Assert.IsFalse(world.Issue(Transcendence(temple)).accepted);
            Assert.AreEqual(125, ironFlail.hp);
            AdvanceTime(world, 179);
            Assert.IsNotEmpty(world.TempleTranscendenceReason(0, temple));
            AdvanceTime(world, 2);
            Accept(world.Issue(Transcendence(temple)));
            Assert.AreEqual(225, ironFlail.hp);
        }

        [Test]
        public void ChineseSkirmishAiAgesThroughThePalaceAndPaysForMixedTroops()
        {
            var world = new World(Catalog.Load(), 314159, World.Chinese, "coast", 5, MapTopology.Frontier);
            world.Players[0].resources = new Cost(1450, 800, 150);
            var ai = new SkirmishAI(world, 0);
            SimEvent trained = null;
            int observed = world.Events.Count;
            for (int i = 0; i < 3300 && trained == null; i++)
            {
                ai.Tick(MatchSimulation.StepSeconds);
                world.Tick();
                for (; observed < world.Events.Count; observed++)
                {
                    var stepEvent = world.Events[observed];
                    if (stepEvent.player == 0 && stepEvent.kind == "BannerArmyTrained") trained = stepEvent;
                }
            }
            Assert.IsTrue(world.Events.Any(e => e.kind == "AgeRouteChosen" && e.player == 0 && e.message == "chinese_summer_palace_2"));
            Assert.AreEqual(1, Alive(world, World.SummerPalace));
            Assert.GreaterOrEqual(Alive(world, World.ChineseVillage), 1);
            Assert.IsNotNull(trained, "The AI never completed a paid Banner Army");
            Assert.AreEqual(World.WarAcademy, world.Get(trained.entity).def.id);
            var banner = World.GetBannerArmy(trained.message);
            Assert.IsNotNull(banner);
            foreach (var member in banner.units) Assert.GreaterOrEqual(Alive(world, member.unit), member.count);
        }

        private static World Arena(out EntityState town, int age = 1)
        {
            var world = new World(Catalog.Load(), 314159, World.Chinese, "coast", 5, MapTopology.Frontier);
            foreach (var actor in world.Entities.Where(e => e.def.id != "town")) world.Remove(actor);
            world.Players[0].age = age;
            town = world.Entities.Single(e => e.Alive && e.def.id == "town" && e.owner == 0);
            world.Fog.Tick(world.Entities);
            return world;
        }

        private static GameCommand Advance(EntityState town, EntityState worker, string choice, Vector2 point) =>
            new GameCommand { kind = CommandKind.AdvanceAge, actors = new[] { town.id, worker.id }, choice = choice, point = point };

        private static GameCommand Mode(EntityState tower, ResourceKind resource, int player = 0, int actor = 0) =>
            new GameCommand { kind = CommandKind.TradeMode, player = player, actors = new[] { actor == 0 ? tower.id : actor }, index = (int)resource };

        private static GameCommand Transcendence(EntityState temple, int player = 0) =>
            new GameCommand { kind = CommandKind.TempleTranscendence, player = player, actors = new[] { temple.id } };

        private static int Alive(World world, string id) => world.Entities.Count(e => e.Alive && e.owner == 0 && e.def.id == id);

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void AdvanceTime(World world, float seconds)
        {
            float deadline = world.Time + seconds;
            Until(world, () => world.Time >= deadline, seconds + 1);
        }

        private static void Until(World world, Func<bool> predicate, float seconds)
        {
            int ticks = Mathf.CeilToInt(seconds / MatchSimulation.StepSeconds);
            for (int i = 0; i < ticks && !predicate(); i++) world.Tick();
            Assert.IsTrue(predicate(), "Expected state did not occur before the simulation deadline");
        }
    }
}
