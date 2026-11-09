using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ProductionCharter092Tests
    {
        [TestCase("coast", "coast_bowguard_2", "coast_homestead_2", "tower", "longbow")]
        [TestCase("river", "river_contracts_2", "river_banking_2", "barracks", "halberdier")]
        [TestCase("france", "france_cavalry_2", "france_homesteads_2", "town", "hussar")]
        [TestCase("ottoman", "ottoman_gunners_2", "ottoman_administration_2", "barracks", "abus")]
        public void PaidTrainingDependsOnTheCompletedRouteAndSurvivesRestore(string civilization, string route,
            string economicRoute, string producer, string unit)
        {
            var rules = Catalog.Load();
            var world = new World(rules, 314159, civilization, "coast", 5, MapTopology.Frontier);
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            // Isolate the training gate from gathering and building placement.
            var site = producer == "town" ? town : world.Spawn(producer, 0, town.position + new Vector2(0, 11));
            world.Spawn("house", 0, town.position + new Vector2(12, 0));
            world.Players[0].resources = new Cost(1400, 400, 400);
            var control = World.Restore(rules, world.CaptureState());
            var age = rules.Age(2);
            var choice = world.AgeChoices(0, 2).Single(c => c.id == route);
            var advance = new GameCommand { player = 0, kind = CommandKind.AdvanceAge, actors = new[] { town.id }, choice = route };
            var train = new GameCommand { player = 0, kind = CommandKind.Train, actors = new[] { site.id }, item = unit, count = 1 };

            Assert.IsTrue(world.Issue(advance).accepted);
            Assert.AreEqual(1400 - age.cost.food, world.Players[0].resources.food);
            world.Tick(age.time - .25f);
            Assert.IsFalse(world.Players[0].technologies.Contains(choice.tech));
            Assert.IsFalse(world.Issue(train).accepted);
            world.Tick(.5f);
            Assert.AreEqual(2, world.Players[0].age);

            advance.choice = economicRoute;
            Assert.IsTrue(control.Issue(advance).accepted);
            control.Tick(age.time + .25f);
            Assert.AreEqual(2, control.Players[0].age);
            var controlBalance = control.Players[0].resources;
            Assert.IsFalse(control.Issue(train).accepted);
            Assert.AreEqual(controlBalance, control.Players[0].resources);

            var state = world.Players[0];
            var definition = rules.Entity(unit);
            var before = state.resources;
            var cost = world.UnitCost(0, definition);
            var result = world.Issue(train);
            Assert.IsTrue(result.accepted, result.reason);
            Assert.AreEqual(before.food - cost.food, state.resources.food);
            Assert.AreEqual(before.wood - cost.wood, state.resources.wood);
            Assert.AreEqual(before.coin - cost.coin, state.resources.coin);
            Assert.AreEqual(definition.population, state.reservedPopulation);

            var snapshot = world.CaptureState();
            var restored = World.Restore(rules, snapshot);
            restored.Tick(definition.time + 1);
            Assert.AreEqual(0, restored.Players[0].reservedPopulation);
            Assert.IsTrue(restored.Events.Any(e => e.kind == "UnitTrained" && e.entity == site.id && e.message == unit));

            var owner = snapshot.players[0];
            owner.technologies = owner.technologies.Where(id => id != choice.tech).ToArray();
            var invalid = Assert.Throws<ArgumentException>(() => World.Restore(rules, snapshot));
            StringAssert.Contains("charter production access", invalid.Message);
        }
    }
}
