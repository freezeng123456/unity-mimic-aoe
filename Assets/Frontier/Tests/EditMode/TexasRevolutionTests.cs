using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TexasRevolutionTests
    {
        [Test]
        public void PaidCommitmentConvertsSettlersAndLocksTheIndustrialAge()
        {
            var world = Opening();
            var town = Town(world);
            var player = world.Players[0];
            player.age = 3;
            Assert.IsFalse(Declare(world, town).accepted);
            player.age = 4;
            Assert.IsFalse(Train(world, town, World.TexasVolunteer).accepted);
            Assert.IsFalse(world.Issue(new GameCommand {kind=CommandKind.Ship,item=World.TexasSettlementCard}).accepted);

            Cost full = player.resources;
            Accept(Declare(world, town));
            Assert.AreEqual(new Cost(1000,1000,1000), town.queue.Single().paid);
            Assert.IsTrue(world.WorkerSourcesClosed(0));
            Accept(world.Issue(new GameCommand {kind=CommandKind.CancelQueue,actors=new[]{town.id}}));
            Assert.AreEqual(full, player.resources);
            Assert.IsFalse(world.WorkerSourcesClosed(0));

            var workers = world.Entities.Where(e=>e.owner==0&&e.Worker&&!e.def.waterborne).ToArray();
            var veteran = workers[0];
            veteran.hp = world.MaxHp(veteran)*.37f;
            int population = player.usedPopulation;
            Accept(Declare(world, town));
            world = Reload(world);
            world.Tick(15.1f);

            Assert.IsTrue(world.HasTexasRevolt(0));
            Assert.AreEqual(PoliticalPhase.Revolutionary, world.Players[0].politicalPhase);
            Assert.AreEqual(4, world.Players[0].age);
            Assert.IsTrue(workers.All(worker=>world.Get(worker.id).def.id==World.TexasVolunteer));
            Assert.AreEqual(.37f, world.Get(veteran.id).hp/world.MaxHp(world.Get(veteran.id)), .001f);
            Assert.AreEqual(population, world.Players[0].usedPopulation);
            Assert.IsFalse(world.Issue(new GameCommand {kind=CommandKind.AdvanceAge,actors=new[]{town.id}}).accepted);
            Assert.IsFalse(world.Issue(new GameCommand {kind=CommandKind.RegionalRevolt,actors=new[]{town.id},choice="mx_highland_guard"}).accepted);
            Assert.IsFalse(Train(world,world.Get(town.id),"villager").accepted);
            Assert.AreEqual(World.TexasRevolt, Reload(world).Players[0].revolutionId);
            TestContext.WriteLine($"TEXAS_TRANSITION converted={workers.Length} population={population} age=4 cancellation=refunded");
        }

        [Test]
        public void SettlementShipmentFreezesItsManifestAndRestoresCoinPaidWorkers()
        {
            var world = Declared();
            var town = Town(world);
            var card=world.Rules.Card(World.TexasSettlementCard);
            int expected=world.ShipmentCargoCount(0,card);
            Assert.Greater(expected, 3);
            Assert.That(world.ProductionReason(0,town,World.CivilianRebuildingTechnology,true),Does.Contain("Settlement Charter"));
            Accept(Ship(world, card.id));
            var player=world.Players[0];
            Assert.AreEqual(expected, player.shipments.Single().quotedUnits);
            var forgery=SnapshotCodec.Clone(world.CaptureState());
            forgery.players[0].shipments.Single().quotedUnits=25;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forgery));
            world.Remove(world.Entities.First(e=>e.owner==0&&e.def.id=="house"));
            Assert.AreEqual(expected-1, world.ShipmentCargoCount(0,card));
            world=Reload(world);
            world.Tick(card.travel+.1f);

            Assert.AreEqual(expected, world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="villager"));
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt, world.Players[0].politicalPhase);
            Assert.IsTrue(world.HasTexasRevolt(0));
            Assert.That(world.ShipmentReason(0,card.id),Does.Contain("Already sent"));
            Accept(Train(world,Town(world),"villager"));
            Assert.AreEqual(new Cost(0,0,70), Town(world).queue.Single().paid);
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt, Reload(world).Players[0].politicalPhase);
            TestContext.WriteLine($"TEXAS_SETTLEMENT quoted={expected} delivered={expected} next_settler=70c");
        }

        [Test]
        public void FortUsesItsPaidQueueFirstAndMustersAfterAColdSave()
        {
            var world=Declared();
            Deliver(world,World.TexasSettlementCard);
            var worker=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            var town=Town(world);
            var point=ClearFortSite(world,town.position);
            Accept(world.Issue(new GameCommand {kind=CommandKind.Build,actors=new[]{worker.id},item=World.IndependenceFort,point=point}));
            var fort=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IndependenceFort);
            Advance(world,()=>fort.Complete,120);
            Assert.IsFalse(Muster(world,fort,World.TexasRegular).accepted);
            Deliver(world,World.TexasFortCard);
            Assert.IsFalse(Muster(world,fort,"musketeer").accepted);
            Accept(Muster(world,fort,World.TexasRegular));
            world.Tick(15);
            Assert.AreEqual(15,fort.texasMusterElapsed,.001);
            Accept(Train(world,fort,World.TexasSharpshooter));
            var paid=fort.queue.Single();
            world.Tick(5);
            Assert.AreEqual(15,fort.texasMusterElapsed,.001);
            world=Reload(world);
            fort=world.Get(fort.id);
            Assert.AreEqual(paid.paid,fort.queue.Single().paid);
            world.Tick(paid.duration+.1f);
            Assert.AreEqual(15,fort.texasMusterElapsed,.001);
            var resources=world.Players[0].resources;
            world.Tick(World.TexasMusterSeconds(World.TexasRegular));
            Assert.AreEqual(resources,world.Players[0].resources);
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.TexasRegular));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="TexasCompanyMustered"&&e.entity==fort.id));
            world.Tick(3);
            Accept(Muster(world,fort,World.TexasRegular));
            Assert.AreEqual(3,fort.texasMusterElapsed,.001);
            Accept(Muster(world,fort,""));
            Assert.AreEqual(0,fort.texasMusterElapsed);
            Assert.AreEqual("",Reload(world).Get(fort.id).texasMusterUnit);
            TestContext.WriteLine("TEXAS_FORT paid_build=1 paid_sharpshooter=1 cold_muster=2_regulars spent_on_muster=0");
        }

        [Test]
        public void MinutemenAndArmyResearchUseSeparatePaidEntitlements()
        {
            var world=Declared();
            var town=Town(world);
            var yard=world.Spawn("barracks",0,town.position+new Vector2(11,4));
            Assert.IsFalse(Train(world,yard,World.MexicanGuard).accepted);
            Assert.IsFalse(Train(world,yard,World.MexicanRifleman).accepted);
            Assert.IsTrue(world.TownLevyOptions(0).Single().id==World.TexasLevy);
            Accept(Research(world,town,World.TexasLevy));
            Assert.AreEqual(6,town.queue.Single().population);
            world=Reload(world);
            world.Tick(5.1f);
            Assert.AreEqual(6,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.TexasMinuteman));
            var guard=world.Entities.First(e=>e.def.id==World.TexasMinuteman);
            float health=guard.hp;
            world.Tick(1);
            Assert.Less(guard.hp,health);
            Assert.IsFalse(Research(world,Town(world),World.TexasLevy).accepted);

            const string upgrade="mx_texas_imperial_regulars";
            yard=world.Get(yard.id);
            Assert.IsFalse(Research(world,yard,upgrade).accepted);
            float coin=world.Players[0].resources.coin;
            Deliver(world,World.TexasArmyCard);
            Assert.AreEqual(coin-500,world.Players[0].resources.coin);
            Accept(Research(world,yard,upgrade));
            Assert.AreEqual(default(Cost),yard.queue.Single().paid);
            Assert.AreEqual(124,yard.queue.Single().duration);
            world=Reload(world);
            world.Tick(124.1f);
            Assert.IsTrue(world.Players[0].technologies.Contains(upgrade));
            var unit=world.Spawn(World.TexasRegular,0,guard.position+Vector2.right*5);
            Assert.AreEqual(unit.def.hp*1.3f,world.MaxHp(unit),.01f);
            TestContext.WriteLine("TEXAS_ORDERS minutemen=6 declining_health=true army_charter=500c regular_upgrade=124s");
        }

        [Test]
        public void TexasBlocksRegionalOverlapAndKeepsThePriorCatalogLoadable()
        {
            var rules=Catalog.Load();
            var prior=new World(CatalogBeforeTexas(rules),314159,World.Mexico,"france",5);
            var restored=World.Restore(rules,SnapshotCodec.Clone(prior.CaptureState()));
            Assert.IsFalse(restored.HasTexasRevolt(0));
            Assert.AreEqual(6,rules.regionalRevolts.Length);
            restored.Players[0].age=4;
            restored.Players[0].resources=new Cost(6000,6000,6000);
            var town=Town(restored);
            Accept(restored.Issue(new GameCommand {kind=CommandKind.RegionalRevolt,actors=new[]{town.id},choice="mx_highland_guard"}));
            restored.Tick(53);
            Assert.IsNotNull(restored.MexicanRevolt(0));
            Assert.That(Declare(restored,town).reason,Does.Contain("Reunify"));
            TestContext.WriteLine("TEXAS_COMPAT candidate285=accepted reversible_routes=6 regional_overlap=denied");
        }

        internal static RuleCatalog CatalogBeforeTexas(RuleCatalog rules)
        {
            var previous=CaliforniaRevolutionTests.CatalogBeforeCalifornia(rules);
            previous.entities=previous.entities.Where(entity=>entity.requiredRevolution!=World.TexasRevolt).ToArray();
            previous.techs=previous.techs.Where(technology=>!technology.id.StartsWith("mx_texas_",StringComparison.Ordinal)).ToArray();
            previous.cards=previous.cards.Where(card=>!card.id.StartsWith("mx_texas_",StringComparison.Ordinal)).ToArray();
            previous.revolutions=previous.revolutions.Where(revolt=>revolt.id!=World.TexasRevolt).ToArray();
            return previous;
        }

        private static World Opening()
        {
            var world=new World(Catalog.Load(),314159,World.Mexico,"france",5);
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6000,6000,6000);
            world.AwardXp(0,3000,0,"Texas test");
            for(int i=0;i<4;i++)world.Spawn("house",0,world.OpeningTownPosition(0)+new Vector2(-8,-9+i*6));
            return world;
        }

        private static World Declared()
        {
            var world=Opening();
            Accept(Declare(world,Town(world)));
            world.Tick(15.1f);
            Assert.IsTrue(world.HasTexasRevolt(0));
            return world;
        }

        private static Vector2 ClearFortSite(World world,Vector2 center)
        {
            world.Fog.Tick(world.Entities);
            for(int z=-13;z<=13;z++)for(int x=-13;x<=13;x++)
            {
                var offset=new Vector2(x,z);
                if(offset.sqrMagnitude<64)continue;
                var site=center+offset;
                if(world.CanBuild(0,World.IndependenceFort,site)=="")return site;
            }
            Assert.Fail("No visible Fort site");
            return default;
        }

        private static void Deliver(World world,string card)
        {
            Accept(Ship(world,card));
            world.Tick(world.Rules.Card(card).travel+.1f);
            Assert.IsFalse(world.Players[0].shipments.Any(job=>job.card==card));
        }

        private static EntityState Town(World world)=>world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
        private static World Reload(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        private static CommandResult Declare(World world,EntityState town)=>
            world.Issue(new GameCommand {kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{town.id}});
        private static CommandResult Train(World world,EntityState producer,string id)=>
            world.Issue(new GameCommand {kind=CommandKind.Train,item=id,actors=new[]{producer.id},count=1});
        private static CommandResult Research(World world,EntityState producer,string id)=>
            world.Issue(new GameCommand {kind=CommandKind.Research,item=id,actors=new[]{producer.id}});
        private static CommandResult Ship(World world,string id)=>
            world.Issue(new GameCommand {kind=CommandKind.Ship,item=id});
        private static CommandResult Muster(World world,EntityState fort,string unit)=>
            world.Issue(new GameCommand {kind=CommandKind.TexasFortMuster,item=unit,actors=new[]{fort.id}});
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static void Advance(World world,Func<bool> complete,int seconds)
        {
            for(int i=0;i<seconds*10&&!complete();i++)world.Tick(.1f);
            Assert.IsTrue(complete(),"Simulation timed out at "+world.Time);
        }
    }
}
