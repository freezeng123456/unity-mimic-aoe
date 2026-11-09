using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ClassicShipment091Tests
    {
        [TestCase("coast", "card_coast_provincial_mints", "economy")]
        [TestCase("coast", "card_coast_foundry_sawmills", "technology")]
        [TestCase("coast", "coast_royal_rocket_5", "military")]
        [TestCase("river", "river_port_flotilla_2", "economy")]
        [TestCase("river", "card_river_imperial_exchange", "economy")]
        [TestCase("river", "card_river_stadswacht_charter", "military")]
        [TestCase("france", "france_royal_watch_2", "military")]
        [TestCase("france", "france_lancer_patrol_2", "military")]
        [TestCase("france", "card_france_remount_depots", "technology")]
        [TestCase("ottoman", "ottoman_imperial_foundry_4", "military")]
        [TestCase("ottoman", "ottoman_field_imams_4", "technology")]
        [TestCase("ottoman", "card_ottoman_siege_establishment", "technology")]
        public void ExclusivePresetCardRespectsAgeAndDeliversItsDefinedReward(string civilization, string id, string preset)
        {
            var rules = Catalog.Load();
            var card = rules.Card(id);
            Assert.IsNotNull(card, id);
            Assert.AreEqual(civilization, card.civilization);
            foreach (var other in rules.civs.Where(c => c.id != civilization))
                Assert.IsFalse(DeckLibrary.CardAllowed(rules, other.id, card), other.id);

            var unit = rules.Entity(card.unit);
            var world = new World(rules, 314159, civilization, "coast", 5,
                unit?.waterborne == true ? MapTopology.River : MapTopology.Frontier);
            var p = world.Players[0];
            p.deck.Clear();
            p.deck.AddRange(DeckLibrary.Preset(rules, civilization, preset));
            Assert.AreEqual("", world.ValidateDeck(0, p.deck));
            CollectionAssert.Contains(p.deck, id);
            world.AwardXp(0, rules.initialXp, 0, "Shipment scenario setup");
            p.age = card.age - 1;
            p.resources.coin = card.coinCost + 10;
            var command = new GameCommand { player = 0, kind = CommandKind.Ship, item = id };
            var early = world.Issue(command);
            Assert.IsFalse(early.accepted);
            StringAssert.Contains("requires age", early.reason);
            Assert.AreEqual(1, p.shipmentTokens);
            Assert.AreEqual(card.coinCost + 10, p.resources.coin);

            p.age = card.age;
            if (unit?.waterborne == true)
            {
                Assert.IsFalse(world.Issue(command).accepted, "A fishing shipment requires a completed harbor.");
                world.Spawn("dock", 0, world.Layout.DockSites[0][0]);
            }
            world.Spawn("house", 0, world.OpeningTownPosition(0) + new Vector2(0, 9));
            int UnitCount() => world.Entities.Count(e => e.Alive && e.owner == 0 && e.def.id == card.unit);
            int before = UnitCount();
            var issued = world.Issue(command);
            Assert.IsTrue(issued.accepted, issued.reason);
            Assert.AreEqual(0, p.shipmentTokens);
            Assert.AreEqual(10, p.resources.coin, .001f);
            world.Tick(card.travel - 1);
            Assert.AreEqual(before, UnitCount());
            if (!string.IsNullOrEmpty(card.tech)) Assert.IsFalse(p.technologies.Contains(card.tech));
            world.Tick(1.1f);
            Assert.IsEmpty(p.shipments, string.Join(", ", p.shipments.Select(s => s.waiting)));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "ShipmentArrived" && e.player == 0));
            if (unit != null) Assert.AreEqual(before + card.count, UnitCount());
            if (!string.IsNullOrEmpty(card.tech)) Assert.IsTrue(p.technologies.Contains(card.tech));
            Assert.AreEqual(10, p.resources.coin, .001f, "Delivery must not charge the shipment price again.");
            StringAssert.Contains("Already sent", world.ShipmentReason(0, id));
        }

        [Test]
        public void DutchOpeningRetainsNavalInvestmentAndLateBankAsDistinctChoices()
        {
            var rules = Catalog.Load();
            var dry = new World(rules, 314159, "river", "coast", 5, MapTopology.Frontier);
            dry.Players[0].age = 5;
            dry.Players[0].resources.coin = 100;
            dry.AwardXp(0, rules.initialXp, 0, "Shipment scenario setup");
            StringAssert.Contains("needs water", dry.ShipmentReason(0, "river_port_flotilla_2"));
            Assert.AreEqual("", dry.ShipmentReason(0, "card_river_imperial_exchange"));
        }

        [TestCase(119, true, "france_royal_watch_2")]
        [TestCase(350, false, "france_royal_watch_2")]
        [TestCase(350, true, "france_lancer_patrol_2")]
        public void FrenchAiUsesCoinForCavalryWhenItCanCounterAVisibleRaid(int coin, bool raid, string expected)
        {
            var world = new World(Catalog.Load(), 314159, "france", "coast", 5, MapTopology.Frontier);
            var p = world.Players[0];
            p.age = 2;
            p.resources = new Cost(500, 0, coin);
            p.deck.Clear();
            p.deck.AddRange(new[] { "france_royal_watch_2", "france_lancer_patrol_2" });
            world.AwardXp(0, world.Rules.initialXp, 0, "Shipment scenario setup");
            if (raid)
            {
                var enemy = world.Spawn("longbow", 1, world.OpeningTownPosition(0) + new Vector2(10, 0));
                world.Fog.Tick(world.Entities);
                Assert.IsTrue(world.IsVisible(0, enemy));
            }

            new SkirmishAI(world, 0).Tick(MatchSimulation.StepSeconds);

            Assert.AreEqual(expected, p.shipments.Single().card);
            Assert.AreEqual(coin - world.Rules.Card(expected).coinCost, p.resources.coin, .001f);
            Assert.AreEqual(0, p.shipmentTokens);
        }
    }
}
