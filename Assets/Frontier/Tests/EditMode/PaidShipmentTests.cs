using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PaidShipmentTests
    {
        private const string CardId = "pikes";

        private static World Prepare(int coinCost, float balance)
        {
            var rules = SnapshotCodec.Clone(Catalog.Load());
            rules.Card(CardId).coinCost = coinCost;
            var world = new World(rules, 314159, "coast", "coast", 3);
            var player = world.Players[0];
            player.age = 2;
            player.resources = new Cost(30, 45, balance);
            player.shipmentTokens = 2;
            player.deck.Clear();
            player.deck.Add(CardId);
            return world;
        }

        private static CommandResult Ship(World world) =>
            world.Issue(new GameCommand { player = 0, kind = CommandKind.Ship, item = CardId });

        [TestCase(99f, 100, "Need 100 coin for this shipment")]
        [TestCase(99.9995f, 100, "Need 100 coin for this shipment")]
        [TestCase(200f, -1, "Invalid shipment cost")]
        public void RejectedPriceKeepsCoinAndShipmentOpportunity(float balance, int cost, string reason)
        {
            var world = Prepare(cost, balance);
            var player = world.Players[0];
            int eventCount = world.Events.Count;

            Assert.AreEqual(reason, world.ShipmentReason(0, CardId));
            var rejected = Ship(world);
            Assert.IsFalse(rejected.accepted);
            Assert.AreEqual(reason, rejected.reason);
            Assert.AreEqual(balance, player.resources.coin);
            Assert.AreEqual(0, player.spent.coin);
            Assert.AreEqual(2, player.shipmentTokens);
            Assert.AreEqual(0, player.shipsSent);
            Assert.IsEmpty(player.sentCards);
            Assert.IsEmpty(player.shipments);
            Assert.AreEqual(eventCount, world.Events.Count);
        }

        [TestCase(30f, 45f)]
        [TestCase(-.0005f, -.0005f)]
        public void PaidShipmentDebitsOnceBeforeTransitAndArrivesAfterHousingOpens(float food, float wood)
        {
            var world = Prepare(100, 100);
            var player = world.Players[0];
            player.resources = new Cost(food, wood, 100);
            var card = world.Rules.Card(CardId);
            player.populationCap = player.usedPopulation;
            int eventCount = world.Events.Count;
            int CountUnits() => world.Entities.Count(entity => entity.Alive && entity.owner == 0 && entity.def.id == card.unit);
            int unitsBefore = CountUnits();

            var accepted = Ship(world);
            Assert.IsTrue(accepted.accepted, accepted.reason);
            Assert.AreEqual(1, player.shipmentTokens);
            Assert.AreEqual(new Cost(food, wood, 0), player.resources);
            Assert.AreEqual(100, player.spent.coin);
            Assert.AreEqual("Payment", world.Events[eventCount].kind);
            StringAssert.Contains(CardId, world.Events[eventCount].message);
            Assert.AreEqual(-100, world.Events[eventCount].economy.actualDelta.coin);
            Assert.AreEqual("ShipmentSent", world.Events[eventCount + 1].kind);
            Assert.AreEqual("Already sent this match", Ship(world).reason);
            Assert.AreEqual(1, player.shipmentTokens);

            world.Tick(card.travel + 1);
            Assert.AreEqual("Waiting for population capacity", player.shipments.Single().waiting);
            Assert.AreEqual(unitsBefore, CountUnits());
            world.Spawn("house", 0, new Vector2(30, 30));
            world.Tick(1);

            Assert.IsEmpty(player.shipments);
            Assert.AreEqual(unitsBefore + card.count, CountUnits());
            Assert.AreEqual(100, player.spent.coin);
            var shipmentEvents = world.Events.Skip(eventCount).Where(e => e.player == 0).ToArray();
            Assert.AreEqual(1, shipmentEvents.Count(e => e.kind == "Payment"));
            Assert.AreEqual(1, shipmentEvents.Count(e => e.kind == "ShipmentArrived"));
        }
    }
}
