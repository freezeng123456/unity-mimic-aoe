using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class Swedish106Tests
    {
        private const string Sweden = "swedish", Torp = "torp", Carolean = "carolean", Cannon = "leather_cannon";
        private const string Match = "swedish106-match", Epoch = "swedish106-epoch";
        private static readonly Vector2 Site = new Vector2(42, 25);

        [Test]
        public void PaidTorpReplacesHouseAndCollectsOnlyWhileCompleteAndAlive()
        {
            var world = Arena();
            var player = world.Players[0];
            var worker = world.Spawn("villager", 0, Site + new Vector2(-5, 0));
            var tree = Source(world, "tree", Site + new Vector2(5, 0));
            world.Fog.Tick(world.Entities);
            Assert.AreEqual("", world.CanBuild(0, Torp, Site));
            Assert.IsNotEmpty(world.CanBuild(0, "house", Site));
            Assert.IsNotEmpty(world.CanBuild(1, Torp, Site));
            Assert.IsTrue(world.EntityAvailable(1, world.Rules.Entity("house")));

            int capacity = player.populationCap;
            float wood = player.resources.wood;
            var torp = QueueBuilding(world, worker, Torp, Site);
            Assert.AreEqual(125, torp.paidConstruction.wood);
            Assert.AreEqual(wood - 125, player.resources.wood);
            Assert.IsFalse(torp.Complete);
            Assert.AreEqual("Leave at least 6 between your Torps", world.CanBuild(0, Torp, Site + new Vector2(0, 5)));
            Tick(world, 10);
            Assert.AreEqual(capacity, player.populationCap);
            Assert.AreEqual(100, tree.remaining);
            Assert.AreEqual(0, player.passiveIncome.wood);
            Assert.IsFalse(world.Events.Any(e => e.kind == "TorpGardenPlanted"));

            Until(world, () => torp.Complete && player.passiveIncome.wood > 0);
            Assert.AreEqual(capacity + 10, player.populationCap);
            Assert.AreEqual(100 - tree.remaining, player.passiveIncome.wood, .001f);
            Assert.AreEqual(wood - 125 + player.passiveIncome.wood, player.resources.wood, .01f);
            var planted = world.Events.Single(e => e.kind == "TorpGardenPlanted" && e.entity == torp.id);
            var garden = world.Get(planted.target);
            Assert.AreEqual("berry", garden.def.id);
            Assert.AreEqual(-1, garden.owner);
            Assert.IsTrue(garden.Alive);
            Assert.LessOrEqual(Vector2.Distance(torp.position, garden.position), World.TorpCollectionRadius);
            Assert.AreEqual(125, garden.remaining + player.passiveIncome.food, .001f);
            Assert.IsTrue(world.Events.Any(e => e.kind == "TorpIncome" && e.entity == torp.id && e.target == garden.id));

            float remaining = tree.remaining;
            wood = player.resources.wood;
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Demolish, actors = new[] { torp.id } }));
            Tick(world, 30);
            Assert.AreEqual(capacity, player.populationCap);
            Assert.AreEqual(remaining, tree.remaining);
            Assert.AreEqual(wood, player.resources.wood);
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "TorpGardenPlanted"));
        }

        [Test]
        public void TorpSelectsOneNearestNaturalSourcePerResourceAndSwitchesAfterDepletion()
        {
            var world = Arena();
            world.Spawn(Torp, 0, Site);
            var near = Source(world, "tree", Site + new Vector2(4, 0), 1);
            var next = Source(world, "tree", Site + new Vector2(0, 7));
            var berry = Source(world, "berry", Site + new Vector2(-5, 0));
            var mine = Source(world, "mine", Site + new Vector2(0, -6));
            var distant = Source(world, "tree", Site + new Vector2(9, 0));
            var deer = Source(world, "deer", Site + new Vector2(-3, 2));
            var crate = world.Spawn("crate_wood", 0, Site + new Vector2(3, 1));
            float crateAmount = crate.remaining;

            Until(world, () => near.remaining < 1);
            Assert.Less(near.remaining, 1);
            Assert.Less(berry.remaining, 100);
            Assert.Less(mine.remaining, 100);
            Assert.AreEqual(100, next.remaining);
            Until(world, () => !near.Alive && next.remaining < 100);
            Assert.AreEqual(1, Depletions(world, near));
            Assert.AreEqual(100, distant.remaining);
            Assert.AreEqual(100, deer.remaining);
            Assert.AreEqual(crateAmount, crate.remaining);
            var income = world.Players[0].passiveIncome;
            Assert.AreEqual(101 - next.remaining, income.wood, .001f);
            Assert.AreEqual(100 - berry.remaining, income.food, .001f);
            Assert.AreEqual(100 - mine.remaining, income.coin, .001f);
        }

        [Test]
        public void TwoTorpsAndAWorkerShareOneFiniteDepositWithoutOverpaying()
        {
            var world = Arena(Sweden);
            world.Spawn(Torp, 0, Site + new Vector2(-6, 0));
            world.Spawn(Torp, 1, Site + new Vector2(6, 0));
            var mine = Source(world, "mine", Site, 4);
            var worker = world.Spawn("villager", 0, Site + new Vector2(0, -1.5f));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(Order(worker, OrderKind.Gather, mine.id)));

            Until(world, () => !mine.Alive);
            var first = world.Players[0];
            var second = world.Players[1];
            Assert.Greater(first.passiveIncome.coin, 0);
            Assert.Greater(second.passiveIncome.coin, 0);
            Assert.Greater(first.gathered.coin, 0);
            Assert.AreEqual(4, first.passiveIncome.coin + second.passiveIncome.coin + first.gathered.coin, .001f);
            Assert.AreEqual(1, Depletions(world, mine));
            float firstCoin = first.resources.coin, secondCoin = second.resources.coin;
            Tick(world, 30);
            Assert.AreEqual(firstCoin, first.resources.coin);
            Assert.AreEqual(secondCoin, second.resources.coin);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ACloserResourceAcrossWaterOrBlockedTerrainIsSkipped(bool river)
        {
            var rules = Catalog.Load();
            var document = new ScenarioDocument
            {
                id = "swedish-barrier", name = "Torp barrier", rulesHash = SnapshotCodec.RulesHash(rules),
                starts = new[]
                {
                    new ScenarioStart { player = 0, team = 0, civilization = Sweden,
                        town = new Vector2(20, 20), explorer = new Vector2(27, 24) },
                    new ScenarioStart { player = 1, team = 1, civilization = "coast",
                        town = new Vector2(108, 108), explorer = new Vector2(101, 104) }
                }
            };
            if (river)
                document.rivers = new[] { new ScenarioRiver { id = "river", smooth = false,
                    points = new[] { new Vector2(64, -5), new Vector2(64, 133) }, halfWidths = new[] { 1f, 1f } } };
            else
                for (int y = 0; y < 128; y++) document.surfaces[64 + y * 128] = 3;
            var world = new World(rules, document, new[] { Sweden, "coast" }, new[] { 0, 1 });
            var bank = new Vector2(60, 50);
            var across = new Vector2(67, 50);
            var center = new Vector2(64, 50);
            Assert.IsFalse(world.Layout.IsWater(bank) || world.Layout.IsWater(across));
            Assert.IsFalse(world.Layout.IsTerrainBlocked(bank) || world.Layout.IsTerrainBlocked(across));
            Assert.IsTrue(river ? world.Layout.IsWater(center) : world.Layout.IsTerrainBlocked(center));
            world.Spawn(Torp, 0, bank);
            var excluded = Source(world, "tree", across);
            var sameBank = Source(world, "tree", bank + new Vector2(0, 7.5f));
            Tick(world, 30);
            Assert.AreEqual(100, excluded.remaining);
            Assert.Less(sameBank.remaining, 100);
        }

        [Test]
        public void AgeTwoFoundryAndBarracksTrainTheirPaidSwedishSpecialists()
        {
            var world = Arena();
            var player = world.Players[0];
            var worker = world.Spawn("villager", 0, Site);
            world.Fog.Tick(world.Entities);
            Assert.AreEqual("Requires age 2", world.CanBuild(0, "foundry", Site + new Vector2(6, 0)));
            var route = world.AgeChoices(0, 2).Single(c => c.id == "swedish_quartermaster_2");
            player.resources = world.Rules.Age(2).cost;
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.AdvanceAge,
                actors = new[] { world.Entities.First(e => e.owner == 0 && e.def.id == "town").id }, choice = route.id }));
            Assert.AreEqual(new Cost(), player.resources);
            Until(world, () => player.age == 2);
            Assert.IsTrue(world.Events.Any(e => e.kind == "AgeRouteChosen" && e.message == route.id));
            player.resources = new Cost(1000, 1000, 1000);

            var barracks = QueueBuilding(world, worker, "barracks", Site + new Vector2(-6, 0));
            Until(world, () => barracks.Complete);
            var foundry = QueueBuilding(world, worker, "foundry", Site + new Vector2(6, 0));
            Until(world, () => foundry.Complete);
            Assert.IsFalse(world.Issue(Train(barracks, "musketeer")).accepted);
            Assert.IsFalse(world.EntityAvailable(1, world.Rules.Entity(Carolean)));
            Assert.IsFalse(world.EntityAvailable(1, world.Rules.Entity(Cannon)));
            Assert.IsTrue(world.EntityAvailable(1, world.Rules.Entity("musketeer")));
            QueuePaid(world, barracks, Carolean);
            QueuePaid(world, foundry, Cannon);
            Until(world, () => Trained(world, barracks, Carolean) && Trained(world, foundry, Cannon));
            Assert.AreEqual(0, player.reservedPopulation);
        }

        [Test]
        public void CaroleanMeleeCountersCavalryAndLeatherCannonSplashesEnemyInfantry()
        {
            Assert.Greater(CaroleanStrike("hussar"), CaroleanStrike("musketeer") * 1.5f);

            var world = Arena();
            var cannon = world.Spawn(Cannon, 0, Site);
            var target = world.Spawn("musketeer", 1, Site + new Vector2(8, 0));
            var near = world.Spawn("musketeer", 1, target.position + new Vector2(0, 1.5f));
            var friendly = world.Spawn("villager", 0, target.position + new Vector2(0, -1.5f));
            var far = world.Spawn("musketeer", 1, target.position + new Vector2(5, 0));
            foreach (var unit in new[] { target, near, friendly, far }) Accept(world.Issue(Order(unit, OrderKind.Hold)));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(Order(cannon, OrderKind.Attack, target.id)));
            Until(world, () => Damage(world, cannon, target) > 0 && Damage(world, cannon, near) > 0);
            Assert.IsTrue(world.Events.Any(e => e.kind == "Impact" && e.entity == cannon.id && e.target == target.id));
            Assert.Greater(Damage(world, cannon, target), Damage(world, cannon, near));
            Assert.AreEqual(0, Damage(world, cannon, friendly));
            Assert.AreEqual(0, Damage(world, cannon, far));
        }

        [TestCase("card_swedish_blueberries", "berry", 1.35f)]
        [TestCase("card_swedish_engelsberg", "mine", 1.5f)]
        [TestCase("card_swedish_northern_forests", "tree", 1.6f)]
        public void ShippedTorpUpgradeAffectsOnlyTheNamedFiniteResource(string cardId, string boostedSource, float multiplier)
        {
            var world = Arena();
            var player = world.Players[0];
            player.age = world.Rules.cards.Single(c => c.id == cardId).age;
            world.Spawn(Torp, 0, Site);
            var sources = new[]
            {
                Source(world, "tree", Site + new Vector2(5, 0)),
                Source(world, "berry", Site + new Vector2(-5, 0)),
                Source(world, "mine", Site + new Vector2(0, 5))
            };
            var amounts = sources.Select(e => e.remaining).ToArray();
            Tick(world, 30);
            var before = sources.Select((e, i) => amounts[i] - e.remaining).ToArray();
            player.deck.Clear();
            player.deck.Add(cardId);
            Assert.IsEmpty(world.ValidateDeck(0, player.deck));
            world.AwardXp(0, world.ShipmentXpThreshold(0), 0, "Torp test shipment");
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Ship, item = cardId }));
            Until(world, () => world.Events.Any(e => e.kind == "ShipmentArrived" && e.player == 0));
            amounts = sources.Select(e => e.remaining).ToArray();
            Tick(world, 30);
            for (int i = 0; i < sources.Length; i++)
            {
                Assert.Greater(before[i], 0);
                float expected = before[i] * (sources[i].def.id == boostedSource ? multiplier : 1);
                Assert.AreEqual(expected, amounts[i] - sources[i].remaining, .005f, sources[i].def.id);
            }
        }

        [Test]
        public void IndependenceBuysTheTorpMiningUpgradeAtTheMarketWithoutHomeCity()
        {
            var world = Arena();
            Accept(world.ConfigureMapObjective(World.IndependenceMode));
            var player = world.Players[0];
            player.age = 2;
            player.resources = new Cost(1000, 1000, 1000);
            var worker = world.Spawn("villager", 0, Site);
            var torp = world.Spawn(Torp, 0, Site + new Vector2(-6, 0));
            var mine = Source(world, "mine", Site + new Vector2(-10, 0));
            world.Fog.Tick(world.Entities);
            var market = QueueBuilding(world, worker, "market", Site + new Vector2(6, 0));
            Until(world, () => market.Complete);
            Assert.AreEqual(.30f, world.TorpIncomeRates(torp).coin, .001f);

            var technology = world.Rules.Tech("swedish_engelsberg");
            Assert.AreEqual("market", world.ResearchBuilding(technology));
            var cost = world.ResearchCost(technology);
            Assert.Greater(cost.wood + cost.coin, 0);
            var before = player.resources;
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Research,
                actors = new[] { market.id }, item = technology.id }));
            Assert.AreEqual(cost, market.queue.Single().paid);
            Assert.AreEqual(before, player.resources + cost);
            Assert.IsFalse(world.Issue(new GameCommand { player = 0, kind = CommandKind.Ship,
                item = "card_swedish_engelsberg" }).accepted);
            Until(world, () => player.technologies.Contains(technology.id));
            int cursor = world.Events.Count;
            Until(world, () => world.Events.Skip(cursor).Any(e => e.kind == "TorpIncome" && e.target == mine.id));
            var receipt = world.Events.Skip(cursor).Single(e => e.kind == "TorpIncome" && e.target == mine.id);
            Assert.AreEqual(.45f, receipt.amount, .001f);
        }

        [Test]
        public void GardenRetriesAfterBlockedSpaceSurvivesSnapshotAndLan()
        {
            var world = Arena();
            var worker = world.Spawn("villager", 0, Site + new Vector2(-5, 0));
            world.Fog.Tick(world.Entities);
            var torp = QueueBuilding(world, worker, Torp, Site);
            Until(world, () => torp.Complete);
            Assert.IsFalse(world.Events.Any(e => e.kind == "TorpGardenPlanted" && e.entity == torp.id));

            var blockers = Enumerable.Range(-3, 7)
                .SelectMany(x => Enumerable.Range(-3, 7).Select(y => new Vector2(x * 2, y * 2)))
                .Where(offset => offset.sqrMagnitude >= 8)
                .Select(offset => Source(world, "tree", Site + offset).id).ToArray();
            Tick(world, 20);
            Assert.IsFalse(world.Events.Any(e => e.kind == "TorpGardenPlanted" && e.entity == torp.id));
            Assert.AreEqual(1, torp.queue.Count);
            Assert.IsFalse(world.Issue(new GameCommand { player = 0, kind = CommandKind.CancelQueue,
                actors = new[] { torp.id }, index = 0 }).accepted);

            var cold = World.Restore(world.Rules, world.CaptureState());
            var queues = new LanQueueTracker();
            var replica = new LanReplica(world.Rules);
            var pending = LanProjection.Full(world, Match, Epoch, 1, 0, queues.Capture(world));
            replica.Install(Wire("full", pending));
            Assert.AreEqual(State(world, false), State(replica.World, false));

            foreach (int blocker in blockers)
            {
                world.Remove(world.Get(blocker));
                cold.Remove(cold.Get(blocker));
            }
            Tick(world, 30);
            Tick(cold, 30);
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "TorpGardenPlanted" && e.entity == torp.id));
            Assert.AreEqual(State(world), State(cold));
            var planted = LanProjection.Full(world, Match, Epoch, 2, 30, queues.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(pending, planted, world.Events))), replica.Error);
            Assert.AreEqual(State(world, false), State(replica.World, false));
        }

        [Test]
        public void PaidTorpAndFiniteDepletionRemainIdenticalThroughColdSaveReplayAndLan()
        {
            var world = Arena();
            var worker = world.Spawn("villager", 0, Site + new Vector2(-5, 0));
            var tree = Source(world, "tree", Site + new Vector2(5, 0), 7);
            world.Fog.Tick(world.Entities);
            var simulation = new MatchSimulation(world);
            var identity = ReplayIdentity.Create(world.Rules, "swedish-106", "swedish-build", "swedish-unity");
            using var recorder = new ReplayRecorder(simulation, identity, segmentId: "swedish106-segment", anchorInterval: 100);
            var replica = new LanReplica(world.Rules);
            var queueTracker = new LanQueueTracker();
            var initial = LanProjection.Full(world, Match, Epoch, 1, 0, queueTracker.Capture(world));
            replica.Install(Wire("full", initial));
            var authority = new LanAuthority(world, Match, Epoch, recorder.Issue, (paused, reason) => recorder.Pause(paused, reason));
            authority.BindPeer("swedish-host", 0, 1);
            var request = new LanCommandRequest
            {
                matchId = Match, epoch = Epoch, peerId = "swedish-host", generation = 1, sequence = 1,
                operation = LanOperation.Command, command = Build(worker, Torp, Site)
            };
            Assert.IsFalse(authority.Submit(Wire("command", request)).terminal);
            Assert.IsTrue(authority.Drain(0, 2).Single().accepted);
            for (int i = 0; i < 500 && world.Players[0].passiveIncome.wood < 2; i++) Step(simulation, 1);
            Assert.GreaterOrEqual(world.Players[0].passiveIncome.wood, 2);
            Assert.IsTrue(tree.Alive);
            var inProgress = LanProjection.Full(world, Match, Epoch, 2, simulation.StepCount, queueTracker.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(initial, inProgress, world.Events))), replica.Error);
            Assert.AreEqual(State(world, false), State(replica.World, false));

            string directory = Path.Combine(Path.GetTempPath(), "frontier-swedish-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string path = MatchSaveStore.SlotPath(directory, 1);
                MatchSaveStore.Write(path, new SavedMatch
                {
                    matchId = Match, appVersion = "1.0.6", world = world.CaptureState(), simulation = simulation.CaptureState(),
                    cameraPosition = new Vector3(50, 30, 20), cameraFocus = Site, cameraSize = 18
                });
                Assert.AreEqual("gzip-base64", JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path)).encoding);
                var save = MatchSaveStore.Read(path, "1.0.6");
                var cold = World.Restore(world.Rules, save.world);
                var resumed = MatchSimulation.Restore(cold, save.simulation);
                Assert.AreEqual(State(world), State(cold));
                Step(simulation, 400);
                Step(resumed, 400);
                Assert.IsFalse(tree.Alive);
                Assert.AreEqual(7, world.Players[0].passiveIncome.wood, .001f);
                Assert.AreEqual(1, Depletions(world, tree));
                Assert.AreEqual(State(world), State(cold));
                var finished = LanProjection.Full(world, Match, Epoch, 3, simulation.StepCount, queueTracker.Capture(world));
                Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(inProgress, finished, world.Events))), replica.Error);
                Assert.AreEqual(State(world, false), State(replica.World, false));

                string replayPath = Path.Combine(directory, "swedish.replay");
                ReplayStore.Write(replayPath, recorder.Finish(), world.Rules, identity);
                using var replay = new ReplaySession(world.Rules, ReplayStore.Read(replayPath, world.Rules, identity), identity);
                Assert.IsTrue(replay.Seek(simulation.StepCount), replay.Error);
                Assert.IsTrue(replay.Verified, replay.Error);
                Assert.AreEqual(State(world), State(replay.World));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private static World Arena(string opponent = "coast")
        {
            var world = new World(Catalog.Load(), 314159, Sweden, opponent, 5, MapTopology.Frontier);
            foreach (var entity in world.Entities.Where(e => e.def.id != "town").ToArray()) world.Remove(entity);
            return world;
        }

        private static EntityState Source(World world, string definition, Vector2 position, float amount = 100)
        {
            var source = world.Spawn(definition, -1, position);
            source.remaining = amount;
            return source;
        }

        private static float CaroleanStrike(string targetId)
        {
            var world = Arena();
            var attacker = world.Spawn(Carolean, 0, Site);
            var target = world.Spawn(targetId, 1, Site + new Vector2(1.4f, 0));
            Accept(world.Issue(Order(target, OrderKind.Hold)));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.ToggleMode, actors = new[] { attacker.id } }));
            Accept(world.Issue(Order(attacker, OrderKind.Attack, target.id)));
            Until(world, () => Damage(world, attacker, target) > 0);
            Assert.IsTrue(world.Events.Any(e => e.kind == "Fire" && e.entity == attacker.id &&
                e.target == target.id && e.message == DamageKind.Melee.ToString()));
            return Damage(world, attacker, target);
        }

        private static float Damage(World world, EntityState attacker, EntityState target) =>
            world.Events.FirstOrDefault(e => e.kind == "Damage" && e.entity == attacker.id && e.target == target.id)?.amount ?? 0;

        private static int Depletions(World world, EntityState source) =>
            world.Events.Count(e => e.kind == "ResourceDepleted" && e.entity == source.id);

        private static EntityState QueueBuilding(World world, EntityState worker, string id, Vector2 position)
        {
            Assert.AreEqual("", world.CanBuild(worker.owner, id, position));
            var player = world.Players[worker.owner];
            var before = player.resources;
            int cursor = world.Entities.Count;
            Accept(world.Issue(Build(worker, id, position)));
            var foundation = world.Entities.Skip(cursor).Single(e => e.owner == worker.owner && e.def.id == id);
            Assert.AreEqual(world.EntityCost(worker.owner, foundation.def), foundation.paidConstruction);
            Assert.AreEqual(before, player.resources + foundation.paidConstruction);
            return foundation;
        }

        private static void QueuePaid(World world, EntityState producer, string id)
        {
            var player = world.Players[producer.owner];
            var definition = world.Rules.Entity(id);
            var before = player.resources;
            int reserved = player.reservedPopulation;
            Accept(world.Issue(Train(producer, id)));
            var cost = world.UnitCost(producer.owner, definition);
            Assert.AreEqual(cost, producer.queue.Last().paid);
            Assert.AreEqual(before, player.resources + cost);
            Assert.AreEqual(reserved + definition.population, player.reservedPopulation);
        }

        private static bool Trained(World world, EntityState producer, string id) =>
            world.Events.Any(e => e.kind == "UnitTrained" && e.entity == producer.id && world.Get(e.target)?.def.id == id);

        private static GameCommand Build(EntityState worker, string id, Vector2 point) =>
            new GameCommand { player = worker.owner, kind = CommandKind.Build, actors = new[] { worker.id }, item = id, point = point };
        private static GameCommand Train(EntityState producer, string id) =>
            new GameCommand { player = producer.owner, kind = CommandKind.Train, actors = new[] { producer.id }, item = id };
        private static GameCommand Order(EntityState actor, OrderKind order, int target = 0) =>
            new GameCommand { player = actor.owner, kind = CommandKind.Order, actors = new[] { actor.id }, order = order, target = target };
        private static string State(World world, bool events = true) => JsonUtility.ToJson(world.CaptureState(events));
        private static T Wire<T>(string kind, T data) => LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind, data, Match, Epoch)));
        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Until(World world, Func<bool> predicate, int steps = 1800)
        {
            for (int i = 0; i < steps && !predicate() && !world.IsMatchEnded; i++) Tick(world, 1);
            Assert.IsTrue(predicate(), "Condition timed out at " + world.Time);
        }

        private static void Tick(World world, int steps)
        {
            for (int i = 0; i < steps; i++) world.Tick(MatchSimulation.StepSeconds);
        }

        private static void Step(MatchSimulation simulation, int steps)
        {
            for (int i = 0; i < steps; i++) Assert.IsTrue(simulation.Step());
        }
    }
}
