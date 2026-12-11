using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HaudenosauneeRelayTests
    {
        [Test]
        public void RelayCouriersNeedAnActiveConnectionThroughoutTransit()
        {
            var world=Create(out _,out var house,out var relay);
            world=RegionalShipmentTests.DeliverEconomyUpgrade(world,"relay_express");
            Assert.AreEqual(1,world.ShipmentTravelRate(0));
            Accept(world,Receiver(relay.id));
            Assert.AreEqual(1.25f,world.ShipmentTravelRate(0));
            world.Players[0].shipmentTokens=1;
            Accept(world,new GameCommand{kind=CommandKind.Ship,item="haud_trade_goods_2"});
            for(int i=0;i<40;i++)world.Tick();
            Assert.AreEqual(5,world.Players[0].shipments.Single().elapsed,.01f);
            world.Remove(world.Get(house.id),1);
            for(int i=0;i<40;i++)world.Tick();
            Assert.AreEqual(9,world.Players[0].shipments.Single().elapsed,.01f);
            world.Spawn(World.HaudLonghouse,0,house.position);
            Assert.AreEqual(1.25f,world.ShipmentTravelRate(0));
        }

        [TestCase("keep")]
        [TestCase("lose_longhouse")]
        [TestCase("lose_relay")]
        public void PendingLandShipmentsUseTheValidReceiverAtArrivalAfterRestoring(string change)
        {
            var world=Create(out var town,out var house,out var relay);
            int townId=town.id,houseId=house.id,relayId=relay.id;
            var player=world.Players[0];
            Assert.IsFalse(world.Issue(Receiver(town.id)).accepted);
            Assert.IsFalse(world.Issue(new GameCommand{player=1,kind=CommandKind.SetShipmentReceiver,
                index=1,actors=new[]{relay.id}}).accepted);
            var replica=new LanReplica(world.Rules);
            var before=LanProjection.Full(world,"relay","test",1,0);
            replica.Install(before);
            Accept(world,Receiver(relay.id));
            Accept(world,new GameCommand{kind=CommandKind.Ship,item="haud_stockade_guard_2"});
            Accept(world,new GameCommand{kind=CommandKind.Ship,item="haud_trade_goods_2"});
            for(int i=0;i<85;i++)world.Tick();
            var selected=LanProjection.Full(world,"relay","test",2,0);
            Assert.IsTrue(replica.Apply(LanProjection.Delta(before,selected,world.Events)),replica.Error);
            Assert.AreEqual(relayId,replica.World.LandShipmentRelay(0)?.id);

            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual(relayId,world.LandShipmentRelay(0).id);
            if(change=="lose_longhouse")
            {
                world.Remove(world.Get(houseId),1);
                Assert.AreEqual(relayId,world.Players[0].LandShipmentReceiverId);
                Assert.IsNull(world.LandShipmentRelay(0));
                world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
                Assert.IsNull(world.LandShipmentRelay(0));
            }
            if(change=="lose_relay")
            {
                world.Remove(world.Get(relayId),1);
                Assert.AreEqual(0,world.Players[0].LandShipmentReceiverId);
            }
            int deliveryBudget=Mathf.CeilToInt(world.Rules.Card("haud_stockade_guard_2").travel+
                world.Rules.Card("haud_trade_goods_2").travel)+10;
            Until(world,()=>world.Players[0].shipments.Count==0,deliveryBudget);
            int expected=change=="keep"?relayId:townId;
            var deliveries=world.Events.Where(item=>item.kind=="ShipmentArrived"&&item.player==0).ToArray();
            Assert.AreEqual(2,deliveries.Length);
            Assert.That(deliveries.All(item=>item.entity==expected));
            var guards=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==World.HaudGuard).ToArray();
            Assert.AreEqual(5,guards.Length);
            Assert.That(guards.All(e=>Vector2.Distance(e.position,world.Get(expected).position)<12));
            Assert.That(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id=="crate_wood"&&
                Mathf.Abs(e.remaining-190)<.01f&&Vector2.Distance(e.position,world.Get(expected).position)<12));
        }

        [Test]
        public void PlacementNeedsCompletedOwnLonghouseAndAiUsesOnlySafeRelays()
        {
            var world=Create(out var town,out var house,out var relay);
            var far=town.position+Vector2.left*10;
            world.Fog.Reveal(0,far,7);
            StringAssert.Contains("completed Longhouse",world.CanBuild(0,World.HaudRelay,far));
            var own=world.Entities.Where(e=>e.Alive&&e.owner==0).ToList();
            var ai=new AiCivilizationEconomy(world,0);
            var workers=own.FindAll(e=>e.Worker);
            Assert.AreEqual(World.HaudRelay,ai.Building);
            ai.Tick(own,workers,new(),new Cost(),false,false);
            Assert.AreEqual(relay.id,world.LandShipmentRelay(0).id);
            ai.Tick(own,workers,new(),new Cost(),false,true);
            Assert.IsNull(world.LandShipmentRelay(0));
            world.Remove(house,1);
            Assert.IsFalse(world.Issue(Receiver(relay.id)).accepted);
        }

        [Test]
        public void ADesignatedRelayDoesNotInterceptNavalShipments()
        {
            var world=new World(Catalog.Load(),42,World.Haudenosaunee,"france",5,MapTopology.Winding);
            var player=world.Players[0];
            player.age=3;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var house=world.Spawn(World.HaudLonghouse,0,town.position+Vector2.left*7);
            var relay=world.Spawn(World.HaudRelay,0,house.position+Vector2.up*6);
            var dock=world.Spawn("dock",0,world.Layout.DockSites[0][0]);
            var card=world.Rules.cards.First(c=>DeckLibrary.CardAllowed(world.Rules,player.civilization,c)&&c.age<=3&&
                world.Rules.Entity(c.unit)?.waterborne==true&&c.count<=2&&c.coinCost==0);
            player.deck.Clear();
            player.deck.Add(card.id);
            world.AwardXp(0,1200,0,"Naval delivery check");
            Accept(world,Receiver(relay.id));
            Accept(world,new GameCommand{kind=CommandKind.Ship,item=card.id});
            Until(world,()=>player.shipments.Count==0,100);
            Assert.AreEqual(dock.id,world.Events.Last(e=>e.kind=="ShipmentArrived"&&e.player==0).entity);
            Assert.AreEqual(relay.id,world.LandShipmentRelay(0).id);
        }

        [Test]
        public void PaidTradeGunDamagesADesignatedEnemyBuilding()
        {
            var world=Create(out _,out _,out _);
            var yard=world.Spawn(World.HaudYard,0,new Vector2(69,25));
            Assert.That(world.ProductionReason(0,yard,World.HaudTradeGun),Does.Contain("age 3"));
            world.Players[0].age=3;
            Accept(world,new GameCommand{kind=CommandKind.Train,item=World.HaudTradeGun,actors=new[]{yard.id}});
            Assert.AreEqual(new Cost(0,110,335),yard.queue.Single().paid);
            Until(world,()=>yard.queue.Count==0,53);
            var gun=world.Entities.Single(e=>e.owner==0&&e.def.id==World.HaudTradeGun);
            var target=world.Spawn("house",1,gun.position+Vector2.right*13);
            world.Fog.Tick(world.Entities);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{gun.id},
                point=target.position,target=target.id});
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==gun.id&&e.target==target.id),24);
            Assert.AreEqual(82,world.MaxHp(target)-target.hp,.01f);
        }

        static World Create(out EntityState town,out EntityState house,out EntityState relay)
        {
            var world=new World(Catalog.Load(),42,World.Haudenosaunee,World.Italian,5,MapTopology.Frontier);
            town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            house=world.Spawn(World.HaudLonghouse,0,town.position+new Vector2(11,-5));
            relay=world.Spawn(World.HaudRelay,0,house.position+new Vector2(8,2));
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(2000,1600,1000);
            world.AwardXp(0,1200,0,"Shipment test setup");
            world.Fog.Tick(world.Entities);
            Assert.AreEqual(35,player.populationCap);
            Assert.AreEqual(World.HaudLonghouse,world.HousingDefinition(0).id);
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity("house")));
            Assert.AreEqual("",world.RelayShipmentReason(0,relay));
            return world;
        }

        static GameCommand Receiver(int id)=>new GameCommand{kind=CommandKind.SetShipmentReceiver,index=1,actors=new[]{id}};

        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }

        static void Until(World world,Func<bool> ready,int seconds)
        {
            for(int i=0;i<seconds*10&&!ready();i++)world.Tick();
            Assert.IsTrue(ready(),"Shipments did not arrive within "+seconds+" game seconds.");
        }
    }
}
