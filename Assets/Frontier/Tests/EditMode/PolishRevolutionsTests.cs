using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PolishRevolutionsTests
    {
        static World Opening(int age=3,int maxAge=5)
        {
            var world=new World(Catalog.Load(),314158,World.Poland,World.Denmark,maxAge);
            world.Players[0].age=age;
            world.Players[0].resources=new Cost(3300,2600,2400);
            return world;
        }

        static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        static GameCommand Join(EntityState town,string choice)=>new GameCommand
            {kind=CommandKind.Revolution,actors=new[]{town.id},choice=choice};
        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }

        static void Until(World world,Func<bool> ready,int ticks=700)
        {
            for(int i=0;i<ticks&&!ready();i++)world.Tick();
            Assert.IsTrue(ready(),"Condition at "+world.Time.ToString("F1")+" seconds");
        }

        [Test]
        public void EarlyRoutesRequireAgeThreeAndCancelBeforeAnotherChoice()
        {
            var early=Opening(2);
            Assert.IsFalse(early.Issue(Join(Town(early),World.PolishLivonianLeague)).accepted);
            var closed=Opening(3,3);
            Assert.IsFalse(closed.Issue(Join(Town(closed),World.PolishFrontierHost)).accepted);
            var world=Opening(3,4);
            var town=Town(world);
            var player=world.Players[0];
            var before=player.resources;
            Assert.IsFalse(world.Issue(Join(town,"")).accepted);
            Assert.IsFalse(world.Issue(Join(town,World.BrazilRevolution)).accepted);
            Accept(world,Join(town,World.PolishLivonianLeague));
            Assert.That(world.RevolutionDefinition(0,World.PolishLivonianLeague).cost,Is.EqualTo(town.queue.Single().paid));
            Assert.IsFalse(world.Issue(Join(town,World.PolishFrontierHost)).accepted);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice="pl_treasurer_4"}).accepted);
            Assert.IsFalse(world.WorkerSourcesClosed(0));
            Accept(world,new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{town.id},index=0});
            Assert.AreEqual(before,player.resources);
            Assert.AreEqual(PoliticalPhase.Empire,player.politicalPhase);
            Accept(world,Join(town,World.PolishFrontierHost));
            Assert.AreEqual(World.PolishFrontierHost,town.queue.Single().item);
        }

        [Test]
        public void FrontierKeepsExistingVillagersAndPaidSettlerCargoWhileAddingFarmAndCavalryProduction()
        {
            var world=Opening();
            var town=Town(world);
            var estate=world.Spawn(World.PolishFolwark,0,town.position+new Vector2(10,7));
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            int startWorkers=world.Entities.Count(e=>e.owner==0&&e.Worker);
            float rate=world.GatherRate(worker,estate);
            world.AwardXp(0,1900,0,"Frontier transition fixture");
            Accept(world,Join(town,World.PolishFrontierHost));
            Until(world,()=>town.queue.Single().elapsed>=22,250);
            Accept(world,new GameCommand{kind=CommandKind.Ship,item="pl_yard_families"});
            Assert.AreEqual(3,world.Players[0].shipments.Single().quotedUnits);
            var snap=SnapshotCodec.Clone(world.CaptureState());
            var bad=SnapshotCodec.Clone(snap);
            bad.entities.Single(e=>e.state.id==town.id).queue.Single().item=World.PolishLivonianLeague;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,bad));
            var tracker=new LanQueueTracker();
            var replica=new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world,"frontier","poland",1,0,tracker.Capture(world)));
            Assert.AreEqual(World.PolishFrontierHost,replica.World.Get(town.id).queue.Single().item);
            world=World.Restore(world.Rules,snap);
            Until(world,()=>world.HasPolishFrontierHost(0));
            Assert.AreEqual(3,world.Players[0].age);
            Assert.IsTrue(world.Get(worker.id).Worker);
            Assert.AreEqual(0,world.Events.Count(e=>e.kind=="WorkerConverted"&&e.player==0));
            Assert.AreEqual(rate*1.2,world.GatherRate(world.Get(worker.id),world.Get(estate.id)),.001);
            Assert.That(world.ActiveShipmentCards(0),Is.EquivalentTo(new[]{"pl_frontier_bows","pl_host_supplies","pl_host_patrol"}));
            Assert.That(world.AgeReason(0,world.Get(town.id)),Does.Contain("III"));
            Assert.IsFalse(world.Issue(Join(world.Get(town.id),World.PolishLivonianLeague)).accepted);
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(World.PolishCharterBastion)));
            Assert.That(world.ProductionReason(0,world.Get(town.id),World.CivilianRebuildingTechnology,true),
                Does.Contain("already open"));
            Accept(world,new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item="villager"});
            var train=new GameCommand{kind=CommandKind.Train,actors=new[]{estate.id},item=World.PolishFrontierArcher};
            Assert.IsFalse(world.Issue(train).accepted);
            Accept(world,new GameCommand{kind=CommandKind.FolwarkCharter,actors=new[]{estate.id},index=(int)FolwarkCharter.Remount});
            Accept(world,train);
            Assert.AreEqual(new Cost(95,0,80),world.Get(estate.id).queue.Single().paid);
            Until(world,()=>world.Get(estate.id).queue.Count==0&&world.Get(town.id).queue.Count==0);
            Assert.AreEqual(startWorkers+4,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.Worker));
            Assert.AreEqual(4,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.PolishFrontierArcher));
        }

        [Test]
        public void LivonianBastionProducesFootmenAndRaisesOnlyItsProtectedPostsDelivery()
        {
            var world=Opening();
            var town=Town(world);
            var socket=world.TradeSockets.First();
            var post=world.Spawn("trade_post",0,world.Get(socket.entity).position);
            var state=world.Players[0];
            state.technologies.Add("cargo_ledgers");
            Accept(world,new GameCommand{kind=CommandKind.TradeMode,actors=new[]{post.id},index=(int)ResourceKind.Coin});
            Accept(world,Join(town,World.PolishLivonianLeague));
            Until(world,()=>world.HasPolishLivonianLeague(0));
            Assert.That(world.ActiveShipmentCards(0),Does.Contain("pl_league_order"));
            Assert.That(world.ActiveShipmentCards(0),Does.Not.Contain("pl_frontier_bows"));
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(World.PolishFrontierArcher)));
            float ordinary=world.Rules.landmarks.tradeResources.coin*world.Rules.landmarks.tradeUpgradeMultiplier;
            world.Fog.Reveal(0,post.position,19);
            var worker=world.Spawn("villager",0,world.Navigation.NearestWalkable(post.position+Vector2.up*7,.4f));
            var point=Enumerable.Range(0,15).SelectMany(r=>Enumerable.Range(-r,r*2+1)
                .SelectMany(x=>Enumerable.Range(-r,r*2+1).Select(y=>post.position+new Vector2(x,y))))
                .First(p=>world.PolishBastionProtects(0,p,post)&&world.CanBuild(0,World.PolishCharterBastion,p)=="");
            Accept(world,new GameCommand{kind=CommandKind.Build,actors=new[]{worker.id},
                item=World.PolishCharterBastion,point=point});
            var bastion=world.Entities.Single(e=>e.def.id==World.PolishCharterBastion);
            Assert.IsFalse(world.PolishCharteredTrade(post));
            Until(world,()=>bastion.Complete,760);
            Assert.IsTrue(world.PolishCharteredTrade(post));
            var foreign=world.Spawn("trade_post",1,world.Get(world.TradeSockets.Skip(1).First().entity).position);
            Assert.IsFalse(world.PolishCharteredTrade(foreign));
            float was=world.Time;
            Until(world,()=>world.Events.Any(e=>e.kind=="TradeDelivery"&&e.entity==post.id&&e.time>was),1700);
            Assert.That(world.Events.Last(e=>e.kind=="TradeDelivery"&&e.entity==post.id).amount,Is.EqualTo(ordinary*1.3f).Within(.001));
            Accept(world,new GameCommand{kind=CommandKind.Train,actors=new[]{bastion.id},item=World.PolishOrderFootman});
            Until(world,()=>bastion.queue.Count==0);
            Assert.That(world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.PolishOrderFootman),Is.EqualTo(4));
            int postId=post.id;
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.IsTrue(world.PolishCharteredTrade(world.Get(postId)));
            Accept(world,new GameCommand{kind=CommandKind.Demolish,actors=new[]{bastion.id}});
            Assert.IsFalse(world.PolishCharteredTrade(world.Get(postId)));
            was=world.Time;
            Until(world,()=>world.Events.Any(e=>e.kind=="TradeDelivery"&&e.entity==postId&&e.time>was),1700);
            Assert.That(world.Events.Last(e=>e.kind=="TradeDelivery"&&e.entity==postId).amount,Is.EqualTo(ordinary).Within(.001));
        }

        [Test]
        public void WarsawUsesSeparateAgeAndKeepsOrdinarySettlerProduction()
        {
            var early=Opening();
            Assert.IsFalse(early.Issue(Join(Town(early),World.PolishWarsawDirectorate)).accepted);
            var closed=Opening(4,4);
            Assert.IsFalse(closed.Issue(Join(Town(closed),World.PolishWarsawDirectorate)).accepted);

            var world=Opening(4);
            var town=Town(world);
            var player=world.Players[0];
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var before=player.resources;
            Assert.IsFalse(world.ClassicIndustryAvailable(0));
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(World.PolishLegionLine)));
            Assert.IsFalse(world.Issue(Join(town,World.PolishFrontierHost)).accepted);
            Accept(world,Join(town,World.PolishWarsawDirectorate));
            Assert.AreEqual(new Cost(750,300,550),town.queue.Single().paid);
            Accept(world,new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{town.id},index=0});
            Assert.AreEqual(before,player.resources);
            Accept(world,Join(town,World.PolishWarsawDirectorate));
            world.Tick();
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual(World.PolishWarsawDirectorate,world.Get(town.id).queue.Single().item);
            Until(world,()=>world.HasPolishWarsawDirectorate(0));
            Assert.AreEqual(4,world.Players[0].age);
            Assert.That(world.AgeReason(0,world.Get(town.id)),Does.Contain("IV"));
            Assert.IsTrue(world.Get(worker.id).Worker);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="WorkerConverted"));
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(World.PolishOrderFootman)));
            Accept(world,new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item="villager"});
            Assert.IsTrue(world.ActiveShipmentCards(0).Contains("pl_warsaw_arsenal"));
            Assert.IsFalse(world.ActiveShipmentCards(0).Contains("pl_frontier_bows"));
        }

        [Test]
        public void WarsawDeploysTwoRealWagonsAndResumesArtilleryProductionAfterRestore()
        {
            var world=Opening(4);
            var town=Town(world);
            world.AwardXp(0,2300,0,"Industrial route fixture");
            Accept(world,Join(town,World.PolishWarsawDirectorate));
            Until(world,()=>world.HasPolishWarsawDirectorate(0));
            Assert.IsTrue(world.ClassicIndustryAvailable(0));
            Assert.AreEqual(World.PolishArsenalGun,world.FactoryArtilleryDefinition(0).id);
            Accept(world,new GameCommand{kind=CommandKind.Ship,item="pl_warsaw_arsenal"});
            Accept(world,new GameCommand{kind=CommandKind.Ship,item="pl_warsaw_works"});
            Assert.AreEqual(2,world.Players[0].shipments.Count);
            Assert.That(world.IndustrialShipmentReason(0,world.Rules.Card("pl_warsaw_arsenal")),Does.Contain("limit"));
            Until(world,()=>world.Players[0].shipments.Count==0,1050);
            var wagons=world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id=="factory_wagon").ToArray();
            Assert.AreEqual(2,wagons.Length);
            foreach(var wagon in wagons)
            {
                var site=Enumerable.Range(-9,19).SelectMany(y=>Enumerable.Range(-9,19)
                    .Select(x=>town.position+new Vector2(x,y))).OrderBy(p=>(p-wagon.position).sqrMagnitude)
                    .First(p=>world.CanBuild(0,"factory",p)==""&&world.IndustrialDeploymentReason(0,p,wagon.id)=="");
                Accept(world,new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item="factory",point=site});
            }
            Until(world,()=>wagons.All(w=>!w.Alive),450);
            var factories=world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id=="factory").ToArray();
            Assert.AreEqual(2,factories.Length);
            Assert.IsTrue(factories.All(f=>!f.Complete));
            Until(world,()=>factories.All(f=>f.Complete));

            world.Spawn("house",0,town.position+new Vector2(12,8));
            world.Spawn("house",0,town.position+new Vector2(12,-8));
            var barracks=world.Spawn("barracks",0,town.position+new Vector2(0,12));
            Accept(world,new GameCommand{kind=CommandKind.Train,actors=new[]{barracks.id},item=World.PolishLegionLine});
            Assert.AreEqual(new Cost(85,0,65),barracks.queue.Single().paid);
            Accept(world,new GameCommand{kind=CommandKind.FactoryMode,actors=new[]{factories[0].id},item="artillery"});
            Accept(world,new GameCommand{kind=CommandKind.FactoryMode,actors=new[]{factories[1].id},item="wood"});
            var originalWood=world.Players[0].resources.wood;
            Until(world,()=>factories[0].factoryElapsed>=20);
            Assert.Greater(world.Players[0].resources.wood,originalWood);
            var gunProgress=factories[0].factoryElapsed;
            int factoryId=factories[0].id;
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual(gunProgress,world.Get(factoryId).factoryElapsed);
            Until(world,()=>world.Events.Any(e=>e.kind=="FactoryArtilleryProduced"&&e.entity==factoryId&&
                e.message==World.PolishArsenalGun));
            var gun=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.PolishArsenalGun);
            Assert.AreEqual(28,gun.def.range);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id==World.PolishLegionLine));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item="pl_warsaw_arsenal"}).accepted);
        }

        [TestCase(World.PolishHungarianUprising,World.PolishGrenzer,World.PolishHonved,World.PolishMagyarHussar,"pl_hungary_hussars")]
        [TestCase(World.PolishAmericanVolunteers,World.PolishContinentalMilitia,World.PolishSharpshooter,World.PolishPulaskiUhlan,"pl_america_legion")]
        public void IndustrialMilitaryRouteConvertsSettlersAndSuppliesItsOwnTroops(string route,string levy,string infantry,string cavalry,string shipment)
        {
            var world=Opening(4);
            var town=Town(world);
            var workers=world.Entities.Where(e=>e.owner==0&&e.Worker).Select(e=>e.id).ToArray();
            var first=world.Get(workers[0]);
            first.hp*=.5f;
            int population=world.Players[0].usedPopulation;
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(levy)));
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(cavalry)));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=shipment}).accepted);
            world.Spawn("house",0,town.position+new Vector2(0,-9));
            var initial=world.Players[0].resources;
            Accept(world,Join(town,route));
            Assert.IsTrue(world.WorkerSourcesClosed(0));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Train,item="villager",actors=new[]{town.id}}).accepted);
            Accept(world,new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{town.id},index=0});
            Assert.AreEqual(initial,world.Players[0].resources);
            Assert.IsFalse(world.WorkerSourcesClosed(0));
            Accept(world,Join(town,route));
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.IsTrue(world.WorkerSourcesClosed(0));
            Until(world,()=>world.Players[0].revolutionId==route);
            Assert.IsTrue(workers.All(id=>world.Get(id).def.id==levy));
            Assert.AreEqual(population,world.Players[0].usedPopulation);
            Assert.AreEqual(.5f,world.Get(first.id).hp/world.MaxHp(world.Get(first.id)),.001f);
            Assert.AreEqual(4,world.Players[0].age);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id}}).accepted);
            Assert.That(world.ActiveShipmentCards(0),Does.Contain(shipment));
            string foreign=route==World.PolishHungarianUprising?"pl_america_legion":"pl_hungary_hussars";
            Assert.That(world.ActiveShipmentCards(0),Does.Not.Contain(foreign));

            world.AwardXp(0,1200,town.id,"Industrial revolution shipment review");
            Accept(world,new GameCommand{kind=CommandKind.Ship,item=shipment});
            var barracks=world.Spawn("barracks",0,town.position+new Vector2(11,6));
            var stable=world.Spawn("stable",0,town.position+new Vector2(-11,8));
            Accept(world,new GameCommand{kind=CommandKind.Train,item=levy,actors=new[]{town.id}});
            Accept(world,new GameCommand{kind=CommandKind.Train,item=infantry,actors=new[]{barracks.id}});
            Accept(world,new GameCommand{kind=CommandKind.Train,item=cavalry,actors=new[]{stable.id}});
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Until(world,()=>world.Players[0].shipments.Count==0&&world.Get(town.id).queue.Count==0&&
                world.Get(stable.id).queue.Count==0&&world.Get(barracks.id).queue.Count==0);
            Assert.AreEqual(world.Rules.Card(shipment).count+1,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==cavalry));
            Assert.AreEqual(workers.Length+1,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==levy));
            var marksman=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==infantry);
            string drill=route==World.PolishHungarianUprising?"pl_hungary_muster":"pl_america_drill";
            Accept(world,new GameCommand{kind=CommandKind.Ship,item=drill});
            var technology=world.Rules.Card(drill).tech;
            Until(world,()=>world.Players[0].technologies.Contains(technology));
            string enemyId=route==World.PolishHungarianUprising?"black_watch_highlander":World.DanishStraitGuard;
            var target=world.Spawn(enemyId,1,world.Navigation.NearestWalkable(marksman.position+new Vector2(9,0),.45f));
            world.Fog.Reveal(0,target.position,8);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{marksman.id},target=target.id,point=target.position});
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==marksman.id&&e.target==target.id));
            var shot=world.Events.First(e=>e.kind=="Damage"&&e.entity==marksman.id&&e.target==target.id);
            Assert.Greater(shot.amount,20);

            Accept(world,new GameCommand{kind=CommandKind.Research,item=World.CivilianRebuildingTechnology,actors=new[]{town.id}});
            Until(world,()=>!world.WorkerSourcesClosed(0));
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt,world.Players[0].politicalPhase);
            Accept(world,new GameCommand{kind=CommandKind.Train,item="villager",actors=new[]{town.id}});
            Debug.Log($"POLISH_REVOLUTION route={route} converted={workers.Length} shipment={shipment} cavalry={world.Rules.Card(shipment).count} shotDamage={shot.amount:F1} paidRestoration={world.Time:F1}");
        }

        [Test]
        public void HungarianWatchtowerReserveSurvivesHousingWaitAndCountsLaterConstructionOnce()
        {
            var world=Opening(4);
            var town=Town(world);
            var tower=world.Spawn("tower",0,town.position+new Vector2(9,8));
            for(int i=0;i<14;i++)world.Spawn("villager",0,town.position+new Vector2(-7-i%4*1.1f,2+i/4*1.1f));
            Accept(world,Join(town,World.PolishHungarianUprising));
            Until(world,()=>world.HasPolishHungarianUprising(0));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="MagyarTowerReserve"&&e.entity==tower.id));
            Assert.IsTrue(world.Players[0].rewards.Any(r=>r.unit==World.PolishMagyarHussar));
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            world.Spawn("house",0,town.position+new Vector2(0,-11));
            Until(world,()=>world.Entities.Any(e=>e.Alive&&e.def.id==World.PolishMagyarHussar));
            Accept(world,new GameCommand{kind=CommandKind.Research,item=World.CivilianRebuildingTechnology,actors=new[]{town.id}});
            Until(world,()=>!world.WorkerSourcesClosed(0));
            Accept(world,new GameCommand{kind=CommandKind.Train,item="villager",actors=new[]{town.id}});
            Until(world,()=>world.Entities.Any(e=>e.Alive&&e.owner==0&&e.Worker));
            var worker=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.Worker);
            var point=Enumerable.Range(0,16).Select(n=>n*Mathf.PI/8).Select(angle=>
                town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*10)
                .First(site=>world.CanBuild(0,"tower",site)=="");
            Accept(world,new GameCommand{kind=CommandKind.Build,actors=new[]{worker.id},item="tower",point=point});
            var foundation=world.Entities.Single(e=>e.owner==0&&e.def.id=="tower"&&!e.Complete);
            Until(world,()=>foundation.Complete,1000);
            Until(world,()=>world.Entities.Count(e=>e.Alive&&e.def.id==World.PolishMagyarHussar)==2);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="MagyarTowerReserve"&&e.entity==foundation.id));
        }

        [TestCase(World.PolishHungarianUprising)]
        [TestCase(World.PolishAmericanVolunteers)]
        public void PolishAiCommitsToACompatibleMilitaryRouteAndReservesCivilianRecovery(string route)
        {
            var world=new World(Catalog.Load(),314156,World.Poland,World.Denmark,5);
            var town=Town(world);
            for(int i=0;i<25;i++)world.Spawn("villager",0,town.position+new Vector2(8+i%5,2+i/5));
            for(int i=0;i<8;i++)world.Spawn(World.PolishMarksman,0,town.position+new Vector2(8+i,10));
            string building=route==World.PolishHungarianUprising?"tower":"barracks";
            world.Spawn(building,0,town.position+new Vector2(-11,5));
            world.Spawn(building,0,town.position+new Vector2(-13,-5));
            if(route==World.PolishAmericanVolunteers)world.Spawn("stable",0,town.position+new Vector2(-7,-10));
            world.Players[0].age=4;
            var rule=world.RevolutionDefinition(0,route);
            var planner=new AiRevolution071(world,0,AiDifficultyProfile.From(world.Rules,"standard"));
            world.Players[0].resources=rule.cost;
            Assert.IsFalse(planner.TryCommit(town));
            var recovery=world.Rules.Tech(World.CivilianRebuildingTechnology).cost+planner.StarterWorkerCost;
            Assert.AreEqual(rule.cost+recovery,planner.Reserve);
            world.Players[0].resources+=recovery;
            Assert.IsTrue(planner.TryCommit(town));
            Assert.AreEqual(route,town.queue.Single().item);
            Assert.AreEqual(recovery,world.Players[0].resources);
        }

        internal static RuleCatalog CatalogBeforeIndustrialRoutes(RuleCatalog current)
        {
            var old=DutchBankingTests.CatalogBeforeDutchBanking(current);
            var routes=new[]{World.PolishHungarianUprising,World.PolishAmericanVolunteers};
            var newCards=old.revolutions.Where(r=>routes.Contains(r.id)).SelectMany(r=>r.cards).ToArray();
            old.revolutions=old.revolutions.Where(r=>!routes.Contains(r.id)).ToArray();
            old.entities=old.entities.Where(d=>!routes.Contains(d.requiredRevolution)).ToArray();
            old.cards=old.cards.Where(c=>!newCards.Contains(c.id)).ToArray();
            old.techs=old.techs.Where(t=>t.id!="pl_hungary_border_drill"&&t.id!="pl_america_continental_drill").ToArray();
            return old;
        }

        [Test]
        public void WarsawSaveWithEarlierCatalogStillRestores()
        {
            var world=Opening(4);
            var old=CatalogBeforeIndustrialRoutes(world.Rules);
            Accept(world,Join(Town(world),World.PolishWarsawDirectorate));
            var snapshot=world.CaptureState();
            snapshot.rulesHash=SnapshotCodec.RulesHash(old);
            var cold=World.Restore(world.Rules,snapshot);
            Assert.AreEqual(World.PolishWarsawDirectorate,Town(cold).queue.Single().item);
            Until(cold,()=>cold.HasPolishWarsawDirectorate(0));
        }

        [Test]
        public void WarsawAiCanWaitForAgeFourAndPayForTheRoute()
        {
            var world=new World(Catalog.Load(),314156,World.Poland,World.Denmark,5);
            var town=Town(world);
            for(int i=0;i<12;i++)world.Spawn("villager",0,town.position+new Vector2(10+i%4,4+i/4));
            for(int i=0;i<5;i++)world.Spawn(World.PolishMarksman,0,town.position+new Vector2(4+i,10));
            var rule=world.RevolutionDefinition(0,World.PolishWarsawDirectorate);
            var planner=new AiRevolution071(world,0,AiDifficultyProfile.From(world.Rules,"standard"));
            world.Players[0].resources=rule.cost;
            world.Players[0].age=3;
            Assert.IsTrue(planner.AllowsAgeAdvance);
            Assert.IsFalse(planner.TryCommit(town));
            world.Players[0].age=4;
            Assert.IsFalse(planner.AllowsAgeAdvance);
            Assert.AreEqual(rule.cost,planner.Reserve);
            Assert.IsTrue(planner.TryCommit(town));
            Assert.AreEqual(rule.id,town.queue.Single().item);
            Assert.AreEqual(new Cost(),world.Players[0].resources);
        }
    }
}
