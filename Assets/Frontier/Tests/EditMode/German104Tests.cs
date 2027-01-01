using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class German104Tests
    {
        private const string Germany = "german", SettlerWagon = "settler_wagon", Uhlan = "uhlan";
        private const string Swordsman = "doppelsoldner", WarWagon = "war_wagon";
        private const string Homesteads = "german_settler_wagons_1", Patrol = "german_uhlan_patrol_2";
        private const string Farmers = "german_germantown_farmers", FarmersCard = "card_german_germantown_farmers";
        private const string Match = "german104-match", Epoch = "german104-epoch";

        [TestCase(314159)]
        [TestCase(7601)]
        public void EveryStandardMapAndRosterStartsGermanyWithThreeUsableWagons(int seed)
        {
            var rules = Catalog.Load();
            foreach (string map in MapTopology.All)
            for (int players = 2; players <= 4; players++)
            {
                var world = new World(rules, seed, Enumerable.Repeat(Germany, players).ToArray(),
                    Enumerable.Range(0, players).ToArray(), 5, map);
                foreach (var player in world.Players)
                {
                    string label = $"{map} / seed {seed} / {players} players / seat {player.id}";
                    var wagons = world.Entities.Where(e => e.owner == player.id && e.Alive && e.Worker).ToArray();
                    Assert.AreEqual(3, wagons.Length, label);
                    Assert.AreEqual(6, player.usedPopulation, label);
                    Assert.AreEqual(0, player.reservedPopulation, label);
                    Assert.AreEqual("villager", world.WorkerDefinition(player.id).id, label);
                    Assert.AreEqual(rules.Civ(Germany).startingResources, player.resources, label);
                    foreach (var wagon in wagons)
                    {
                        Assert.AreEqual(SettlerWagon, wagon.def.id, label);
                        Assert.AreEqual(2, wagon.def.population, label);
                        Assert.IsFalse(wagon.Military, label);
                        Assert.IsFalse(world.IsWater(wagon.position), label);
                        Assert.IsTrue(world.Navigation.IsWalkable(wagon.position, wagon.def.radius), label);
                        Assert.Less(Vector2.Distance(wagon.position, world.OpeningTownPosition(player.id)), 18, label);
                    }
                    for (int i = 0; i < wagons.Length; i++)
                    for (int j = i + 1; j < wagons.Length; j++)
                        Assert.GreaterOrEqual(Vector2.Distance(wagons[i].position, wagons[j].position) + .001f,
                            wagons[i].def.radius + wagons[j].def.radius, label);
                }
            }
        }

        [Test]
        public void OpeningWagonsActuallyGatherFasterAndTownStillTrainsOrdinarySettlers()
        {
            var world = Start();
            var p = world.Players[0];
            var town = Own(world, "town");
            var wagon = Own(world, SettlerWagon);
            var berry = world.Entities.Where(e => e.Alive && e.def.id == "berry" && world.IsVisible(0, e))
                .OrderBy(e => (e.position - wagon.position).sqrMagnitude).First();

            Assert.IsFalse(world.Issue(Train(town, SettlerWagon)).accepted);
            QueuePaid(world, town, "villager");
            Assert.AreEqual(1, p.reservedPopulation);
            Until(world, () => Count(world, "villager") == 1);
            var settler = Own(world, "villager");
            Assert.AreEqual(3, Count(world, SettlerWagon));
            Assert.AreEqual(7, p.usedPopulation);
            Assert.AreEqual(0, p.reservedPopulation);
            Assert.AreEqual(world.GatherRate(settler, berry) * 1.8f, world.GatherRate(wagon, berry), .0001f);

            var before = p.resources.food;
            float remains = berry.remaining;
            Accept(world.Issue(Order(wagon, OrderKind.Gather, berry.id)));
            Until(world, () => wagon.IsWorkingAt(world.Time));
            var settled = p.resources.food;
            for (int step = 0; step < 20; step++) world.Tick(MatchSimulation.StepSeconds);
            float expected = world.GatherRate(wagon, berry) * MatchSimulation.StepSeconds * 20;
            Assert.AreEqual(expected, p.resources.food - settled, .02f);
            Assert.AreEqual(remains - berry.remaining, p.resources.food - before, .02f);
            Assert.IsTrue(world.Events.Any(e => e.kind == "Gather" && e.entity == wagon.id && e.target == berry.id));

            var cache = world.Treasures.Where(t => t.guards.Count == 0 && world.IsVisible(0, world.Get(t.entity)))
                .Select(t => world.Get(t.entity)).OrderBy(e => (e.position - wagon.position).sqrMagnitude).First();
            int crates = Count(world, "crate_wood");
            Assert.IsFalse(world.Issue(Order(settler, OrderKind.Claim, cache.id)).accepted);
            Accept(world.Issue(Order(wagon, OrderKind.Claim, cache.id)));
            Until(world, () => !cache.Alive);
            Assert.AreEqual(crates + 1, Count(world, "crate_wood"));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "TreasureClaimed" &&
                e.entity == cache.id && e.target == wagon.id));
        }

        [Test]
        public void GermanExperienceIsMoreExpensiveAndEscortCountsFollowTheCardAge()
        {
            var world = Start();
            for (int level = 0; level < 3; level++)
            {
                float ordinary = world.Rules.initialXp + world.Rules.xpIncrease * level;
                Assert.AreEqual(ordinary * 1.1f, world.ShipmentXpThreshold(0), .0001f);
                Assert.AreEqual(ordinary, world.ShipmentXpThreshold(1), .0001f);
                world.AwardXp(0, ordinary, 0, "German threshold fixture");
                world.AwardXp(1, ordinary, 0, "Ordinary threshold fixture");
                Assert.AreEqual(level, world.Players[0].shipmentTokens);
                Assert.AreEqual(level + 1, world.Players[1].shipmentTokens);
                world.AwardXp(0, ordinary * .1f, 0, "Finish German shipment threshold");
                Assert.AreEqual(level + 1, world.Players[0].shipmentTokens);
            }
            world.Players[0].age = 5;
            int[] escorts = { 0, 2, 3, 4, 4 };
            for (int age = 1; age <= 5; age++)
            {
                var card = DeckLibrary.Available(world.Rules, Germany).First(c => c.age == age);
                Assert.AreEqual(escorts[age - 1], world.ShipmentEscortCount(0, card));
                Assert.AreEqual(0, world.ShipmentEscortCount(1, card));
            }

            SetDeck(world, Homesteads, Patrol);
            Send(world, Homesteads, earnXp: false);
            Until(world, () => world.Players[0].shipments.Count == 0);
            Assert.AreEqual(5, Count(world, SettlerWagon));
            Assert.AreEqual(0, Count(world, Uhlan), "An Age-I card stays unescorted when sent late.");
            Send(world, Patrol, earnXp: false);
            Until(world, () => world.Players[0].shipments.Count == 0);
            Assert.AreEqual(4, Count(world, Uhlan), "Two Uhlans are the cargo and two are the Age-II escort.");
            Assert.AreEqual(2, Arrivals(world));
        }

        [Test]
        public void EscortedCratesWaitForRealHousingAndLandingSpaceBeforeAnyPartArrives()
        {
            var world = Start();
            var p = world.Players[0];
            p.age = 2;
            const string card = "coin_supply_2";
            SetDeck(world, card, "wood_supply_2");
            int escortPopulation = 2 * world.Rules.Entity(Uhlan).population;
            int pressure = p.populationCap - p.usedPopulation - escortPopulation + 1;
            for (int i = 0; i < pressure; i++)
                world.Spawn("villager", 0, new Vector2(45 + i % 5 * 2, 16 + i / 5 * 2));

            Send(world, card);
            Until(world, () => Waiting(world));
            StringAssert.Contains("population", p.shipments.Single().waiting.ToLowerInvariant());
            Assert.AreEqual(0, Count(world, Uhlan));
            Assert.AreEqual(0, Count(world, "crate_coin"));
            Assert.AreEqual(0, Arrivals(world));

            var house = BuildPaid(world, "house");
            Assert.IsTrue(house.Complete);
            Until(world, () => p.shipments.Count == 0);
            Assert.AreEqual(2, Count(world, Uhlan));
            Assert.AreEqual(600, Own(world, "crate_coin").remaining);
            Assert.AreEqual(1, Arrivals(world));

            int woodCrates = Count(world, "crate_wood");
            var town = Own(world, "town");
            var open = world.Navigation.CaptureState();
            world.Navigation.SetBlocked(town.position, 16, true);
            Send(world, "wood_supply_2");
            Until(world, () => Waiting(world));
            Assert.AreEqual(2, Count(world, Uhlan));
            Assert.AreEqual(woodCrates, Count(world, "crate_wood"));
            Assert.AreEqual(1, Arrivals(world));
            world.Navigation.RestoreState(open);
            int cursor = world.Entities.Count;
            Until(world, () => p.shipments.Count == 0);
            var delivered = world.Entities.Skip(cursor).Where(e => e.Alive && e.owner == 0).ToArray();
            Assert.AreEqual(2, delivered.Count(e => e.def.id == Uhlan));
            Assert.AreEqual(600, delivered.Single(e => e.def.id == "crate_wood").remaining);
            AssertClearance(world, delivered);
            Assert.AreEqual(2, Arrivals(world));
        }

        [Test]
        public void NavalCargoAndLandEscortWaitAndLandInTheirOwnChannels()
        {
            const string card = "naval_transport";
            var world = Start(MapTopology.River);
            var p = world.Players[0];
            p.age = 3;
            SetDeck(world, card);
            var dock = world.Spawn("dock", 0, world.Layout.DockSites[0][0]);
            var openWater = world.WaterNavigation.CaptureState();
            world.WaterNavigation.SetBlocked(dock.position, 16, true);
            Send(world, card);
            Until(world, () => Waiting(world));
            Assert.AreEqual(0, Count(world, Uhlan));
            Assert.AreEqual(0, Count(world, "transport_ship"));
            Assert.AreEqual(0, Arrivals(world));

            world.WaterNavigation.RestoreState(openWater);
            var openLand = world.Navigation.CaptureState();
            world.Navigation.SetBlocked(Own(world, "town").position, 16, true);
            world.Tick(MatchSimulation.StepSeconds);
            Assert.IsTrue(Waiting(world));
            Assert.AreEqual(0, Count(world, Uhlan));
            Assert.AreEqual(0, Count(world, "transport_ship"));

            world.Navigation.RestoreState(openLand);
            int cursor = world.Entities.Count;
            Until(world, () => p.shipments.Count == 0);
            var delivered = world.Entities.Skip(cursor).Where(e => e.Alive && e.owner == 0).ToArray();
            var ship = delivered.Single(e => e.def.id == "transport_ship");
            Assert.IsTrue(world.WaterNavigation.IsWalkable(ship.position, ship.def.radius));
            var escorts = delivered.Where(e => e.def.id == Uhlan).ToArray();
            Assert.AreEqual(2, escorts.Length, "The naval card is Age II even though Germany is now Age III.");
            Assert.IsTrue(escorts.All(e => (e.position - Own(world, "town").position).sqrMagnitude < 225));
            AssertClearance(world, escorts);
            Assert.AreEqual(1, Arrivals(world));
            Assert.AreEqual(dock.id, world.Events.Single(e => e.kind == "ShipmentArrived" && e.player == 0).entity);
        }

        [Test]
        public void GermantownFarmersOpensPaidFarmWagonsAndHonorsTheirSeparateCap()
        {
            var world = Start();
            var p = world.Players[0];
            p.age = 3;
            p.resources = new Cost(2000, 2000, 2000);
            var farm = BuildPaid(world, "farm");
            Assert.IsFalse(world.Issue(Train(farm, SettlerWagon)).accepted);
            SetDeck(world, FarmersCard);
            int deliveryCursor = world.Entities.Count;
            Send(world, FarmersCard);
            Until(world, () => p.shipments.Count == 0);
            AssertClearance(world, world.Entities.Skip(deliveryCursor).Where(e => e.owner == 0 && e.Alive).ToArray());
            Assert.IsTrue(p.technologies.Contains(Farmers));
            Assert.AreEqual(4, Count(world, SettlerWagon));
            Assert.AreEqual(3, Count(world, Uhlan));
            Assert.IsFalse(world.Issue(Train(Own(world, "town"), SettlerWagon)).accepted);
            var wagon = world.Rules.Entity(SettlerWagon);
            Assert.AreEqual(20, wagon.trainingLimit);
            QueuePaid(world, farm, SettlerWagon);
            var forged = world.CaptureState();
            forged.entities.Single(e => e.state.id == farm.id).queue.Single().paid = new Cost();
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, forged), "A free Farm Wagon is an invalid receipt.");
            world = World.Restore(world.Rules, world.CaptureState());
            farm = world.Get(farm.id);
            p = world.Players[0];
            Until(world, () => farm.queue.Count == 0);
            Assert.AreEqual(5, Count(world, SettlerWagon));
            Assert.IsTrue(world.Events.Any(e => e.kind == "UnitTrained" && e.entity == farm.id && world.Get(e.target)?.def.id == SettlerWagon));

            for (int i = 5; i < 19; i++)
                world.Spawn(SettlerWagon, 0, new Vector2(46 + i % 7 * 2, 18 + i / 7 * 2));
            p.populationCap = world.Rules.populationLimit;
            QueuePaid(world, farm, SettlerWagon);
            var blocked = world.Issue(Train(farm, SettlerWagon));
            Assert.IsFalse(blocked.accepted);
            StringAssert.Contains("limit", blocked.reason);
            Assert.AreEqual(20, world.UnitCountIncludingProduction(0, SettlerWagon));
            var overCap = world.CaptureState();
            var savedFarm = overCap.entities.Single(e => e.state.id == farm.id);
            savedFarm.queue = new[] { savedFarm.queue[0], SnapshotCodec.Clone(savedFarm.queue[0]) };
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, overCap), "A cold queue cannot exceed the German Wagon cap.");
        }

        [Test]
        public void GermanAgeRoutesPaidSpecialistsAndDecksAreDistinctAndLegal()
        {
            var world = Start();
            var p = world.Players[0];
            var rules = world.Rules;
            Assert.AreEqual(2,world.AgeChoices(0,2).Count);
            Assert.AreEqual(3,world.AgeChoices(0,3).Count);
            Assert.AreEqual(3,world.AgeChoices(0,4).Count);
            Assert.IsTrue(world.AgeChoices(0,3).Any(choice=>choice.id=="german_free_companies_3"));
            Assert.IsTrue(world.AgeChoices(0,4).Any(choice=>choice.id=="german_mobile_arsenal_4"));
            CollectionAssert.AreEquivalent(new[] { "german_treasurer_5", "german_general_5", "mercenary_contractor_german_5" },
                world.AgeChoices(0, 5).Select(choice => choice.id));
            Assert.GreaterOrEqual(DeckLibrary.Available(rules, Germany).Count(c => c.civilization == Germany), 12);
            foreach (string preset in new[] { "economy", "military", "technology" })
            {
                var deck = DeckLibrary.Preset(rules, Germany, preset);
                Assert.AreEqual(25, deck.Count);
                Assert.IsEmpty(world.ValidateDeck(0, deck));
                CollectionAssert.IsSubsetOf(new[] { Homesteads, Patrol, FarmersCard, "german_war_wagon_column_3" }, deck);
            }

            AdvanceAge(world, "german_quartermaster_2", 2);
            Until(world, () => Count(world, SettlerWagon) == 4);
            Assert.AreEqual(0, Arrivals(world), "A politician reward is separate from a shipment escort.");
            p.resources = new Cost(3000, 3000, 3000);
            var stable = BuildPaid(world, "stable");
            var barracks = BuildPaid(world, "barracks");
            Assert.IsFalse(world.Issue(Train(stable, "hussar")).accepted);
            Assert.IsFalse(world.Issue(Train(stable, WarWagon)).accepted);
            QueuePaid(world, stable, Uhlan);
            QueuePaid(world, barracks, Swordsman);
            Until(world, () => stable.queue.Count == 0 && barracks.queue.Count == 0);
            AdvanceAge(world, world.AgeChoices(0, 3).First().id, 3);
            p.resources = new Cost(3000, 3000, 3000);
            QueuePaid(world, stable, WarWagon);
            Until(world, () => stable.queue.Count == 0);
            Assert.IsTrue(world.Events.Any(e => e.kind == "UnitTrained" && e.entity == stable.id && world.Get(e.target)?.def.id == WarWagon));
            foreach (string id in new[] { SettlerWagon, Uhlan, Swordsman, WarWagon })
                Assert.IsFalse(world.EntityAvailable(1, rules.Entity(id)), id);
        }

        [Test]
        public void GermanSweepsHitOnlyNearbyEnemiesAndWarWagonShotsCounterCavalry()
        {
            var world = Arena();
            var attacker = world.Spawn(Swordsman, 0, new Vector2(40, 25));
            var target = world.Spawn("hussar", 1, new Vector2(41.4f, 25));
            var nearby = world.Spawn("hussar", 1, new Vector2(41.4f, 26.4f));
            var friendly = world.Spawn("villager", 0, new Vector2(41.4f, 23.6f));
            var far = world.Spawn("hussar", 1, new Vector2(49, 25));
            foreach (var actor in new[] { target, nearby, friendly, far }) Accept(world.Issue(Order(actor, OrderKind.Hold)));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(Order(attacker, OrderKind.Attack, target.id)));
            Until(world, () => world.Events.Any(e => e.kind == "MeleeAreaHit" && e.entity == attacker.id));
            Assert.Greater(FirstDamage(world, attacker, target), FirstDamage(world, attacker, nearby));
            Assert.IsFalse(world.Events.Any(e => e.kind == "Damage" && e.entity == attacker.id &&
                (e.target == friendly.id || e.target == far.id)));
            Assert.Greater(WagonShot("hussar"), WagonShot("musketeer") * 1.5f);

            var lancer = world.Rules.Entity(Uhlan);
            var hussar = world.Rules.Entity("hussar");
            Assert.Less(lancer.hp, hussar.hp);
            Assert.Greater(lancer.damage, hussar.damage);
        }

        [Test]
        public void ColdSaveReplayAndLanDeliverOneEscortedPayload()
        {
            var world = Start();
            var p = world.Players[0];
            p.age = 2;
            SetDeck(world, Patrol);
            world.AwardXp(0, world.ShipmentXpThreshold(0), 0, "Earn queued shipment");
            var simulation = new MatchSimulation(world);
            var identity = ReplayIdentity.Create(world.Rules, "german-104", "german-build", "german-unity");
            using var recorder = new ReplayRecorder(simulation, identity, segmentId: "german104-segment", anchorInterval: 100);
            var replica = new LanReplica(world.Rules);
            var queueTracker = new LanQueueTracker();
            var initial = LanProjection.Full(world, Match, Epoch, 1, 0, queueTracker.Capture(world));
            replica.Install(Wire("full", initial));
            var authority = new LanAuthority(world, Match, Epoch, recorder.Issue, (paused, reason) => recorder.Pause(paused, reason));
            authority.BindPeer("german-host", 0, 1);
            var request = new LanCommandRequest
            {
                matchId = Match, epoch = Epoch, peerId = "german-host", generation = 1, sequence = 1,
                operation = LanOperation.Command, command = Ship(Patrol)
            };
            Assert.IsFalse(authority.Submit(Wire("command", request)).terminal);
            Assert.IsTrue(authority.Drain(0, 2).Single().accepted);
            Step(simulation, 15);
            Assert.AreEqual(Patrol, p.shipments.Single().card);
            var inFlight = LanProjection.Full(world, Match, Epoch, 2, simulation.StepCount, queueTracker.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(initial, inFlight, world.Events))), replica.Error);
            Assert.AreEqual(State(world, false), State(replica.World, false));
            Assert.AreEqual(0, Count(replica.World, Uhlan));

            var directory = Path.Combine(Path.GetTempPath(), "frontier-german-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string path = MatchSaveStore.SlotPath(directory, 1);
                MatchSaveStore.Write(path, new SavedMatch
                {
                    matchId = Match, appVersion = "1.0.4", world = world.CaptureState(), simulation = simulation.CaptureState(),
                    cameraPosition = new Vector3(50, 30, 20), cameraFocus = new Vector2(52, 24), cameraSize = 18
                });
                Assert.AreEqual("gzip-base64", JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path)).encoding);
                var save = MatchSaveStore.Read(path, "1.0.4");
                var cold = World.Restore(world.Rules, save.world);
                var resumed = MatchSimulation.Restore(cold, save.simulation);
                Assert.AreEqual(State(world), State(cold));
                Step(simulation, 500);
                Step(resumed, 500);
                Assert.AreEqual(4, Count(world, Uhlan));
                Assert.AreEqual(1, Arrivals(world));
                Assert.AreEqual(State(world), State(cold));
                var finished = LanProjection.Full(world, Match, Epoch, 3, simulation.StepCount, queueTracker.Capture(world));
                Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(inFlight, finished, world.Events))), replica.Error);
                Assert.AreEqual(State(world, false), State(replica.World, false));

                string replayPath = Path.Combine(directory, "german.replay");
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

        [Test]
        public void IndependenceHasNoGermanEscortAndCanPayForFarmTraining()
        {
            var world = Start();
            Accept(world.ConfigureMapObjective(World.IndependenceMode));
            Assert.AreEqual(3, Count(world, SettlerWagon));
            var p = world.Players[0];
            p.age = 3;
            p.resources = new Cost(3000, 3000, 3000);
            var farm = BuildPaid(world, "farm");
            var tech = world.Rules.Tech(Farmers);
            Assert.AreEqual("farm", world.ResearchBuilding(tech));
            var cost = world.ResearchCost(tech);
            Assert.Greater(cost.food + cost.wood + cost.coin, 0);
            var wallet = p.resources;
            var research = new GameCommand { player = 0, kind = CommandKind.Research, actors = new[] { farm.id }, item = tech.id };
            Accept(world.Issue(research));
            Assert.AreEqual(wallet, p.resources + cost);
            Until(world, () => p.technologies.Contains(Farmers));
            QueuePaid(world, farm, SettlerWagon);
            Until(world, () => farm.queue.Count == 0);
            Assert.AreEqual(4, Count(world, SettlerWagon));
            world.AwardXp(0, 1000, 0, "Independence has no Home City");
            Assert.AreEqual(0, p.shipmentTokens);
            Assert.AreEqual(0, world.ShipmentEscortCount(0, world.Rules.Card(FarmersCard)));
            Assert.IsFalse(world.Issue(Ship(FarmersCard)).accepted);
            Assert.AreEqual(0, Count(world, Uhlan));
            Assert.AreEqual(0, Arrivals(world));
        }

        private static World Start(string map = MapTopology.Frontier) => new World(Catalog.Load(), 314159, Germany, "coast", 5, map);

        private static World Arena()
        {
            var world = Start();
            foreach (var entity in world.Entities.Where(e => e.def.id != "town").ToArray()) world.Remove(entity);
            return world;
        }

        private static float WagonShot(string targetId)
        {
            var world = Arena();
            var wagon = world.Spawn(WarWagon, 0, new Vector2(40, 25));
            var target = world.Spawn(targetId, 1, new Vector2(48, 25));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(Order(target, OrderKind.Hold)));
            Accept(world.Issue(Order(wagon, OrderKind.Attack, target.id)));
            Until(world, () => world.Events.Any(e => e.kind == "Damage" && e.entity == wagon.id && e.target == target.id));
            var shot = world.Events.First(e => e.kind == "Fire" && e.entity == wagon.id && e.target == target.id);
            Assert.AreEqual(DamageKind.Ranged.ToString(), shot.message);
            return FirstDamage(world, wagon, target);
        }

        private static float FirstDamage(World world, EntityState attacker, EntityState target) =>
            world.Events.First(e => e.kind == "Damage" && e.entity == attacker.id && e.target == target.id).amount;

        private static void AssertClearance(World world, EntityState[] group)
        {
            foreach (var actor in group)
                Assert.IsTrue(world.Navigation.IsWalkable(actor.position, actor.def.radius), actor.def.id);
            for (int i = 0; i < group.Length; i++)
            for (int j = i + 1; j < group.Length; j++)
                Assert.GreaterOrEqual(Vector2.Distance(group[i].position, group[j].position) + .001f,
                    group[i].def.radius + group[j].def.radius, group[i].def.id + " / " + group[j].def.id);
        }

        private static void AdvanceAge(World world, string choice, int age)
        {
            var p = world.Players[0];
            p.resources = world.Rules.Age(age).cost;
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.AdvanceAge,
                actors = new[] { Own(world, "town").id }, choice = choice }));
            Assert.AreEqual(new Cost(), p.resources);
            Until(world, () => p.age == age);
            Assert.IsTrue(world.Events.Any(e => e.kind == "AgeRouteChosen" && e.player == 0 && e.message == choice));
        }

        private static EntityState QueueBuilding(World world, string id)
        {
            var worker = Own(world, SettlerWagon);
            var points = Enumerable.Range(4, 38).SelectMany(x => Enumerable.Range(4, 45).Select(y => new Vector2(x, y)));
            var point = points.OrderBy(pos => (pos - worker.position).sqrMagnitude)
                .First(pos => world.CanBuild(0, id, pos) == "");
            var before = world.Players[0].resources;
            int cursor = world.Entities.Count;
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Build, item = id,
                actors = new[] { worker.id }, point = point }));
            var foundation = world.Entities.Skip(cursor).Single(e => e.owner == 0 && e.def.id == id);
            Assert.AreEqual(world.EntityCost(0, foundation.def), foundation.paidConstruction);
            Assert.AreEqual(before, world.Players[0].resources + foundation.paidConstruction);
            return foundation;
        }

        private static EntityState BuildPaid(World world, string id)
        {
            var building = QueueBuilding(world, id);
            Until(world, () => building.Complete);
            return building;
        }

        private static void QueuePaid(World world, EntityState producer, string id)
        {
            var p = world.Players[producer.owner];
            var definition = world.Rules.Entity(id);
            var before = p.resources;
            int reserved = p.reservedPopulation;
            Accept(world.Issue(Train(producer, id)));
            var cost = world.UnitCost(producer.owner, definition);
            Assert.AreEqual(cost, producer.queue.Last().paid);
            Assert.AreEqual(before, p.resources + cost);
            Assert.AreEqual(reserved + definition.population, p.reservedPopulation);
        }

        private static void SetDeck(World world, params string[] cards)
        {
            world.Players[0].deck.Clear();
            world.Players[0].deck.AddRange(cards);
            Assert.IsEmpty(world.ValidateDeck(0, world.Players[0].deck));
        }

        private static void Send(World world, string id, bool earnXp = true)
        {
            if (earnXp) world.AwardXp(0, world.ShipmentXpThreshold(0), 0, "German shipment fixture");
            Accept(world.Issue(Ship(id)));
        }

        private static GameCommand Ship(string id) => new GameCommand { player = 0, kind = CommandKind.Ship, item = id };
        private static GameCommand Train(EntityState actor, string id) =>
            new GameCommand { player = actor.owner, kind = CommandKind.Train, actors = new[] { actor.id }, item = id };
        private static GameCommand Order(EntityState actor, OrderKind order, int target = 0) =>
            new GameCommand { player = actor.owner, kind = CommandKind.Order, actors = new[] { actor.id }, order = order, target = target };
        private static EntityState Own(World world, string id) => world.Entities.First(e => e.Alive && e.owner == 0 && e.def.id == id);
        private static int Count(World world, string id) => world.Entities.Count(e => e.Alive && e.owner == 0 && e.def.id == id);
        private static int Arrivals(World world) => world.Events.Count(e => e.kind == "ShipmentArrived" && e.player == 0);
        private static bool Waiting(World world) => world.Players[0].shipments.Count > 0 && !string.IsNullOrEmpty(world.Players[0].shipments[0].waiting);
        private static string State(World world, bool events = true) => JsonUtility.ToJson(world.CaptureState(events));
        private static T Wire<T>(string kind, T data) => LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind, data, Match, Epoch)));
        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static void Until(World world, Func<bool> predicate, int steps = 1800)
        {
            for (int step = 0; step < steps && !predicate() && !world.IsMatchEnded; step++)
                world.Tick(MatchSimulation.StepSeconds);
            Assert.IsTrue(predicate(), "Condition timed out at " + world.Time);
        }

        private static void Step(MatchSimulation simulation, int steps)
        {
            for (int step = 0; step < steps; step++) Assert.IsTrue(simulation.Step());
        }
    }
}
