using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IndianCeasefire118Tests
    {
        [Test]
        public void TajMahalUsesThePaidAgeRouteAndStaysUniqueAfterDemolition()
        {
            var world = Arena();
            world.Players[0].age = 2;
            world.Players[0].resources = new Cost(9000, 9000, 9000);
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var worker = world.Spawn(World.IndianVillager, 0, new Vector2(37, 25));
            var point = new Vector2(42, 25);
            var funds = world.Players[0].resources;
            var cost = world.Rules.Age(3).cost;
            world.Fog.Tick(world.Entities);

            Accept(world.Issue(new GameCommand
            {
                kind = CommandKind.AdvanceAge, actors = new[] { town.id, worker.id },
                choice = "indian_taj_mahal_3", point = point
            }));
            var foundation = world.PendingAgeWonder(0);
            Assert.AreEqual(World.TajMahal, foundation.def.id);
            Assert.AreEqual(cost, foundation.paidConstruction);
            Assert.AreEqual(funds + cost * -1, world.Players[0].resources);
            Assert.IsFalse(world.Issue(Cast(foundation)).accepted);

            world = World.Restore(world.Rules, world.CaptureState());
            foundation = world.Get(foundation.id);
            Until(world, () => world.Players[0].age == 3, 150);
            Assert.IsTrue(foundation.Complete);
            Assert.IsTrue(world.Events.Any(e => e.kind == "AgeRouteChosen" && e.message == "indian_taj_mahal_3"));
            Accept(world.Issue(new GameCommand { kind = CommandKind.Demolish, actors = new[] { foundation.id } }));
            Assert.IsFalse(World.Restore(world.Rules, world.CaptureState()).AgeChoices(0, 4).Any(c => c.wonder == World.TajMahal));
        }

        [Test]
        public void CastStopsRivalFireAndPreservesOrdersWhileMovementAndNeutralCombatContinue()
        {
            var world = Arena();
            var taj = world.Spawn(World.TajMahal, 0, new Vector2(30, 15));
            var attacker = world.Spawn("sepoy", 0, new Vector2(42, 25));
            var rival = world.Spawn("musketeer", 1, new Vector2(50, 25));
            var moving = world.Spawn("sepoy", 0, new Vector2(41, 40));
            var worker = world.Spawn(World.IndianVillager, 0, new Vector2(41, 44));
            var neutral = world.Spawn("guardian", -1, new Vector2(58, 55));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(Attack(attacker, rival)));
            Until(world, () => world.Projectiles.Any(projectile => projectile.source == attacker.id && projectile.target == rival.id), 5);
            float rivalHealth = rival.hp;
            float workerSpeed = world.Speed(worker);
            float moveSpeed = world.Speed(moving);
            float rivalSpeed = world.Speed(rival);
            float started = world.Time;

            Accept(world.Issue(Cast(taj)));
            Assert.IsTrue(world.CeasefireActive);
            Assert.AreEqual(World.CeasefireDuration, world.CeasefireRemainingSeconds, .001f);
            Assert.IsFalse(world.Projectiles.Any(projectile => projectile.source == attacker.id && projectile.target == rival.id));
            Assert.AreEqual(World.CeasefireAttackMessage, world.Issue(Attack(attacker, rival)).reason);
            Assert.AreEqual(moveSpeed * .85f, world.Speed(moving), .001f);
            Assert.AreEqual(rivalSpeed, world.Speed(rival), .001f);
            Assert.AreEqual(workerSpeed, world.Speed(worker), .001f);
            Assert.AreEqual(3, world.Events.Single(e => e.kind == "IndianCeasefire").visibilityMask);

            var start = moving.position;
            Accept(world.Issue(new GameCommand { kind = CommandKind.Order, order = OrderKind.AttackMove,
                actors = new[] { moving.id }, point = start + new Vector2(7, 0) }));
            world.ApplyDamage(rival, 25, DamageKind.Ranged, 0, attacker.id);
            float neutralHealth = neutral.hp;
            world.ApplyDamage(neutral, 10, DamageKind.Ranged, 0, attacker.id);
            Assert.Less(neutral.hp, neutralHealth);
            for (int i = 0; i < 20; i++) world.Tick();
            Assert.AreEqual(rivalHealth, rival.hp);
            Assert.AreEqual(rival.id, attacker.orders.Peek().target);
            Assert.Greater(Vector2.Distance(moving.position, start), 1);
            Assert.IsFalse(world.Events.Any(e => e.kind == "Fire" && e.time > started && e.target == rival.id));

            Accept(world.Issue(new GameCommand { kind = CommandKind.Demolish, actors = new[] { taj.id } }));
            world = World.Restore(world.Rules, world.CaptureState());
            Assert.IsTrue(world.CeasefireActive, "Destroying the Taj does not end an active cast.");
            Assert.AreEqual(moveSpeed * .85f, world.Speed(world.Get(moving.id)), .001f);
            var invalid = world.CaptureState();
            invalid.entities.Single(e => e.state.id == taj.id).state.nextEconomyLog = world.Time + World.CeasefireCooldown + 1;
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, invalid));
            Until(world, () => !world.CeasefireActive, 22);
            Assert.AreEqual(moveSpeed, world.Speed(world.Get(moving.id)), .001f);
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "IndianCeasefireEnded"));
            Until(world, () => world.Events.Any(e => e.kind == "Damage" && e.time > started + World.CeasefireDuration &&
                e.entity == attacker.id && e.target == rival.id), 5);
        }

        [Test]
        public void CeasefireIsGlobalNonStackingAndSurvivesLanDeltaAndCooldown()
        {
            var world = Arena(fourPlayers: true);
            var firstTaj = world.Spawn(World.TajMahal, 0, new Vector2(32, 25));
            var rivalTaj = world.Spawn(World.TajMahal, 1, new Vector2(94, 95));
            var alliedUnit = world.Spawn("musketeer", 2, new Vector2(42, 41));
            var opposingUnit = world.Spawn("janissary", 3, new Vector2(67, 44));
            var tracker = new LanQueueTracker();
            LanFullState Full(long revision) => LanProjection.Full(world, "taj-match", "taj-epoch",
                revision, Mathf.RoundToInt(world.Time * 10), tracker.Capture(world));
            var before = Full(1);
            var replica = new LanReplica(world.Rules);
            replica.Install(before);

            Assert.IsFalse(world.Issue(Cast(firstTaj, 1)).accepted);
            Accept(world.Issue(Cast(firstTaj)));
            Assert.IsFalse(world.Issue(Cast(rivalTaj, 1)).accepted);
            float health = opposingUnit.hp;
            world.ApplyDamage(opposingUnit, 10, DamageKind.Ranged, 2, alliedUnit.id);
            Assert.AreEqual(health, opposingUnit.hp, "Non-casting factions also cannot attack one another.");
            var active = Full(2);
            Assert.IsTrue(replica.Apply(LanProjection.Delta(before, active, world.Events)), replica.Error);
            Assert.AreEqual(world.CeasefireRemainingSeconds, replica.World.CeasefireRemainingSeconds, .001f);
            Assert.AreEqual(active.digest, LanProjection.Digest(replica.World.CaptureState(false), replica.QueueSnapshot));

            var overlapping = world.CaptureState();
            overlapping.entities.Single(e => e.state.id == rivalTaj.id).state.nextEconomyLog = World.CeasefireCooldown;
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, overlapping));
            Until(world, () => !world.CeasefireActive, 21);
            var expired = Full(3);
            Assert.IsTrue(replica.Apply(LanProjection.Delta(active, expired, world.Events)), replica.Error);
            Assert.IsFalse(replica.World.CeasefireActive);
            Assert.IsFalse(world.Issue(Cast(firstTaj)).accepted);
            Accept(world.Issue(Cast(rivalTaj, 1)));
            Until(world, () => world.CeasefireCooldownRemaining(0) == 0, 162);
            Accept(world.Issue(Cast(firstTaj)));
        }

        [Test]
        public void OpeningTreatyHasPriorityAndOutnumberedIndiaUsesTheTajAfterwards()
        {
            var world = Arena();
            Accept(world.ConfigureMapObjective("treaty_10"));
            var home = world.OpeningTownPosition(0);
            var taj = world.Spawn(World.TajMahal, 0, home + new Vector2(-6, 0));
            Assert.AreEqual("The opening treaty is still active", world.Issue(Cast(taj)).reason);
            Assert.AreEqual(0, world.CeasefireCooldownRemaining(0));

            world.Tick(600);
            for (int i = 0; i < 4; i++) world.Spawn("musketeer", 1, home + new Vector2(6 + i, 3));
            world.Spawn(World.IndianVillager, 0, home + new Vector2(3, 0));
            world.Fog.Tick(world.Entities);
            var ai = new SkirmishAI(world, 0);
            ai.Tick(.1f);
            Assert.IsTrue(world.CeasefireActive, "Visible raiders outnumber the defenders near home.");
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "IndianCeasefire"));
        }

        private static World Arena(bool fourPlayers = false)
        {
            var rules = Catalog.Load();
            var world = fourPlayers
                ? new World(rules, 314159, new[] { World.Indian, World.Indian, "france", "ottoman" },
                    new[] { 0, 1, 0, 1 }, 5, MapTopology.Frontier)
                : new World(rules, 314159, World.Indian, "france", 5, MapTopology.Frontier);
            foreach (var e in world.Entities.Where(e => e.def.id != "town")) world.Remove(e);
            foreach (var player in world.Players) if (player.civilization == World.Indian) player.age = 3;
            world.Fog.Tick(world.Entities);
            return world;
        }

        private static GameCommand Cast(EntityState taj, int player = 0) =>
            new GameCommand { kind = CommandKind.IndianCeasefire, player = player, actors = new[] { taj.id } };
        private static GameCommand Attack(EntityState attacker, EntityState enemy) =>
            new GameCommand { kind = CommandKind.Order, order = OrderKind.Attack, player = attacker.owner,
                actors = new[] { attacker.id }, target = enemy.id };
        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);
        private static void Until(World world, Func<bool> condition, int seconds)
        {
            for (int i = 0; i < seconds * 10 && !condition(); i++) world.Tick();
            Assert.IsTrue(condition(), "Expected simulation state within " + seconds + " seconds.");
        }
    }
}
