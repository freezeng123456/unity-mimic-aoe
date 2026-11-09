using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class JapaneseNavy110Tests
    {
        static World Prepare(int age)
        {
            var world=new World(Catalog.Load(),314159,World.Japanese,"coast",5,MapTopology.River);
            world.Players[0].age=age;
            world.Players[0].resources=new Cost(5000,5000,5000);
            world.Spawn(World.Shrine,0,new Vector2(40,18));
            world.Spawn(World.Shrine,0,new Vector2(41,23));
            world.Fog.Tick(world.Entities);
            return world;
        }

        static void Until(World world,Func<bool> condition,float seconds,string purpose)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds*10)&&!condition();i++)world.Tick(.1f);
            Assert.IsTrue(condition(),purpose+" t="+world.Time);
        }

        static EntityState Harbor(World world)=>world.Spawn("dock",0,new Vector2(55,28));
        static CommandResult Train(World world,EntityState producer,string id,int count=1)=>world.Issue(
            new GameCommand{player=producer.owner,kind=CommandKind.Train,actors=new[]{producer.id},item=id,count=count});
        static EntityState Ship(World world,string id)=>world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==id);
        static void Accepted(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        [Test]
        public void JapanHasThreeDistinctHarborRolesAndAgeGates()
        {
            var world=Prepare(2);var harbor=Harbor(world);var p=world.Players[0];
            Assert.AreEqual(World.Fune,world.FishingShipDefinition(0).id);
            Assert.AreEqual(World.Fune,world.TransportShipDefinition(0).id);
            Assert.AreEqual(World.Atakebune,world.PatrolShipDefinition(0).id);
            Assert.AreEqual(World.Tekkousen,world.BombardmentShipDefinition(0).id);
            Assert.AreEqual("transport_ship",world.TransportShipDefinition(1).id);
            Assert.AreEqual("gunboat",world.PatrolShipDefinition(1).id);
            foreach(string id in new[]{"fishing_boat","transport_ship","gunboat","frigate","monitor"})
            {
                Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(id)),id);
                Assert.IsTrue(world.EntityAvailable(1,world.Rules.Entity(id)),id);
                Assert.IsFalse(Train(world,harbor,id).accepted,id);
            }
            Assert.IsFalse(Train(world,harbor,World.Atakebune).accepted);
            Assert.IsFalse(Train(world,harbor,World.Tekkousen).accepted);
            p.age=3;
            Accepted(Train(world,harbor,World.Atakebune));
            Assert.IsFalse(Train(world,harbor,World.Tekkousen).accepted);
            p.age=4;
            Accepted(Train(world,harbor,World.Tekkousen));
            Until(world,()=>harbor.queue.Count==0,150,"Both paid ships should launch");
            Assert.IsTrue(world.IsWater(Ship(world,World.Atakebune).position));
            Assert.IsTrue(world.IsWater(Ship(world,World.Tekkousen).position));
        }

        [Test]
        public void PaidFuneFishesThenBoardsAndDisembarksAnExistingUnit()
        {
            var world=Prepare(2);var harbor=Harbor(world);var p=world.Players[0];
            var fish=world.Spawn("fish",-1,new Vector2(64,24));
            world.Fog.Tick(world.Entities);
            Accepted(world.Issue(new GameCommand{player=0,kind=CommandKind.Rally,actors=new[]{harbor.id},target=fish.id}));
            var cost=world.UnitCost(0,world.FishingShipDefinition(0));float funds=p.resources.wood;
            Accepted(Train(world,harbor,World.Fune));
            Assert.AreEqual(funds-cost.wood,p.resources.wood,.001f);
            Until(world,()=>fish.remaining<fish.def.amount,70,"Fune reaches fish and credits its yield");
            var ship=Ship(world,World.Fune);
            Assert.Greater(p.gathered.food,0);
            Assert.AreEqual(fish.def.gatherRate*.75f,world.GatherRate(ship,fish),.001f);
            var warrior=world.Spawn("ashigaru",0,new Vector2(53,20));
            Accepted(world.Issue(new GameCommand{player=0,kind=CommandKind.Embark,actors=new[]{warrior.id},target=ship.id,point=new Vector2(56,20)}));
            Until(world,()=>warrior.garrisonedIn==ship.id,35,"The warrior must physically board the Fune");
            Accepted(world.Issue(new GameCommand{player=0,kind=CommandKind.Disembark,actors=new[]{ship.id},point=new Vector2(73,20)}));
            Until(world,()=>warrior.garrisonedIn==0,35,"The Fune must unload at the opposite bank");
            Assert.Greater(warrior.position.x,MapTopology.RiverMaxX);
            Assert.IsFalse(world.IsWater(warrior.position));
        }

        [Test]
        public void AtakebunePaidBatchWaitsOffshoreThenLandsAfterColdRestore()
        {
            var world=Prepare(3);var ship=world.Spawn(World.Atakebune,0,new Vector2(64,18));
            var recruit=world.Rules.Entity("ashigaru");var p=world.Players[0];int used=p.usedPopulation;
            Assert.IsFalse(Train(world,ship,"villager").accepted);
            Assert.IsFalse(Train(world,ship,"naginata").accepted);
            Assert.IsFalse(Train(world,ship,World.Fune).accepted);
            var cost=world.UnitCost(0,recruit)*2;var funds=p.resources;
            Accepted(Train(world,ship,recruit.id,2));
            Assert.AreEqual(funds.food-cost.food,p.resources.food,.001f);
            Assert.AreEqual(funds.coin-cost.coin,p.resources.coin,.001f);
            world.TickEconomy(recruit.time+1);
            Assert.AreEqual(2*recruit.population,p.reservedPopulation);
            Assert.AreEqual(used,p.usedPopulation);
            Assert.AreEqual("Move beside a clear shore to land recruits",ship.status);
            Assert.AreEqual(recruit.time,ship.queue.Single().elapsed,.001f);

            var snapshot=world.CaptureState();
            var forged=SnapshotCodec.Clone(snapshot);
            forged.entities.Single(e=>e.state.id==ship.id).queue.Single().paid=new Cost();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));
            world=World.Restore(world.Rules,snapshot);ship=world.Get(ship.id);p=world.Players[0];
            Accepted(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{ship.id},point=new Vector2(60,18)}));
            Until(world,()=>ship.queue.Count==0,15,"Completed field recruits should land beside the ship");
            var produced=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==recruit.id).ToArray();
            Assert.AreEqual(2,produced.Length);
            Assert.IsTrue(produced.All(e=>e.position.x<MapTopology.RiverMinX&&world.Navigation.IsWalkable(e.position,e.def.radius)));
            Assert.AreEqual(0,p.reservedPopulation);
            Assert.AreEqual(used+2*recruit.population,p.usedPopulation);
            Assert.AreEqual(cost.food,p.spent.food,.001f);
            Assert.AreEqual(cost.coin,p.spent.coin,.001f);
        }

        [TestCase("japanese_fune_2",World.Fune)]
        [TestCase("japanese_atakebune_3",World.Atakebune)]
        [TestCase("japanese_tekkousen_4",World.Tekkousen)]
        public void NavalCardsRequireAnOwnedHarborAndLaunchOneRealShip(string id,string unit)
        {
            var world=Prepare(4);var p=world.Players[0];p.deck.Clear();p.deck.Add(id);p.shipmentTokens=1;
            var order=new GameCommand{player=0,kind=CommandKind.Ship,item=id};
            Assert.IsFalse(world.Issue(order).accepted);
            Assert.AreEqual(1,p.shipmentTokens);
            Harbor(world);Accepted(world.Issue(order));
            Until(world,()=>p.shipments.Count==0,55,"Ship card should deliver at the harbor");
            var vessel=Ship(world,unit);
            Assert.IsTrue(world.IsWater(vessel.position));
            Assert.IsTrue(world.WaterNavigation.IsWalkable(vessel.position,vessel.def.radius));
            Assert.IsFalse(world.Issue(order).accepted);
        }

        [Test]
        public void TekkousenActuallyDamagesABuildingFromOpenWater()
        {
            var world=Prepare(4);var ship=world.Spawn(World.Tekkousen,0,new Vector2(64,24));
            var target=world.Spawn("house",1,new Vector2(78,24));
            world.Fog.Tick(world.Entities);
            Accepted(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{ship.id},target=target.id}));
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==ship.id&&e.target==target.id),12,"Heavy ship should bombard its ordered shore target");
            Assert.Greater(target.def.hp-target.hp,180);
            Assert.IsTrue(world.IsWater(ship.position));
        }
    }
}
