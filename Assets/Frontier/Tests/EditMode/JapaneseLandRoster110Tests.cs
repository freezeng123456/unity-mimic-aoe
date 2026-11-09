using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class JapaneseLandRoster110Tests
    {
        [Test]
        public void CastleAndCavalryUsePaidEraAndProducerRules()
        {
            var world = Arena();
            var player = world.Players[0];
            var site = new Vector2(42, 25);
            var worker = world.Spawn("villager", 0, site - new Vector2(6, 0));
            var stable = world.Spawn("stable", 0, site + new Vector2(-1, 11));
            world.Spawn(World.Shrine, 0, site + new Vector2(9, -4));
            world.Fog.Tick(world.Entities);
            player.resources = new Cost(6000, 6000, 6000);
            player.age = 2;
            var build = Command(CommandKind.Build, worker, World.JapaneseCastle);
            build.point = site;
            Assert.IsFalse(world.Issue(build).accepted);
            Assert.IsFalse(world.Issue(Command(CommandKind.Train, stable, World.Yabusame)).accepted);

            player.age = 3;
            foreach (var id in new[] { "foundry", "cannon", "mortar", "culverin" })
                Assert.IsFalse(world.EntityAvailable(0, world.Rules.Entity(id)), id);
            foreach (var id in new[] { "foundry", "cannon", "mortar" })
                Assert.IsTrue(world.EntityAvailable(1, world.Rules.Entity(id)), id);
            Assert.IsFalse(world.EntityAvailable(1, world.Rules.Entity(World.JapaneseCastle)));

            var castleCost = world.EntityCost(0, world.Rules.Entity(World.JapaneseCastle));
            var balance = player.resources;
            Accept(world.Issue(build));
            var castle = world.Entities.Single(e => e.Alive && e.def.id == World.JapaneseCastle);
            Assert.AreEqual(castleCost, castle.paidConstruction);
            Assert.AreEqual(balance.wood - castleCost.wood, player.resources.wood);
            Assert.AreEqual(balance.coin - castleCost.coin, player.resources.coin);
            Assert.IsFalse(world.Issue(Command(CommandKind.Train, castle, World.FlamingArrow)).accepted);
            Until(world, () => castle.Complete, 70);
            Assert.Greater(castle.def.garrison, 0);
            Assert.Greater(world.Attack(castle), 0);

            Assert.IsFalse(world.Issue(Command(CommandKind.Train, stable, World.FlamingArrow)).accepted);
            Assert.IsFalse(world.Issue(Command(CommandKind.Train, castle, World.Morutaru)).accepted);
            QueuePaid(world, stable, World.Yabusame);
            QueuePaid(world, castle, World.FlamingArrow);
            player.age = 4;
            QueuePaid(world, castle, World.Morutaru);
            Until(world, () => castle.queue.Count == 0 && stable.queue.Count == 0, 110);
            Assert.AreEqual(0, player.reservedPopulation);
            Assert.IsTrue(world.Entities.Any(e => e.Alive && e.owner == 0 && e.def.id == World.Yabusame));
            Assert.IsTrue(world.Entities.Any(e => e.Alive && e.owner == 0 && e.def.id == World.FlamingArrow));
            Assert.IsTrue(world.Entities.Any(e => e.Alive && e.owner == 0 && e.def.id == World.Morutaru));

            var commander = world.Spawn(World.Daimyo, 0, site + new Vector2(11, 5));
            Assert.AreEqual("", world.ProductionReason(0, commander, World.Yabusame));
            Assert.IsNotEmpty(world.ProductionReason(0, commander, World.FlamingArrow));

            var artillery = world.Entities.First(e => e.Alive && e.owner == 0 && e.def.id == World.FlamingArrow);
            float attack = world.Attack(artillery);
            Accept(world.Issue(Command(CommandKind.Research, castle, "guard_flaming_arrow")));
            Until(world, () => player.technologies.Contains("guard_flaming_arrow"), 60);
            Assert.Greater(world.Attack(artillery), attack);
        }

        [TestCase(World.Yabusame, "hussar")]
        [TestCase(World.Yabusame, "cannon")]
        [TestCase(World.FlamingArrow, "musketeer")]
        [TestCase(World.FlamingArrow, "cannon")]
        public void SpecializationAppliesDuringActualFire(string attacker, string target)
        {
            var world = Arena();
            var actor = world.Spawn(attacker, 0, new Vector2(38, 25));
            var enemy = world.Spawn(target, 1, new Vector2(54, 25));
            enemy.hold = true;
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(Attack(actor, enemy)));
            Until(world, () => world.Events.Any(e => e.kind == "Damage" && e.entity == actor.id && e.target == enemy.id), 12);
            var shot = world.Events.First(e => e.kind == "Fire" && e.entity == actor.id && e.target == enemy.id);
            float bonus = actor.def.bonuses.Where(b => (b.tags & enemy.def.tags) != 0).Max(b => b.multiplier);
            Assert.Greater(bonus, 1);
            Assert.AreEqual(actor.def.damage * bonus, shot.amount, .01f);
            Assert.Less(enemy.hp, world.MaxHp(enemy));
        }

        [Test]
        public void MorutaruRejectsInfantryAndActuallyBombardsBuildingsAndShips()
        {
            var world = Arena();
            var mortar = world.Spawn(World.Morutaru, 0, new Vector2(39, 25));
            var foot = world.Spawn("musketeer", 1, new Vector2(51, 25));
            var barracks = world.Spawn("barracks", 1, new Vector2(60, 25));
            foot.hold = true;
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0, foot));
            Assert.IsFalse(world.Issue(Attack(mortar, foot)).accepted);
            Assert.IsTrue(world.CanAttackTarget(mortar, barracks));
            // Idle auto-acquisition follows the same restrictions as a clicked target.
            Until(world, () => barracks.hp < world.MaxHp(barracks), 12);
            Assert.AreEqual(world.MaxHp(foot), foot.hp);
            Assert.IsTrue(world.Events.Any(e => e.kind == "Fire" && e.entity == mortar.id && e.target == barracks.id));

            var rules = Catalog.Load();
            var document = new ScenarioDocument
            {
                id = "japan-mortar-river", name = "Japan mortar river", rulesHash = SnapshotCodec.RulesHash(rules),
                starts = new[]
                {
                    new ScenarioStart { player = 0, team = 0, civilization = World.Japanese, town = new Vector2(20, 20), explorer = new Vector2(27, 24) },
                    new ScenarioStart { player = 1, team = 1, civilization = "coast", town = new Vector2(108, 108), explorer = new Vector2(101, 104) }
                },
                rivers = new[] { new ScenarioRiver { id = "river", smooth = false,
                    points = new[] { new Vector2(64, -5), new Vector2(64, 133) }, halfWidths = new[] { 3f, 3f } } }
            };
            world = new World(rules, document, new[] { World.Japanese, "coast" }, new[] { 0, 1 });
            mortar = world.Spawn(World.Morutaru, 0, new Vector2(49, 50));
            var ship = world.Spawn("gunboat", 1, new Vector2(64, 50));
            ship.hold = true;
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsWater(ship.position));
            Accept(world.Issue(Attack(mortar, ship)));
            Until(world, () => ship.hp < world.MaxHp(ship), 12);
            Assert.IsTrue(world.Events.Any(e => e.kind == "Fire" && e.entity == mortar.id && e.target == ship.id));
        }

        [Test]
        public void SpecialistCardsDeliverTheJapaneseRoster()
        {
            var world = Arena();
            var player = world.Players[0];
            var cards = new[] { "japanese_yabusame_patrol_3", "japanese_flaming_arrow_battery_3", "japanese_morutaru_battery_4" };
            player.age = 4;
            player.deck.Clear();
            player.deck.AddRange(cards);
            world.Spawn(World.Shrine, 0, new Vector2(38, 20));
            world.Spawn(World.Shrine, 0, new Vector2(38, 31));
            world.AwardXp(0, 1000, 0, "Shipment setup");
            foreach (var id in cards)
            {
                var card = world.Rules.Card(id);
                Assert.IsTrue(DeckLibrary.CardAllowed(world.Rules, World.Japanese, card));
                Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules, "coast", card));
                Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Ship, item = id }));
            }
            Until(world, () => player.shipments.Count == 0, 155);
            foreach (var id in cards)
            {
                var card = world.Rules.Card(id);
                Assert.AreEqual(card.count, world.Entities.Count(e => e.Alive && e.owner == 0 && e.def.id == card.unit));
            }
        }

        private static World Arena()
        {
            var world = new World(Catalog.Load(), 314159, World.Japanese, "coast", 5, MapTopology.Frontier);
            foreach (var entity in world.Entities.Where(e => e.def.id != "town").ToArray()) world.Remove(entity);
            return world;
        }

        private static GameCommand Command(CommandKind kind, EntityState actor, string item) =>
            new GameCommand { kind = kind, player = actor.owner, actors = new[] { actor.id }, item = item };

        private static GameCommand Attack(EntityState actor, EntityState target) =>
            new GameCommand { kind = CommandKind.Order, player = actor.owner, actors = new[] { actor.id }, order = OrderKind.Attack, target = target.id };

        private static void QueuePaid(World world, EntityState site, string id)
        {
            var state = world.Players[site.owner];
            var before = state.resources;
            var cost = world.UnitCost(site.owner, world.Rules.Entity(id));
            Accept(world.Issue(Command(CommandKind.Train, site, id)));
            Assert.AreEqual(cost, site.queue.Last().paid);
            Assert.AreEqual(before.food - cost.food, state.resources.food);
            Assert.AreEqual(before.wood - cost.wood, state.resources.wood);
            Assert.AreEqual(before.coin - cost.coin, state.resources.coin);
        }

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Until(World world, Func<bool> complete, float seconds)
        {
            for (int i = 0; i < Mathf.CeilToInt(seconds * 10) && !complete(); i++) world.Tick();
            Assert.IsTrue(complete(), $"Expected simulation state within {seconds} seconds");
        }
    }
}
