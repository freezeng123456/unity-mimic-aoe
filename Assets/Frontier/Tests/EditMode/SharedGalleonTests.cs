using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SharedGalleonTests
    {
        [TestCase("coast", "longbow", 2)]
        [TestCase("denmark", "dk_strait_guard", 2)]
        [TestCase("malta", "malta_warden", 2)]
        [TestCase("poland", "pl_winged_lancer", 2)]
        [TestCase("swedish", "carolean", 2)]
        [TestCase("france", "cuirassier", 3)]
        [TestCase("german", "uhlan", 2)]
        [TestCase("indian", "sowar", 2)]
        [TestCase("ottoman", "janissary", 2)]
        [TestCase("russia", "strelet", 2)]
        [TestCase("spanish", "rodelero", 2)]
        public void ElevenCivilizationsPayTheDockAndRecruitTheirLocalRoster(string civilization, string unitId, int age)
        {
            var world = Opening(civilization);
            var dock = Dock(world);
            var owner = world.Players[0];
            var recruit = world.Rules.Entity(unitId);
            owner.age = 1;
            Assert.That(Train(world, dock, World.Galleon).reason, Does.Contain("age 2"));
            owner.age = 2;
            Accept(Train(world, dock, World.Galleon));
            Assert.AreEqual(new Cost(0, 300, 300), dock.queue.Single().paid);
            var ship = Moor(world);
            Assert.AreEqual(age, world.MinimumTrainingAge(0, recruit, World.Galleon));
            if (age > owner.age)
                Assert.That(Train(world, ship, unitId).reason, Does.Contain("age " + age));
            owner.age = age;
            Assert.IsFalse(Train(world, ship, "villager").accepted);
            Assert.IsFalse(Train(world, ship, "cannon").accepted);
            Assert.IsFalse(Train(world, ship, civilization == "indian" ? "mahout_lancer" : "sepoy").accepted);
            Accept(Train(world, ship, unitId));
            int count = civilization == World.Russian ? 5 : 1;
            var job = ship.queue.Single();
            Assert.AreEqual(count, job.count);
            Assert.AreEqual(recruit.population * count, job.population);
            Assert.AreEqual(world.UnitCost(0, recruit) * count, job.paid);
            var restored = Reload(world);
            Assert.AreEqual(job.paid, restored.Get(ship.id).queue.Single().paid);
            TestContext.WriteLine($"GALLEON_ROSTER {civilization} age={age} unit={unitId} count={count}");
        }

        [Test]
        public void MexicoPaysForCapturedShipsAndRetainsFinishableLocalInfantryAfterRestore()
        {
            var world = Opening(World.Mexico);
            var dock = Dock(world);
            var player = world.Players[0];
            AddCard(world, World.CapturedGalleonsCommerce);
            AddCard(world, World.CapturedGalleonsFortress);
            var two = world.Rules.Card(World.CapturedGalleonsCommerce);
            var three = world.Rules.Card(World.CapturedGalleonsFortress);
            world.AwardXp(0, 3000, 0, "Captured fleet test");
            Assert.That(Train(world, dock, World.Galleon).reason, Does.Contain("Captured Galleons"));
            Assert.That(world.ShipmentReason(0, three.id), Does.Contain("age 3"));
            player.resources = new Cost(700, 299, 100);
            Assert.That(world.ShipmentReason(0, two.id), Does.Contain("Need"));
            player.resources = new Cost(700, 700, 100);
            int tokens = player.shipmentTokens;
            Accept(Ship(world, two.id));
            Assert.AreEqual(new Cost(400, 400, 100), player.resources);
            Assert.AreEqual(tokens - 1, player.shipmentTokens);
            player.age = 3;
            Assert.That(world.ShipmentReason(0, three.id), Does.Contain("limit"));
            world = Reload(world);
            world.Tick(two.travel + .1f);
            var fleet = world.Entities.Where(e => e.owner == 0 && e.def.id == World.Galleon).ToArray();
            Assert.AreEqual(2, fleet.Length);
            Assert.IsTrue(fleet.All(e => world.IsWater(e.position)));
            Assert.IsEmpty(world.Players[0].shipments);
            Assert.AreEqual(new Cost(400, 400, 100), world.Players[0].resources);

            var ship = fleet[0];
            Accept(world.Issue(new GameCommand { kind = CommandKind.Order, player = 0, actors = new[] { ship.id },
                order = OrderKind.Move, point = new Vector2(60, 18) }));
            Advance(world, () => ship.orders.Count == 0, 50);
            Assert.IsTrue(world.FindSpawnPositions(ship, 1, world.Rules.Entity(World.MexicanGuard), out _));
            Accept(Train(world, ship, World.MexicanGuard));
            var once = Reload(world);
            once.Tick(once.Rules.Entity(World.MexicanGuard).time + .1f);
            Assert.That(once.Entities, Has.Some.Matches<EntityState>(e => e.owner == 0 && e.def.id == World.MexicanGuard && !once.IsWater(e.position)));
            // Both historical cards are one use, but legal on distinct fleets built in alternate matches.
            foreach (var vessel in fleet) world.Remove(vessel);
            world.Players[0].resources = new Cost(700, 700, 100);
            Accept(Ship(world, three.id));
            Assert.AreEqual(new Cost(400, 400, 100), world.Players[0].resources);
            world.Tick(three.travel + .1f);
            Assert.AreEqual(3, world.Entities.Count(e => e.Alive && e.owner == 0 && e.def.id == World.Galleon));
            TestContext.WriteLine("GALLEON_CAPTURED ageII=2 ageIII=3 each=300f300w dock_order=refused retains_mexican_roster");
        }

        [Test]
        public void BritishReformChangesFutureShipOrdersAndKeepsAnAlreadyPaidLongbowJob()
        {
            var world = Opening("coast");
            var player = world.Players[0];
            player.age = 4;
            AddCard(world, World.BritishRangersCard);
            world.AwardXp(0, 3000, 0, "Ranger reform test");
            var ship = Moor(world);
            Assert.IsFalse(Train(world, ship, World.BritishRanger).accepted);
            Accept(Ship(world, World.BritishRangersCard));
            world.Tick(world.Rules.Card(World.BritishRangersCard).travel - 3);
            Accept(Train(world, ship, "longbow"));
            var paid = ship.queue.Single().paid;
            world.Tick(3.1f);
            Assert.IsTrue(world.CanTrainBritishRangers(0));
            Assert.IsFalse(Train(world, ship, "longbow").accepted);
            Accept(Train(world, ship, World.BritishRanger));
            var restored = Reload(world);
            Assert.AreEqual(paid, restored.Get(ship.id).queue[0].paid);
            Advance(restored, () => restored.Get(ship.id).queue.Count == 0, 65);
            Assert.AreEqual(2, restored.Events.Count(e => e.kind == "UnitTrained" && e.entity == ship.id && e.message == World.BritishRanger));
            TestContext.WriteLine("GALLEON_RANGERS earlier_paid_longbow=converted new_ranger=trained");
        }

        [Test]
        public void OttomanSchoolDiscountAndFullPriceReceiptBothSurviveReformAndRejectForgery()
        {
            var world = Opening("ottoman");
            world.Players[0].age = 4;
            const string school = "card_ottoman_acemi_oglan";
            AddCard(world, school);
            world.AwardXp(0, 3000, 0, "Naval infantry discount test");
            var ship = Moor(world);
            Accept(Ship(world, school));
            world.Tick(world.Rules.Card(school).travel - 2);
            Accept(Train(world, ship, "janissary"));
            var unit = world.Rules.Entity("janissary");
            Assert.AreEqual(unit.cost, ship.queue.Single().paid);
            world.Tick(2.1f);
            Accept(Train(world, ship, "janissary"));
            Assert.AreEqual(unit.cost * .8f, ship.queue[1].paid);
            Assert.AreEqual(2, Reload(world).Get(ship.id).queue.Count);
            var forged = SnapshotCodec.Clone(world.CaptureState());
            forged.entities.Single(e => e.state.id == ship.id).queue[1].paid = default;
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, forged));
            TestContext.WriteLine("GALLEON_ACEMI full_and_discounted_receipts=restored forged_receipt=rejected");
        }

        [Test]
        public void HomeCityShipsGermanEscortsSeparatelyAnd283SavesKeepPortugueseQueues()
        {
            var world = Opening(World.German);
            var dock = Dock(world);
            const string german = "naval_galleon_german";
            AddCard(world, german);
            world.AwardXp(0, 3000, 0, "Galleon escort test");
            Accept(Ship(world, german));
            world.Tick(world.Rules.Card(german).travel + .1f);
            var ship = world.Entities.Single(e => e.owner == 0 && e.def.id == World.Galleon);
            Assert.IsTrue(world.IsWater(ship.position));
            Assert.AreEqual(2, world.Entities.Count(e => e.owner == 0 && e.def.id == World.Uhlan && !world.IsWater(e.position)));
            Assert.IsTrue(world.Events.Any(e => e.kind == "GermanEscortArrived" && e.entity != dock.id));

            var currentRules = world.Rules;
            var old = Opening(World.Portuguese, CatalogBeforeSharedGalleon(currentRules));
            var portuguese = Moor(old, World.PortugueseGalleon);
            Accept(Train(old, portuguese, World.PortugueseCrossbowman));
            var restored = World.Restore(currentRules, SnapshotCodec.Clone(old.CaptureState()));
            Assert.AreEqual(World.PortugueseCrossbowman, restored.Get(portuguese.id).queue.Single().item);
            CollectionAssert.AreEqual(old.Players[0].deck, restored.Players[0].deck);
            TestContext.WriteLine("GALLEON_COMPAT 283_paid_portuguese_order=restored german_escorts=dry_land");
        }

        [Test]
        public void FleetAccessAndOneGalleonCardsMatchTheCivilizationPools()
        {
            var rules = Catalog.Load();
            var shared = new[] { "coast", "denmark", "malta", "mexico", "poland", "swedish", "france", "german", "indian", "ottoman", "russia", "spanish" };
            CollectionAssert.AreEquivalent(shared, rules.civs.Where(c => DeckLibrary.EntityAllowed(rules, c.id, World.Galleon)).Select(c => c.id));
            CollectionAssert.AreEquivalent(new[] { "coast", "france", "german", "malta", "ottoman", "poland", "portuguese", "russia", "spanish", "swedish" },
                rules.cards.Where(c => c.count == 1 && (c.unit == World.Galleon || c.unit == World.PortugueseGalleon)).Select(c => c.civilization));
            foreach (var rival in new[] { "river", "italian", "usa", "japanese" })
            {
                var world = Opening(rival);
                var dock = Dock(world);
                Assert.IsFalse(Train(world, dock, World.Galleon).accepted, rival);
                Assert.IsFalse(Train(world, dock, World.PortugueseGalleon).accepted, rival);
            }
            TestContext.WriteLine("GALLEON_ACCESS 12_dock_civilizations_including_portugal mexico_captured_only");
        }

        internal static RuleCatalog CatalogBeforeSharedGalleon(RuleCatalog rules)
        {
            var old = ItalianGalleassTests.CatalogBeforeGalleass(rules);
            old.entities = old.entities.Where(e => e.id != World.Galleon).ToArray();
            old.cards = old.cards.Where(c => c.unit != World.Galleon && c.unit != World.PortugueseGalleon).ToArray();
            return old;
        }

        private static World Opening(string civilization, RuleCatalog rules = null)
        {
            var world = new World(rules ?? Catalog.Load(), 314159, civilization, civilization == "coast" ? "france" : "coast", 5, MapTopology.River);
            world.Players[0].age = 2;
            world.Players[0].resources = new Cost(6000, 6000, 6000);
            for (int i = 0; i < 3; i++)
                world.Spawn("house", 0, world.OpeningTownPosition(0) + new Vector2(-7, -7 + i * 7));
            return world;
        }

        private static EntityState Dock(World world) => world.Spawn("dock", 0, new Vector2(55, 28));

        private static EntityState Moor(World world, string hull = World.Galleon)
        {
            var ship = world.Spawn(hull, 0, new Vector2(60, 18));
            world.Fog.Tick(world.Entities);
            return ship;
        }

        private static void AddCard(World world, string id)
        {
            var deck = world.Players[0].deck;
            if (deck.Contains(id)) return;
            if (deck.Count >= world.Rules.deckCapacity) deck.RemoveAt(deck.FindLastIndex(card => !card.Contains("galleon")));
            deck.Add(id);
            Assert.AreEqual("", world.ValidateDeck(0, deck));
        }

        private static World Reload(World world) => World.Restore(world.Rules, SnapshotCodec.Clone(world.CaptureState()));
        private static CommandResult Train(World world, EntityState at, string item) =>
            world.Issue(new GameCommand { kind = CommandKind.Train, player = 0, actors = new[] { at.id }, item = item, count = 1 });
        private static CommandResult Ship(World world, string item) =>
            world.Issue(new GameCommand { kind = CommandKind.Ship, player = 0, item = item });
        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Advance(World world, Func<bool> done, int seconds)
        {
            for (int step = 0; step < seconds * 10 && !done(); step++) world.Tick(.1f);
            Assert.IsTrue(done(), "Simulation timed out at " + world.Time);
        }
    }
}
