using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class Spanish103Tests
    {
        private const string Spain = "spanish", Dog = "war_dog", Rodelero = "rodelero", Lancer = "lancer", Missionary = "missionary";
        private const string Logistician = "spanish_logistician_2", Charter = "charter_spanish_logistician_2";
        private const string Match = "spanish103-match", Epoch = "spanish103-epoch";

        [Test]
        public void SpainHasDistinctValidDecksAndAuthoredAgeRoutes()
        {
            var world = Start();
            var rules = world.Rules;
            Assert.AreEqual(rules.Civ(Spain).startingWorkers, Count(world, world.WorkerDefinition(0).id));
            AssertCost(rules.Civ(Spain).startingResources, world.Players[0].resources);
            var exclusive = DeckLibrary.Available(rules, Spain).Where(card => card.civilization == Spain).ToArray();
            Assert.GreaterOrEqual(exclusive.Length, 10);
            foreach (var rival in rules.civs.Where(civ => civ.id != Spain))
                foreach (var card in exclusive)
                    Assert.IsFalse(DeckLibrary.CardAllowed(rules, rival.id, card), rival.id + " " + card.id);

            var decks = new[] { "economy", "military", "technology" }
                .Select(preset => DeckLibrary.Preset(rules, Spain, preset)).ToArray();
            foreach (var deck in decks)
            {
                Assert.AreEqual(rules.deckCapacity, deck.Count);
                Assert.AreEqual("", world.ValidateDeck(0, deck));
                CollectionAssert.IsSubsetOf(new[] { "spanish_settlers_1", "spanish_rodelero_company_2",
                    "spanish_lancer_company_3", "card_spanish_gold" }, deck);
                Assert.IsTrue(deck.Any(id => rules.Card(id).age == 1));
                Assert.IsTrue(deck.Any(id => rules.Card(id).age == 5));
            }
            CollectionAssert.IsSubsetOf(new[] { "spanish_road_provisions_1", "card_spanish_marvelous_year" }, decks[0]);
            CollectionAssert.IsSubsetOf(new[] { "spanish_battery_3", "card_spanish_caballeros" }, decks[1]);
            CollectionAssert.IsSubsetOf(new[] { "card_spanish_kennel_care", "card_spanish_tercio_drill" }, decks[2]);
            Assert.AreEqual(3, decks.Select(deck => string.Join(",", deck.OrderBy(id => id))).Distinct().Count());
            Assert.IsTrue(decks.SelectMany(deck => deck).Any(id => rules.Card(id).unit == "factory_wagon"));
            for (int age = 2; age <= 5; age++)
            {
                var choices = world.AgeChoices(0, age);
                if (age == 3)
                    CollectionAssert.AreEquivalent(new[] { "spanish_bishop_3", "spanish_lancer_captain_3", World.SpanishAdventurer },
                        choices.Select(choice => choice.id));
                else if (age == 4)
                    CollectionAssert.AreEquivalent(new[] { "spanish_trade_consul_4", "spanish_master_of_horse_4", World.SpanishPapalGuardAge },
                        choices.Select(choice => choice.id));
                else Assert.AreEqual(2, choices.Count);
                Assert.IsTrue(choices.All(choice => choice.civilization == Spain && choice.age == age));
            }
        }

        [Test]
        public void SpanishExperienceUsesTheReducedCurveAndIndependenceDisablesIt()
        {
            var world = Start();
            for (int level = 0; level < 3; level++)
            {
                float baseline = world.Rules.initialXp + world.Rules.xpIncrease * level;
                Assert.AreEqual(baseline * .74f, world.ShipmentXpThreshold(0), .0001f);
                Assert.AreEqual(baseline, world.ShipmentXpThreshold(1), .0001f);
                world.AwardXp(0, baseline * .74f - 1, 0, "Test below Spanish shipment threshold");
                world.AwardXp(1, baseline * .74f, 0, "Same experience under ordinary curve");
                Assert.AreEqual(level, world.Players[0].shipmentTokens);
                Assert.AreEqual(level, world.Players[1].shipmentTokens);
                world.AwardXp(0, 1, 0, "Test exact Spanish shipment threshold");
                world.AwardXp(1, baseline * .26f, 0, "Test exact ordinary shipment threshold");
                Assert.AreEqual(level + 1, world.Players[0].shipmentTokens);
                Assert.AreEqual(level + 1, world.Players[1].shipmentTokens);
                Assert.AreEqual(0, world.Players[0].xp, .0001f);
                Assert.AreEqual(0, world.Players[1].xp, .0001f);
            }

            var independent = Start();
            Accept(independent.ConfigureMapObjective(World.IndependenceMode));
            independent.AwardXp(0, 1000, 0, "No Home City in Independence");
            Assert.AreEqual(0, independent.Players[0].xp);
            Assert.AreEqual(0, independent.Players[0].xpLevels);
            Assert.AreEqual(0, independent.Players[0].shipmentTokens);
            Assert.IsFalse(independent.Issue(new GameCommand { player = 0, kind = CommandKind.Ship,
                item = independent.Players[0].deck.First() }).accepted);
        }

        [Test]
        public void PaidAgeRoutesAndProductionUseTheCorrectSpanishBuildingsAndReservations()
        {
            var world = Start();
            var rules = world.Rules;
            var town = Building(world, "town");
            Assert.IsFalse(world.Issue(Train(town, Rodelero)).accepted);
            Assert.IsFalse(world.Issue(Train(town, Dog)).accepted, "Dogs require the Explorer.");

            AdvanceAge(world, Logistician, 2);
            Assert.IsTrue(world.Players[0].technologies.Contains(Charter));
            var barracks = BuildPaid(world, "barracks");
            var church = BuildPaid(world, "church");
            var stable = BuildPaid(world, "stable");

            world.Players[0].resources = new Cost(1200, 1200, 1200);
            Assert.IsFalse(world.Issue(Train(church, "priest")).accepted);
            Assert.IsFalse(world.Issue(Train(stable, Lancer)).accepted);
            Assert.IsFalse(world.Issue(Train(barracks, Missionary)).accepted);
            QueuePaid(world, town, Rodelero);
            QueuePaid(world, barracks, Rodelero);
            QueuePaid(world, church, Missionary);
            int[] producerIds = { town.id, barracks.id, church.id, stable.id };
            world = World.Restore(rules, world.CaptureState());
            Until(world, () => producerIds.Take(3).All(id => world.Get(id).queue.Count == 0));
            AssertTrained(world, Rodelero, producerIds[0]);
            AssertTrained(world, Rodelero, producerIds[1]);
            AssertTrained(world, Missionary, producerIds[2]);
            Assert.AreEqual(0, world.Players[0].reservedPopulation);

            AdvanceAge(world, world.AgeChoices(0, 3).First().id, 3);
            world.Players[0].resources = new Cost(1200, 1200, 1200);
            QueuePaid(world, world.Get(producerIds[3]), Lancer);
            Until(world, () => world.Get(producerIds[3]).queue.Count == 0);
            AssertTrained(world, Lancer, producerIds[3]);
            Assert.AreEqual(0, world.Players[0].reservedPopulation);

            var rivalChurch = world.Spawn("church", 1, world.OpeningTownPosition(1) + new Vector2(-8, 0));
            world.Players[1].age = 3;
            Assert.IsFalse(world.Issue(Train(rivalChurch, Missionary)).accepted);
            Assert.IsFalse(world.EntityAvailable(1, rules.Entity(Rodelero)));
            Assert.IsFalse(world.EntityAvailable(1, rules.Entity(Lancer)));
            Assert.IsFalse(world.EntityAvailable(1, rules.Entity(Dog)));
        }

        [Test]
        public void WarDogCapCountsLiveAndQueuedAnimalsAndReleasesASeatOnLoss()
        {
            var world = Start();
            var explorer = Explorer(world);
            var definition = world.Rules.Entity(Dog);
            var p = world.Players[0];
            Assert.AreEqual(5, world.UnitLimit(0, definition));
            Assert.AreEqual(0, definition.population);
            AssertCost(new Cost(80, 0, 0), world.UnitCost(0, definition));
            p.resources = new Cost(600, 0, 0);
            int population = p.usedPopulation;
            var rival = world.Entities.First(e => e.owner == 1 && e.def.id == "explorer");
            Assert.IsFalse(world.Issue(Train(rival, Dog)).accepted);

            QueuePaid(world, explorer, Dog);
            Until(world, () => Count(world, Dog) == 1);
            for (int i = 0; i < 4; i++) QueuePaid(world, explorer, Dog);
            Assert.AreEqual(5, world.UnitCountIncludingProduction(0, Dog));
            var capped = world.Issue(Train(explorer, Dog));
            Assert.IsFalse(capped.accepted);
            StringAssert.Contains("limit", capped.reason);
            Assert.AreEqual(200, p.resources.food, .001f);
            Assert.AreEqual(population, p.usedPopulation);
            Assert.AreEqual(0, p.reservedPopulation);

            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.CancelQueue, actors = new[] { explorer.id }, index = 3 }));
            Assert.AreEqual(280, p.resources.food, .001f);
            QueuePaid(world, explorer, Dog);
            Until(world, () => Count(world, Dog) == 5, 1900);
            Assert.AreEqual(population, p.usedPopulation);
            var lost = world.Entities.First(e => e.owner == 0 && e.Alive && e.def.id == Dog);
            world.Remove(lost, 1);
            QueuePaid(world, explorer, Dog);
            Until(world, () => Count(world, Dog) == 5);
            Assert.AreEqual(population, p.usedPopulation);
            Assert.AreEqual(120, p.resources.food, .001f);
        }

        [Test]
        public void RealCombatAndHealingShowTheRolesOfTheFourNewUnits()
        {
            float lancerInfantry = FirstHit(Lancer, "musketeer", 1);
            float lancerCavalry = FirstHit(Lancer, "hussar", 1);
            Assert.Greater(lancerInfantry, lancerCavalry * 1.5f);
            float rodeleroCavalry = FirstHit(Rodelero, "hussar", 1);
            float rodeleroInfantry = FirstHit(Rodelero, "musketeer", 1);
            Assert.Greater(rodeleroCavalry, rodeleroInfantry * 1.5f);
            Assert.Greater(FirstHit(Dog, "guardian", -1), FirstHit(Dog, "musketeer", 1) * 1.5f);

            var world = Arena();
            var healer = world.Spawn(Missionary, 0, new Vector2(42, 26));
            var patient = world.Spawn(Rodelero, 0, new Vector2(46, 26));
            var rival = world.Spawn("musketeer", 1, new Vector2(47, 30));
            patient.hp *= .5f;
            rival.hp *= .5f;
            var p = world.Players[0];
            var money = p.resources;
            float previous = patient.hp;
            Assert.Greater(world.Speed(healer), world.Rules.Entity("priest").speed);
            Assert.IsTrue(healer.Healer);
            Assert.IsFalse(healer.Military);
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(Order(rival, OrderKind.Hold)));
            Assert.IsFalse(world.Issue(Order(healer, OrderKind.Heal, rival.id)).accepted);
            world.Remove(rival);
            Accept(world.Issue(Order(healer, OrderKind.Heal, patient.id)));
            Until(world, () => world.Events.Any(e => e.hasHealing && e.entity == healer.id && e.target == patient.id));
            Assert.Greater(patient.hp, previous);
            AssertCost(money, p.resources);
        }

        [Test]
        public void ColdSaveReplayAndLanKeepQueuedDogsAndPaidShipmentExactlyOnce()
        {
            const string shipment = "spanish_missionary_2";
            var world = Start();
            var p = world.Players[0];
            p.age = 2;
            p.resources = new Cost(600, 600, 600);
            p.deck.Clear();
            p.deck.Add(shipment);
            world.AwardXp(0, world.ShipmentXpThreshold(0), 0, "Fixture earned shipment");
            var explorer = Explorer(world);
            var simulation = new MatchSimulation(world);
            var identity = ReplayIdentity.Create(world.Rules, "spanish-103", "spanish-build", "spanish-unity");
            using var recorder = new ReplayRecorder(simulation, identity, segmentId: "spanish103-segment", anchorInterval: 100);
            var replica = new LanReplica(world.Rules);
            var queues = new LanQueueTracker();
            var initial = LanProjection.Full(world, Match, Epoch, 1, 0, queues.Capture(world));
            replica.Install(Wire("full", initial));
            var authority = new LanAuthority(world, Match, Epoch, recorder.Issue, (paused, reason) => recorder.Pause(paused, reason));
            authority.BindPeer("spanish-host", 0, 1);
            Assert.IsTrue(Submit(authority, Train(explorer, Dog), 1).accepted);
            Assert.IsTrue(Submit(authority, new GameCommand { player = 0, kind = CommandKind.Ship, item = shipment }, 2).accepted);
            Step(simulation, 15);
            Assert.AreEqual(Dog, explorer.queue.Single().item);
            Assert.AreEqual(shipment, p.shipments.Single().card);
            var inFlight = LanProjection.Full(world, Match, Epoch, 2, simulation.StepCount, queues.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(initial, inFlight, world.Events))), replica.Error);
            Assert.AreEqual(State(world, false), State(replica.World, false));
            Assert.AreEqual(explorer.id, replica.QueueSnapshot.Single().entity);
            Assert.AreEqual(1, replica.QueueSnapshot.Single().jobs.Length);

            var directory = Path.Combine(Path.GetTempPath(), "frontier-spanish-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string path = MatchSaveStore.SlotPath(directory, 1);
                MatchSaveStore.Write(path, new SavedMatch
                {
                    matchId = Match, appVersion = "1.0.3", world = world.CaptureState(), simulation = simulation.CaptureState(),
                    cameraPosition = new Vector3(50, 30, 20), cameraFocus = new Vector2(52, 24), cameraSize = 18
                });
                Assert.AreEqual("gzip-base64", JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path)).encoding);
                var save = MatchSaveStore.Read(path, "1.0.3");
                var cold = World.Restore(world.Rules, save.world);
                var resumed = MatchSimulation.Restore(cold, save.simulation);
                Assert.AreEqual(State(world), State(cold));
                Step(simulation, 600);
                Step(resumed, 600);
                AssertTrained(world, Dog, explorer.id);
                Assert.AreEqual(1, Count(world, Dog));
                Assert.AreEqual(world.Rules.Card(shipment).count, Count(world, Missionary));
                Assert.AreEqual(1, world.Events.Count(e => e.kind == "ShipmentArrived" && e.player == 0));
                Assert.AreEqual(State(world), State(cold));

                var finished = LanProjection.Full(world, Match, Epoch, 3, simulation.StepCount, queues.Capture(world));
                Assert.IsTrue(replica.Apply(Wire("delta", LanProjection.Delta(inFlight, finished, world.Events))), replica.Error);
                Assert.AreEqual(State(world, false), State(replica.World, false));
                Assert.IsEmpty(replica.QueueSnapshot);

                string replayPath = Path.Combine(directory, "spanish.replay");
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
        public void SavedExplorerCannotRestoreAnUnpaidDogOrTrainAnUnrelatedUnit()
        {
            var world = Start();
            var explorer = Explorer(world);
            QueuePaid(world, explorer, Dog);
            Assert.AreEqual(Dog, World.Restore(world.Rules, world.CaptureState()).Get(explorer.id).queue.Single().item);
            var wrongUnit = world.CaptureState();
            wrongUnit.entities.Single(e => e.state.id == explorer.id).queue[0].item = Missionary;
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, wrongUnit));
            var freeDog = world.CaptureState();
            freeDog.entities.Single(e => e.state.id == explorer.id).queue[0].paid = new Cost();
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, freeDog));
            var overCap = world.CaptureState();
            var savedExplorer = overCap.entities.Single(e => e.state.id == explorer.id);
            savedExplorer.queue = Enumerable.Range(0, 6).Select(i => SnapshotCodec.Clone(savedExplorer.queue[0])).ToArray();
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, overCap));
        }

        [Test]
        public void SpanishGoldAddsOneCollectableCrateToEachArrivalAndRetriesAtomically()
        {
            const string gold = "card_spanish_gold", units = "spanish_rodelero_company_2", provisions = "spanish_road_provisions_1", coin = "coin_supply_2";
            var world = Start();
            var p = world.Players[0];
            p.age = 3;
            p.deck.Clear();
            p.deck.AddRange(new[] { gold, units, provisions, coin });
            int townId = Building(world, "town").id;
            var position = world.Get(townId).position;
            var normalNavigation = world.Navigation.CaptureState();
            var wallet = p.resources;
            int openingFood = Count(world, "crate_food"), openingWood = Count(world, "crate_wood");

            SendShipment(world, gold);
            world.Navigation.SetBlocked(position, 16, true);
            Until(world, () => p.shipments.Single().waiting != "");
            Assert.AreEqual(0, Count(world, "crate_coin"));
            Assert.IsFalse(p.technologies.Contains("spanish_gold"));
            Assert.AreEqual(0, Arrivals(world));
            AssertCost(wallet, p.resources);
            world = World.Restore(world.Rules, world.CaptureState());
            p = world.Players[0];
            world.Navigation.RestoreState(normalNavigation);
            Until(world, () => p.shipments.Count == 0);
            Assert.IsTrue(p.technologies.Contains("spanish_gold"));
            Assert.AreEqual(1, Count(world, "crate_coin"));
            Assert.AreEqual(1, Arrivals(world));
            AssertCost(wallet, p.resources);

            SendShipment(world, units);
            world.Navigation.SetBlocked(position, 16, true);
            Until(world, () => p.shipments.Single().waiting != "");
            Assert.AreEqual(1, Count(world, "crate_coin"));
            Assert.AreEqual(0, Count(world, Rodelero));
            Assert.AreEqual(1, Arrivals(world));
            world.Navigation.RestoreState(normalNavigation);
            Until(world, () => p.shipments.Count == 0);
            Assert.AreEqual(world.Rules.Card(units).count, Count(world, Rodelero));
            Assert.AreEqual(2, Count(world, "crate_coin"));
            Assert.AreEqual(2, Arrivals(world));

            SendShipment(world, provisions);
            Until(world, () => p.shipments.Count == 0);
            Assert.AreEqual(openingFood + 1, Count(world, "crate_food"));
            Assert.AreEqual(openingWood + 1, Count(world, "crate_wood"));
            Assert.AreEqual(3, Count(world, "crate_coin"));
            Assert.AreEqual(3, Arrivals(world));
            SendShipment(world, coin);
            Until(world, () => p.shipments.Count == 0);
            Assert.AreEqual(4, Arrivals(world));
            Assert.AreEqual(4, world.Events.Count(e => e.kind == "SpanishGoldDelivered" && e.player == 0 && e.amount == 330));
            AssertCost(wallet, p.resources);
            var crates = world.Entities.Where(e => e.Alive && e.owner == 0 && e.def.id == "crate_coin").ToArray();
            CollectionAssert.AreEquivalent(new[] { 330f, 330f, 330f, 330f, 600f }, crates.Select(crate => crate.remaining));
            var worker = world.Entities.First(e => e.Alive && e.owner == 0 && e.Worker);
            var nearest = crates.Where(crate => crate.remaining == 330).OrderBy(crate => Vector2.Distance(worker.position, crate.position)).First();
            Accept(world.Issue(Order(worker, OrderKind.Gather, nearest.id)));
            Until(world, () => p.resources.coin > wallet.coin);
            Assert.Less(nearest.remaining, 330);
        }

        [Test]
        public void MarvelousYearAcceleratesSettlersWithoutChangingOtherQueues()
        {
            const string technology = "spanish_marvelous_year", card = "card_spanish_marvelous_year";
            var world = Start();
            var p = world.Players[0];
            p.age = 3;
            p.resources = new Cost(700, 700, 700);
            p.deck.Clear();
            p.deck.Add(card);
            var barracks = world.Spawn("barracks", 0, world.OpeningTownPosition(0) + new Vector2(-8, 0));
            var baseline = World.Restore(world.Rules, world.CaptureState());
            SendShipment(world, card);
            Until(world, () => p.technologies.Contains(technology));

            var jobs = new[] { (producer: Building(world, "town").id, unit: "villager"),
                (producer: Explorer(world).id, unit: Dog), (producer: barracks.id, unit: Rodelero) };
            foreach (var job in jobs)
            {
                QueuePaid(world, world.Get(job.producer), job.unit);
                QueuePaid(baseline, baseline.Get(job.producer), job.unit);
            }
            for (int i = 0; i < 10; i++)
            {
                world.Tick(MatchSimulation.StepSeconds);
                baseline.Tick(MatchSimulation.StepSeconds);
            }
            foreach (var job in jobs)
            {
                float withCard = world.Get(job.producer).queue.Single().elapsed;
                float normal = baseline.Get(job.producer).queue.Single().elapsed;
                if (job.unit == "villager") Assert.Greater(withCard, normal);
                else Assert.AreEqual(normal, withCard, .0001f, job.unit);
            }
        }

        [Test]
        public void SpanishGoldAlsoArrivesWithANavalShipmentAtTheHarbor()
        {
            const string gold = "card_spanish_gold", naval = "naval_transport";
            var world = new World(Catalog.Load(), 314159, Spain, "coast", 5, MapTopology.River);
            var p = world.Players[0];
            p.age = 3;
            p.deck.Clear();
            p.deck.AddRange(new[] { gold, naval });
            var dock = world.Spawn("dock", 0, world.Layout.DockSites[0][0]);
            SendShipment(world, gold);
            Until(world, () => p.shipments.Count == 0);
            int before = world.Entities.Count;
            SendShipment(world, naval);
            Until(world, () => p.shipments.Count == 0);
            var delivered = world.Entities.Skip(before).Where(e => e.Alive && e.owner == 0).ToArray();
            var ship = delivered.Single(e => e.def.id == "transport_ship");
            var crate = delivered.Single(e => e.def.id == "crate_coin");
            Assert.AreEqual(330, crate.remaining, .001f);
            Assert.IsTrue(world.Navigation.IsWalkable(crate.position));
            Assert.IsTrue(world.WaterNavigation.IsWalkable(ship.position, ship.def.radius));
            Assert.AreEqual(dock.id, world.Events.Last(e => e.kind == "SpanishGoldDelivered" && e.player == 0).entity);
            Assert.AreEqual(2, Arrivals(world));
        }

        private static void SendShipment(World world, string card)
        {
            world.AwardXp(0, world.ShipmentXpThreshold(0), 0, "Fixture earned shipment");
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Ship, item = card }));
        }

        private static int Arrivals(World world) => world.Events.Count(e => e.kind == "ShipmentArrived" && e.player == 0);

        private static World Start() => new World(Catalog.Load(), 314159, Spain, "coast", 5);

        private static World Arena()
        {
            var world = Start();
            foreach (var entity in world.Entities.Where(e => e.def.id != "town").ToArray()) world.Remove(entity);
            return world;
        }

        private static float FirstHit(string unit, string target, int targetOwner)
        {
            var world = Arena();
            var actor = world.Spawn(unit, 0, new Vector2(40, 26));
            var enemy = world.Spawn(target, targetOwner, new Vector2(41.3f, 26));
            world.Fog.Tick(world.Entities);
            if (targetOwner >= 0) Accept(world.Issue(Order(enemy, OrderKind.Hold)));
            Accept(world.Issue(Order(actor, OrderKind.Attack, enemy.id)));
            Until(world, () => world.Events.Any(e => e.kind == "Damage" && e.entity == actor.id && e.target == enemy.id), 120);
            return world.Events.First(e => e.kind == "Damage" && e.entity == actor.id && e.target == enemy.id).amount;
        }

        private static void AdvanceAge(World world, string choice, int age)
        {
            var town = Building(world, "town");
            var player = world.Players[0];
            player.resources = world.Rules.Age(age).cost;
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.AdvanceAge, actors = new[] { town.id }, choice = choice }));
            AssertCost(new Cost(), player.resources);
            Until(world, () => player.age == age, 1400);
            Assert.IsTrue(world.Events.Any(e => e.kind == "AgeRouteChosen" && e.player == 0 && e.message == choice));
        }

        private static EntityState BuildPaid(World world, string building)
        {
            var workers = world.Entities.Where(e => e.Alive && e.owner == 0 && e.Worker).ToArray();
            var worker = workers[0];
            var player = world.Players[0];
            var cost = world.EntityCost(0, world.Rules.Entity(building));
            player.resources = cost;
            var points = Enumerable.Range(3, 39).SelectMany(x => Enumerable.Range(3, 46).Select(y => new Vector2(x, y)));
            var point = points.OrderBy(p => (p - worker.position).sqrMagnitude).First(p => world.CanBuild(0, building, p) == "");
            int cursor = world.Entities.Count;
            Accept(world.Issue(new GameCommand { player = 0, kind = CommandKind.Build, item = building,
                actors = workers.Select(e => e.id).ToArray(), point = point }));
            AssertCost(new Cost(), player.resources);
            var foundation = world.Entities.Skip(cursor).Single(e => e.owner == 0 && e.def.id == building);
            AssertCost(cost, foundation.paidConstruction);
            Until(world, () => foundation.Complete);
            return foundation;
        }

        private static void QueuePaid(World world, EntityState producer, string unit)
        {
            var player = world.Players[producer.owner];
            var before = player.resources;
            int reserved = player.reservedPopulation;
            var definition = world.Rules.Entity(unit);
            var cost = world.UnitCost(producer.owner, definition);
            Accept(world.Issue(Train(producer, unit)));
            AssertCost(cost, producer.queue.Last().paid);
            AssertCost(before, player.resources + cost);
            Assert.AreEqual(reserved + definition.population, player.reservedPopulation);
        }

        private static EntityState Explorer(World world) => Building(world, "explorer");
        private static EntityState Building(World world, string id) => world.Entities.First(e => e.owner == 0 && e.Alive && e.def.id == id);
        private static int Count(World world, string id) => world.Entities.Count(e => e.owner == 0 && e.Alive && e.def.id == id);
        private static GameCommand Train(EntityState producer, string unit) =>
            new GameCommand { player = producer.owner, kind = CommandKind.Train, actors = new[] { producer.id }, item = unit, count = 1 };
        private static GameCommand Order(EntityState actor, OrderKind order, int target = 0) =>
            new GameCommand { player = actor.owner, kind = CommandKind.Order, actors = new[] { actor.id }, order = order, target = target };
        private static void AssertTrained(World world, string unit, int producer) =>
            Assert.IsTrue(world.Events.Any(e => e.kind == "UnitTrained" && e.entity == producer && world.Get(e.target)?.def.id == unit), unit);
        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);
        private static void AssertCost(Cost expected, Cost actual)
        {
            Assert.AreEqual(expected.food, actual.food, .001f);
            Assert.AreEqual(expected.wood, actual.wood, .001f);
            Assert.AreEqual(expected.coin, actual.coin, .001f);
        }

        private static void Until(World world, Func<bool> predicate, int steps = 1500)
        {
            for (int i = 0; i < steps && !predicate() && !world.IsMatchEnded; i++) world.Tick(MatchSimulation.StepSeconds);
            Assert.IsTrue(predicate(), "Condition timed out at " + world.Time);
        }

        private static void Step(MatchSimulation simulation, int steps)
        {
            for (int i = 0; i < steps; i++) Assert.IsTrue(simulation.Step());
        }

        private static LanCommandAck Submit(LanAuthority authority, GameCommand command, int sequence)
        {
            var request = new LanCommandRequest
            {
                matchId = Match, epoch = Epoch, peerId = "spanish-host", generation = 1, sequence = sequence,
                operation = LanOperation.Command, command = command
            };
            Assert.IsFalse(authority.Submit(Wire("command", request)).terminal);
            return authority.Drain(0, 2).Single();
        }

        private static string State(World world, bool events = true) => JsonUtility.ToJson(world.CaptureState(events));
        private static T Wire<T>(string kind, T data) => LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind, data, Match, Epoch)));
    }
}
