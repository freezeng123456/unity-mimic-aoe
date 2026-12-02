using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class DanishCustomsTests
    {
        static World Opening(string map=MapTopology.Frontier)=>new World(Catalog.Load(),314159,World.Denmark,"france",5,map);
        static EntityState Office(World world)=>world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.DanishCustomsHouse);
        static GameCommand Ship(int owner,string id)=>new GameCommand{player=owner,kind=CommandKind.Ship,item=id};
        static GameCommand Order(int office,string item)=>new GameCommand{kind=CommandKind.DanishRequisition,actors=new[]{office},item=item};
        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
        static void Until(World world,Func<bool> ready,int ticks=600)
        {
            for(int tick=0;tick<ticks&&!ready();tick++)world.Tick();
            Assert.IsTrue(ready(),"Condition at "+world.Time.ToString("F1")+" seconds");
        }

        [Test]
        public void RivalCargoPaysOnceOnArrivalAcrossColdRestoreAndNeverAfterTheOfficeFalls()
        {
            var world=Opening();
            var office=Office(world);
            var p=world.Players[0];
            var enemy=world.Players[1];
            world.AwardXp(1,1800,0,"Customs duty test");
            const string cardId="france_coureurs_1";
            var card=world.Rules.Card(cardId);
            Assert.IsTrue(enemy.deck.Contains(cardId));
            Accept(world,Ship(1,cardId));
            for(int i=0;i<50;i++)world.Tick();
            Assert.AreEqual(0,p.passiveIncome.coin);

            var enemyTown=world.Entities.Single(e=>e.owner==1&&e.def.id=="town");
            // Block the already-paid shipment with population pressure.
            while(enemy.usedPopulation+card.count<=enemy.populationCap)
                world.Spawn(world.WorkerDefinition(1).id,1,enemyTown.position+Vector2.down*7);
            int officeId=office.id;
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            p=world.Players[0];
            enemy=world.Players[1];
            Until(world,()=>enemy.shipments.Single().elapsed>=card.travel);
            Assert.AreEqual(0,p.passiveIncome.coin);
            Assert.IsNotEmpty(enemy.shipments.Single().waiting);
            var housing=world.Spawn("house",1,enemyTown.position+Vector2.up*9);
            Assert.IsTrue(housing.Complete);
            Until(world,()=>enemy.shipments.Count==0);
            Assert.AreEqual(36,p.passiveIncome.coin,.001);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="CustomsDuty"&&e.entity==officeId));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="CustomsDuty"&&e.entity==officeId&&e.target==officeId));
            world.Remove(world.Get(officeId),1);
            var another=enemy.deck.Select(id=>world.Rules.Card(id))
                .First(c=>string.IsNullOrEmpty(c.unit)&&c.age==1&&world.ShipmentReason(1,c.id)=="");
            Accept(world,Ship(1,another.id));
            Until(world,()=>enemy.shipments.Count==0);
            Assert.AreEqual(36,p.passiveIncome.coin,.001);
        }

        [Test]
        public void OwnAndAlliedShipmentsPayNoDutyEvenOnAFourPlayerWaterMap()
        {
            var world=new World(Catalog.Load(),314159,new[]{World.Denmark,"france","river",World.Mexico},new[]{0,0,1,1},5,MapTopology.Winding);
            Assert.IsTrue(Office(world).Complete);
            world.AwardXp(0,1100,0,"Own shipment fixture");
            world.AwardXp(1,1100,0,"Allied shipment fixture");
            Accept(world,Ship(0,"dk_coastal_timber_1"));
            Accept(world,Ship(1,"france_coureurs_1"));
            Until(world,()=>world.Players[0].shipments.Count+world.Players[1].shipments.Count==0);
            Assert.AreEqual(0,world.Players[0].passiveIncome.coin);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="CustomsDuty"));
        }

        [Test]
        public void PaidSupplyRemembersItsQuoteAcrossAgeUpAndCanBeCancelledWithoutLosingTheSlot()
        {
            var world=Opening();
            var office=Office(world);
            var p=world.Players[0];
            p.resources=new Cost(1400,700,800);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Assert.AreEqual(720,world.AgeCommitmentCost(0,2).food,.001);
            Accept(world,new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice="dk_gate_2"});
            Assert.AreEqual(720,town.queue.Single().paid.food,.001);
            Until(world,()=>world.Time>=71,730);
            int officeId=office.id,id=p.id;
            var cancel=new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{officeId},index=0};
            var before=p.resources.coin;
            Accept(world,Order(officeId,World.DanishGrainOrder));
            Accept(world,cancel);
            Assert.AreEqual(before,p.resources.coin,.001);
            Assert.IsFalse(world.Issue(cancel).accepted);
            Accept(world,Order(officeId,World.DanishTimberOrder));
            Assert.AreEqual(100,office.queue.Single().paid.coin,.001);
            Assert.IsFalse(world.Issue(Order(officeId,World.DanishGrainOrder)).accepted);
            var snapshot=SnapshotCodec.Clone(world.CaptureState());
            var damaged=SnapshotCodec.Clone(snapshot);
            damaged.entities.Single(e=>e.state.id==officeId).queue.Single().choice="2";
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,damaged));
            var queues=new LanQueueTracker();
            var replica=new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world,"customs","denmark",1,0,queues.Capture(world)));
            Assert.AreEqual("1",replica.World.Get(officeId).queue.Single().choice);
            world=World.Restore(world.Rules,snapshot);
            p=world.Players[id];
            Until(world,()=>p.age==2);
            Assert.That(world.Get(officeId).queue.Count,Is.EqualTo(1));
            Until(world,()=>world.Get(officeId).queue.Count==0);
            Assert.AreEqual(1,p.danishSupplyAge);
            Assert.IsTrue(world.Entities.Any(e=>e.owner==id&&e.def.id=="crate_wood"&&Mathf.Abs(e.remaining-180)<.01f));
            Accept(world,Order(officeId,World.DanishGrainOrder));
            Assert.AreEqual(140,world.Get(officeId).queue.Single().paid.coin,.001);
            Until(world,()=>world.Get(officeId).queue.Count==0);
            Assert.AreEqual(2,p.danishSupplyAge);
            Assert.IsTrue(world.Entities.Any(e=>e.owner==id&&e.def.id=="crate_food"&&Mathf.Abs(e.remaining-330)<.01f));
            Assert.IsFalse(world.Issue(Order(officeId,World.DanishTimberOrder)).accepted);
        }

        [Test]
        public void PaidCutterCanFireOnASpecifiedShipAndVillagersFireFromRoundChurch()
        {
            var world=Opening(MapTopology.Winding);
            var player=world.Players[0];
            player.age=2;
            player.resources+=new Cost(1500,1000,1100);
            var dock=world.Spawn("dock",0,world.Layout.DockSites[0][0]);
            Accept(world,new GameCommand{kind=CommandKind.Train,actors=new[]{dock.id},item=World.DanishCutter});
            Assert.AreEqual(new Cost(0,125,100),dock.queue.Single().paid);
            Until(world,()=>dock.queue.Count==0,330);
            var cutter=world.Entities.Single(e=>e.owner==0&&e.def.id==World.DanishCutter);
            Vector2 point=Enumerable.Range(0,24)
                .Select(i=>cutter.position+new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12))*8)
                .First(p=>world.IsWater(p)&&world.WaterNavigation.IsWalkable(p,.95f));
            var target=world.Spawn("gunboat",1,point);
            target.hold=true;
            world.Fog.Tick(world.Entities);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{cutter.id},point=point,target=target.id});
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==cutter.id&&e.target==target.id),35);

            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var church=world.Spawn(World.DanishRoundChurch,0,town.position+new Vector2(-9,1));
            var villager=world.Entities.First(e=>e.owner==0&&e.Worker&&e.Alive);
            Assert.AreEqual(0,world.Attack(church),.001);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,actors=new[]{villager.id},
                point=church.position,target=church.id});
            Until(world,()=>villager.garrisonedIn==church.id,220);
            Assert.AreEqual(12,world.Attack(church),.001);
        }
    }
}
