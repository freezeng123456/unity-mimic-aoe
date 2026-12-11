using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HausaInfluence121Tests
    {
        [Test]
        public void TownCenterSupportsOneCampusAndScholarshipChangesTheWholeNetwork()
        {
            var world=Opening();
            var town=Town(world);
            var site=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(13,0));
            var remote=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(31,8));
            var cow=world.Entities.Single(e=>e.owner==0&&e.def.id==World.HausaZebu);
            Assert.IsFalse(world.IsWater(cow.position));
            Tick(world,10);
            Assert.AreEqual(1.5f,world.HausaUniversityRate(site));
            Assert.AreEqual(.75f,world.HausaUniversityRate(remote));
            Assert.AreEqual(22.5f,world.Players[0].influence,.01f);
            float xp=world.Players[0].xp;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.HausaUniversityMode,actors=new[]{site.id},index=1}));
            Assert.IsFalse(world.Issue(new GameCommand{player=1,kind=CommandKind.HausaUniversityMode,actors=new[]{site.id},index=0}).accepted);
            Tick(world,10);
            Assert.AreEqual(22.5f,world.Players[0].influence,.01f);
            Assert.AreEqual(xp+22.5f,world.Players[0].xp,.01f);
            var cold=World.Restore(world.Rules,world.CaptureState());
            Assert.IsTrue(cold.Get(site.id).hausaUniversityXp);
            Assert.IsTrue(cold.Get(remote.id).hausaUniversityXp);
            Tick(cold,10);
            Assert.AreEqual(22.5f,cold.Players[0].influence,.01f);
            Assert.AreEqual(xp+45f,cold.Players[0].xp,.01f);
        }

        [Test]
        public void ARealMarketHerdMaturesAndSaleRemovesOneAnimalExactlyOnce()
        {
            var world=Opening();
            var cow=world.Entities.Single(e=>e.owner==0&&e.def.id==World.HausaZebu);
            var market=world.Spawn(World.HausaMarket,0,cow.position+new Vector2(0,9));
            Tick(world,1);
            int young=world.HausaCattleSaleValue(cow,true);
            Assert.Greater(world.Players[0].influence,0);
            Assert.AreEqual(cow,world.HausaCattleForSale(0,market));
            Tick(world,60);
            int mature=world.HausaCattleSaleValue(cow,true);
            Assert.Greater(mature,young);
            var sale=new GameCommand{player=0,kind=CommandKind.HausaSellCattle,actors=new[]{market.id},target=cow.id,index=1};
            var owner=world.Players[0];var before=owner.resources;
            Accept(world.Issue(sale));
            Assert.AreEqual(before+new Cost(0,mature,0),owner.resources);
            Assert.IsFalse(cow.Alive);
            Assert.IsFalse(world.Issue(sale).accepted);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="HausaCattleSold"&&e.target==cow.id&&e.hasEconomy));
            float influence=owner.influence;
            Tick(world,10);
            Assert.AreEqual(influence,owner.influence);
        }

        [TestCase("hausa_akan_alliance_3",World.HausaAkanAlliance,World.HausaAkanMusketeer,World.HausaBerberCamel,125)]
        [TestCase("hausa_berber_alliance_3",World.HausaBerberAlliance,World.HausaBerberCamel,World.HausaAkanMusketeer,145)]
        public void AgeAllianceGatesHiringAndPaymentCanResumeAfterColdRestore(string route,string alliance,string recruit,string other,int price)
        {
            var world=Opening();
            var owner=world.Players[0];owner.age=2;owner.resources=new Cost(4000,2000,2000);owner.influence=400;
            var town=Town(world);
            var order=new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice="military"};
            Assert.IsFalse(world.Issue(order).accepted);
            order.choice=route;
            Accept(world.Issue(order));
            Tick(world,world.Rules.Age(3).time+1);
            Assert.AreEqual(3,owner.age);
            Assert.IsTrue(owner.technologies.Contains(alliance));
            int alreadyDelivered=world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==recruit);
            var palace=world.Spawn(World.HausaPalace,0,town.position+new Vector2(11,2));
            Assert.IsFalse(world.Issue(Train(palace,other)).accepted);
            var cash=owner.resources;
            Accept(world.Issue(Train(palace,recruit)));
            Assert.AreEqual(400-price,owner.influence);
            Assert.AreEqual(cash,owner.resources);
            Assert.AreEqual(price,palace.queue.Single().paidInfluence);
            var snapshot=world.CaptureState();
            var damaged=SnapshotCodec.Clone(snapshot);
            damaged.entities.Single(e=>e.state.id==palace.id).queue[0].paidInfluence=0;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,damaged));
            var cold=World.Restore(world.Rules,snapshot);
            var restoredPalace=cold.Get(palace.id);
            Assert.AreEqual(400-price,cold.Players[0].influence);
            Tick(cold,restoredPalace.queue[0].duration+1);
            Assert.AreEqual(alreadyDelivered+1,cold.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==recruit));
            Assert.AreEqual(400-price,cold.Players[0].influence);
            Assert.AreEqual(1,cold.Events.Count(e=>e.kind=="HausaInfluencePaid"&&e.message==recruit));
        }

        [Test]
        public void PalaceChargeAndCancellationReplicateThroughWireWithoutSpendingOrdinaryResources()
        {
            var world=Opening();var owner=world.Players[0];owner.age=3;owner.influence=189;
            var palace=world.Spawn(World.HausaPalace,0,Town(world).position+new Vector2(13,0));
            var cash=owner.resources;
            Assert.IsFalse(world.Issue(Train(palace,World.Maigadi)).accepted);
            Assert.AreEqual(189,owner.influence);
            owner.influence=190;
            const string match="hausa-influence",epoch="hausa-epoch";
            var queues=new LanQueueTracker();
            var before=LanProjection.Full(world,match,epoch,1,0,queues.Capture(world));
            var replica=new LanReplica(world.Rules);
            replica.Install(Wire("full",before,match,epoch));
            Accept(world.Issue(Train(palace,World.Maigadi)));
            var paid=LanProjection.Full(world,match,epoch,2,0,queues.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta",LanProjection.Delta(before,paid,world.Events),match,epoch)),replica.Error);
            Assert.AreEqual(0,replica.World.Players[0].influence);
            Assert.AreEqual(190,replica.World.Get(palace.id).queue.Single().paidInfluence);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{palace.id}}));
            var cancelled=LanProjection.Full(world,match,epoch,3,0,queues.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta",LanProjection.Delta(paid,cancelled,world.Events),match,epoch)),replica.Error);
            Assert.AreEqual(190,replica.World.Players[0].influence);
            Assert.AreEqual(cash,replica.World.Players[0].resources);
            Assert.IsEmpty(replica.World.Get(palace.id).queue);
        }

        static T Wire<T>(string kind,T value,string match,string epoch)
            =>LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind,value,match,epoch)));
        static World Opening()=>new World(Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
        static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        static GameCommand Train(EntityState site,string recruit)
            =>new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{site.id},item=recruit};
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Tick(World world,float seconds){for(int i=0;i<Mathf.CeilToInt(seconds*10);i++)world.Tick(.1f);}
    }
}
