using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SonghaiAllianceTests
    {
        internal static void RemoveSonghaiRules(RuleCatalog rules)
        {
            YorubaAllianceTests.RemoveYorubaRules(rules);
            rules.entities=rules.entities.Where(unit=>unit.id!=World.SonghaiCampBuilder).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id is not (World.SonghaiCharter or World.SonghaiRaid or World.TimbuktuChronicle or World.MansaMusaEpic)).ToArray();
            rules.ageChoices=rules.ageChoices.Where(choice=>choice.tech!=World.SonghaiCharter||choice.age==2).ToArray();
            var original=rules.ageChoices.Single(choice=>choice.id=="hausa_songhai_alliance_2");
            original.description="Receive 220 wood for civilian infrastructure.";
            original.tech="";original.unit="";original.count=0;original.crates=new Cost(0,220,0);
        }

        [TestCase(2,200,1)]
        [TestCase(3,700,0)]
        [TestCase(4,1000,0)]
        [TestCase(5,2000,0)]
        public void SonghaiCanBeChosenOnceAtAnyAge(int age,int coin,int builders)
        {
            var world=Opening(age-1);
            var p=world.Players[0];
            if(age>2)world.ApplyTechnology(0,World.HausaCharter);
            var crates=CoinCrates(world);
            Advance(world,"hausa_songhai_alliance_"+age);
            Assert.AreEqual(age,p.age);
            Assert.IsTrue(world.HasSonghaiAlliance(0));
            Assert.AreEqual(coin,CoinCrates(world)-crates);
            Assert.AreEqual(builders,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.SonghaiCampBuilder));
            if(age<5)
            {
                Assert.IsFalse(world.AgeChoices(0,age+1).Any(choice=>choice.tech==World.SonghaiCharter));
                Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{Town(world).id},
                    choice="hausa_songhai_alliance_"+(age+1)}).accepted);
            }
            Assert.IsTrue(Reload(world).HasSonghaiAlliance(0));
        }

        [Test]
        public void CampBuilderDeploysFreeWatchtowerThroughColdRestore()
        {
            var world=Opening(1);
            Advance(world,"hausa_songhai_alliance_2");
            var builder=world.Entities.Single(e=>e.owner==0&&e.def.id==World.SonghaiCampBuilder);
            Assert.AreEqual(0,builder.def.population);
            CollectionAssert.AreEquivalent(new[]{"barracks","stable","tower"},builder.def.constructs);
            var home=Town(world).position;
            var point=Enumerable.Range(0,24).Select(i=>i*Mathf.PI/12).Select(a=>
                world.BuildPoint(0,"tower",home+12*new Vector2(Mathf.Cos(a),Mathf.Sin(a))))
                .First(site=>world.AllianceBuilderDeploymentReason(0,site,builder.id,"tower")=="");
            Assert.IsNotEmpty(world.AllianceBuilderDeploymentReason(0,point,builder.id,"university"));
            var resources=world.Players[0].resources;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,item="tower",point=point,actors=new[]{builder.id}}));
            var builderId=builder.id;
            world=Reload(world);
            builder=world.Get(builderId);
            Assert.AreEqual(3,builder.orders.Single().target);
            for(int i=0;i<480&&builder.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(builder.Alive,builder.status);
            var tower=world.Entities.Single(e=>e.owner==0&&e.def.id=="tower");
            Assert.IsTrue(tower.wagonFoundation);
            Assert.AreEqual(default(Cost),tower.paidConstruction);
            world=Reload(world);
            world.Tick(tower.def.time+1);
            Assert.IsTrue(world.Get(tower.id).Complete);
            Assert.AreEqual(resources,world.Players[0].resources);
        }

        [Test]
        public void RaidReservesHousingAndCanRepeatFromBothProducers()
        {
            var world=Opening(2);
            var town=Town(world);
            var tower=world.Spawn("tower",0,town.position+new Vector2(10,4));
            var p=world.Players[0];p.influence=1500;
            int baseCapacity=p.populationCap;
            var housing=world.Spawn("house",0,town.position+new Vector2(-11,2));
            for(int i=0;p.usedPopulation<baseCapacity-5;i++)
                world.Spawn(world.WorkerDefinition(0).id,0,town.position+new Vector2(-7-i%4,8+i/4));
            var order=Study(tower,World.SonghaiRaid);
            StringAssert.Contains("Songhai Alliance",world.Issue(order).reason);
            world.ApplyTechnology(0,World.SonghaiCharter);
            Assert.That(world.TownLevyOptions(0).Select(t=>t.id),Is.EqualTo(new[]{World.SonghaiRaid}));
            var resources=p.resources;
            Accept(world.Issue(order));
            Assert.AreEqual(1000,p.influence);
            Assert.AreEqual(500,tower.queue.Single().paidInfluence);
            Assert.AreEqual(world.Rules.Entity(World.HausaRaider).population*5,p.reservedPopulation);
            Assert.IsFalse(world.Issue(Study(town,World.SonghaiRaid)).accepted);
            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.entities.Single(e=>e.state.id==tower.id).queue.Single().paidInfluence=499;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));

            var replica=new LanReplica(world.Rules);
            const string match="songhai316",epoch="test";
            var state=LanProjection.Full(world,match,epoch,1,0,new LanQueueTracker().Capture(world));
            replica.Install(LanWire.Body<LanFullState>(LanWire.Decode(LanWire.Encode("full",state,match,epoch))));
            Assert.AreEqual(500,replica.World.Get(tower.id).queue.Single().paidInfluence);
            world=Reload(world);p=world.Players[0];
            world.Tick(10.1f);
            Assert.AreEqual(5,Raiders(world));
            Assert.IsFalse(p.technologies.Contains(World.SonghaiRaid));
            Assert.AreEqual(0,p.reservedPopulation);

            world.Remove(world.Get(housing.id));
            Assert.IsFalse(world.Issue(Study(Town(world),World.SonghaiRaid)).accepted);
            world.Spawn("house",0,town.position+new Vector2(-11,2));
            Accept(world.Issue(Study(Town(world),World.SonghaiRaid)));
            world.Tick(10.1f);
            Assert.AreEqual(10,Raiders(world));
            Assert.AreEqual(500,p.influence);
            Assert.AreEqual(resources,p.resources);
        }

        [Test]
        public void ChronicleCountsActualEnemyLossesAndPaysOnceAfterReload()
        {
            var world=Opening(1);
            var home=Town(world).position;
            var enemy=world.Spawn("musketeer",1,home+new Vector2(7,0));
            var building=world.Spawn("house",1,home+new Vector2(-8,0));
            var discarded=world.Spawn("musketeer",1,home+new Vector2(7,-4));
            var attacker=world.Entities.First(e=>e.owner==0&&e.Worker);
            world.Remove(discarded);
            world.ApplyDamage(enemy,10000,DamageKind.Melee,0,attacker.id);
            world.ApplyDamage(building,10000,DamageKind.Siege,0,attacker.id);
            float expected=.1f*(Value(enemy.def.cost)+Value(building.def.cost));
            Assert.AreEqual(expected,world.SonghaiPayout(0,World.TimbuktuChronicle),.001f);
            Advance(world,"hausa_songhai_alliance_2");
            var campus=University(world);world.Players[0].influence=600;
            Accept(world.Issue(Study(campus,World.TimbuktuChronicle)));
            world=Reload(world);
            Assert.AreEqual(expected,world.SonghaiPayout(0,World.TimbuktuChronicle),.001f);
            world.Tick(10.1f);
            Assert.IsTrue(world.Players[0].technologies.Contains(World.TimbuktuChronicle));
            Assert.AreEqual(expected,world.Events.Single(e=>e.kind=="SonghaiPayout").amount,.001f);
            Assert.IsFalse(world.Issue(Study(world.Get(campus.id),World.TimbuktuChronicle)).accepted);
            world.Tick(12);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="SonghaiPayout"));
        }

        [Test]
        public void EpicUsesCreditedMinesAndTradeGoodsButExcludesTradeInfluence()
        {
            var world=Opening(2);
            var mine=world.Entities.First(e=>e.def.id=="mine"&&world.IsVisible(0,e));
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,target=mine.id,actors=new[]{worker.id}}));
            var post=world.Spawn("trade_post",0,world.Get(world.TradeSockets[0].entity).position);
            Accept(world.Issue(new GameCommand{kind=CommandKind.UpgradeTradeRoute,actors=new[]{post.id},index=1}));
            world.Tick(World.TradeRouteUpgradeFor(1).seconds+.1f);
            Accept(Trade(world,post,ResourceKind.Influence));
            WaitDelivery(world,post,ResourceKind.Influence);
            var p=world.Players[0];
            Assert.That(p.gathered.coin,Is.GreaterThan(0));
            Assert.AreEqual(p.gathered.coin*.1f,world.SonghaiPayout(0,World.MansaMusaEpic),.001f);
            Accept(Trade(world,post,ResourceKind.Wood));
            WaitDelivery(world,post,ResourceKind.Wood);
            Assert.That(p.tradeIncome.wood,Is.GreaterThan(0));
            Accept(Trade(world,post,ResourceKind.Influence));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Stop,actors=new[]{worker.id}}));
            var expected=(p.gathered.coin+p.tradeIncome.wood)*.1f;
            Assert.AreEqual(expected,world.SonghaiPayout(0,World.MansaMusaEpic),.001f);

            world.ApplyTechnology(0,World.SonghaiCharter);
            var campus=University(world);p.influence=600;
            Accept(world.Issue(Study(campus,World.MansaMusaEpic)));
            world=Reload(world);p=world.Players[0];
            var coin=p.resources.coin;
            world.Tick(10.1f);
            Assert.AreEqual(expected,p.resources.coin-coin,.001f);
            Assert.AreEqual(expected,world.Events.Single(e=>e.kind=="SonghaiPayout").amount,.001f);
        }

        [Test]
        public void OlderWoodRewardSaveDoesNotReceiveASecondAgeTwoReward()
        {
            var rules=Catalog.Load();var prior=SnapshotCodec.Clone(rules);
            RemoveSonghaiRules(prior);
            var world=Opening(1,prior);
            Advance(world,"hausa_songhai_alliance_2");
            world=World.Restore(rules,world.CaptureState());
            Assert.IsFalse(world.HasSonghaiAlliance(0));
            Assert.AreEqual(0,world.SonghaiPayout(0,World.TimbuktuChronicle));
            Assert.AreEqual(0,world.SonghaiPayout(0,World.MansaMusaEpic));
            Assert.IsFalse(world.Entities.Any(e=>e.def.id==World.SonghaiCampBuilder));
            Assert.IsTrue(world.AgeChoices(0,3).Any(choice=>choice.tech==World.SonghaiCharter));
        }

        [Test]
        public void HausaAiDeploysAnUnassignedCampBuilder()
        {
            var world=Opening(1);
            Advance(world,"hausa_songhai_alliance_2");
            var builder=world.Entities.Single(e=>e.owner==0&&e.def.id==World.SonghaiCampBuilder);
            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);
            Assert.AreEqual(OrderKind.DeployAlliance,builder.orders.Single().kind);
            Assert.AreEqual(1,builder.orders.Single().target);
        }

        private static World Opening(int age,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
            world.Players[0].age=age;
            world.Players[0].resources=new Cost(8000,8000,8000);
            return world;
        }
        private static World Reload(World world)=>World.Restore(world.Rules,world.CaptureState());
        private static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        private static EntityState University(World world)=>world.Spawn(World.HausaUniversity,0,Town(world).position+new Vector2(11,4));
        private static int Raiders(World world)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaRaider);
        private static float CoinCrates(World world)=>world.Entities.Where(e=>e.owner==0&&e.def.id=="crate_coin").Sum(e=>e.remaining);
        private static float Value(Cost cost)=>cost.food+cost.wood+cost.coin;
        private static GameCommand Study(EntityState site,string item)=>new GameCommand{kind=CommandKind.Research,item=item,actors=new[]{site.id}};
        private static CommandResult Trade(World world,EntityState site,ResourceKind mode)
            =>world.Issue(new GameCommand{kind=CommandKind.TradeMode,actors=new[]{site.id},index=(int)mode});
        private static void WaitDelivery(World world,EntityState site,ResourceKind mode)
        {
            int start=world.Events.Count;
            for(int i=0;i<240;i++)
            {
                world.Tick(1);
                if(world.Events.Skip(start).Any(e=>e.kind=="TradeDelivery"&&e.entity==site.id&&e.message==mode.ToString()))return;
            }
            Assert.Fail("No "+mode+" delivery");
        }
        private static void Advance(World world,string choice)
        {
            var town=Town(world);
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=choice}));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
        }
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
