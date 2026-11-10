using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class RussianBatches120Tests
    {
        [Test]
        public void SettlersPayAndReserveForThreeThenArriveTogetherAfterRestore()
        {
            var world=Opening();
            var owner=world.Players[0];
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Assert.AreEqual(6,Count(world,"villager"));
            Assert.AreEqual(3,world.TrainingBatchSize(0,"villager"));
            var initial=owner.resources;
            Assert.IsFalse(world.Issue(Train(town,"villager",2)).accepted);
            Assert.AreEqual(initial,owner.resources);
            Accept(world.Issue(Train(town,"villager",1)));
            Assert.AreEqual(initial+new Cost(-240,0,0),owner.resources);
            Assert.AreEqual(3,owner.reservedPopulation);
            Assert.AreEqual(46,town.queue.Single().duration);
            Until(world,()=>town.queue[0].elapsed>=20,21);
            Assert.AreEqual(6,Count(world,"villager"));

            var snapshot=world.CaptureState();
            var invalid=SnapshotCodec.Clone(snapshot);
            invalid.entities.Single(e=>e.state.id==town.id).queue[0].paid=new Cost(80,0,0);
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,invalid));
            invalid=SnapshotCodec.Clone(snapshot);
            invalid.players[0].state.reservedPopulation=1;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,invalid));
            world=World.Restore(world.Rules,snapshot);
            town=world.Get(town.id);
            Until(world,()=>town.queue.Count==0,27);
            Assert.AreEqual(9,Count(world,"villager"));
            Assert.AreEqual(0,world.Players[0].reservedPopulation);
            Assert.AreEqual(initial+new Cost(-240,0,0),world.Players[0].resources);
            var births=world.Events.Where(e=>e.kind=="UnitTrained"&&e.entity==town.id&&e.message=="villager").ToArray();
            Assert.AreEqual(3,births.Length);
            Assert.AreEqual(1,births.Select(e=>e.time).Distinct().Count());
        }

        [TestCase(World.Strelet,170,50,0)]
        [TestCase(World.RussianMusketeer,260,0,100)]
        public void BlockhouseChargesWholeBatchAndCancellationRefundsExactly(string unit,int food,int wood,int coin)
        {
            var world=Opening();
            var owner=world.Players[0];
            var blockhouse=world.Spawn(World.Blockhouse,0,new Vector2(40,24));
            var paid=new Cost(food,wood,coin);
            owner.resources=new Cost(2000,2000,2000);
            Assert.IsFalse(world.Issue(Train(blockhouse,unit,5)).accepted,"Age I must gate the roster");
            owner.age=2;
            Assert.IsFalse(world.Issue(Train(blockhouse,unit,4)).accepted);
            var opening=owner.resources;
            Accept(world.Issue(Train(blockhouse,unit,5)));
            Assert.AreEqual(5,owner.reservedPopulation);
            Assert.AreEqual(opening+paid*-1,owner.resources);
            Assert.AreEqual(paid,blockhouse.queue.Single().paid);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{blockhouse.id}}));
            Assert.AreEqual(opening,owner.resources);
            Assert.AreEqual(0,owner.reservedPopulation);
            Assert.IsEmpty(blockhouse.queue);
            Assert.AreEqual(0,Count(world,unit));
        }

        [Test]
        public void BlockhouseFiresAndACompletedInfantryBatchWaitsForReplacementHousing()
        {
            var world=Opening();
            var owner=world.Players[0];
            owner.age=2;
            owner.resources=new Cost(2000,2000,2000);
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity("tower")));
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity("barracks")));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var blockhousePoint=world.Navigation.FormationSlots(town.position,550,1.5f)
                .Select(p=>world.BuildPoint(0,World.Blockhouse,p))
                .First(p=>world.CanBuild(0,World.Blockhouse,p)=="");
            int baseCap=owner.populationCap;
            var blockhouse=world.Spawn(World.Blockhouse,0,blockhousePoint);
            Assert.AreEqual(baseCap+5,owner.populationCap);
            var home=world.Spawn("house",0,new Vector2(30,37));
            while(owner.usedPopulation<baseCap+3)
                world.Spawn("villager",0,new Vector2(20+owner.usedPopulation%8,39+owner.usedPopulation/8));
            Accept(world.Issue(Train(blockhouse,World.Strelet,5)));
            world.Remove(home,1);
            var target=world.Spawn("hussar",1,blockhousePoint+new Vector2(8,0));
            world.Fog.Tick(world.Entities);
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==blockhouse.id&&e.target==target.id),6);
            Until(world,()=>blockhouse.status=="Production waiting for housing",blockhouse.queue[0].duration+3);
            Assert.AreEqual(0,Count(world,World.Strelet));
            Assert.AreEqual(5,owner.reservedPopulation);
            world.Spawn("house",0,new Vector2(30,37));
            Until(world,()=>blockhouse.queue.Count==0,3);
            Assert.AreEqual(5,Count(world,World.Strelet));
            Assert.AreEqual(0,owner.reservedPopulation);

            owner.age=3;
            var upgrade=world.Rules.Tech("russian_frontier_blockhouse");
            float before=world.MaxHp(blockhouse);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Research,actors=new[]{blockhouse.id},item=upgrade.id}));
            Until(world,()=>owner.technologies.Contains(upgrade.id),upgrade.time+2);
            Assert.Greater(world.MaxHp(blockhouse),before);
        }

        [Test]
        public void SaintPetersburgPresetsCanSendTheirIndustrialWagon()
        {
            var world=Opening();
            var owner=world.Players[0];
            owner.age=4;
            owner.shipmentTokens=1;
            var card=world.ActiveShipmentCards(0).Select(world.Rules.Card).First(c=>c.unit=="factory_wagon"&&c.age<=owner.age);
            Assert.AreEqual("",world.ShipmentReason(0,card.id));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=card.id}));
            Until(world,()=>Count(world,"factory_wagon")==1,card.travel+5);
        }

        private static World Opening()=>new World(Catalog.Load(),314159,World.Russian,"france",5,MapTopology.Frontier);
        private static int Count(World world,string unit)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==unit);
        private static GameCommand Train(EntityState producer,string unit,int count)
            =>new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{producer.id},item=unit,count=count};
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static void Until(World world,Func<bool> check,float seconds)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds*10)&&!check();i++)world.Tick(.1f);
            Assert.IsTrue(check(),"Condition did not resolve at "+world.Time);
        }
    }
}
