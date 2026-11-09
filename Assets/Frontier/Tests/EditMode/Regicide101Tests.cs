using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class Regicide101Tests
    {
        private const string Match = "regicide101-match", Epoch = "regicide101-epoch";

        [Test]
        public void AllStandardMapsPlaceARegentForEachSlotAcrossTwoSeeds()
        {
            foreach (string topology in MapTopology.All)
            foreach (int seed in new[] { 42, 314159 })
            for (int slots = 2; slots <= 4; slots++)
            {
                var world = Create(Enumerable.Range(0, slots).ToArray(), topology, seed);
                string opening = topology + " seed " + seed + " slots " + slots;
                Assert.IsFalse(world.Entities.Any(e => e.def.id == World.RegentDefinition), opening);
                var configured = world.ConfigureMapObjective(World.RegicideMode);
                Assert.IsTrue(configured.accepted, opening + " " + configured.reason);
                Assert.AreEqual(slots, world.Entities.Count(e => e.Alive && e.def.id == World.RegentDefinition), opening);
                for (int slot = 0; slot < slots; slot++)
                {
                    var regent = world.Regent(slot);
                    Assert.IsNotNull(regent, opening + " slot " + slot);
                    Assert.IsTrue(world.Navigation.IsWalkable(regent.position, regent.def.radius), opening);
                    Assert.Less(Vector2.Distance(world.OpeningTownPosition(slot), regent.position), 20, opening);
                }
            }
        }

        [Test]
        public void EverySlotStartsWithOneMobileRegentAndOnlyRegularUnitsCanBeDisbanded()
        {
            var world = Create(new[] { 0, 1, 0, 1 });
            Assert.IsFalse(world.Entities.Any(e => e.def.id == "regent"));
            Accept(world.ConfigureMapObjective(World.RegicideMode));
            Assert.IsFalse(world.ConfigureMapObjective(World.RegicideMode).accepted);
            Assert.AreEqual(4, world.Entities.Count(e => e.Alive && e.def.id == "regent"));
            for (int player = 0; player < 4; player++)
            {
                var regent = world.Regent(player);
                Assert.IsNotNull(regent);
                Assert.AreEqual(player, regent.owner);
                Assert.IsFalse(regent.def.waterborne);
                Assert.Greater(regent.def.speed, 0);
                Assert.IsTrue(world.Navigation.IsWalkable(regent.position, regent.def.radius));
                Assert.Less(Vector2.Distance(world.OpeningTownPosition(player), regent.position), 20);
            }

            var own = world.Regent(0);
            Assert.IsFalse(world.Issue(Disband(own)).accepted);
            var ordinary = world.Spawn("musketeer", 0, new Vector2(47, 61));
            Accept(world.Issue(Disband(own, ordinary)));
            Assert.IsTrue(own.Alive);
            Assert.IsFalse(ordinary.Alive);
            Assert.IsFalse(world.Events.Any(e => e.kind == "UnitDisbanded" && e.entity == own.id));

            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            world.Fog.Tick(world.Entities);
            Assert.IsFalse(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Order, order = OrderKind.Garrison, actors = new[] { own.id }, target = town.id
            }).accepted);
            var start = own.position;
            var destination = world.Navigation.FormationSlots(start, 100, 2).First(point =>
                Vector2.Distance(start, point) > 3 && world.Navigation.IsWalkable(point, own.def.radius));
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Order, order = OrderKind.Move, actors = new[] { own.id }, point = destination
            }));
            TickUntil(world, () => Vector2.Distance(start, own.position) > 1);
            Assert.IsTrue(world.IsPlayerActive(0));
        }

        [Test]
        public void DirectArtilleryFireEndsTheDuelWhileTheDefeatedTownAndArmyAreAlive()
        {
            var world = Start(new[] { 0, 1 });
            var regent = world.Regent(1);
            var cannon = SetUpArtillery(world, 0, regent, new Vector2(63, 65));
            var town = world.Entities.Single(e => e.owner == 1 && e.def.id == "town");
            var soldier = world.Spawn("musketeer", 1, world.OpeningTownPosition(1) + new Vector2(-6, 0));
            Accept(world.Issue(Attack(cannon, regent)));
            TickUntil(world, () => world.IsMatchEnded);

            AssertProjectileElimination(world, cannon, regent);
            Assert.IsTrue(town.Alive);
            Assert.IsTrue(soldier.Alive);
            Assert.AreEqual(0, world.Winner);
            Assert.AreEqual(0, World.Restore(world.Rules, world.CaptureState()).Winner);
        }

        [TestCase(0, 1, 0, 1)]
        [TestCase(0, 1, 2, 3)]
        public void ARegentDeathEliminatesOneSlotAndOnlyTheLastLivingTeamWins(int t0, int t1, int t2, int t3)
        {
            var world = Start(new[] { t0, t1, t2, t3 });
            var first = world.Regent(0);
            bool allied = world.AreAllies(0, 2);
            var cannon = SetUpArtillery(world, allied ? 1 : 2, first, new Vector2(63, 65));
            var survivingRegent = world.Regent(2);
            var worker = world.Entities.First(e => e.Alive && e.Worker && e.owner == 0);
            var move = new GameCommand
            {
                player = 0, kind = CommandKind.Order, order = OrderKind.Move, actors = new[] { worker.id },
                point = worker.position + new Vector2(0, 15)
            };
            Accept(world.Issue(move));
            if (allied)
            {
                var observer = world.Entities.First(e => e.Alive && e.Worker && e.owner == 2);
                world.Fog.Reveal(2, first.position, 3);
                Assert.IsFalse(world.Issue(Attack(observer, first)).accepted);
            }
            Accept(world.Issue(Attack(cannon, first)));
            TickUntil(world, () => !world.IsPlayerActive(0));
            AssertProjectileElimination(world, cannon, first);
            Assert.AreEqual(-1, world.Winner);
            Assert.IsTrue(world.IsPlayerActive(2));
            Assert.AreSame(survivingRegent, world.Regent(2));

            Assert.IsTrue(worker.Alive);
            Assert.IsEmpty(worker.orders);
            Assert.IsFalse(world.Issue(move).accepted);
            var workerAtDefeat = worker.position;
            var restored = World.Restore(world.Rules, world.CaptureState());
            Assert.IsFalse(restored.IsPlayerActive(0));
            Assert.IsTrue(restored.Get(worker.id).Alive);

            var second = world.Regent(1);
            var secondCannon = SetUpArtillery(world, 2, second, new Vector2(63, 86));
            Accept(world.Issue(Attack(secondCannon, second)));
            TickUntil(world, () => !world.IsPlayerActive(1));
            Assert.AreEqual(-1, world.Winner);
            Assert.IsTrue(world.IsPlayerActive(3));

            var third = world.Regent(3);
            var finalCannon = SetUpArtillery(world, 2, third, new Vector2(63, 106));
            Accept(world.Issue(Attack(finalCannon, third)));
            TickUntil(world, () => world.IsMatchEnded);
            Assert.AreEqual(2, world.Winner);
            Assert.AreEqual(workerAtDefeat, worker.position);
        }

        [Test]
        public void ArtilleryDeathContinuesThroughCompressedSaveReplayAndLanDelta()
        {
            var host = Start(new[] { 0, 1, 0, 1 });
            var regent = host.Regent(1);
            var cannon = SetUpArtillery(host, 0, regent, new Vector2(63, 65));
            var town = host.Entities.Single(e => e.owner == 1 && e.def.id == "town");
            var simulation = new MatchSimulation(host);
            var identity = ReplayIdentity.Create(host.Rules, "regicide-101", "regicide-build", "regicide-unity");
            using var recorder = new ReplayRecorder(simulation, identity, segmentId: "regicide101-segment", anchorInterval: 500);
            var replica = new LanReplica(host.Rules);
            var first = LanProjection.Full(host, Match, Epoch, 1, 0);
            replica.Install(Wire("full", first));
            Assert.AreEqual(regent.id, replica.World.Regent(1).id);

            var attack = Attack(cannon, regent);
            var authority = new LanAuthority(host, Match, Epoch, recorder.Issue, (paused, reason) => recorder.Pause(paused, reason));
            authority.BindPeer("regicide-host", 0, 1);
            var request = new LanCommandRequest
            {
                matchId = Match, epoch = Epoch, peerId = "regicide-host", generation = 1, sequence = 1,
                operation = LanOperation.Command, command = attack
            };
            Assert.IsFalse(authority.Submit(Wire("command", request)).terminal);
            var applied = authority.Drain(0, 2).Single();
            Assert.IsTrue(applied.accepted, applied.reason);
            for (int step = 0; step < 850 && host.IsPlayerActive(1); step++)
                Assert.IsTrue(simulation.Step());
            AssertProjectileElimination(host, cannon, regent);
            Assert.AreEqual(-1, host.Winner);

            var second = LanProjection.Full(host, Match, Epoch, 2, simulation.StepCount);
            Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(first, second, host.Events))), replica.Error);
            Assert.IsFalse(replica.World.IsPlayerActive(1));
            Assert.IsFalse(replica.World.Regent(1).Alive);
            Assert.IsTrue(replica.World.Get(town.id).Alive);
            Assert.AreEqual(State(host, false), State(replica.World, false));

            var directory = Path.Combine(Path.GetTempPath(), "frontier-regicide-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var path = MatchSaveStore.SlotPath(directory, 1);
                MatchSaveStore.Write(path, new SavedMatch
                {
                    matchId = Match, appVersion = "1.0.1", world = host.CaptureState(), simulation = simulation.CaptureState(),
                    cameraPosition = new Vector3(50, 30, 20), cameraFocus = new Vector2(52, 24), cameraSize = 18
                });
                Assert.AreEqual("gzip-base64", JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path)).encoding);
                var save = MatchSaveStore.Read(path, "1.0.1");
                var cold = World.Restore(host.Rules, save.world);
                var resumed = MatchSimulation.Restore(cold, save.simulation);
                Assert.AreEqual(World.RegicideMode, cold.MapObjective.mode);
                Assert.AreEqual(State(host), State(cold));

                for (int step = 0; step < 5; step++)
                {
                    Assert.IsTrue(simulation.Step());
                    Assert.IsTrue(resumed.Step());
                }
                Accept(recorder.Issue(new GameCommand { player = 3, kind = CommandKind.Resign }));
                Accept(cold.Issue(new GameCommand { player = 3, kind = CommandKind.Resign }));
                Assert.AreEqual(0, host.Winner);
                Assert.AreEqual(simulation.StepCount, resumed.StepCount);
                Assert.AreEqual(State(host), State(cold));

                var final = LanProjection.Full(host, Match, Epoch, 3, simulation.StepCount);
                Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(second, final, host.Events))), replica.Error);
                Assert.AreEqual(0, replica.World.Winner);
                Assert.AreEqual(State(host, false), State(replica.World, false));

                var replayPath = Path.Combine(directory, "regicide.replay");
                ReplayStore.Write(replayPath, recorder.Finish(), host.Rules, identity);
                using var replay = new ReplaySession(host.Rules, ReplayStore.Read(replayPath, host.Rules, identity), identity);
                Assert.IsTrue(replay.World.IsPlayerActive(1));
                Assert.IsTrue(replay.Seek(simulation.StepCount), replay.Error);
                Assert.AreEqual(0, replay.World.Winner);
                Assert.AreEqual(State(host), State(replay.World));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void RegentCanLandAndReboardAndIsLostWhenEnemyFireSinksTheTransport()
        {
            var world = Start(new[] { 0, 1 }, MapTopology.River);
            var regent = world.Regent(0);
            var ship = world.Spawn("transport_ship", 0, new Vector2(64, 12));
            var request = new Vector2(55, 12);
            Assert.IsTrue(world.TryTransportShore(ship, request, regent.def.radius, out var shore, out _));
            Place(regent, shore + new Vector2(-2, -1));
            world.Fog.Tick(world.Entities);

            Board(world, regent, ship, shore);
            Assert.AreEqual(regent.id, World.Restore(world.Rules, world.CaptureState()).Regent(0).id);
            Assert.IsTrue(world.IsPlayerActive(0));
            Assert.IsFalse(world.IsVisible(1, regent));
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Disembark, actors = new[] { ship.id }, point = request
            }));
            TickUntil(world, () => regent.garrisonedIn == 0, 900);
            Assert.IsTrue(regent.Alive);
            Assert.IsTrue(world.Navigation.IsWalkable(regent.position, regent.def.radius));
            Assert.IsTrue(world.IsPlayerActive(0));

            Board(world, regent, ship, shore);
            var enemy = world.Spawn("frigate", 1, new Vector2(64, 22));
            world.Fog.Tick(world.Entities);
            Assert.IsFalse(world.Issue(Attack(enemy, regent)).accepted);
            Accept(world.Issue(Attack(enemy, ship)));
            TickUntil(world, () => world.IsMatchEnded, 900);
            Assert.IsFalse(ship.Alive);
            Assert.IsFalse(regent.Alive);
            Assert.AreSame(regent, world.Regent(0));
            Assert.AreEqual(1, world.Winner);
            Assert.IsTrue(world.Events.Any(e => e.kind == "Impact" && e.entity == enemy.id && e.target == ship.id));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "PlayerEliminated" && e.player == 0));
        }

        private static World Create(int[] teams, string topology = MapTopology.Frontier, int seed = 314159) =>
            new World(Catalog.Load(), seed, new[] { "coast", "river", "france", "ottoman" }.Take(teams.Length).ToArray(),
                teams, 5, topology);

        private static World Start(int[] teams, string topology = MapTopology.Frontier)
        {
            var world = Create(teams, topology);
            Accept(world.ConfigureMapObjective(World.RegicideMode));
            return world;
        }

        private static void Place(EntityState actor, Vector2 point) =>
            actor.position = actor.previousPosition = actor.origin = point;

        private static EntityState SetUpArtillery(World world, int player, EntityState target, Vector2 point)
        {
            // Isolate the player-versus-player firing lane from scripted treasure guards.
            foreach (var guardian in world.Entities.Where(e => e.Alive && World.Guardian(e)).ToArray())
                world.Remove(guardian);
            Place(target, point);
            var attacker = world.Spawn("cannon", player, point + new Vector2(-9, 0));
            world.Fog.Tick(world.Entities);
            return attacker;
        }

        private static GameCommand Attack(EntityState actor, EntityState target) => new GameCommand
        {
            player = actor.owner, kind = CommandKind.Order, order = OrderKind.Attack,
            actors = new[] { actor.id }, target = target.id
        };

        private static GameCommand Disband(params EntityState[] actors) => new GameCommand
        {
            player = actors[0].owner, kind = CommandKind.Disband, actors = actors.Select(e => e.id).ToArray()
        };

        private static void Board(World world, EntityState regent, EntityState ship, Vector2 shore)
        {
            Accept(world.Issue(new GameCommand
            {
                player = regent.owner, kind = CommandKind.Embark, actors = new[] { regent.id },
                target = ship.id, point = shore
            }));
            TickUntil(world, () => regent.garrisonedIn == ship.id, 900);
            Assert.AreEqual(1, world.TransportLoad(ship));
        }

        private static void AssertProjectileElimination(World world, EntityState attacker, EntityState regent)
        {
            Assert.IsFalse(regent.Alive, $"Regent HP {regent.hp}, attacker HP {attacker.hp}, status {attacker.status}");
            Assert.IsFalse(world.IsPlayerActive(regent.owner));
            Assert.AreSame(regent, world.Regent(regent.owner));
            Assert.IsTrue(world.Events.Any(e => e.kind == "Fire" && e.entity == attacker.id && e.target == regent.id));
            Assert.IsTrue(world.Events.Any(e => e.kind == "Impact" && e.entity == attacker.id && e.target == regent.id));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "PlayerEliminated" && e.player == regent.owner));
            var loss = world.Events.Single(e => e.kind == "RegentLost" && e.player == regent.owner);
            Assert.AreEqual((1 << world.Players.Length) - 1, loss.visibilityMask);
            Assert.AreEqual(Vector2.zero, loss.position);
        }

        private static void TickUntil(World world, Func<bool> condition, int maxSteps = 850)
        {
            for (int i = 0; i < maxSteps && !condition() && !world.IsMatchEnded; i++)
                world.Tick(MatchSimulation.StepSeconds);
            Assert.IsTrue(condition(), "Condition timed out at simulation time " + world.Time + ". " +
                string.Join("; ", world.Entities.Where(e => e.def.id == World.RegentDefinition || e.def.id == "cannon")
                    .Select(e => $"{e.def.id} {e.owner}: HP {e.hp} at {e.position}, {e.status}")));
        }

        private static string State(World world, bool events = true) => JsonUtility.ToJson(world.CaptureState(events));
        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);
        private static T Wire<T>(string kind, T data) =>
            LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind, data, Match, Epoch)));
    }
}
