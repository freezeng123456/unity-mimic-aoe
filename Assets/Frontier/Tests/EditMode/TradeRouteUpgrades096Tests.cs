using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TradeRouteUpgrades096Tests
    {
        [Test]
        public void RouteUpgradeChargesOnceAndReleasesTheQueueOnCancellationOrLoss()
        {
            var world = Prepared(out var sponsor, out var rival, out _);
            var player = world.Players[sponsor.owner];
            var stagecoach = World.TradeRouteUpgradeFor(1);
            player.age = 1;
            player.resources = stagecoach.cost;
            Assert.IsFalse(world.Issue(Upgrade(sponsor, 1)).accepted);
            player.age = 2;
            Assert.IsFalse(world.Issue(Upgrade(sponsor, 2)).accepted, "Cannot skip Stagecoach");
            Assert.IsFalse(world.Issue(Upgrade(rival, 1, player.id)).accepted, "Cannot pay from someone else's post");
            var offRoute = world.Spawn("trade_post", sponsor.owner, new Vector2(60, 20));
            Assert.IsFalse(world.Issue(Upgrade(offRoute, 1)).accepted);
            player.resources.wood -= 1;
            Assert.IsFalse(world.Issue(Upgrade(sponsor, 1)).accepted);
            Assert.AreEqual(199, player.resources.wood);
            Assert.AreEqual(new Cost(), player.spent);
            player.resources = stagecoach.cost;

            Accepted(world.Issue(Upgrade(sponsor, 1)));
            Assert.AreSame(sponsor, world.TradeRouteUpgradePost);
            Assert.AreEqual(new Cost(), player.resources);
            Assert.AreEqual(stagecoach.cost, player.spent);
            Assert.IsFalse(world.Issue(Upgrade(sponsor, 1)).accepted);
            Assert.IsFalse(world.Issue(Upgrade(rival, 1)).accepted, "The shared route can have only one pending upgrade");
            Assert.AreEqual(new Cost(), world.Players[rival.owner].spent);
            world.Tick(10);

            Accepted(world.Issue(new GameCommand
            {
                player = sponsor.owner, kind = CommandKind.CancelQueue, actors = new[] { sponsor.id }, index = 0
            }));
            Assert.AreEqual(stagecoach.cost, player.resources);
            Assert.AreEqual(stagecoach.cost, player.refunded);
            Assert.IsNull(world.TradeRouteUpgradePost);
            Assert.AreEqual(0, world.TradeRouteTier);
            Accepted(world.Issue(Upgrade(sponsor, 1)));
            world.Remove(sponsor, rival.owner);
            Assert.IsNull(world.TradeRouteUpgradePost);
            Assert.AreEqual(new Cost(), player.resources);
            Assert.AreEqual(stagecoach.cost, player.refunded);

            Accepted(world.Issue(Upgrade(rival, 1)));
            var cold = World.Restore(world.Rules, world.CaptureState());
            Assert.AreEqual(rival.id, cold.TradeRouteUpgradePost.id);
            cold.Tick(stagecoach.seconds);
            Assert.AreEqual(1, cold.TradeRouteTier);
        }

        [Test]
        public void ResigningSponsorLosesTheUpgradeAndAnotherTeamCanFinishIt()
        {
            var world = Prepared(out var sponsor, out var rival, out _);
            var payer = world.Players[sponsor.owner];
            payer.resources = World.TradeRouteUpgradeFor(1).cost;
            Accepted(world.Issue(Upgrade(sponsor, 1)));
            world.Tick(4);
            Accepted(world.Issue(new GameCommand { player = sponsor.owner, kind = CommandKind.Resign }));
            Assert.AreEqual(new Cost(), payer.resources);
            Assert.AreEqual(new Cost(), payer.refunded);
            Assert.IsNull(world.TradeRouteUpgradePost);
            Assert.AreEqual(0, world.TradeRouteTier);

            Accepted(world.Issue(Upgrade(rival, 1)));
            var cold = World.Restore(world.Rules, world.CaptureState());
            cold.Tick(World.TradeRouteUpgradeFor(1).seconds);
            Assert.AreEqual(1, cold.TradeRouteTier);
            Assert.AreEqual(rival.owner, cold.Events.Single(e => e.kind == "TradeRouteUpgraded").player);
        }

        [Test]
        public void UpgradesAccelerateRealDeliveriesForRivalsAndKeepCargoLedgersPrivate()
        {
            var world = Prepared(out var sponsor, out var rival, out var ally);
            world.Players[ally.owner].technologies.Add("cargo_ledgers");
            Assert.IsFalse(world.CanSelectTradeResources(rival.owner));
            Assert.IsFalse(world.Issue(TradeMode(rival, ResourceKind.Coin)).accepted);
            Assert.IsTrue(world.CanSelectTradeResources(ally.owner));
            Accepted(world.Issue(TradeMode(ally, ResourceKind.Coin)));
            float wagonLoop = MeasureDeliveryLoop(world, rival.id);

            var coach = World.TradeRouteUpgradeFor(1);
            Accepted(world.Issue(Upgrade(sponsor, coach.tier)));
            world.Tick(coach.seconds - .25f);
            Assert.AreEqual(0, world.TradeRouteTier);
            var position = world.CaravanPosition;
            var route = (Vector2[])world.TradeRoute.Clone();
            world.Tick(.25f);
            Assert.AreEqual(1, world.TradeRouteTier);
            Assert.LessOrEqual(Vector2.Distance(position, world.CaravanPosition), world.Rules.landmarks.caravanSpeed * .25f + .001f);
            Assert.AreEqual(world.Rules.landmarks.caravanSpeed * 1.4f, world.TradeRouteSpeed, .001f);
            Assert.AreEqual(15, world.Events.Single(e => e.kind == "TradeRouteUpgraded").visibilityMask);
            CollectionAssert.AreEqual(route, world.TradeRoute);

            Assert.IsTrue(world.CanSelectTradeResources(rival.owner));
            Assert.IsFalse(world.Players[rival.owner].technologies.Contains("cargo_ledgers"));
            Accepted(world.Issue(TradeMode(rival, ResourceKind.Coin)));
            int cursor = world.Events.Count;
            float coachLoop = MeasureDeliveryLoop(world, rival.id);
            float coin = world.Rules.landmarks.tradeResources.coin;
            var deliveries = world.Events.Skip(cursor).Where(e => e.kind == "TradeDelivery").ToArray();
            Assert.AreEqual(coin, deliveries.First(e => e.entity == rival.id).amount);
            Assert.AreEqual(coin * world.Rules.landmarks.tradeUpgradeMultiplier, deliveries.First(e => e.entity == ally.id).amount);
            Assert.AreEqual(wagonLoop / 1.4f, coachLoop, .5f);

            var railroad = World.TradeRouteUpgradeFor(2);
            world.Players[rival.owner].age = 3;
            Assert.IsFalse(world.Issue(Upgrade(rival, railroad.tier)).accepted);
            world.Players[rival.owner].age = 4;
            Accepted(world.Issue(Upgrade(rival, railroad.tier)));
            Assert.IsFalse(world.Issue(Upgrade(sponsor, coach.tier)).accepted);
            world.Tick(railroad.seconds);
            Assert.AreEqual(2, world.TradeRouteTier);
            Assert.AreEqual(world.Rules.landmarks.caravanSpeed * 2, world.TradeRouteSpeed, .001f);
            Assert.AreEqual(wagonLoop / 2, MeasureDeliveryLoop(world, sponsor.id), .5f);
        }

        [Test]
        public void PendingAndCompletedUpgradesSurviveRestoreReplayAndLanDelta()
        {
            var world = Prepared(out var sponsor, out _, out _);
            var simulation = new MatchSimulation(world);
            var identity = ReplayIdentity.Create(world.Rules, "route-096-test", "route-build-096", "route-unity-096");
            var queues = new LanQueueTracker();
            using var recorder = new ReplayRecorder(simulation, identity, segmentId: "trade-route-096", anchorInterval: 500);
            var replica = new LanReplica(world.Rules);
            var opening = LanProjection.Full(world, "route", "epoch", 1, 0, queues.Capture(world));
            replica.Install(opening);
            Accepted(recorder.Issue(Upgrade(sponsor, 1)));
            Step(simulation, 100);
            var pending = LanProjection.Full(world, "route", "epoch", 2, simulation.StepCount, queues.Capture(world));
            Assert.IsTrue(replica.Apply(LanProjection.Delta(opening, pending, world.Events)), replica.Error);
            Assert.AreEqual(sponsor.id, replica.World.TradeRouteUpgradePost.id);
            var coldWorld = World.Restore(world.Rules, world.CaptureState());
            var cold = MatchSimulation.Restore(coldWorld, simulation.CaptureState());
            Assert.AreEqual(State(world), State(coldWorld));
            Assert.AreEqual(sponsor.id, coldWorld.TradeRouteUpgradePost.id);
            Assert.AreEqual(0, coldWorld.TradeRouteTier);

            Step(simulation, 260);
            Step(cold, 260);
            Assert.AreEqual(1, world.TradeRouteTier);
            Assert.AreEqual(State(world), State(coldWorld));
            var completed = LanProjection.Full(world, "route", "epoch", 3, simulation.StepCount, queues.Capture(world));
            Assert.IsTrue(replica.Apply(LanProjection.Delta(pending, completed, world.Events)), replica.Error);
            Assert.AreEqual(1, replica.World.TradeRouteTier);
            Assert.IsNull(replica.World.TradeRouteUpgradePost);
            Assert.AreEqual(State(world, false), State(replica.World, false));

            using var replay = new ReplaySession(world.Rules, recorder.Finish(), identity);
            Assert.IsTrue(replay.Seek(100), replay.Error);
            Assert.AreEqual(0, replay.World.TradeRouteTier);
            Assert.AreEqual(sponsor.id, replay.World.TradeRouteUpgradePost.id);
            Assert.IsTrue(replay.Seek(simulation.StepCount), replay.Error);
            Assert.AreEqual(State(world), State(replay.World));
        }

        [Test]
        public void SchemaFiveScenarioDefaultsToWagonAndCannotClaimAnUpgrade()
        {
            var rules = Catalog.Load();
            var scenario = ScenarioEditorSession.FromMap(rules, MapTopology.Frontier, 314159, 2);
            var world = new World(rules, scenario, new[] { "coast", "coast" }, new[] { 0, 1 }, 5);
            var snapshot = world.CaptureState();
            snapshot.schema = 5;
            var oldJson = JsonUtility.ToJson(snapshot).Replace(",\"tradeRouteTier\":0", "");
            var legacy = JsonUtility.FromJson<WorldSnapshot>(oldJson);
            var restored = World.Restore(rules, legacy);
            Assert.IsTrue(restored.HasScenario);
            Assert.AreEqual(0, restored.TradeRouteTier);
            Assert.AreEqual(world.TradeRouteSpeed, restored.TradeRouteSpeed);
            Assert.AreEqual(State(world), State(restored));

            legacy.tradeRouteTier = 1;
            Assert.Throws<System.ArgumentException>(() => World.Restore(rules, legacy));
        }

        private static World Prepared(out EntityState sponsor, out EntityState rival, out EntityState ally)
        {
            var world = new World(Catalog.Load(), 314159, new[] { "france", "coast", "river", "ottoman" },
                new[] { 0, 1, 0, 1 }, 5, MapTopology.Frontier);
            foreach (var player in world.Players)
            {
                player.age = 4;
                player.resources = new Cost(1000, 1000, 1000);
            }
            sponsor = Post(world, 0, 0);
            rival = Post(world, 1, 1);
            ally = Post(world, 2, 2);
            return world;
        }

        private static EntityState Post(World world, int site, int owner) =>
            world.Spawn("trade_post", owner, world.Get(world.TradeSockets[site].entity).position);

        private static GameCommand Upgrade(EntityState post, int tier, int? player = null) =>
            new GameCommand { player = player ?? post.owner, kind = CommandKind.UpgradeTradeRoute, actors = new[] { post.id }, index = tier };

        private static GameCommand TradeMode(EntityState post, ResourceKind resource) =>
            new GameCommand { player = post.owner, kind = CommandKind.TradeMode, actors = new[] { post.id }, index = (int)resource };

        private static void Accepted(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static string State(World world, bool events = true) => JsonUtility.ToJson(world.CaptureState(events));

        private static void Step(MatchSimulation simulation, int count)
        {
            for (int i = 0; i < count; i++) Assert.IsTrue(simulation.Step());
        }

        private static float MeasureDeliveryLoop(World world, int post)
        {
            int cursor = world.Events.Count, deliveries = 0;
            float first = 0, latest = 0;
            // Three visits to the same station span one full out-and-back loop.
            for (int step = 0; step < 440 && deliveries < 3; step++)
            {
                world.Tick(.25f);
                for (; cursor < world.Events.Count; cursor++)
                {
                    var receipt = world.Events[cursor];
                    if (receipt.kind != "TradeDelivery" || receipt.entity != post) continue;
                    if (deliveries++ == 0) first = receipt.time;
                    latest = receipt.time;
                }
            }
            Assert.AreEqual(3, deliveries, "Caravan must make three real deliveries to measure the full loop");
            return latest - first;
        }
    }
}
