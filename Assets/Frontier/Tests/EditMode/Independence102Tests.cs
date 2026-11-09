using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class Independence102Tests
    {
        private const string Match = "independence102-match", Epoch = "independence102-epoch";

        [Test]
        public void AllStandardMapsKeepTheirInstantStartingResourcesAndAuthoredScenariosDeclineTheMode()
        {
            foreach (string map in MapTopology.All)
            for (int count = 2; count <= 4; count++)
            {
                var world = Create(map, count);
                var balances = world.Players.Select(player => world.Entities
                    .Where(e => e.Alive && e.owner == player.id && (e.def.id == "crate_food" || e.def.id == "crate_wood"))
                    .Aggregate(player.resources, (balance, crate) => balance + (crate.def.id == "crate_food"
                        ? new Cost(crate.remaining, 0, 0) : new Cost(0, crate.remaining, 0)))).ToArray();
                Assert.AreEqual("", world.MapObjectiveAvailability(World.IndependenceMode), map);
                Accept(world.ConfigureMapObjective(World.IndependenceMode));
                Assert.IsTrue(world.IndependenceActive, map);
                CollectionAssert.AreEqual(balances, world.Players.Select(player => player.resources).ToArray(), map);
                Assert.IsFalse(world.Entities.Any(e => e.Alive && e.owner >= 0 &&
                    (e.def.id == "crate_food" || e.def.id == "crate_wood")), map);
                Assert.IsFalse(world.ConfigureMapObjective("elimination").accepted);
                foreach (var player in world.Players) AssertNoHomeCity(player);
            }

            var rules = Catalog.Load();
            var scenario = ScenarioEditorSession.FromMap(rules, MapTopology.Frontier, 314159, 2);
            var authored = new World(rules, scenario, new[] { "coast", "ottoman" }, new[] { 0, 1 }, 5);
            Assert.IsNotEmpty(authored.MapObjectiveAvailability(World.IndependenceMode));
            Assert.IsFalse(authored.ConfigureMapObjective(World.IndependenceMode).accepted);
            Assert.IsFalse(authored.IndependenceActive);
        }

        [Test]
        public void RealSettlerOrdersGatherTenPercentFasterAndNeverEarnExperienceOrShipments()
        {
            var regular = Create();
            var world = Start();
            var regularWorker = FindWorker(regular);
            var worker = FindWorker(world);
            var regularBerry = FindFood(regular, regularWorker);
            var berry = world.Get(regularBerry.id);
            Accept(regular.Issue(Gather(regularWorker, regularBerry)));
            Accept(world.Issue(Gather(worker, berry)));
            for (int step = 0; step < 220; step++)
            {
                regular.Tick(MatchSimulation.StepSeconds);
                world.Tick(MatchSimulation.StepSeconds);
            }

            var player = world.Players[0];
            Assert.Greater(regular.Players[0].gathered.food, 8);
            Assert.AreEqual(regular.Players[0].gathered.food * 1.10f, player.gathered.food, .03f);
            Assert.AreEqual(player.gathered.food, regularBerry.def.amount - berry.remaining, .03f);
            Assert.IsTrue(world.Events.Any(e => e.kind == "Gather" && e.entity == worker.id && e.target == berry.id));
            Assert.Greater(regular.Players[0].xp, 0);

            world.AwardXp(0, 500, worker.id, "Test completion reward");
            AssertNoHomeCity(player);
            Assert.IsFalse(world.Events.Any(e => e.kind == "Experience" || e.kind == "ShipmentEarned"));
            var ship = Ship();
            Assert.IsNotEmpty(world.ShipmentReason(0, ship.item));
            Assert.IsFalse(world.Issue(ship).accepted);
            // Even a forged token cannot authorize a shipment in Independence.
            player.shipmentTokens = 1;
            Assert.IsFalse(world.Issue(ship).accepted);
            Assert.IsEmpty(player.shipments);

            regular.AwardXp(0, 500, regularWorker.id, "Test completion reward");
            Assert.Greater(regular.Players[0].shipmentTokens, 0);
            Accept(regular.Issue(ship));
            Assert.AreEqual(ship.item, regular.Players[0].shipments.Single().card);
        }

        [Test]
        public void WagonPaysAllThreeResourcesAndPaidStagecoachCanSpecialize()
        {
            var world = Start();
            var regular = Create();
            var post = Post(world, 0);
            var regularPost = Post(regular, 0);
            var opening = world.Players[0].resources;
            var player = world.Players[0];
            var beforeUpgrade = WaitDelivery(world, post);
            var wagonIncome = player.tradeIncome;
            var routeValues = world.Rules.landmarks.tradeResources;
            Assert.AreEqual(routeValues.food / 3, wagonIncome.food, .001f);
            Assert.AreEqual(routeValues.wood / 3, wagonIncome.wood, .001f);
            Assert.AreEqual(routeValues.coin / 3, wagonIncome.coin, .001f);
            Assert.AreEqual(opening + wagonIncome, player.resources);
            Assert.AreNotEqual("XP", beforeUpgrade.message);
            AssertNoHomeCity(player);
            Assert.AreEqual("XP", WaitDelivery(regular, regularPost).message);
            Assert.AreEqual(new Cost(), regular.Players[0].tradeIncome);
            Assert.Greater(regular.Players[0].xp, 0);

            player.age = 2;
            var stagecoach = World.TradeRouteUpgradeFor(1);
            player.resources = stagecoach.cost;
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.UpgradeTradeRoute, actors = new[] { post.id }, index = 1
            }));
            Assert.AreEqual(new Cost(), player.resources);
            Assert.AreEqual(stagecoach.cost, player.spent);
            TickUntil(world, () => world.TradeRouteTier == 1);
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.TradeMode, actors = new[] { post.id }, index = (int)ResourceKind.Wood
            }));
            var tradeBefore = player.tradeIncome;
            var upgradedDelivery = WaitDelivery(world, post);
            Assert.AreEqual("Wood", upgradedDelivery.message);
            Assert.AreEqual(tradeBefore + new Cost(0, world.Rules.landmarks.tradeResources.wood, 0), player.tradeIncome);
            AssertNoHomeCity(player);
        }

        [Test]
        public void RealTreasureClaimConvertsItsExperienceToACollectableCoinCrate()
        {
            var world = Start();
            var treasure = world.Treasures.First(t => t.definition.xp > 0);
            var cache = world.Get(treasure.entity);
            var explorer = world.Entities.Single(e => e.owner == 0 && e.def.id == "explorer");
            foreach (int guard in treasure.guards) world.Remove(world.Get(guard), 0);
            explorer.position = explorer.previousPosition = cache.position + Vector2.left;
            world.Fog.Tick(world.Entities);
            int cursor = world.Entities.Count;
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Order, order = OrderKind.Claim,
                actors = new[] { explorer.id }, target = cache.id
            }));
            TickUntil(world, () => !cache.Alive);
            var coin = world.Entities.Skip(cursor).Single(e => e.owner == 0 && e.def.id == "crate_coin");
            Assert.AreEqual(treasure.definition.crates.coin + treasure.definition.xp, coin.remaining);
            Assert.AreEqual(1, world.Players[0].treasuresClaimed);
            Assert.AreEqual(0, world.Events.Single(e => e.kind == "TreasureClaimed" && e.entity == cache.id).amount);
            AssertNoHomeCity(world.Players[0]);
        }

        [Test]
        public void BritishSettlersPayForFactoriesThatFinishWorkAndCountAgainstTheLimit()
        {
            var world = Start();
            var regular = Create();
            var player = world.Players[0];
            var worker = FindWorker(world);
            var factoryDefinition = world.Rules.Entity("factory");
            var factoryPrice = new Cost(0, 450, 300);
            var budget = new Cost(1000, 2000, 1500);
            player.resources = budget;
            player.age = 3;
            Assert.IsFalse(world.Issue(Build(worker, "factory", worker.position)).accepted);
            Assert.AreEqual(budget, player.resources);
            Assert.IsFalse(regular.CanConstruct(FindWorker(regular), "factory"));

            player.age = 4;
            var first = BuildPaid(world, "factory");
            Assert.IsFalse(first.Complete);
            AssertCost(factoryPrice, first.paidConstruction);
            AssertCost(factoryPrice, player.spent);
            AssertCost(new Cost(1000, 1550, 1200), player.resources);
            var cold = World.Restore(world.Rules, world.CaptureState());
            var resumedFactory = cold.Get(first.id);
            TickUntil(cold, () => resumedFactory.Complete);
            TickUntil(world, () => first.Complete);
            Assert.AreEqual(State(world), State(cold));
            Assert.IsFalse(world.Events.Any(e => e.kind == "FactoryIncome" && e.entity == first.id));
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.FactoryMode, actors = new[] { first.id }, item = "wood"
            }));
            TickUntil(world, () => world.Events.Any(e => e.kind == "FactoryIncome" && e.entity == first.id && e.message == "wood"));
            Assert.Greater(player.passiveIncome.wood, 0);
            Assert.IsFalse(world.Entities.Any(e => e.Alive && e.def.id == "factory_wagon"));

            var second = BuildPaid(world, "factory");
            var before = player.resources;
            Assert.IsFalse(second.Complete);
            StringAssert.Contains("limit", world.CanBuild(0, factoryDefinition.id, second.position).ToLowerInvariant());
            Assert.IsFalse(world.Issue(Build(worker, factoryDefinition.id, second.position)).accepted);
            Assert.AreEqual(before, player.resources);
            AssertNoHomeCity(player);
        }

        [Test]
        public void OttomanPaidFortTrainsSpahiAndResearchesWarhorsesWithoutShipments()
        {
            var world = Create(civilization: "ottoman");
            Accept(world.ConfigureMapObjective(World.IndependenceMode));
            var player = world.Players[0];
            player.resources = new Cost(1000, 1500, 1000);
            player.age = 2;
            var worker = FindWorker(world);
            Assert.IsFalse(world.Issue(Build(worker, "fort", worker.position)).accepted);
            player.age = 3;
            var fort = BuildPaid(world, "fort");
            Assert.AreEqual(new Cost(0, 500, 300), fort.paidConstruction);
            TickUntil(world, () => fort.Complete);
            var spahi = new GameCommand { player = 0, kind = CommandKind.Train, actors = new[] { fort.id }, item = "spahi" };
            Assert.IsFalse(world.Issue(spahi).accepted);
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Research, actors = new[] { fort.id }, item = "ottoman_spahi_horses"
            }));
            TickUntil(world, () => player.technologies.Contains("ottoman_spahi_horses"));

            player.age = 4;
            var before = player.spent;
            Accept(world.Issue(spahi));
            Assert.AreEqual(before + new Cost(250, 0, 150), player.spent);
            var cold = World.Restore(world.Rules, world.CaptureState());
            Assert.AreEqual("spahi", cold.Get(fort.id).queue.Single().item);
            TickUntil(world, () => world.Entities.Any(e => e.Alive && e.owner == 0 && e.def.id == "spahi"));
            var trained = world.Entities.Single(e => e.Alive && e.owner == 0 && e.def.id == "spahi");
            Assert.AreEqual(trained.def.hp * 1.15f, world.MaxHp(trained), .01f);
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "UnitTrained" && e.entity == fort.id && e.target == trained.id));
            AssertNoHomeCity(player);
        }

        [TestCase("coast", "factory", "coast_foundry_sawmills", 0, 150, 100)]
        [TestCase("river", "bank", "river_clearing_houses", 0, 100, 175)]
        [TestCase("france", "stable", "france_cavalry_school", 100, 0, 125)]
        [TestCase("ottoman", "fort", "ottoman_spahi_horses", 125, 0, 175)]
        [TestCase("portuguese", "fort", "portuguese_cassador_drill", 0, 125, 125)]
        [TestCase("spanish", "stable", "spanish_caballeros", 150, 0, 175)]
        [TestCase("wayfarer", "waystation", "wayfarer_customs_agreements", 0, 150, 100)]
        [TestCase("highland", "workshop", "highland_workshop_shifts", 0, 125, 150)]
        public void EachCivilizationBuysItsOrganicTechnologyAtTheExpectedProducer(
            string civilization, string building, string technology, int food, int wood, int coin)
        {
            var world = Create(civilization: civilization);
            Accept(world.ConfigureMapObjective(World.IndependenceMode));
            var player = world.Players[0];
            player.age = 4;
            player.resources = new Cost(food, wood, coin);
            var producer = world.Spawn(building, 0, new Vector2(25, 44));
            var command = new GameCommand
            {
                player = 0, kind = CommandKind.Research, actors = new[] { producer.id }, item = technology
            };
            Accept(world.Issue(command));
            Assert.AreEqual(new Cost(), player.resources);
            Assert.AreEqual(new Cost(food, wood, coin), player.spent);
            Assert.IsFalse(world.Issue(command).accepted);
            TickUntil(world, () => player.technologies.Contains(technology));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "ResearchComplete" && e.entity == producer.id));

            var ordinary = Create(civilization: civilization);
            ordinary.Players[0].age = 4;
            ordinary.Players[0].resources = new Cost(1000, 1000, 1000);
            var ordinaryProducer = ordinary.Spawn(building, 0, producer.position);
            command.actors = new[] { ordinaryProducer.id };
            Assert.IsFalse(ordinary.Issue(command).accepted);
            AssertNoHomeCity(player);
        }

        [Test]
        public void SnapshotRejectsExperienceTokensAndPendingShipmentsInIndependence()
        {
            var world = Start();
            var badXp = world.CaptureState();
            badXp.players[0].state.xp = 1;
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, badXp));

            var badToken = world.CaptureState();
            badToken.players[0].state.shipmentTokens = 1;
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, badToken));

            var badShipment = world.CaptureState();
            badShipment.players[0].shipments = new[] { new ShipmentJob { card = Ship().item } };
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, badShipment));
        }

        [Test]
        public void HostAuthoritySaveAndReplayPreserveTheEconomicModeAndResumeTheSameGathering()
        {
            var host = Start();
            var worker = FindWorker(host);
            var berry = FindFood(host, worker);
            var simulation = new MatchSimulation(host);
            var identity = ReplayIdentity.Create(host.Rules, "independence-102", "independence-build", "independence-unity");
            using var recorder = new ReplayRecorder(simulation, identity, segmentId: "independence102-segment", anchorInterval: 500);
            var replica = new LanReplica(host.Rules);
            var opening = LanProjection.Full(host, Match, Epoch, 1, 0);
            replica.Install(Wire("full", opening));
            Assert.IsTrue(replica.World.IndependenceActive);

            var authority = new LanAuthority(host, Match, Epoch, recorder.Issue, (paused, reason) => recorder.Pause(paused, reason));
            authority.BindPeer("independence-host", 0, 1);
            Assert.IsFalse(Submit(authority, Ship(), 1).accepted);
            Assert.IsTrue(Submit(authority, Gather(worker, berry), 2).accepted);
            Step(simulation, 180);
            Assert.Greater(host.Players[0].gathered.food, 0);
            var pending = LanProjection.Full(host, Match, Epoch, 2, simulation.StepCount);
            Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(opening, pending, host.Events))), replica.Error);
            Assert.IsTrue(replica.World.IndependenceActive);
            Assert.AreEqual(State(host, false), State(replica.World, false));

            string directory = Path.Combine(Path.GetTempPath(), "frontier-independence-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string path = MatchSaveStore.SlotPath(directory, 1);
                MatchSaveStore.Write(path, new SavedMatch
                {
                    matchId = Match, appVersion = "1.0.2", world = host.CaptureState(), simulation = simulation.CaptureState(),
                    cameraPosition = new Vector3(50, 30, 20), cameraFocus = new Vector2(52, 24), cameraSize = 18
                });
                Assert.AreEqual("gzip-base64", JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path)).encoding);
                var save = MatchSaveStore.Read(path, "1.0.2");
                var cold = World.Restore(host.Rules, save.world);
                var resumed = MatchSimulation.Restore(cold, save.simulation);
                Assert.IsTrue(cold.IndependenceActive);
                Assert.AreEqual(State(host), State(cold));
                Assert.IsFalse(cold.Issue(Ship()).accepted);
                Step(simulation, 50);
                Step(resumed, 50);
                Assert.AreEqual(State(host), State(cold));

                var resign = new GameCommand { player = 1, kind = CommandKind.Resign };
                Accept(recorder.Issue(resign));
                Accept(cold.Issue(resign));
                Assert.AreEqual(0, host.Winner);
                Assert.AreEqual(State(host), State(cold));
                var final = LanProjection.Full(host, Match, Epoch, 3, simulation.StepCount);
                Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(pending, final, host.Events))), replica.Error);
                Assert.AreEqual(State(host, false), State(replica.World, false));

                string replayPath = Path.Combine(directory, "independence.replay");
                ReplayStore.Write(replayPath, recorder.Finish(), host.Rules, identity);
                using var replay = new ReplaySession(host.Rules, ReplayStore.Read(replayPath, host.Rules, identity), identity);
                Assert.IsTrue(replay.World.IndependenceActive);
                Assert.IsTrue(replay.Seek(simulation.StepCount), replay.Error);
                Assert.AreEqual(State(host), State(replay.World));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private static World Create(string map = MapTopology.Frontier, int count = 2, string civilization = "coast") =>
            new World(Catalog.Load(), 314159, new[] { civilization, "ottoman", "france", "portuguese" }.Take(count).ToArray(),
                Enumerable.Range(0, count).ToArray(), 5, map);

        private static World Start()
        {
            var world = Create();
            Accept(world.ConfigureMapObjective(World.IndependenceMode));
            return world;
        }

        private static EntityState FindWorker(World world) => world.Entities.First(e => e.Alive && e.owner == 0 && e.Worker);

        private static EntityState FindFood(World world, EntityState worker) => world.Entities
            .Where(e => e.Alive && e.def.id == "berry" && world.IsVisible(worker.owner, e))
            .OrderBy(e => (e.position - worker.position).sqrMagnitude).First();

        private static GameCommand Gather(EntityState worker, EntityState food) => new GameCommand
        {
            player = worker.owner, kind = CommandKind.Order, order = OrderKind.Gather, actors = new[] { worker.id }, target = food.id
        };

        private static GameCommand Ship() => new GameCommand { player = 0, kind = CommandKind.Ship, item = "food_crates" };

        private static GameCommand Build(EntityState worker, string building, Vector2 point) => new GameCommand
        {
            player = 0, kind = CommandKind.Build, actors = new[] { worker.id }, item = building, point = point
        };

        private static EntityState BuildPaid(World world, string building)
        {
            var worker = FindWorker(world);
            var points = Enumerable.Range(3, 39).SelectMany(x => Enumerable.Range(3, 46).Select(y => new Vector2(x, y)));
            var point = points.OrderBy(p => (p - worker.position).sqrMagnitude)
                .First(p => world.CanBuild(0, building, p) == "");
            int cursor = world.Entities.Count;
            Accept(world.Issue(Build(worker, building, point)));
            return world.Entities.Skip(cursor).Single(e => e.owner == 0 && e.def.id == building);
        }

        private static EntityState Post(World world, int site) =>
            world.Spawn("trade_post", 0, world.Get(world.TradeSockets[site].entity).position);

        private static SimEvent WaitDelivery(World world, EntityState post)
        {
            int cursor = world.Events.Count;
            SimEvent receipt = null;
            TickUntil(world, () =>
            {
                for (; cursor < world.Events.Count; cursor++)
                    if (world.Events[cursor].kind == "TradeDelivery" && world.Events[cursor].entity == post.id)
                    { receipt = world.Events[cursor]; return true; }
                return false;
            });
            return receipt;
        }

        private static void AssertNoHomeCity(PlayerState player)
        {
            Assert.AreEqual(0, player.xp);
            Assert.AreEqual(0, player.xpLevels);
            Assert.AreEqual(0, player.shipmentTokens);
            Assert.AreEqual(0, player.shipsSent);
            Assert.IsEmpty(player.sentCards);
            Assert.IsEmpty(player.shipments);
        }

        private static LanCommandAck Submit(LanAuthority authority, GameCommand command, int sequence)
        {
            var request = new LanCommandRequest
            {
                matchId = Match, epoch = Epoch, peerId = "independence-host", generation = 1, sequence = sequence,
                operation = LanOperation.Command, command = command
            };
            Assert.IsFalse(authority.Submit(Wire("command", request)).terminal);
            return authority.Drain(0, 2).Single();
        }

        private static void Step(MatchSimulation simulation, int steps)
        {
            for (int step = 0; step < steps; step++) Assert.IsTrue(simulation.Step());
        }

        private static void TickUntil(World world, Func<bool> predicate, int steps = 1800)
        {
            for (int step = 0; step < steps && !predicate() && !world.IsMatchEnded; step++)
                world.Tick(MatchSimulation.StepSeconds);
            Assert.IsTrue(predicate(), "Condition timed out at " + world.Time);
        }

        private static string State(World world, bool events = true) => JsonUtility.ToJson(world.CaptureState(events));
        private static void AssertCost(Cost expected, Cost actual)
        {
            Assert.AreEqual(expected.food, actual.food, .001f);
            Assert.AreEqual(expected.wood, actual.wood, .001f);
            Assert.AreEqual(expected.coin, actual.coin, .001f);
        }

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);
        private static T Wire<T>(string kind, T data) => LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind, data, Match, Epoch)));
    }
}
