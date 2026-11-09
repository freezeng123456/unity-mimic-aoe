using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FortressTempo093Tests
    {
        [TestCase("river")]
        [TestCase("france")]
        [TestCase("ottoman")]
        public void FastRoutePaysTheFullPriceAndRestoresTheRemainingTime(string civilization)
        {
            var rules = Catalog.Load();
            var world = Opening(rules, civilization);
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var age = rules.Age(3);
            world.Players[0].resources = age.cost;
            var command = new GameCommand
            {
                player = 0, kind = CommandKind.AdvanceAge, actors = new[] { town.id },
                choice = civilization + "_exiled_prince_3"
            };

            Assert.IsTrue(world.Issue(command).accepted);
            Assert.AreEqual(new Cost(), world.Players[0].resources);
            Assert.AreEqual(80, town.queue.Single().duration);
            world.Tick(30);
            Assert.IsTrue(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.CancelQueue, actors = new[] { town.id }, index = 0
            }).accepted);
            Assert.AreEqual(age.cost, world.Players[0].resources);
            Assert.IsTrue(world.Issue(command).accepted);
            world.Tick(40);

            var saved = world.CaptureState();
            var restored = World.Restore(rules, saved);
            restored.Tick(39);
            Assert.AreEqual(2, restored.Players[0].age);
            restored.Tick(1);
            Assert.AreEqual(3, restored.Players[0].age);
            Assert.IsEmpty(restored.Players[0].technologies);
            Assert.IsEmpty(restored.Players[0].rewards);
            Assert.IsFalse(restored.Events.Any(e => e.kind == "AgeRewardArrived"));
            Assert.AreEqual(100, restored.Events.Single(e => e.kind == "Experience" && e.player == 0 &&
                e.message == "Age advancement").amount);

            var job = saved.entities.Single(e => e.state.id == town.id).queue.Single();
            job.duration = 79;
            var invalid = Assert.Throws<ArgumentException>(() => World.Restore(rules, saved));
            StringAssert.Contains("age route payment or duration", invalid.Message);
            job.duration = 80;
            job.choice = civilization == "france" ? "river_exiled_prince_3" : "france_exiled_prince_3";
            invalid = Assert.Throws<ArgumentException>(() => World.Restore(rules, saved));
            StringAssert.Contains("age route identity", invalid.Message);
        }

        [Test]
        public void DutchRuyterCanFinishTrainingBeforeTheStandardAgeCompletes()
        {
            var rules = Catalog.Load();
            var start = Opening(rules, "river");
            var town = start.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var stable = start.Spawn("stable", 0, town.position + new Vector2(0, 11));
            var unit = rules.Entity("carabineer");
            start.Players[0].resources = rules.Age(3).cost + start.UnitCost(0, unit);
            var standard = World.Restore(rules, start.CaptureState());
            GameCommand Advance(string route) => new GameCommand
            {
                player = 0, kind = CommandKind.AdvanceAge, actors = new[] { town.id }, choice = route
            };
            var train = new GameCommand
            {
                player = 0, kind = CommandKind.Train, actors = new[] { stable.id }, item = unit.id, count = 1
            };

            Assert.IsTrue(start.Issue(Advance("river_exiled_prince_3")).accepted);
            Assert.IsTrue(standard.Issue(Advance("river_contracts_3")).accepted);
            start.Tick(80);
            standard.Tick(80);
            Assert.IsTrue(start.Issue(train).accepted);
            Assert.IsFalse(standard.Issue(train).accepted);

            start.Tick(unit.time);
            standard.Tick(unit.time);
            Assert.IsTrue(start.Events.Any(e => e.kind == "UnitTrained" && e.message == unit.id));
            Assert.AreEqual(2, standard.Players[0].age);
            standard.Tick(110 - 80 - unit.time);
            Assert.AreEqual(3, standard.Players[0].age);
            Assert.IsTrue(standard.Players[0].technologies.Contains("charter_river_contracts_3"));
        }

        private static World Opening(RuleCatalog rules, string civilization)
        {
            var world = new World(rules, 314159, civilization, "coast", 5, MapTopology.Frontier);
            world.Players[0].age = 2;
            return world;
        }
    }
}
