using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TownLevies169Tests
    {
        [Test]
        public void LevyReservesTheFullGroupOnceAndSurvivesRestoreAtTheChosenTown()
        {
            var world=Match("ottoman");
            var town=Town(world,0);
            var second=world.Spawn("town",0,new Vector2(32,25));
            int secondId=second.id;
            var treasury=world.Players[0].resources;
            Accept(world,Research(second,World.TownLevy));
            var player=world.Players[0];
            Assert.AreEqual(150,treasury.food-player.resources.food);
            Assert.AreEqual(150,treasury.coin-player.resources.coin);
            Assert.AreEqual(6,player.reservedPopulation);
            Assert.That(world.Issue(Research(town,World.TownLevy)).reason,Does.Contain("queued"));

            world=World.Restore(world.Rules,JsonUtility.FromJson<WorldSnapshot>(JsonUtility.ToJson(world.CaptureState())));
            second=world.Get(secondId);
            Assert.AreEqual(6,world.Players[0].reservedPopulation);
            Until(world,()=>second.queue.Count==0,7);
            var result=world.Events.Single(e=>e.kind=="TownLevyMustered");
            Assert.AreEqual(second.id,result.entity);
            Assert.AreEqual(6,result.amount);
            Assert.AreEqual(6,Count(world,World.Bashibozuk));
            Assert.AreEqual(0,world.Players[0].reservedPopulation);
            Assert.That(world.Issue(Research(second,World.TownLevy)).reason,Does.Contain("completed"));

            var bashi=world.Get(result.target);
            float before=bashi.hp;
            world.Tick(1);
            Assert.AreEqual(3.15f,before-bashi.hp,.01f);
            for(int i=0;i<60;i++)world.Tick(1);
            Assert.AreEqual(1,bashi.hp);
            Assert.IsTrue(bashi.Alive);
        }

        [Test]
        public void CityDefenseBoostsGarrisonFireAndUnlocksSeparatePaidTwelveUnitMuster()
        {
            var world=Match("ottoman");
            var player=world.Players[0];var town=Town(world,0);
            var worker=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,actors=new[]{worker.id},target=town.id});
            Until(world,()=>worker.garrisonedIn==town.id,30);
            Assert.AreEqual(9,world.Attack(town));
            Assert.IsFalse(world.Issue(Research(town,World.OttomanCityLevy)).accepted);

            player.deck.Clear();player.deck.Add(World.OttomanCityDefenseCard);
            world.AwardXp(0,900,0,"City Defense");
            Accept(world,new GameCommand{kind=CommandKind.Ship,item=World.OttomanCityDefenseCard});
            Assert.IsFalse(world.Issue(Research(town,World.OttomanCityLevy)).accepted);
            Until(world,()=>player.shipments.Count==0,38);
            Assert.AreEqual(13.5f,world.Attack(town));
            Assert.AreEqual(0,Count(world,World.Bashibozuk));

            var before=player.resources;
            Accept(world,Research(town,World.OttomanCityLevy));
            Assert.AreEqual(400,before.food-player.resources.food);
            Assert.AreEqual(400,before.coin-player.resources.coin);
            Assert.AreEqual(12,player.reservedPopulation);
            Accept(world,new GameCommand{kind=CommandKind.CancelQueue,index=0,actors=new[]{town.id}});
            Assert.AreEqual(before,player.resources);
            Assert.AreEqual(0,player.reservedPopulation);
            Accept(world,Research(town,World.OttomanCityLevy));
            Until(world,()=>Count(world,World.Bashibozuk)==12,7);
            Assert.AreEqual("",world.ProductionReason(0,town,World.TownLevy,true));
        }

        [Test]
        public void OtherEuropeanLevyUsesOrdinaryMilitiaAndTheOttomanCardIsExclusive()
        {
            var world=Match("france");
            var town=Town(world,0);
            Assert.IsTrue(DeckLibrary.CardAllowed(world.Rules,"france",world.Rules.Card(World.TownMilitiaCard)));
            Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules,"ottoman",world.Rules.Card(World.TownMilitiaCard)));
            Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules,"france",world.Rules.Card(World.OttomanCityDefenseCard)));
            Assert.IsFalse(world.Issue(Research(town,World.OttomanCityLevy)).accepted);
            Accept(world,Research(town,World.TownLevy));
            Until(world,()=>Count(world,World.Militiaman)==6,7);
            Assert.AreEqual(0,Count(world,World.Bashibozuk));
            var militia=world.Entities.First(e=>e.owner==0&&e.def.id==World.Militiaman);
            float before=militia.hp;
            world.Tick(1);
            Assert.AreEqual(4,before-militia.hp,.01f);
        }

        [Test]
        public void YorukIsTheOpeningAutomaticAndShipmentWorkerWithPaidMosqueIntervals()
        {
            var world=Match("ottoman");
            var player=world.Players[0];var town=Town(world,0);
            Assert.AreEqual(6,Count(world,World.Yoruk));
            Assert.AreEqual(48,world.AutoRecruitInterval(0));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Train,item=World.Yoruk,actors=new[]{town.id}}).accepted);

            var choice=world.AgeChoices(0,2).First(c=>string.IsNullOrEmpty(c.unit));
            Accept(world,new GameCommand{kind=CommandKind.AdvanceAge,choice=choice.id,actors=new[]{town.id}});
            town.autoRecruitElapsed=47;
            Until(world,()=>Count(world,World.Yoruk)==7,2);
            Assert.AreEqual("Age",town.queue[0].kind);
            Accept(world,new GameCommand{kind=CommandKind.CancelQueue,index=0,actors=new[]{town.id}});

            var mosque=world.Spawn("mosque",0,new Vector2(36,25));
            player.age=3;
            foreach(var upgrade in new[]{("mosque_millet",44),("mosque_koprulu",38),("mosque_bazaar",30)})
            {
                Accept(world,Research(mosque,upgrade.Item1));
                Until(world,()=>player.technologies.Contains(upgrade.Item1),17);
                Assert.AreEqual(upgrade.Item2,world.AutoRecruitInterval(0));
            }
            string card="ottoman_settlers_1";
            Assert.AreEqual(World.Yoruk,world.ShipmentUnit(0,world.Rules.Card(card)).id);
            Assert.AreEqual(World.Yoruk,world.ShipmentUnit(0,world.Rules.Card("settlers")).id);
        }

        [Test]
        public void YorukConstructionPenaltyAppliesToTownCenterButLeavesHouseWorkRate()
        {
            var world=Match("ottoman");
            var town=world.Spawn("town",0,new Vector2(43,39),false);
            var house=world.Spawn("house",0,new Vector2(43,46),false);
            var first=world.Spawn(World.Yoruk,0,new Vector2(39.6f,39));
            var second=world.Spawn(World.Yoruk,0,new Vector2(41.5f,46));
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Build,target=town.id,actors=new[]{first.id}});
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Build,target=house.id,actors=new[]{second.id}});
            Until(world,()=>first.status=="Constructing"&&second.status=="Constructing",12);
            float initialTown=town.construction,initialHouse=house.construction;
            for(int i=0;i<10;i++)world.Tick();
            Assert.AreEqual(.5f,(town.construction-initialTown)*town.def.time,.01f);
            Assert.AreEqual(1f,(house.construction-initialHouse)*house.def.time,.01f);
        }

        [Test]
        public void OttomanAiPaysForLevyWhenVisibleRaidersThreatenItsTown()
        {
            var world=Match("ottoman");
            var town=Town(world,0);
            for(int i=0;i<3;i++)
                world.Spawn("musketeer",1,town.position+new Vector2(8,i*1.4f-1.4f));
            world.Fog.Tick(world.Entities);
            var player=world.Players[0];
            player.resources=new Cost(150,0,150);
            player.shipmentTokens=0;
            var ai=new SkirmishAI(world,0);
            ai.Tick(.1f);
            Assert.AreEqual(World.TownLevy,town.queue.Single().item);
            Assert.AreEqual(new Cost(),player.resources);
            Until(world,()=>Count(world,World.Bashibozuk)>0,7);
            Assert.AreEqual(6,Count(world,World.Bashibozuk));
        }

        static World Match(string civilization)
        {
            var world=new World(Catalog.Load(),42,civilization,"coast",5);
            world.Players[0].resources=new Cost(5500,5500,5500);
            foreach(var guard in world.Entities.Where(World.Guardian).ToArray())world.Remove(guard);
            for(int i=0;i<3;i++)world.Spawn("house",0,new Vector2(10+i*5,12));
            return world;
        }

        static EntityState Town(World world,int player)=>world.Entities.First(e=>e.owner==player&&e.def.id=="town");
        static int Count(World world,string id)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==id);
        static GameCommand Research(EntityState producer,string technology)=>
            new GameCommand{kind=CommandKind.Research,actors=new[]{producer.id},item=technology};
        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
        static void Until(World world,Func<bool> condition,float seconds)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds*10)&&!condition();i++)world.Tick();
            Assert.IsTrue(condition(),$"Condition did not hold by {world.Time:0.0}s.");
        }
    }
}
