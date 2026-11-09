using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IndianEconomy117Tests
    {
        [Test]
        public void OpeningSettlersTrainForWoodAndHaveTheTwoForestryBonuses()
        {
            var world = Opening();
            var owner = world.Players[0];
            var worker = world.Entities.First(entity => entity.owner == 0 && entity.Worker);
            var town = world.Entities.Single(entity => entity.owner == 0 && entity.def.id == "town");
            var tree = world.Entities.First(entity => entity.def.id == "tree");
            var deer = world.Entities.First(entity => entity.def.id == "deer");
            Assert.AreEqual(World.IndianVillager, worker.def.id);
            CollectionAssert.AreEquivalent(new[] { "indian_forestry_tools", "indian_timber_contracts" }, owner.technologies);
            Assert.AreEqual(tree.def.gatherRate * 1.15f, world.GatherRate(worker, tree), .0001f);
            Assert.AreEqual(deer.def.gatherRate, world.GatherRate(worker, deer), .0001f);

            var opening = owner.resources;
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Train, actors = new[] { town.id }, item = worker.def.id }));
            Assert.AreEqual(opening + new Cost(0, -100, 0), owner.resources);
            Assert.AreEqual(1, town.queue.Count);
            Assert.AreEqual(1, owner.reservedPopulation);
        }

        [Test]
        public void DelhiSuppliesStillArriveAtThePermanentSettlerLimit()
        {
            var world = Opening();
            int limit = world.WorkerLimit(0);
            for (int i = Count(world, World.IndianVillager); i < limit; i++)
                world.Spawn(World.IndianVillager, 0, new Vector2(7 + i % 12, 73 + i / 12));
            int crates = Count(world, "crate_wood");
            var card = Ship(world, "indian_delhi_timber_1");
            Assert.AreEqual(0, world.ShipmentPopulation(0, card));
            Advance(world, card.travel + 2);
            Assert.AreEqual(limit, Count(world, World.IndianVillager));
            Assert.AreEqual(crates + 1, Count(world, "crate_wood"));
            Assert.AreEqual(0, Arrivals(world));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "ShipmentArrived"));
            Assert.IsEmpty(world.Players[0].shipments);
        }

        [Test]
        public void DelhiCratesAndSettlerWaitForHousingAndClearExitThenArriveOnce()
        {
            var world = Opening();
            var owner = world.Players[0];
            int originalCrates = Count(world, "crate_wood");
            while (owner.usedPopulation < owner.populationCap)
                world.Spawn(World.IndianVillager, 0, new Vector2(13, 7 + owner.usedPopulation));

            var card = Ship(world, "indian_delhi_timber_1");
            Assert.AreEqual(1, world.ShipmentPopulation(0, card));
            Advance(world, card.travel + 2);
            Assert.AreEqual(1, owner.shipments.Count);
            Assert.AreEqual("Waiting for population capacity", owner.shipments[0].waiting);
            Assert.AreEqual(originalCrates, Count(world, "crate_wood"));
            Assert.AreEqual(0, Arrivals(world));

            world = World.Restore(world.Rules, world.CaptureState());
            world.Remove(world.Entities.First(entity => entity.owner == 0 && entity.Worker));
            int openWorkers = Count(world, World.IndianVillager);
            var town = world.Entities.Single(entity => entity.owner == 0 && entity.def.id == "town");
            var navigation = world.Navigation.CaptureState();
            world.Navigation.SetBlocked(town.position, 14, true);
            Advance(world, 2);
            Assert.AreEqual("Delhi settler landing area blocked", world.Players[0].shipments.Single().waiting);
            Assert.AreEqual(originalCrates, Count(world, "crate_wood"));
            Assert.AreEqual(openWorkers, Count(world, World.IndianVillager));

            world.Navigation.RestoreState(navigation);
            Advance(world, 3);
            Assert.AreEqual(openWorkers + 1, Count(world, World.IndianVillager));
            Assert.AreEqual(originalCrates + 1, Count(world, "crate_wood"));
            Assert.AreEqual(1, Arrivals(world));
            Assert.IsEmpty(world.Players[0].shipments);
        }

        [Test]
        public void DelhiMilitaryCargoUsesDistinctDryExitsAndWorkerCargoGetsNoDuplicate()
        {
            var world = Opening();
            world.Players[0].age = 2;
            world.Spawn("house", 0, new Vector2(12, 12));
            int originalWorkers = Count(world, World.IndianVillager);
            var card = Ship(world, "indian_sepoy_company_2");
            Assert.AreEqual(card.count + 1, world.ShipmentPopulation(0, card));
            Advance(world, card.travel + 2);
            Assert.AreEqual(card.count, Count(world, "sepoy"));
            Assert.AreEqual(originalWorkers + 1, Count(world, World.IndianVillager));
            var arrival = world.Events.Single(entry => entry.kind == "DelhiSettlerArrived");
            var settler = world.Get(arrival.target);
            Assert.IsFalse(world.IsWater(settler.position));
            foreach (var unit in world.Entities.Where(entity => entity.owner == 0 && entity.def.id == "sepoy"))
                Assert.Greater(Vector2.Distance(unit.position, settler.position), unit.def.radius + settler.def.radius);

            card = Ship(world, "indian_settlers_1");
            Assert.AreEqual(card.count, world.ShipmentPopulation(0, card));
            Advance(world, card.travel + 2);
            Assert.AreEqual(originalWorkers + 1 + card.count, Count(world, World.IndianVillager));
            Assert.AreEqual(1, Arrivals(world));
        }

        [Test]
        public void SacredCowGrazingDoesNotStackAndThePartialSecondSurvivesRestore()
        {
            var world = Opening();
            var field = world.Spawn(World.SacredField, 0, new Vector2(36, 30));
            var secondField = world.Spawn(World.SacredField, 0, new Vector2(45, 30));
            var cow = world.Spawn(World.SacredCow, 0, new Vector2(40, 30));
            var worker = world.Entities.First(entity => entity.owner == 0 && entity.Worker);
            var initialXp = world.Players[0].xp;
            Assert.IsFalse(world.CanGather(worker, cow));
            Assert.AreEqual(World.SacredCowXpPerSecond, world.SacredCowXpRate(cow));
            Advance(world, .5f);
            Assert.AreEqual(initialXp, world.Players[0].xp);

            world = World.Restore(world.Rules, world.CaptureState());
            cow = world.Get(cow.id);
            Advance(world, .5f);
            Assert.AreEqual(initialXp + World.SacredCowXpPerSecond, world.Players[0].xp, .0001f);
            world.Remove(world.Get(field.id));
            world.Remove(world.Get(secondField.id));
            Assert.AreEqual(0, world.SacredCowXpRate(cow));
            Advance(world, 2);
            Assert.AreEqual(initialXp + World.SacredCowXpPerSecond, world.Players[0].xp, .0001f);
        }

        [Test]
        public void SacredCowLimitCountsLiveHerdAndQueuedPaidTraining()
        {
            var world = Opening();
            var owner = world.Players[0];
            var field = world.Spawn(World.SacredField, 0, new Vector2(37, 30));
            for (int i = 0; i < 7; i++)
                world.Spawn(World.SacredCow, 0, new Vector2(37, 35 + i));
            int usedPopulation = owner.usedPopulation;
            var opening = owner.resources;
            var train = new GameCommand { player = 0, kind = CommandKind.Train, actors = new[] { field.id }, item = World.SacredCow };
            Accept(world.Issue(train));
            Assert.AreEqual(opening + new Cost(0, -70, 0), owner.resources);
            Assert.AreEqual(usedPopulation, owner.usedPopulation);
            Assert.AreEqual(0, owner.reservedPopulation);
            Assert.IsFalse(world.Issue(train).accepted);
            Assert.AreEqual(8, world.UnitCountIncludingProduction(0, World.SacredCow));
        }

        private static World Opening() => new World(Catalog.Load(), 60318, World.Indian, "coast", 5);

        private static int Count(World world, string definition) =>
            world.Entities.Count(entity => entity.Alive && entity.owner == 0 && entity.def.id == definition);

        private static int Arrivals(World world) => world.Events.Count(entry => entry.kind == "DelhiSettlerArrived");

        private static CardDef Ship(World world, string id)
        {
            var owner = world.Players[0];
            if (!owner.deck.Contains(id))
            {
                if (owner.deck.Count >= world.Rules.deckCapacity) owner.deck.RemoveAt(owner.deck.Count - 1);
                owner.deck.Add(id);
            }
            owner.shipmentTokens++;
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Ship, item = id }));
            return world.Rules.Card(id);
        }

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Advance(World world, float seconds)
        {
            for (int tick = 0; tick < Mathf.CeilToInt(seconds * 10); tick++) world.Tick();
        }
    }
}
