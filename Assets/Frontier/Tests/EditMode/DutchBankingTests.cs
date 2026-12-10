using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class DutchBankingTests
    {
        [Test]
        public void ShippedWagonDeploysForFreeAndProducesCoinAfterTwoColdRestores()
        {
            var world = DutchWorld();
            var player = world.Players[0];
            EarnShipment(world);
            Assert.IsFalse(Ship(world, World.BankWagonCard).accepted);
            player.age = 2;
            Accept(Ship(world, World.BankWagonCard));
            Assert.IsFalse(Ship(world, World.BankWagonCard).accepted);
            world.Tick(34);
            Assert.IsFalse(world.Entities.Any(e => e.def.id == World.BankWagon));
            world.Tick(2);
            var wagon = world.Entities.Single(e => e.Alive && e.def.id == World.BankWagon);
            Cost resources = new Cost(123, 125, 0);
            player.resources = resources;
            var site = ClearBankSite(world, wagon.id);
            var start = wagon.position;
            var build = BankOrder(wagon, site);
            Assert.IsFalse(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Order, actors = build.actors, order = OrderKind.DeployBank, point = site
            }).accepted);
            Assert.IsFalse(world.Issue(BankOrder(wagon, world.OpeningTownPosition(0))).accepted);
            Accept(world.Issue(build));
            StepUntil(world, () => Vector2.Distance(start, wagon.position) > .7f, 12);
            Assert.AreEqual(resources, player.resources);
            Assert.IsTrue(wagon.Alive);
            world = Restore(world);

            StepUntil(world, () => world.Entities.Any(e => e.Alive && e.def.id == "bank"), 65);
            var foundation = world.Entities.Single(e => e.Alive && e.def.id == "bank");
            Assert.AreEqual(site, foundation.position);
            Assert.IsTrue(foundation.wagonFoundation);
            Assert.IsFalse(foundation.Complete);
            Assert.IsFalse(world.Get(wagon.id)?.Alive ?? false);
            Assert.AreEqual(new Cost(), foundation.paidConstruction);
            Assert.AreEqual(resources, world.Players[0].resources);
            world = Restore(world);

            var bank = world.Get(foundation.id);
            StepUntil(world, () => bank.Complete, 75);
            float before = world.Players[0].resources.coin;
            world.Tick(10);
            Assert.AreEqual(world.CountingHouseRate(0) * 10, world.Players[0].resources.coin - before, .01f);
            Assert.AreEqual(resources.food, world.Players[0].resources.food);
            Assert.AreEqual(resources.wood, world.Players[0].resources.wood);
            TestContext.WriteLine($"BANK_WAGON paidFood=0 paidWood=0 bankIncome10s={world.Players[0].resources.coin-before:F2}");
        }

        [Test]
        public void BranchCharterArrivesInAgeOneAndOpensTheFifthBankAndFiveWorkerPlaces()
        {
            var world = DutchWorld();
            var rules = world.Rules;
            var p = world.Players[0];
            CollectionAssert.Contains(p.deck, World.DutchBranchCharterCard);
            Assert.IsFalse(DeckLibrary.CardAllowed(rules, "france", rules.Card(World.DutchBranchCharterCard)));
            Assert.IsFalse(DeckLibrary.CardAllowed(rules, "france", rules.Card(World.BankWagonCard)));
            var town = world.OpeningTownPosition(0);
            int banks = world.CountingHouseLimit(0);
            int workers = world.WorkerLimit(0);
            for (int i = 0; i < banks; i++)
                world.Spawn("bank",0,town + new Vector2(12 + i * 6, -11));
            while (world.WorkerCountIncludingProduction(0) < workers)
                world.Spawn("villager",0,town + new Vector2(-11,10));
            var villager = world.WorkerDefinition(0);
            Assert.IsNotEmpty(world.UnitLimitReason(0, villager, 1));

            EarnShipment(world);
            Accept(Ship(world, World.DutchBranchCharterCard));
            Assert.AreEqual(1, p.age);
            Assert.AreEqual(banks, world.CountingHouseLimit(0));
            Assert.AreEqual(workers, world.WorkerLimit(0));
            world.Tick(36);
            Assert.AreEqual(banks + 1, world.CountingHouseLimit(0));
            Assert.AreEqual(workers + 5, world.WorkerLimit(0));
            Assert.AreEqual("", world.UnitLimitReason(0, villager, 5));
            Assert.IsNotEmpty(world.UnitLimitReason(0, villager, 6));

            p.age = 2;
            p.resources = new Cost(600,650,0);
            var site = ClearBankSite(world, 0);
            var worker = world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            Accept(world.Issue(BankOrder(worker,site)));
            Assert.AreEqual(new Cost(250,300,0),p.resources);
            var another = world.Spawn(World.BankWagon,0,town+new Vector2(0,-7));
            Assert.IsTrue(Enumerable.Range(0,32).Select(i=>Mathf.PI*i/16).Select(a=>
                world.BuildPoint(0,"bank",town+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*16)).Any(point=>
                    world.BankWagonDeploymentReason(0,point,another.id).Contains("limit reached")));
            TestContext.WriteLine($"DUTCH_CHARTER bankLimit={banks}->{world.CountingHouseLimit(0)} workerLimit={workers}->{world.WorkerLimit(0)}");
        }

        [Test]
        public void ExistingOrdinarySaveStillLoadsWithItsOriginalDeckAndAllowsPaidBanks()
        {
            var previous = CatalogBeforeDutchBanking(Catalog.Load());
            Assert.AreEqual("", DeckLibrary.Preset(previous,"river","economy").Find(id=>id==World.BankWagonCard)??"");
            var old = new World(previous,314159,"river","france",5,MapTopology.Frontier);
            old.Players[0].age = 2;
            old.Players[0].resources = new Cost(800,800,0);
            var loaded = World.Restore(Catalog.Load(),SnapshotCodec.Clone(old.CaptureState()));
            CollectionAssert.AreEqual(old.Players[0].deck,loaded.Players[0].deck);
            Assert.AreEqual(old.CountingHouseLimit(0),loaded.CountingHouseLimit(0));
            var worker = loaded.Entities.First(unit=>unit.Alive&&unit.owner==0&&unit.Worker);
            Accept(loaded.Issue(BankOrder(worker,ClearBankSite(loaded,0))));
            Assert.AreEqual(450,loaded.Players[0].resources.wood);
        }

        internal static RuleCatalog CatalogBeforeDutchBanking(RuleCatalog current)
        {
            var previous = PortugueseCommerceTests.CatalogBeforePortugueseCommerce(current);
            previous.entities = previous.entities.Where(entity=>entity.id!=World.BankWagon).ToArray();
            previous.techs = previous.techs.Where(technology=>technology.id!=World.DutchBranchCharter).ToArray();
            previous.cards = previous.cards.Where(card=>card.id!=World.BankWagonCard&&card.id!=World.DutchBranchCharterCard).ToArray();
            return previous;
        }

        [Test]
        public void DutchAiKeepsTheShipmentForTroopsWhenItsTownIsUnderAttack()
        {
            var world = DutchWorld();
            var player = world.Players[0];
            player.age = 2;
            player.deck.Clear();
            player.deck.Add(World.BankWagonCard);
            player.deck.Add("river_skirmishers_2");
            EarnShipment(world);
            var town = world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
            var attackers = Enumerable.Range(0,3).Select(i=>world.Spawn("hussar",1,
                world.Navigation.NearestWalkable(town.position+new Vector2(9,(i-1)*2),world.Rules.Entity("hussar").radius))).ToArray();
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(attackers.All(unit=>world.IsVisible(0,unit)));
            Accept(world.Issue(new GameCommand { player=1,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=attackers.Select(unit=>unit.id).ToArray(),target=town.id }));
            new MatchSimulation(world,0).Step();
            Assert.AreEqual("river_skirmishers_2",player.shipments.Single().card);
        }

        [Test]
        public void DefaultDutchAiDispatchesAndUsesTheBankWagonFromTheNormalOpening()
        {
            var world = DutchWorld();
            var simulation = new MatchSimulation(world,0,1);
            for (int step = 0; step < 7200 && !world.IsMatchEnded; step++)
            {
                simulation.Step();
                if (world.Events.Any(e => e.kind == "BuildingComplete" && e.player == 0 &&
                    world.Events.Any(f => f.kind == "BankFoundationStarted" && f.entity == e.entity))) break;
            }
            var ordered = world.Events.FirstOrDefault(e => e.player == 0 && e.kind == "BankDeploymentOrdered");
            var foundation = world.Events.FirstOrDefault(e => e.player == 0 && e.kind == "BankFoundationStarted");
            Assert.IsNotNull(ordered);
            Assert.IsNotNull(foundation);
            var built = world.Events.FirstOrDefault(e => e.kind == "BuildingComplete" && e.entity == foundation.entity);
            Assert.IsNotNull(built,"The wagon must reach a safe site and finish an actual Bank.");
            Assert.IsTrue(world.Get(built.entity).Complete);
            var dispatch = world.Events.First(e => e.player == 0 && e.kind == "ShipmentSent" && e.message == "Bank Wagon");
            Assert.That(ordered.time, Is.GreaterThan(dispatch.time));
            Assert.That(foundation.time, Is.GreaterThan(ordered.time));
            TestContext.WriteLine($"DUTCH_AI_BANK sent={dispatch.time:F1}s ordered={ordered.time:F1}s founded={foundation.time:F1}s built={built.time:F1}s");
        }

        static World DutchWorld() => new World(Catalog.Load(),314159,"river","france",5,MapTopology.Frontier);
        static World Restore(World world) => World.Restore(world.Rules, SnapshotCodec.Clone(world.CaptureState()));
        static GameCommand BankOrder(EntityState actor, Vector2 point) =>
            new GameCommand { player = actor.owner, kind = CommandKind.Build, item = "bank", actors = new[] { actor.id }, point = point };
        static CommandResult Ship(World world,string id) => world.Issue(new GameCommand { player = 0, kind = CommandKind.Ship, item = id });
        static void EarnShipment(World world) => world.AwardXp(0,world.Rules.initialXp,0,"Banking fixture");
        static void Accept(CommandResult result) => Assert.IsTrue(result.accepted,result.reason);

        static Vector2 ClearBankSite(World world,int wagon)
        {
            var center = world.OpeningTownPosition(0);
            return Enumerable.Range(0,48).Select(i =>
            {
                float angle = Mathf.PI*(i%16)/8;
                return world.BuildPoint(0,"bank",center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(10+(i/16)*4));
            }).First(point=>wagon>0?world.BankWagonDeploymentReason(0,point,wagon)=="":world.CanBuild(0,"bank",point)=="");
        }

        static void StepUntil(World world,System.Func<bool> condition,int seconds)
        {
            for (int i = 0; i < seconds * 10 && !condition(); i++) world.Tick(.1f);
            Assert.IsTrue(condition());
        }
    }
}
