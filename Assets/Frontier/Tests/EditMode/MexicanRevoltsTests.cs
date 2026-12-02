using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class MexicanRevoltsTests
    {
        static World Setup()
        {
            var world=new World(Catalog.Load(),314159,World.Mexico,World.UnitedStates,5,MapTopology.Frontier);
            world.Players[0].resources=new Cost(25000,7000,25000);
            return world;
        }
        static EntityState Home(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        static GameCommand Revolt(int town,string choice)=>new GameCommand{kind=CommandKind.RegionalRevolt,choice=choice,actors=new[]{town}};
        static GameCommand Advance(int town,string choice)=>new GameCommand{kind=CommandKind.AdvanceAge,choice=choice,actors=new[]{town}};
        static GameCommand Ship(string card)=>new GameCommand{kind=CommandKind.Ship,item=card};
        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
        static void Until(World world,Func<bool> ready,int ticks=1800)
        {
            for(int tick=0;tick<ticks&&!ready();tick++)world.Tick();
            Assert.IsTrue(ready(),"Condition at "+world.Time.ToString("F1")+"s");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AllThreeAgesSupportARealRevoltAndPaidReunification(bool military)
        {
            var world=Setup();
            int town=Home(world).id;
            var deck=world.Players[0].deck.ToArray();
            Assert.IsFalse(world.Issue(Revolt(town,"mx_sierra_council")).accepted);
            Accept(world,Advance(town,"mx_durango_2"));
            Until(world,()=>world.Players[0].age==2);
            Assert.Contains("mx_durango_supply_2",world.ActiveShipmentCards(0));
            for(int age=2;age<=4;age++)
            {
                var option=world.Rules.regionalRevolts.Single(r=>r.age==age&&(!string.IsNullOrEmpty(r.earlyRecruit))==military);
                var other=world.Rules.regionalRevolts.Single(r=>r.age==age&&r.id!=option.id);
                var target=world.AgeChoices(0,age+1).First();
                Assert.IsFalse(world.Issue(Ship(option.cards[0])).accepted);
                var before=world.Players[0].resources;
                Accept(world,Revolt(town,option.id));
                Assert.AreEqual(before,world.Players[0].resources+option.cost);
                Assert.IsNull(world.MexicanRevolt(0));
                Assert.IsFalse(world.Issue(Revolt(town,other.id)).accepted);
                Assert.IsFalse(world.Issue(Advance(town,target.id)).accepted);
                var pending=SnapshotCodec.Clone(world.CaptureState());
                var corrupt=SnapshotCodec.Clone(pending);
                corrupt.entities.Single(e=>e.state.id==town).queue.Single().paid=new Cost();
                Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,corrupt));
                world=World.Restore(world.Rules,pending);
                Until(world,()=>world.MexicanRevolt(0)!=null);
                Assert.AreEqual(age,world.Players[0].age);
                CollectionAssert.AreEqual(option.cards,world.ActiveShipmentCards(0));
                Assert.IsFalse(world.Issue(Ship("mx_durango_supply_2")).accepted);
                Assert.IsFalse(world.Issue(Ship(other.cards[0])).accepted);
                Assert.IsTrue(world.CivilianWorkersEnabled(0));
                Assert.That(world.Entities.Any(e=>e.owner==0&&e.Alive&&e.Worker));
                Assert.AreEqual(option.returnCost,world.AgeCommitmentCost(0,age+1));

                Accept(world,Advance(town,target.id));
                Assert.AreEqual(option.returnCost,Home(world).queue.Single().paid);
                Until(world,()=>Home(world).queue.Single().elapsed>=Home(world).queue.Single().duration-12);
                string shipment=option.cards.First(id=>world.Rules.Card(id).crates.wood>0||
                    world.Rules.Card(id).crates.coin>0);
                world.AwardXp(0,1300,town,"Regional shipment fixture");
                Accept(world,Ship(shipment));
                var queues=new LanQueueTracker();
                var full=LanProjection.Full(world,"mexico","regional-state",1,0,queues.Capture(world));
                var replica=new LanReplica(world.Rules);
                replica.Install(full);
                CollectionAssert.AreEqual(option.cards,replica.World.ActiveShipmentCards(0));
                Assert.AreEqual(shipment,replica.World.Players[0].shipments.Single().card);
                world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
                int next=age+1;
                Until(world,()=>world.Players[0].age==next);
                Assert.IsNull(world.MexicanRevolt(0));
                var united=LanProjection.Full(world,"mexico","regional-state",2,0,queues.Capture(world));
                Assert.IsTrue(replica.Apply(LanProjection.Delta(full,united,world.Events)),replica.Error);
                Assert.IsNull(replica.World.MexicanRevolt(0));
                CollectionAssert.AreEqual(world.ActiveShipmentCards(0),replica.World.ActiveShipmentCards(0));
                Assert.Contains("mx_durango_supply_2",world.ActiveShipmentCards(0));
                Assert.IsTrue(world.ActiveShipmentCards(0).Any(id=>world.Rules.Card(id).statehood==target.tech));
                Assert.IsFalse(world.ActiveShipmentCards(0).Contains(shipment));
                Assert.IsFalse(world.Issue(Ship(shipment)).accepted);
                Assert.AreEqual(shipment,world.Players[0].shipments.Single().card);
                Until(world,()=>world.Players[0].shipments.Count==0,370);
                string name=world.Rules.Card(shipment).name+" arrived";
                Assert.AreEqual(1,world.Events.Count(e=>e.kind=="ShipmentArrived"&&e.message==name));
                CollectionAssert.AreEqual(deck,world.Players[0].deck);
                Assert.That(World.Restore(world.Rules,world.CaptureState()).Players[0].sentCards.Contains(shipment));
            }
        }

        [Test]
        public void CancelledRevoltRefundsOnceAndBajaVaquerosAreActuallyAffordableAtAgeTwo()
        {
            var world=Setup();
            var town=Home(world);
            Accept(world,Advance(town.id,"mx_tlaxcala_2"));
            Until(world,()=>world.Players[0].age==2);
            var player=world.Players[0];
            var stable=world.Spawn("stable",0,new Vector2(38,24));
            var before=player.resources;
            Assert.That(world.ProductionReason(0,stable,World.MexicanVaquero),Does.Contain("age 3"));
            Accept(world,Revolt(town.id,"mx_baja_assembly"));
            var cancel=new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{town.id},index=0};
            Accept(world,cancel);
            Assert.AreEqual(before,player.resources);
            Assert.IsFalse(world.Issue(cancel).accepted);
            Assert.IsNull(world.MexicanRevolt(0));
            Accept(world,Revolt(town.id,"mx_baja_assembly"));
            Until(world,()=>world.MexicanRevolt(0)!=null,390);
            var horse=world.Rules.Entity(World.MexicanVaquero);
            float start=world.Time;
            Accept(world,new GameCommand{kind=CommandKind.Train,item=horse.id,actors=new[]{stable.id}});
            Assert.AreEqual(horse.cost,stable.queue.Single().paid);
            Until(world,()=>stable.queue.Count==0,420);
            Assert.Less(world.Time-start,horse.time);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==horse.id));
            Assert.AreEqual(2,player.age);
        }

        [Test]
        public void HaciendaIncomeIncreasesOnlyWhileAnAgrarianRevoltIsActive()
        {
            var world=Setup();
            var town=Home(world);
            var player=world.Players[0];
            Accept(world,Advance(town.id,"mx_durango_2"));
            Until(world,()=>player.age==2);
            var hacienda=world.Spawn(World.MexicanHacienda,0,new Vector2(38,25));
            Assert.AreEqual(5.5f,FoodOverTenSeconds(),.01f);
            Accept(world,Revolt(town.id,"mx_sierra_council"));
            Until(world,()=>world.MexicanRevolt(0)!=null,330);
            Assert.AreEqual(8.525f,FoodOverTenSeconds(),.01f);
            Accept(world,Advance(town.id,"mx_tabasco_3"));
            Until(world,()=>player.age==3);
            Assert.AreEqual(5.5f,FoodOverTenSeconds(),.01f);
            world.Remove(hacienda);
            Assert.AreEqual(0,FoodOverTenSeconds(),.01f);

            float FoodOverTenSeconds()
            {
                float before=player.passiveIncome.food;
                for(int step=0;step<100;step++)world.Tick();
                return player.passiveIncome.food-before;
            }
        }
    }
}
