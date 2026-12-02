using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PolishEstatesTests
    {
        static World Opening()
        {
            var world=new World(Catalog.Load(),314159,World.Poland,World.Denmark);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(1800,1400,1200);
            return world;
        }

        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }

        static void Until(World world,Func<bool> ready,int ticks)
        {
            for(int i=0;i<ticks&&!ready();i++)world.Tick();
            Assert.IsTrue(ready(),"Condition at "+world.Time.ToString("F1")+" seconds");
        }

        static GameCommand Charter(EntityState estate,FolwarkCharter charter)=>new GameCommand
            {kind=CommandKind.FolwarkCharter,actors=new[]{estate.id},index=(int)charter};

        [Test]
        public void PaidManorPigGrowsOnlyInPastureAndProcessesToOneCollectibleCrateAfterRestore()
        {
            var world=Opening();
            var pasture=world.Spawn(World.PolishFolwark,0,new Vector2(76,25));
            var train=new GameCommand{kind=CommandKind.Train,actors=new[]{pasture.id},item=World.PolishPig};
            Assert.IsFalse(world.Issue(train).accepted);
            Accept(world,Charter(pasture,FolwarkCharter.Pasture));
            Accept(world,train);
            Assert.AreEqual(new Cost(55,15,0),pasture.queue.Single().paid);
            Assert.IsFalse(world.Issue(Charter(pasture,FolwarkCharter.Remount)).accepted);
            Until(world,()=>pasture.queue.Count==0,240);
            var pig=world.Entities.Single(e=>e.Alive&&e.def.id==World.PolishPig);
            Until(world,()=>pig.polishPigFedSeconds>=12,150);
            Assert.AreEqual(pasture.id,world.PolishPigPasture(pig).id);
            var outside=new Vector2(94,25);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{pig.id},point=outside});
            Until(world,()=>Vector2.Distance(pig.position,outside)<1,160);
            float away=pig.polishPigFedSeconds;
            var process=new GameCommand{kind=CommandKind.ProcessPolishPig,actors=new[]{pig.id}};
            Assert.IsFalse(world.Issue(process).accepted);
            for(int i=0;i<45;i++)world.Tick();
            Assert.AreEqual(away,pig.polishPigFedSeconds,.001);
            var snap=SnapshotCodec.Clone(world.CaptureState());
            world=World.Restore(world.Rules,snap);
            pig=world.Get(pig.id);
            Assert.AreEqual(away,pig.polishPigFedSeconds,.001);
            var nearby=new Vector2(83,25);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{pig.id},point=nearby});
            Until(world,()=>pig.polishPigFedSeconds>=World.PolishPigMaturity,890);
            Assert.AreEqual(155,World.PolishPigFood(pig));
            float wallet=world.Players[0].resources.food;
            Accept(world,process);
            Assert.IsFalse(world.Issue(process).accepted);
            Assert.IsFalse(pig.Alive);
            Assert.AreEqual(wallet,world.Players[0].resources.food,.001);
            var crate=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="crate_food"&&Mathf.Abs(e.remaining-155)<.001);
            var worker=world.Spawn("villager",0,world.Navigation.NearestWalkable(crate.position+Vector2.right*2,.4f));
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{worker.id},target=crate.id,point=crate.position});
            Until(world,()=>world.Players[0].resources.food>wallet,180);
            Assert.That(world.Events.Count(e=>e.kind=="ManorPigProcessed"),Is.EqualTo(1));
        }

        [Test]
        public void FolwarkCargoQuoteSurvivesLostHousingAndCannotGrowWhileInTransit()
        {
            var world=Opening();
            var owner=world.Players[0];
            var first=world.Spawn(World.PolishFolwark,0,new Vector2(72,20));
            var second=world.Spawn(World.PolishFolwark,0,new Vector2(82,20));
            world.Spawn(World.PolishFolwark,0,new Vector2(72,31),false);
            world.Spawn(World.PolishFolwark,1,new Vector2(103,107));
            var card=world.Rules.Card("pl_county_standards");
            Assert.That(owner.deck,Does.Contain(card.id));
            int expected=card.count+2;
            Assert.AreEqual(expected,world.ShipmentCargoCount(0,card));
            world.AwardXp(0,1500,0,"County standards test");
            int tokens=owner.shipmentTokens;
            var coin=owner.resources.coin;
            Accept(world,new GameCommand{kind=CommandKind.Ship,item=card.id});
            Assert.AreEqual(coin-110,owner.resources.coin,.001);
            Assert.AreEqual(tokens-1,owner.shipmentTokens);
            Assert.AreEqual(expected,owner.shipments.Single().quotedUnits);
            world.Remove(first,1);
            world.Remove(second,1);
            Assert.AreEqual(card.count,world.ShipmentCargoCount(0,card));
            for(int index=0;owner.usedPopulation+expected<=owner.populationCap;index++)
                world.Spawn("villager",0,new Vector2(40+index%4*2,17+index/4*2));
            Until(world,()=>owner.shipments.Single().elapsed>=card.travel,450);
            Assert.That(owner.shipments.Single().waiting,Does.Contain("population"));
            var snapshot=SnapshotCodec.Clone(world.CaptureState());
            var invalid=SnapshotCodec.Clone(snapshot);
            invalid.players[0].shipments.Single().quotedUnits=card.count+card.folwarkBonusCap+1;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,invalid));
            var queues=new LanQueueTracker();
            var replica=new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world,"county","poland",1,0,queues.Capture(world)));
            Assert.AreEqual(expected,replica.World.Players[0].shipments.Single().quotedUnits);

            world=World.Restore(world.Rules,snapshot);
            owner=world.Players[0];
            for(int index=0;index<5;index++)
                world.Spawn(World.PolishFolwark,0,new Vector2(72+index*8,45));
            Assert.AreEqual(card.count+card.folwarkBonusCap,world.ShipmentCargoCount(0,card));
            Assert.AreEqual(expected,world.ShipmentPopulation(0,card,owner.shipments.Single()));
            Until(world,()=>owner.shipments.Count==0,65);
            Assert.AreEqual(expected,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.PolishMarksman));
            Assert.AreEqual(expected,world.Events.Single(e=>e.kind=="ShipmentArrived"&&e.message=="County Standards arrived").amount);
        }
    }
}
