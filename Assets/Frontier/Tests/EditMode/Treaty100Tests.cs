using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class Treaty100Tests
    {
        private const string Match = "treaty100-match", Epoch = "treaty100-epoch";

        [TestCase(10)]
        [TestCase(20)]
        [TestCase(40)]
        public void EachDurationExpiresAtItsBoundaryAndEliminationStillSettlesTheMatch(int minutes)
        {
            var world = Start(minutes);
            float duration = minutes * 60;
            Assert.AreEqual(duration, world.ObjectiveDefinition(world.MapObjective.mode).deadline);
            Assert.AreEqual(duration, world.TreatyRemainingSeconds);
            Assert.IsFalse(world.ConfigureMapObjective("elimination").accepted);

            Advance(world, duration - .25f);
            Assert.IsTrue(world.TreatyActive);
            Assert.AreEqual(.25f, world.TreatyRemainingSeconds);
            if (minutes == 10)
            {
                var early = World.Restore(world.Rules, world.CaptureState());
                Accept(early.Issue(new GameCommand { player = 1, kind = CommandKind.Resign }));
                Assert.IsFalse(early.TreatyActive);
                Assert.AreEqual(0, World.Restore(early.Rules, early.CaptureState()).Winner);
                Assert.IsFalse(early.Events.Any(e => e.kind == "MapTreatyExpired"));
            }
            world.Paused = true;
            world.Tick(1);
            Assert.AreEqual(duration - .25f, world.Time);
            Assert.IsTrue(world.TreatyActive);
            world.Paused = false;
            world.Tick(.25f);
            Assert.AreEqual(duration, world.Time);
            Assert.IsFalse(world.TreatyActive);
            Assert.AreEqual(0, world.TreatyRemainingSeconds);
            Assert.AreEqual(-1, world.Winner);
            var expired = world.Events.Single(e => e.kind == "MapTreatyExpired");
            Assert.AreEqual(duration, expired.time);
            Assert.AreEqual(3, expired.visibilityMask);

            Accept(world.Issue(new GameCommand { player = 1, kind = CommandKind.Resign }));
            Assert.AreEqual(0, world.Winner);
            Assert.AreEqual(0, World.Restore(world.Rules, world.CaptureState()).Winner);
        }

        [Test]
        public void TreatyBlocksPlayerDamageAndAutomaticFireButAllowsNeutralCombat()
        {
            var world = Start(10);
            ClearCombatants(world);
            var infantry = world.Spawn("musketeer", 0, new Vector2(45, 65));
            var enemy = world.Spawn("musketeer", 1, new Vector2(51, 65));
            var tower = world.Spawn("tower", 0, new Vector2(45, 74));
            var cannon = world.Spawn("cannon", 0, new Vector2(42, 96));
            var guardian = world.Spawn("guardian", -1, new Vector2(51, 96));
            var bystander = world.Spawn("villager", 1, new Vector2(53, 96));
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0, enemy));
            Assert.IsTrue(world.IsVisible(0, guardian));

            Assert.IsFalse(world.Issue(Attack(infantry, enemy)).accepted);
            var start = infantry.position;
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Order, order = OrderKind.AttackMove,
                actors = new[] { infantry.id }, point = start + new Vector2(2.5f, 0)
            }));
            world.ApplyDamage(enemy, 25, DamageKind.Ranged, 0, infantry.id);
            Accept(world.Issue(Attack(cannon, guardian)));
            Advance(world, 4, .1f);
            Assert.Greater(Vector2.Distance(start, infantry.position), 1, "Attack-move can still move across the map");
            Assert.IsTrue(world.Events.Any(e => e.kind == "Damage" && e.entity == cannon.id && e.target == guardian.id));
            var impact = world.Events.First(e => e.kind == "Impact" && e.entity == cannon.id && e.target == guardian.id);
            Assert.Less(Vector2.Distance(impact.position, bystander.position), cannon.def.splash);
            Assert.IsTrue(world.Events.Any(e => e.kind == "Damage" && e.entity == guardian.id && e.target == bystander.id));
            Assert.IsFalse(world.Events.Any(e => e.kind == "Damage" && e.entity == cannon.id && e.target == bystander.id),
                "An actual hit on a neutral cannot splash onto a protected opponent");
            Assert.AreEqual(enemy.def.hp, enemy.hp);
            Assert.IsFalse(world.Events.Any(e => e.kind == "Fire" && (e.entity == infantry.id || e.entity == tower.id) && e.target == enemy.id));

            Advance(world, 600, 1);
            Assert.AreEqual(enemy.def.hp, enemy.hp, "Expiry itself cannot land a shot without its windup");
            Accept(world.Issue(Attack(infantry, enemy)));
            Advance(world, 605, .1f);
            Assert.IsTrue(world.Events.Any(e => e.kind == "Damage" && e.entity == infantry.id && e.target == enemy.id));
            Assert.IsTrue(world.Events.Any(e => e.kind == "Damage" && e.entity == tower.id && e.target == enemy.id));
            Assert.Less(enemy.hp, enemy.def.hp);
        }

        [Test]
        public void RealConstructionPaymentRespectsTheOpeningTerritoryUntilExpiry()
        {
            var world = Start(10);
            var worker = world.Entities.First(e => e.Alive && e.owner == 0 && e.Worker);
            var home = world.OpeningTownPosition(0);
            var localSite = home + new Vector2(-7, 0);
            var outsideSite = new Vector2(81, 48);
            world.Fog.Reveal(0, outsideSite, 4);
            float balance = world.Players[0].resources.wood;
            Assert.IsFalse(world.Issue(Build(worker, outsideSite)).accepted);
            Assert.AreEqual(balance, world.Players[0].resources.wood);

            world.Fog.Reveal(0, localSite, 4);
            var cost = world.EntityCost(0, world.Rules.Entity("house"));
            Accept(world.Issue(Build(worker, localSite)));
            Assert.AreEqual(balance - cost.wood, world.Players[0].resources.wood);
            Advance(world, 50, .1f);
            Assert.IsTrue(world.Entities.Any(e => e.Alive && e.Complete && e.owner == 0 && e.def.id == "house" && e.position == localSite));

            Advance(world, 600, 1);
            world.Fog.Reveal(0, outsideSite, 4);
            Accept(world.Issue(Build(worker, outsideSite)));
            Assert.AreEqual(balance - 2 * cost.wood, world.Players[0].resources.wood);
        }

        [Test]
        public void ConstructionCannotStraddleTheTreatyBoundary()
        {
            var world = new World(Catalog.Load(), 314159, "coast", "coast", 5, MapTopology.Frontier);
            var definition = world.Rules.Entity("house");
            var center = world.OpeningTownPosition(0);
            world.Fog.Reveal(0, center, 40);
            var point = Enumerable.Range(0, 32).Select(index =>
            {
                float angle = index * Mathf.PI / 16;
                return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (World.TreatyBuildRadius - .5f);
            }).First(site => world.TreatyBuildZoneContains(0, site) && world.CanBuild(0, "house", site) == "" &&
                world.BuildingFootprintCorners(definition, site).Any(corner => !world.TreatyBuildZoneContains(0, corner)));
            var worker = world.Entities.First(e => e.Alive && e.owner == 0 && e.Worker);
            Accept(world.ConfigureMapObjective("treaty_10"));
            Assert.IsFalse(world.Issue(Build(worker, point)).accepted, "The entire footprint must fit");
        }

        [Test]
        public void ACoastalDockCanBeBuiltBeforeTreatyExpiresEvenWhenItsPierCrossesTheBoundary()
        {
            var world = new World(Catalog.Load(), 314159, "coast", "coast", 5, MapTopology.River);
            Accept(world.ConfigureMapObjective("treaty_10"));
            var site = world.Layout.DockSites[0][0];
            var dock = world.Rules.Entity("dock");
            Assert.IsTrue(world.BuildingFootprintCorners(dock, site).Any(corner => !world.TreatyBuildZoneContains(0, corner)));
            world.Players[0].age = 2;
            world.Fog.Reveal(0, site, 8);
            var worker = world.Entities.First(e => e.owner == 0 && e.Worker);
            float wood = world.Players[0].resources.wood;
            Accept(world.Issue(new GameCommand{player = 0, kind = CommandKind.Build, actors = new[]{worker.id}, item = dock.id, point = site}));
            Assert.AreEqual(wood - world.EntityCost(0, dock).wood, world.Players[0].resources.wood);
            Advance(world, 160, .1f);
            Assert.IsTrue(world.TreatyActive);
            Assert.IsTrue(world.Entities.Any(e => e.owner == 0 && e.Alive && e.Complete && e.def.id == dock.id && e.position == site));
        }

        [Test]
        public void TeamTreatyAllowsAnAllysOriginalTerritoryButNotTheOpposingYard()
        {
            var world = new World(Catalog.Load(), 314159, new[] { "coast", "river", "france", "ottoman" },
                new[] { 0, 1, 0, 1 }, 5, MapTopology.Frontier);
            var worker = world.Entities.First(e => e.Alive && e.owner == 0 && e.Worker);
            var alliedSite = ClearSiteNear(world, world.OpeningTownPosition(2));
            var enemySite = ClearSiteNear(world, world.OpeningTownPosition(1));
            Accept(world.ConfigureMapObjective("treaty_20"));

            Assert.IsFalse(world.Issue(Build(worker, enemySite)).accepted);
            var balance = world.Players[0].resources.wood;
            Accept(world.Issue(Build(worker, alliedSite)));
            Assert.Less(world.Players[0].resources.wood, balance);
            Assert.IsTrue(world.Entities.Any(e => e.Alive && e.owner == 0 && e.def.id == "house" && e.position == alliedSite));
        }

        [Test]
        public void ProtectedAndExpiredStateContinueThroughColdRestoreReplayAndLanDelta()
        {
            var host = Start(10);
            ClearCombatants(host);
            var infantry = host.Spawn("musketeer", 0, new Vector2(45, 65));
            var target = host.Spawn("musketeer", 1, new Vector2(51, 65));
            Advance(host, 599.75f);
            var cold = World.Restore(host.Rules, host.CaptureState());
            var hostSimulation = new MatchSimulation(host);
            var coldSimulation = new MatchSimulation(cold);
            var identity = ReplayIdentity.Create(host.Rules, "treaty-100", "treaty-build", "treaty-unity");
            using var recorder = new ReplayRecorder(hostSimulation, identity, segmentId: "treaty100-segment", anchorInterval: 500);
            var replica = new LanReplica(host.Rules);
            var first = LanProjection.Full(host, Match, Epoch, 1, 0);
            replica.Install(Wire("full", first));
            Assert.IsTrue(cold.TreatyActive);
            Assert.IsTrue(replica.World.TreatyActive);
            Assert.IsFalse(cold.Issue(Attack(cold.Get(infantry.id), cold.Get(target.id))).accepted);

            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(hostSimulation.Step());
                Assert.IsTrue(coldSimulation.Step());
            }
            Assert.AreEqual(State(host), State(cold));
            var second = LanProjection.Full(host, Match, Epoch, 2, hostSimulation.StepCount);
            Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(first, second, host.Events))), replica.Error);
            Assert.IsFalse(cold.TreatyActive);
            Assert.IsFalse(replica.World.TreatyActive);
            Assert.AreEqual(State(host, false), State(replica.World, false));

            using var replay = new ReplaySession(host.Rules, recorder.Finish(), identity);
            Assert.IsTrue(replay.World.TreatyActive);
            Assert.IsTrue(replay.Seek(hostSimulation.StepCount), replay.Error);
            Assert.IsFalse(replay.World.TreatyActive);
            Assert.AreEqual(State(host), State(replay.World));
        }

        private static World Start(int minutes)
        {
            var world = new World(Catalog.Load(), 314159, "coast", "coast", 5, MapTopology.Frontier);
            Accept(world.ConfigureMapObjective($"treaty_{minutes}"));
            return world;
        }

        private static Vector2 ClearSiteNear(World world, Vector2 origin)
        {
            world.Fog.Reveal(0, origin, 18);
            return Enumerable.Range(0, 16).Select(index =>
            {
                float angle = index * Mathf.PI / 8;
                return origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 10;
            }).First(point => world.CanBuild(0, "house", point) == "");
        }

        private static void ClearCombatants(World world)
        {
            foreach (var entity in world.Entities.Where(e => e.Alive &&
                (e.owner >= 0 && e.def.id != "town" || World.Guardian(e))).ToArray()) world.Remove(entity);
        }

        private static GameCommand Attack(EntityState actor, EntityState target) => new GameCommand
        {
            player = actor.owner, kind = CommandKind.Order, order = OrderKind.Attack,
            actors = new[] { actor.id }, target = target.id
        };

        private static GameCommand Build(EntityState worker, Vector2 point) => new GameCommand
        {
            player = worker.owner, kind = CommandKind.Build, item = "house",
            actors = new[] { worker.id }, point = point
        };

        private static T Wire<T>(string kind, T data) =>
            LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind, data, Match, Epoch)));

        private static string State(World world, bool events = true) =>
            JsonUtility.ToJson(world.CaptureState(events));

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Advance(World world, float target, float step = 5)
        {
            while (world.Time < target && !world.IsMatchEnded)
                world.Tick(Mathf.Min(step, target - world.Time));
            Assert.AreEqual(target, world.Time, .0001f);
        }
    }
}
