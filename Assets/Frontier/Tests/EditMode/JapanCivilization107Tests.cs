using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class JapanCivilization107Tests
    {
        private static readonly Vector2 Site = new Vector2(42, 25);

        [Test]
        public void JapaneseWorkersCannotHuntAndTheAiCollectsFromTheOrchard()
        {
            var world = Arena();
            var worker = world.Spawn("villager", 0, Site + new Vector2(-3, 0));
            var deer = world.Spawn("deer", -1, Site);
            var orchard = world.Spawn(World.CherryOrchard, -1, Site + new Vector2(-3, 5));
            var britishWorker = world.Spawn("villager", 1, new Vector2(97, 94));
            var britishDeer = world.Spawn("deer", -1, new Vector2(94, 94));
            world.Fog.Tick(world.Entities);

            Assert.IsTrue(world.IsVisible(0, deer));
            Assert.IsFalse(world.Issue(Gather(worker, deer)).accepted);
            Accept(world.Issue(Gather(britishWorker, britishDeer)));
            Assert.IsTrue(world.CanGather(worker, orchard));

            var workforce = new AiWorkforce(world, 0);
            workforce.Assign(new List<EntityState> { worker }, new Cost(1000, 0, 0), new List<EntityState>());
            Assert.AreEqual(OrderKind.Gather, worker.orders.Peek().kind);
            Assert.AreEqual(orchard.id, worker.orders.Peek().target);
            float deerFood = deer.remaining;
            float orchardFood = orchard.remaining;
            Until(world, () => world.Players[0].gathered.food > 0, 15);
            Assert.Less(orchard.remaining, orchardFood);
            Assert.AreEqual(deerFood, deer.remaining);
        }

        [Test]
        public void PaidShrineAddsHousingAndProducesOnlyItsSelectedResource()
        {
            var world = Arena();
            var player = world.Players[0];
            var worker = world.Spawn("villager", 0, Site + new Vector2(-5, 0));
            var deer = world.Spawn("deer", -1, Site + new Vector2(5, 0));
            world.Fog.Tick(world.Entities);

            Assert.AreEqual(World.Shrine, world.HousingDefinition(0).id);
            Assert.AreEqual("house", world.HousingDefinition(1).id);
            Assert.IsNotEmpty(world.CanBuild(0, "house", Site));
            Assert.IsNotEmpty(world.CanBuild(1, World.Shrine, Site));
            var before = player.resources;
            int populationCap = player.populationCap;
            float deerFood = deer.remaining;
            Accept(world.Issue(new GameCommand { kind = CommandKind.Build, player = 0, item = World.Shrine,
                actors = new[] { worker.id }, point = Site }));
            var shrine = world.Entities.Single(e => e.Alive && e.def.id == World.Shrine);
            Assert.AreEqual(new Cost(0, 120, 0), shrine.paidConstruction);
            Assert.AreEqual(before.wood - 120, player.resources.wood);
            Assert.AreEqual(populationCap, player.populationCap);
            Assert.AreEqual(0, world.ShrineIncomeRate(shrine));
            Assert.IsFalse(world.Issue(ShrineMode(shrine, ResourceKind.Coin)).accepted);

            Until(world, () => shrine.Complete && player.passiveIncome.food > 0, 40);
            Assert.AreEqual(populationCap + 10, player.populationCap);
            Assert.AreEqual(1, world.ShrineAnimalCount(shrine));
            Assert.AreEqual(ResourceKind.Food, world.ShrineOutputResource(shrine));
            Assert.AreEqual(.21f, world.ShrineIncomeRate(shrine), .001f);
            Assert.IsFalse(world.Issue(ShrineMode(shrine, ResourceKind.Coin, 1)).accepted);
            Accept(world.Issue(ShrineMode(shrine, ResourceKind.Wood)));
            float food = player.passiveIncome.food;
            Until(world, () => player.passiveIncome.wood > 0, 3);
            Assert.AreEqual(food, player.passiveIncome.food);
            Assert.AreEqual(0, player.passiveIncome.coin);
            Assert.AreEqual(.15f, world.ShrineIncomeRate(shrine), .001f);

            var closer = world.Spawn(World.Shrine, 0, Site + new Vector2(9, 0));
            Assert.AreEqual(0, world.ShrineAnimalCount(shrine));
            Assert.AreEqual(1, world.ShrineAnimalCount(closer));
            world.Remove(closer);
            Assert.AreEqual(1, world.ShrineAnimalCount(shrine));
            Assert.AreEqual(deerFood, deer.remaining);
        }

        [Test]
        public void ShrinesCountNearbyAnimalsOnlyOnTheirOwnRiverBank()
        {
            var rules = Catalog.Load();
            var document = new ScenarioDocument
            {
                id = "japan-shrine-river", name = "Shrine river bank", rulesHash = SnapshotCodec.RulesHash(rules),
                starts = new[]
                {
                    new ScenarioStart { player = 0, team = 0, civilization = World.Japanese,
                        town = new Vector2(20, 20), explorer = new Vector2(27, 24) },
                    new ScenarioStart { player = 1, team = 1, civilization = "coast",
                        town = new Vector2(108, 108), explorer = new Vector2(101, 104) }
                },
                rivers = new[] { new ScenarioRiver { id = "river", smooth = false,
                    points = new[] { new Vector2(64, -5), new Vector2(64, 133) }, halfWidths = new[] { 1f, 1f } } }
            };
            var world = new World(rules, document, new[] { World.Japanese, "coast" }, new[] { 0, 1 });
            var shrine = world.Spawn(World.Shrine, 0, new Vector2(60, 50));
            var across = world.Spawn("deer", -1, new Vector2(67, 50));
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0, across));
            Assert.Less(Vector2.Distance(shrine.position, across.position), World.ShrineRadius);
            Assert.IsTrue(world.Layout.IsWater(new Vector2(64, 50)));
            Assert.AreEqual(0, world.ShrineAnimalCount(shrine));

            world.Spawn("deer", -1, new Vector2(60, 56));
            Assert.AreEqual(1, world.ShrineAnimalCount(shrine));
        }

        [Test]
        public void SelectedCardsHaveTwoUsesAndBothQueuedShipmentsSurviveRestore()
        {
            var world = Arena();
            var player = world.Players[0];
            var twice = new[] { "japanese_orchard_food_1", "japanese_building_wood_1", "japanese_ashigaru_company_2",
                "japanese_yumi_detachment_2", "japanese_shrine_timber_2", "japanese_samurai_company_3",
                "japanese_naginata_company_3", "japanese_imperial_ashigaru_5", "japanese_imperial_samurai_5",
                World.ShipRonin, World.ShipRoninArmy };
            CollectionAssert.AreEquivalent(twice, DeckLibrary.Available(world.Rules, World.Japanese)
                .Where(card => world.ShipmentUsesRemaining(0, card) == 2).Select(card => card.id));
            Assert.IsTrue(twice.All(id => !DeckLibrary.CardAllowed(world.Rules, "coast", world.Rules.Card(id))));

            const string cardId = "japanese_ashigaru_company_2", sharedId = "food_supply_2";
            var card = world.Rules.Card(cardId);
            player.age = card.age;
            player.deck.Clear();
            player.deck.AddRange(new[] { cardId, sharedId });
            world.Spawn(World.Shrine, 0, Site);
            Assert.GreaterOrEqual(player.populationCap - player.usedPopulation,
                2 * card.count * world.Rules.Entity(card.unit).population);
            world.AwardXp(0, 1600, 0, "Shipment setup");
            var ship = new GameCommand { kind = CommandKind.Ship, player = 0, item = cardId };
            Accept(world.Issue(ship));
            Assert.AreEqual(1, world.ShipmentUsesRemaining(0, card));
            Accept(world.Issue(ship));
            Assert.AreEqual(0, world.ShipmentUsesRemaining(0, card));
            Assert.AreEqual(2, player.shipments.Count);
            Assert.Greater(player.shipmentTokens, 0);

            var restored = World.Restore(world.Rules, world.CaptureState());
            Assert.AreEqual(2, restored.Players[0].shipments.Count);
            StringAssert.Contains("Already sent", restored.Issue(ship).reason);
            var shared = new GameCommand { kind = CommandKind.Ship, player = 0, item = sharedId };
            Accept(restored.Issue(shared));
            StringAssert.Contains("Already sent", restored.Issue(shared).reason);
            float totalTravel = 2 * card.travel + world.Rules.Card(sharedId).travel;
            Until(restored, () => restored.Players[0].shipments.Count == 0, totalTravel + 5);
            Assert.AreEqual(2 * card.count, restored.Entities.Count(e => e.Alive && e.owner == 0 && e.def.id == card.unit));
            Assert.AreEqual(3, restored.Events.Count(e => e.kind == "ShipmentArrived" && e.player == 0));
        }

        [Test]
        public void FourJapaneseSpecialistsRequireTheirProducerAgeAndPaidTraining()
        {
            var world = Arena();
            var player = world.Players[0];
            player.age = 2;
            player.resources = new Cost(1000, 1000, 1000);
            var barracks = world.Spawn("barracks", 0, Site);
            var stable = world.Spawn("stable", 0, Site + new Vector2(8, 0));
            Assert.IsFalse(world.Issue(Train(barracks, "musketeer")).accepted);
            Assert.IsFalse(world.Issue(Train(stable, "hussar")).accepted);
            Assert.IsFalse(world.Issue(Train(barracks, "samurai")).accepted);
            Assert.IsFalse(world.Issue(Train(stable, "naginata")).accepted);
            Assert.IsFalse(world.Issue(Train(stable, "ashigaru")).accepted);
            Assert.IsFalse(world.EntityAvailable(0, world.Rules.Entity("factory")));
            Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules, World.Japanese, world.Rules.Card("factory_wagon")));
            Assert.IsTrue(DeckLibrary.CardAllowed(world.Rules, "coast", world.Rules.Card("factory_wagon")));

            QueuePaid(world, barracks, "ashigaru");
            QueuePaid(world, barracks, "yumi");
            player.age = 3;
            QueuePaid(world, barracks, "samurai");
            QueuePaid(world, stable, "naginata");
            Until(world, () => barracks.queue.Count == 0 && stable.queue.Count == 0, 120);
            foreach (var id in new[] { "ashigaru", "yumi", "samurai", "naginata" })
            {
                Assert.IsTrue(world.Events.Any(e => e.kind == "UnitTrained" && e.player == 0 && e.message == id), id);
                Assert.IsFalse(world.EntityAvailable(1, world.Rules.Entity(id)), id);
            }
            Assert.AreEqual(0, player.reservedPopulation);
        }

        [TestCase(MapTopology.Frontier, 0)]
        [TestCase(MapTopology.Winding, 1)]
        [TestCase(MapTopology.Tropical, 0)]
        [TestCase(MapTopology.GeneratedDelta, 1)]
        public void GeneratedAndAuthoredOpeningsGiveJapanAReachableOrchard(string map, int japan)
        {
            var civilizations = japan == 0 ? new[] { World.Japanese, "coast" } : new[] { "coast", World.Japanese };
            var world = new World(Catalog.Load(), 314159, civilizations, new[] { 0, 1 }, 5, map);
            var orchard = world.Entities.Single(e => e.Alive && e.def.id == World.CherryOrchard);
            var workers = world.Entities.Where(e => e.Alive && e.owner == japan && e.Worker).ToArray();
            var routes = new AiGatherRoutes074(world, japan, new List<EntityState>());

            Assert.AreEqual(6, workers.Length);
            Assert.IsTrue(workers.All(worker => worker.def.id == "villager"));
            Assert.AreEqual(1200, orchard.remaining);
            Assert.IsFalse(world.Layout.IsWater(orchard.position));
            Assert.IsTrue(workers.Any(worker => routes.CanGather(worker, orchard)));
        }

        private static World Arena()
        {
            var world = new World(Catalog.Load(), 314159, World.Japanese, "coast", 5, MapTopology.Frontier);
            foreach (var entity in world.Entities.Where(e => e.def.id != "town").ToArray()) world.Remove(entity);
            return world;
        }

        private static GameCommand Gather(EntityState worker, EntityState source) => new GameCommand
        {
            kind = CommandKind.Order, player = worker.owner, actors = new[] { worker.id },
            order = OrderKind.Gather, target = source.id
        };

        private static GameCommand ShrineMode(EntityState shrine, ResourceKind resource, int player = 0) => new GameCommand
        {
            kind = CommandKind.TradeMode, player = player, actors = new[] { shrine.id }, index = (int)resource
        };

        private static GameCommand Train(EntityState producer, string unit) => new GameCommand
        {
            kind = CommandKind.Train, player = producer.owner, actors = new[] { producer.id }, item = unit, count = 1
        };

        private static void QueuePaid(World world, EntityState producer, string unit)
        {
            var player = world.Players[producer.owner];
            var before = player.resources;
            var cost = world.UnitCost(player.id, world.Rules.Entity(unit));
            Accept(world.Issue(Train(producer, unit)));
            Assert.AreEqual(cost, producer.queue.Last().paid);
            Assert.AreEqual(before, player.resources + cost);
        }

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Until(World world, System.Func<bool> condition, float seconds)
        {
            int steps = Mathf.CeilToInt(seconds / MatchSimulation.StepSeconds);
            for (int i = 0; i < steps && !condition(); i++) world.Tick(MatchSimulation.StepSeconds);
            Assert.IsTrue(condition(), "Expected simulation state within " + seconds + " seconds");
        }
    }
}
