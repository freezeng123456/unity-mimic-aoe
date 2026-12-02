using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PolishCommonwealthTests
    {
        static World Opening()=>new World(Catalog.Load(),314159,World.Poland,"france");
        static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        static EntityState Worker(World world)=>world.Entities.First(e=>e.owner==0&&e.Worker);
        static GameCommand Use(EntityState site,CommandKind kind,int index)=>new GameCommand{kind=kind,actors=new[]{site.id},index=index};
        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }

        static void Until(World world,Func<bool> ready,int ticks=550)
        {
            for(int i=0;i<ticks&&!ready();i++)world.Tick();
            Assert.IsTrue(ready(),"Condition at "+world.Time.ToString("F1")+" seconds");
        }

        static EntityState Build(World world,string id,Vector2 near)
        {
            var point=Enumerable.Range(0,12).SelectMany(r=>Enumerable.Range(-r,r*2+1)
                .SelectMany(x=>Enumerable.Range(-r,r*2+1).Select(y=>near+new Vector2(x,y))))
                .First(p=>world.CanBuild(0,id,p)=="");
            Accept(world,new GameCommand{kind=CommandKind.Build,actors=new[]{Worker(world).id},item=id,point=point});
            var site=world.Entities.Single(e=>e.owner==0&&e.def.id==id&&e.position==point);
            Until(world,()=>site.Complete,650);
            return site;
        }

        [Test]
        public void PaidChartersAreLocalAndUnlockOnlyTheRemountQueue()
        {
            var world=Opening();
            var owner=world.Players[0];
            var town=Town(world);
            var hetman=world.Entities.Single(e=>e.owner==0&&e.def.id==World.PolishHetman);
            Assert.IsTrue(World.CanClaimTreasure(hetman));
            Assert.IsTrue(world.CanConstruct(hetman,"trade_post"));
            Assert.IsFalse(world.CanConstruct(hetman,"stable"));
            owner.resources=new Cost(1900,1600,1300);
            var farm=Build(world,World.PolishFolwark,town.position+new Vector2(10,8));
            Assert.AreEqual(28,owner.populationCap);
            Assert.IsFalse(world.Issue(Use(farm,CommandKind.FolwarkCharter,(int)FolwarkCharter.Grain)).accepted);
            owner.age=2;
            var other=Build(world,World.PolishFolwark,town.position+new Vector2(8,-10));
            float baseRate=world.GatherRate(Worker(world),farm);
            float wood=owner.resources.wood,coin=owner.resources.coin;
            Accept(world,Use(farm,CommandKind.FolwarkCharter,(int)FolwarkCharter.Grain));
            Assert.AreEqual(wood-65,owner.resources.wood,.01f);
            Assert.AreEqual(coin-20,owner.resources.coin,.01f);
            Assert.IsFalse(world.Issue(Use(farm,CommandKind.FolwarkCharter,(int)FolwarkCharter.Grain)).accepted);
            Assert.AreEqual(baseRate*1.35f,world.GatherRate(Worker(world),farm),.001f);
            Assert.AreEqual(baseRate,world.GatherRate(Worker(world),other),.001f);
            var train=new GameCommand{kind=CommandKind.Train,item=World.PolishBorderHorse,actors=new[]{other.id}};
            Assert.IsFalse(world.Issue(train).accepted);
            Accept(world,Use(other,CommandKind.FolwarkCharter,(int)FolwarkCharter.Remount));
            Assert.AreEqual(baseRate*.75f,world.GatherRate(Worker(world),other),.001f);
            Accept(world,train);
            Assert.AreEqual(new Cost(85,0,65),other.queue.Single().paid);
            Assert.IsFalse(world.Issue(Use(other,CommandKind.FolwarkCharter,(int)FolwarkCharter.Grain)).accepted);
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            var restored=world.Get(other.id);
            Assert.AreEqual(FolwarkCharter.Grain,world.Get(farm.id).folwarkCharter);
            Assert.AreEqual(FolwarkCharter.Remount,restored.folwarkCharter);
            Until(world,()=>restored.queue.Count==0);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==World.PolishBorderHorse));
        }

        [Test]
        public void SejmSwitchesRealIncomeWithSettlerPopulationAndStopsIfDemolished()
        {
            var world=Opening();
            var owner=world.Players[0];
            owner.age=2;
            owner.resources=new Cost(1200,1200,1200);
            var town=Town(world);
            var site=Build(world,World.PolishSejm,town.position+new Vector2(9,8));
            var counter=owner.passiveIncome;
            for(int i=0;i<100;i++)world.Tick();
            Assert.AreEqual(4.2f,owner.passiveIncome.food-counter.food,.02f);
            Accept(world,Use(site,CommandKind.TradeMode,(int)ResourceKind.Coin));
            Assert.IsFalse(world.Issue(Use(site,CommandKind.TradeMode,0)).accepted);
            var altered=Use(site,CommandKind.TradeMode,(int)ResourceKind.Wood);
            altered.player=1;
            Assert.IsFalse(world.Issue(altered).accepted);
            var worker=world.Spawn(world.WorkerDefinition(0).id,0,town.position+Vector2.right*7);
            Assert.AreEqual(.49,world.SejmPolicyRate(0),.001);
            for(int i=0;i<100;i++)world.Tick();
            Assert.AreEqual(4.9f,owner.passiveIncome.coin-counter.coin,.02f);
            Assert.AreEqual(4.2f,owner.passiveIncome.food-counter.food,.02f);
            var queues=new LanQueueTracker();
            var replica=new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world,"sejm","poland",1,0,queues.Capture(world)));
            Assert.AreEqual(ResourceKind.Coin,World.SejmResource(replica.World.Get(site.id)));
            world.Remove(worker);
            Assert.AreEqual(.42,world.SejmPolicyRate(0),.001);
            Accept(world,Use(site,CommandKind.Demolish,0));
            float final=owner.passiveIncome.coin;
            for(int i=0;i<50;i++)world.Tick();
            Assert.AreEqual(final,owner.passiveIncome.coin,.001f);
        }

        [Test]
        public void PaidWingedLancerChargesAfterMovementAndOnlyHitsTheLineBehind()
        {
            var world=Opening();
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(1800,1600,1200);
            var stable=Build(world,"stable",Town(world).position+new Vector2(10,8));
            Accept(world,new GameCommand{kind=CommandKind.Train,actors=new[]{stable.id},item=World.PolishLancer});
            Assert.AreEqual(new Cost(155,0,110),stable.queue.Single().paid);
            Until(world,()=>stable.queue.Count==0);
            var cavalry=world.Entities.Single(e=>e.owner==0&&e.def.id==World.PolishLancer);
            cavalry.position=new Vector2(87,25);
            var target=world.Spawn("pike",1,new Vector2(99,25));
            var behind=world.Spawn("pike",1,new Vector2(101,25));
            var beside=world.Spawn("pike",1,new Vector2(99,28));
            var ally=world.Spawn("pike",0,new Vector2(101,25.45f));
            foreach(var unit in new[]{target,behind,beside,ally})unit.hold=true;
            world.Fog.Tick(world.Entities);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{cavalry.id},target=target.id,point=target.position});
            Until(world,()=>cavalry.polishRun>=5.5f,120);
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Until(world,()=>world.Events.Any(e=>e.kind=="WingedLanceImpact"&&e.entity==cavalry.id),60);
            Assert.That(world.Events.Any(e=>e.kind=="Damage"&&e.entity==cavalry.id&&e.target==target.id));
            Assert.That(world.Events.Any(e=>e.kind=="Damage"&&e.entity==cavalry.id&&e.target==behind.id));
            Assert.IsFalse(world.Events.Any(e=>e.kind=="Damage"&&e.entity==cavalry.id&&(e.target==beside.id||e.target==ally.id)));
            for(int i=0;i<50;i++)world.Tick();
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="WingedLanceImpact"&&e.entity==cavalry.id));
        }
    }
}
