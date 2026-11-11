using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class Yeomen163Tests
    {
        const string CardId = "card_coast_yeomen";
        const string TechnologyId = "coast_yeomen";

        [TestCase(0, "food_supply_2")]
        [TestCase(6, CardId)]
        public void BritishAiChoosesTheShipmentForAnExistingLongbowArmy(int longbows, string expected)
        {
            var rules = Catalog.Load();
            var world = new World(rules, 42, "coast", "ottoman", 5);
            var player = world.Players[0];
            player.age = 3;
            player.resources = new Cost(1100, 400, 600);
            player.deck.Clear();
            player.deck.AddRange(new[] { CardId, "food_supply_2" });
            for (int i = 0; i < longbows; i++)
                world.Spawn("longbow", 0, new Vector2(36 + i * 1.2f, 38));
            world.AwardXp(0, rules.initialXp, 0, "Controlled AI shipment setup");
            var simulation = new MatchSimulation(world, 0);
            for (int i = 0; i < 120 && player.shipments.Count == 0; i++) simulation.Step();
            Assert.AreEqual(expected, player.shipments.Single().card);
        }

        [Test]
        public void UpgradedLongbowsCloseToSiegeRangeBeforeFiringOnABuilding()
        {
            var rules = Catalog.Load();
            var world = new World(rules, 42, "coast", "ottoman", 5);
            var archer = world.Spawn("longbow", 0, new Vector2(40, 31));
            var building = world.Spawn("house", 1, new Vector2(64, 31));
            world.Spawn("villager", 0, new Vector2(48, 32));
            world.Fog.Tick(world.Entities);
            world.ApplyTechnology(0, TechnologyId);
            Assert.AreEqual(25, world.WeaponRange(archer));
            Assert.AreEqual(21, world.WeaponRange(archer, building));
            Assert.That(world.EdgeDistance(archer, building), Is.InRange(22f, 24f));
            Vector2 start = archer.position;
            var order = world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Order, order = OrderKind.Attack,
                actors = new[] { archer.id }, target = building.id, point = building.position
            });
            Assert.IsTrue(order.accepted, order.reason);
            for (int i = 0; i < 150 && !world.Events.Any(e => e.kind == "Fire" && e.entity == archer.id); i++)
                world.Tick(.05f);
            var shot = world.Events.First(e => e.kind == "Fire" && e.entity == archer.id);
            Assert.AreEqual(DamageKind.Siege.ToString(), shot.message);
            Assert.AreEqual(building.id, shot.target);
            Assert.Greater(Vector2.Distance(start, archer.position), 1);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ADeliveredShipmentExtendsPaidArchersThroughColdRestore(bool hold)
        {
            var rules = Catalog.Load();
            var world = new World(rules, 42, "coast", "ottoman", 5, MapTopology.Frontier);
            var simulation = new MatchSimulation(world);
            var player = world.Players[0];
            player.deck.Clear();
            player.deck.AddRange(DeckLibrary.Preset(rules, "coast", "military"));
            player.resources = new Cost(3200, 1200, 2000);
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var worker = world.Entities.First(e => e.owner == 0 && e.Worker);
            var scout = world.Entities.Single(e => e.owner == 0 && e.def.id == "explorer");
            Assert.IsFalse(DeckLibrary.CardAllowed(rules, "ottoman", rules.Card(CardId)));
            CollectionAssert.Contains(player.deck, CardId);
            CollectionAssert.Contains(DeckLibrary.Preset(rules, "coast", "technology"), CardId);

            AdvanceTo(2);
            world.AwardXp(0, rules.initialXp, town.id, "Controlled shipment setup");
            var send = new GameCommand { player = 0, kind = CommandKind.Ship, item = CardId };
            StringAssert.Contains("requires age", world.Issue(send).reason);
            var site = new[] { new Vector2(29, 34), new Vector2(18, 32), new Vector2(22, 23) }
                .First(point => world.CanBuild(0, "barracks", point) == "");
            Accept(new GameCommand
            {
                player = 0, kind = CommandKind.Build, item = "barracks", point = site, actors = new[] { worker.id }
            });
            var barracks = world.Entities.Single(e => e.owner == 0 && e.def.id == "barracks");
            Until(() => barracks.Complete, 100);
            var archer = Train();
            AdvanceTo(3);
            var staging = new Vector2(40, 31);
            var targetPoint = new Vector2(64, 31);
            Accept(new GameCommand { player = 0, kind = CommandKind.Order, order = OrderKind.Move,
                actors = new[] { archer.id }, point = staging });
            Until(() => Vector2.Distance(archer.position, staging) < .25f, 45);
            Accept(new GameCommand { player = 0, kind = CommandKind.Order, order = OrderKind.Hold,
                actors = new[] { archer.id } });
            Accept(new GameCommand { player = 0, kind = CommandKind.Order, order = OrderKind.Move,
                actors = new[] { scout.id }, point = new Vector2(47, 31) });
            Until(() => Vector2.Distance(scout.position, new Vector2(47, 31)) < .25f, 40);
            Accept(new GameCommand { player = 0, kind = CommandKind.Order, order = OrderKind.Hold,
                actors = new[] { scout.id } });

            var target = world.Spawn("janissary", 1, targetPoint);
            Accept(new GameCommand { player = 1, kind = CommandKind.Order, order = OrderKind.Hold,
                actors = new[] { target.id } });
            Until(() => world.IsVisible(0, target), 2);
            var position = archer.position;
            Assert.That(world.EdgeDistance(archer, target), Is.InRange(22.7f, 23.6f));
            Assert.AreEqual(21, world.WeaponRange(archer));
            float hp = target.hp;
            int tokens = player.shipmentTokens;
            Accept(send);
            Assert.AreEqual(tokens - 1, player.shipmentTokens);
            Assert.IsFalse(world.Issue(send).accepted, "The same card cannot be sent twice");
            Until(() => player.shipments.Single(s => s.card == CardId).elapsed >= 17f, 18);
            Assert.AreEqual(21, world.WeaponRange(archer));
            Assert.AreEqual(hp, target.hp);
            Assert.IsFalse(world.Events.Any(e => e.kind == "Fire" && e.entity == archer.id));

            int archerId = archer.id, targetId = target.id, barracksId = barracks.id;
            RestoreFromDisk();
            Assert.AreEqual(21, world.WeaponRange(archer));
            Assert.IsFalse(player.technologies.Contains(TechnologyId));
            Until(() => player.technologies.Contains(TechnologyId), 24);
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "ShipmentArrived" && e.message == "Yeomen arrived"));
            Assert.AreEqual(25, world.WeaponRange(archer));
            Assert.AreEqual(21, archer.def.range);
            Assert.AreEqual(.25f, world.RangedBonusAddition(archer, Tags.HeavyInfantry));
            Assert.AreEqual(0f, world.RangedBonusAddition(archer, Tags.LightInfantry));
            Assert.AreEqual(0f, world.RangedBonusAddition(world.Get(worker.id), Tags.HeavyInfantry));

            RestoreFromDisk();
            Assert.AreEqual(25, world.WeaponRange(archer));
            if (!hold)
                Accept(new GameCommand { player = 0, kind = CommandKind.Order, order = OrderKind.Attack,
                    actors = new[] { archer.id }, target = target.id, point = target.position });
            Until(() => world.Events.Any(e => e.kind == "Damage" && e.entity == archer.id && e.target == target.id), 6);
            var firstHit = world.Events.First(e => e.kind == "Damage" && e.entity == archer.id && e.target == target.id);
            Assert.AreEqual(DamageKind.Ranged.ToString(), firstHit.message);
            Assert.AreEqual(33.75f, firstHit.amount, .001f);
            Assert.AreEqual(position, archer.position, "The upgraded archer fires without closing distance");
            Assert.AreEqual(25, world.WeaponRange(Train()), "Newly trained longbows receive the delivered technology");

            void AdvanceTo(int age)
            {
                var choice = rules.ageChoices.First(a => a.civilization == "coast" && a.age == age);
                Accept(new GameCommand { player = 0, kind = CommandKind.AdvanceAge, actors = new[] { town.id }, choice = choice.id });
                Until(() => player.age == age, 160);
            }

            EntityState Train()
            {
                var existing = world.Entities.Count(e => e.owner == 0 && e.def.id == "longbow");
                Accept(new GameCommand { player = 0, kind = CommandKind.Train,
                    actors = new[] { barracks.id }, item = "longbow", count = 1 });
                Until(() => world.Entities.Count(e => e.owner == 0 && e.def.id == "longbow") > existing, 45);
                return world.Entities.Last(e => e.owner == 0 && e.def.id == "longbow");
            }

            void RestoreFromDisk()
            {
                string file = Path.Combine(Path.GetTempPath(), "frontier-yeomen-" + Guid.NewGuid().ToString("N") + ".json");
                try
                {
                    MatchSaveStore.Write(file, new SavedMatch
                    {
                        matchId = "yeomen-163", appVersion = Application.version,
                        world = world.CaptureState(), simulation = simulation.CaptureState()
                    });
                    var saved = MatchSaveStore.Read(file, Application.version);
                    world = World.Restore(rules, saved.world);
                    simulation = MatchSimulation.Restore(world, saved.simulation);
                    player = world.Players[0];
                    archer = world.Get(archerId);
                    target = world.Get(targetId);
                    barracks = world.Get(barracksId);
                }
                finally { File.Delete(file); }
            }

            void Accept(GameCommand command)
            {
                var result = world.Issue(command);
                Assert.IsTrue(result.accepted, result.reason);
            }

            void Until(Func<bool> predicate, float seconds)
            {
                float limit = world.Time + seconds;
                while (!predicate() && world.Time < limit) Assert.IsTrue(simulation.Step());
                Assert.IsTrue(predicate(), "Condition not reached by simulation time " + world.Time);
            }
        }
    }
}
