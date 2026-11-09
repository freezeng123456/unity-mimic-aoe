using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class Spyglass099Tests
    {
        private const string Match = "spyglass099-match", Epoch = "spyglass099-epoch";

        [Test]
        public void OnlyTheOwningPortuguesePathfinderCanScoutWithinRangeAndCooldown()
        {
            var world = Prepare(out var explorer, out var ally, out var enemy, out var site);
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var otherExplorer = world.Spawn("explorer", 0, explorer.position + new Vector2(-3, 0));
            var before = State(world);
            Assert.IsFalse(world.Issue(Cast(0, town.id, site.position)).accepted);
            Assert.IsFalse(world.Issue(Cast(0, ally.id, site.position)).accepted);
            Assert.IsFalse(world.Issue(Cast(1, enemy.id, site.position)).accepted);
            Assert.IsFalse(world.Issue(Cast(0, explorer.id, new Vector2(float.NaN, 0))).accepted);
            Assert.IsFalse(world.Issue(Cast(0, explorer.id, new Vector2(-1, 55))).accepted);
            Assert.IsFalse(world.Issue(Cast(0, explorer.id, explorer.position + Vector2.right * (World.SpyglassRange + .5f))).accepted);
            Assert.AreEqual(before, State(world), "Rejected casts have no simulation effects");

            var start = explorer.position;
            var balance = world.Players[0].resources;
            Accept(world.Issue(Cast(0, explorer.id, site.position)));
            Assert.AreEqual(start, explorer.position, "Scouting a point does not move the Pathfinder");
            Assert.AreEqual(balance, world.Players[0].resources);
            Assert.AreEqual(World.SpyglassCooldown, world.SpyglassCooldownRemaining(0), .01f);
            Assert.IsFalse(world.Issue(Cast(0, otherExplorer.id, site.position)).accepted, "A second Pathfinder shares the same player's cooldown");
            Assert.AreEqual(0, world.SpyglassCooldownRemaining(2), "An allied Portugal keeps its own cooldown");

            Advance(world, World.SpyglassCooldown + .1f);
            Assert.AreEqual(0, world.SpyglassCooldownRemaining(0));
            Accept(world.Issue(Cast(0, explorer.id, site.position)));
        }

        [Test]
        public void TeamVisionDiscoversLandmarksAndOrdinaryUnitsWithoutDetectingStealth()
        {
            var world = Prepare(out var explorer, out _, out _, out var site);
            var ordinary = world.Spawn("musketeer", 1, site.position + new Vector2(3, 0));
            var hidden = world.Spawn("native_scout", 1, site.position + new Vector2(0, 3));
            Accept(world.Issue(new GameCommand { player = 1, kind = CommandKind.ToggleStealth, actors = new[] { hidden.id } }));
            world.Fog.Tick(world.Entities);
            Assert.AreEqual(VisibilityState.Unexplored, world.Fog.At(0, site.position));
            Assert.AreEqual(VisibilityState.Unexplored, world.Fog.At(2, site.position));
            Assert.AreEqual(VisibilityState.Unexplored, world.Fog.At(3, site.position));
            Assert.IsFalse(world.IsVisible(0, ordinary));
            int cursor = world.Events.Count;

            Accept(world.Issue(Cast(0, explorer.id, site.position)));
            Assert.AreEqual(VisibilityState.Visible, world.Fog.At(0, site.position));
            Assert.AreEqual(VisibilityState.Visible, world.Fog.At(2, site.position));
            Assert.AreEqual(VisibilityState.Unexplored, world.Fog.At(3, site.position));
            Assert.AreEqual(VisibilityState.Visible, world.Fog.At(0, site.position + Vector2.up * World.SpyglassRadius));
            Assert.AreEqual(VisibilityState.Unexplored, world.Fog.At(0, site.position + Vector2.up * (World.SpyglassRadius + 1)));
            Assert.IsTrue(world.TryGetSpyglass(2, 0, out var point));
            Assert.AreEqual(site.position, point);
            Assert.IsFalse(world.TryGetSpyglass(1, 0, out _));
            Assert.IsFalse(world.TryGetSpyglass(3, 0, out _));
            var cast = world.Events.Skip(cursor).Single(e => e.kind == "SpyglassUsed");
            Assert.AreEqual((1 << 0) | (1 << 2), cast.visibilityMask);
            Assert.IsTrue(world.IsVisible(0, ordinary));
            Assert.IsTrue(world.IsVisible(2, ordinary));
            Assert.AreEqual(VisibilityState.Visible, world.Fog.At(0, hidden.position));
            Assert.IsFalse(world.IsVisible(0, hidden));
            Assert.IsFalse(world.IsVisible(2, hidden));

            Advance(world, World.SpyglassDuration * .5f);
            Assert.AreEqual(VisibilityState.Visible, world.Fog.At(0, site.position), "Ordinary fog refresh keeps active Spyglass vision");
            var discovery = world.Events.Skip(cursor)
                .Where(e => e.kind == "LandmarkDiscovered" && e.entity == site.id).Select(e => e.player).ToArray();
            Assert.AreEqual(1, discovery.Count(player => player == 0));
            Assert.AreEqual(1, discovery.Count(player => player == 2));
            CollectionAssert.DoesNotContain(discovery, 3);
            Advance(world, World.SpyglassDuration + .6f);
            Assert.IsFalse(world.TryGetSpyglass(0, 0, out _));
            Assert.AreEqual(VisibilityState.Explored, world.Fog.At(0, site.position));
            Assert.AreEqual(VisibilityState.Explored, world.Fog.At(2, site.position));
            Assert.IsFalse(world.IsVisible(0, ordinary));
            Assert.Greater(world.SpyglassCooldownRemaining(0), 0);
        }

        [Test]
        public void ActiveAndExpiredSpyglassMatchAfterColdRestoreReplayAndLanWireDeltas()
        {
            var world = Prepare(out var explorer, out _, out _, out var site);
            var simulation = new MatchSimulation(world);
            var identity = ReplayIdentity.Create(world.Rules, "spyglass-099", "spyglass-build", "spyglass-unity");
            using var recorder = new ReplayRecorder(simulation, identity, segmentId: "spyglass099-segment", anchorInterval: 500);
            var replica = new LanReplica(world.Rules);
            var opening = LanProjection.Full(world, Match, Epoch, 1, 0);
            replica.Install(Wire("full", opening));

            Accept(recorder.Issue(Cast(0, explorer.id, site.position)));
            Step(simulation, 20);
            var active = LanProjection.Full(world, Match, Epoch, 2, simulation.StepCount);
            Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(opening, active, world.Events))), replica.Error);
            Assert.IsTrue(replica.World.TryGetSpyglass(2, 0, out var point));
            Assert.AreEqual(site.position, point);
            Assert.AreEqual(State(world, false), State(replica.World, false));

            var coldWorld = World.Restore(world.Rules, world.CaptureState());
            var cold = MatchSimulation.Restore(coldWorld, simulation.CaptureState());
            Assert.AreEqual(State(world), State(coldWorld));
            int untilExpiry = Mathf.CeilToInt(World.SpyglassDuration * 10) + 10;
            Step(simulation, untilExpiry);
            Step(cold, untilExpiry);
            Assert.AreEqual(State(world), State(coldWorld));
            Assert.IsFalse(coldWorld.TryGetSpyglass(2, 0, out _));
            Assert.AreEqual(VisibilityState.Explored, coldWorld.Fog.At(2, site.position));

            var expired = LanProjection.Full(world, Match, Epoch, 3, simulation.StepCount);
            Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(active, expired, world.Events))), replica.Error);
            Assert.AreEqual(State(world, false), State(replica.World, false));
            using var replay = new ReplaySession(world.Rules, recorder.Finish(), identity);
            Assert.IsTrue(replay.Seek(20), replay.Error);
            Assert.IsTrue(replay.World.TryGetSpyglass(2, 0, out _));
            Assert.IsTrue(replay.Seek(simulation.StepCount), replay.Error);
            Assert.AreEqual(State(world), State(replay.World));
        }

        private static World Prepare(out EntityState explorer, out EntityState ally, out EntityState enemy, out EntityState site)
        {
            var world = new World(Catalog.Load(), 314159, new[] { World.Portuguese, "france", World.Portuguese, "ottoman" },
                new[] { 0, 1, 0, 2 }, 5, MapTopology.Frontier);
            foreach (var entity in world.Entities.Where(e => e.owner >= 0 && e.def.id != "town" || World.Guardian(e)).ToArray())
                world.Remove(entity);
            explorer = world.Spawn("explorer", 0, new Vector2(34, 54));
            ally = world.Spawn("explorer", 2, world.OpeningTownPosition(2) + new Vector2(7, 4));
            enemy = world.Spawn("explorer", 1, world.OpeningTownPosition(1) + new Vector2(-7, -4));
            site = world.Get(world.TradeSockets.Single(s => s.waypoint == 2).entity);
            Assert.Less(Vector2.Distance(explorer.position, site.position), World.SpyglassRange);
            world.Fog.RestoreState(new int[128 * 128 * world.Players.Length]);
            world.Fog.Tick(world.Entities);
            return world;
        }

        private static GameCommand Cast(int player, int actor, Vector2 point) =>
            new GameCommand { player = player, kind = CommandKind.Spyglass, actors = new[] { actor }, point = point };

        private static T Wire<T>(string kind, T data) =>
            LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind, data, Match, Epoch)));

        private static string State(World world, bool events = true) => JsonUtility.ToJson(world.CaptureState(events));

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Advance(World world, float to)
        {
            while (world.Time < to && !world.IsMatchEnded) world.Tick();
            Assert.GreaterOrEqual(world.Time, to);
        }

        private static void Step(MatchSimulation simulation, int count)
        {
            for (int i = 0; i < count; i++) Assert.IsTrue(simulation.Step());
        }
    }
}
