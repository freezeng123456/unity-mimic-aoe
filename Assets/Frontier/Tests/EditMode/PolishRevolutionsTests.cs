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
    }
}
