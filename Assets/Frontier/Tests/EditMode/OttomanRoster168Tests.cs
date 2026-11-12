using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class OttomanRoster168Tests
    {
        [Test]
        public void CommerceRosterPaysForTrainingAndReceivesHomeCityReinforcements()
        {
            var world=Match();
            var player=world.Players[0];
            var barracks=world.Spawn("barracks",0,new Vector2(27,24));
            var stable=world.Spawn("stable",0,new Vector2(34,24));
            var foundry=world.Spawn("foundry",0,new Vector2(40,24));
            var producers=new[]{barracks,stable,foundry};
            var units=new[]{"azap","deli","humbaraci"};
            foreach(var unit in units)
                Assert.IsFalse(world.EntityAvailable(1,world.Rules.Entity(unit)));
            Assert.IsTrue(world.EntityAvailable(1,world.Rules.Entity("hussar")));
            Assert.That(world.ProductionReason(0,stable,"hussar"),Does.Contain("Civilization"));
            for(int i=0;i<units.Length;i++)
            {
                string item=units[i];
                var actors=new[]{producers[i].id};
                player.age=1;
                Assert.That(world.ProductionReason(0,producers[i],item),Does.Contain("Requires age 2"));
                player.age=2;
                var before=player.resources;
                var cost=world.Rules.Entity(item).cost;
                Accept(world,new GameCommand{kind=CommandKind.Train,actors=actors,item=item,count=1});
                Assert.AreEqual(cost.food,before.food-player.resources.food);
                Assert.AreEqual(cost.wood,before.wood-player.resources.wood);
                Assert.AreEqual(cost.coin,before.coin-player.resources.coin);
            }
            Assert.AreEqual(5,player.reservedPopulation);
            Until(world,()=>producers.All(site=>site.queue.Count==0),44);
            foreach(var unit in units)Assert.AreEqual(1,Count(world,unit));
            Assert.AreEqual(0,player.reservedPopulation);

            const string shipment="ottoman_azap_2";
            player.deck.Clear();player.deck.AddRange(DeckLibrary.Preset(world.Rules,"ottoman","military"));
            foreach(var card in new[]{shipment,"ottoman_deli_2","ottoman_humbaraci_2"})
                CollectionAssert.Contains(player.deck,card);
            world.AwardXp(0,900,0,"Roster shipment");
            Accept(world,new GameCommand{kind=CommandKind.Ship,item=shipment});
            Until(world,()=>Count(world,"azap")==8,38);
        }

        [Test]
        public void VeteranResearchExtendsAzapBowRangeAndCebeciProtectsBothFoundryUnits()
        {
            var world=Match();
            var player=world.Players[0];
            var barracks=world.Spawn("barracks",0,new Vector2(27,24));
            var azap=world.Spawn("azap",0,new Vector2(40,34));
            var abus=world.Spawn("abus",0,new Vector2(37,34));
            var grenadier=world.Spawn("humbaraci",0,new Vector2(43,34));
            const string card="card_ottoman_cebeci";
            player.deck.Clear();player.deck.Add(card);world.AwardXp(0,900,0,"Cebeci shipment");
            Accept(world,new GameCommand{kind=CommandKind.Ship,item=card});
            player.age=3;
            var actors=new[]{barracks.id};
            Assert.That(world.ProductionReason(0,barracks,"guard_azap",true),Does.Contain("Requires age 4"));
            Accept(world,new GameCommand{kind=CommandKind.Research,item="veteran_azap",actors=actors});
            Until(world,()=>player.technologies.Contains("veteran_azap")&&player.technologies.Contains("ottoman_cebeci"),43);
            Assert.AreEqual(15,world.RangedRange(azap));
            Assert.AreEqual(144,world.MaxHp(azap),.01f);
            Assert.AreEqual(156,world.MaxHp(abus),.01f);
            Assert.AreEqual(270,world.MaxHp(grenadier),.01f);
            Assert.AreEqual("Rumeliots",world.Rules.Tech("guard_deli").name);
            Assert.AreEqual("Ulufelis",world.Rules.Tech("guard_humbaraci").name);
        }

        [TestCase("azap","dragoon",false,28f,DamageKind.Ranged)]
        [TestCase("azap","hussar",false,8f,DamageKind.Ranged)]
        [TestCase("azap","hussar",true,40f,DamageKind.Melee)]
        [TestCase("deli","cannon",false,25f,DamageKind.Melee)]
        [TestCase("humbaraci","cannon",false,36f,DamageKind.Siege)]
        [TestCase("humbaraci","hussar",false,4.5f,DamageKind.Siege)]
        [TestCase("humbaraci","house",false,50f,DamageKind.Siege)]
        public void DirectedAttackUsesTheCorrectWeaponAndTargetMultiplier(string unit,string victim,bool melee,float expected,DamageKind kind)
        {
            var world=Match();
            var actor=world.Spawn(unit,0,new Vector2(40,40));
            var target=world.Spawn(victim,1,new Vector2(47,40));
            world.Fog.Tick(world.Entities);
            if(melee)Accept(world,new GameCommand{kind=CommandKind.ToggleMode,actors=new[]{actor.id}});
            Attack(world,actor,target);
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==actor.id&&e.target==target.id),8);
            var shot=world.Events.First(e=>e.kind=="Fire"&&e.entity==actor.id&&e.target==target.id);
            Assert.AreEqual(expected,shot.amount,.01f);
            Assert.AreEqual(kind.ToString(),shot.message);
            Assert.AreEqual(kind==DamageKind.Melee,shot.fireMelee);
            if(unit=="deli")
            {
                Assert.Greater(actor.position.x,43,"Deli should close on the designated target");
                var hussar=world.Rules.Entity("hussar");
                Assert.Greater(world.Speed(actor),hussar.speed);
                Assert.Less(world.WeaponPeriod(actor,true),hussar.period);
            }
        }

        [Test]
        public void GrenadeSplashUsesTheSecondaryVictimsPenalty()
        {
            var world=Match();
            var actor=world.Spawn("humbaraci",0,new Vector2(40,40));
            var cannon=world.Spawn("cannon",1,new Vector2(47,40));
            var rider=world.Spawn("hussar",1,new Vector2(47,41));
            Accept(world,new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{rider.id}});
            world.Fog.Tick(world.Entities);
            Attack(world,actor,cannon);
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==actor.id&&e.target==rider.id),4);
            Assert.AreEqual(2.25f,world.Events.First(e=>e.kind=="Damage"&&e.entity==actor.id&&e.target==rider.id).amount,.01f);
        }

        static World Match()
        {
            var world=new World(Catalog.Load(),42,"ottoman","france",5);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(8500,8000,9000);
            foreach(var guard in world.Entities.Where(World.Guardian).ToArray())world.Remove(guard);
            for(int i=0;i<4;i++)world.Spawn("house",0,new Vector2(12+i*5,17));
            return world;
        }

        static int Count(World world,string unit)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==unit);
        static void Attack(World world,EntityState actor,EntityState target)=>
            Accept(world,new GameCommand{kind=CommandKind.Order,actors=new[]{actor.id},order=OrderKind.Attack,target=target.id,point=target.position});
        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
        static void Until(World world,Func<bool> condition,float seconds)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds*10)&&!condition();i++)world.Tick();
            Assert.IsTrue(condition(),$"Condition was not reached at {world.Time:0.0}s.");
        }
    }
}
