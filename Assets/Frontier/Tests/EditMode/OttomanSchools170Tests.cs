using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class OttomanSchools170Tests
    {
        [Test]
        public void DerbentlerUnlocksPaidForwardProductionThroughBothMilitaryBuilders()
        {
            var world=Match();
            var janissary=world.Spawn("janissary",0,new Vector2(39,33));
            var azap=world.Spawn("azap",0,new Vector2(42,33));
            world.Fog.Tick(world.Entities);
            var point=Enumerable.Range(0,80).Select(i=>new Vector2(36+i%10,31+i/10))
                .First(p=>world.CanBuild(0,"barracks",p)=="");
            var order=new GameCommand{kind=CommandKind.Build,item="barracks",point=point,actors=new[]{janissary.id,azap.id}};
            Assert.IsFalse(world.Issue(order).accepted);
            Ship(world,World.DerbentlerTechnology);
            Assert.IsFalse(world.CanConstruct(azap,"foundry"),"A shipment in transit does not yet unlock construction");
            CompleteShipment(world);
            foreach(var actor in new[]{janissary,azap})
            {
                Assert.IsTrue(world.CanConstruct(actor,"barracks"));
                Assert.IsTrue(world.CanConstruct(actor,"stable"));
                Assert.IsTrue(world.CanConstruct(actor,"foundry"));
                Assert.IsFalse(world.CanConstruct(actor,"town"));
                Assert.IsFalse(world.CanConstruct(actor,"house"));
            }
            var before=world.Players[0].resources;
            Accept(world,order);
            var forward=world.Entities.Single(e=>e.owner==0&&e.def.id=="barracks");
            Assert.AreEqual(world.EntityCost(0,forward.def).wood,before.wood-world.Players[0].resources.wood);
            Until(world,()=>forward.Complete,100);
            Accept(world,new GameCommand{kind=CommandKind.Train,actors=new[]{forward.id},item="azap",count=1});
            Until(world,()=>forward.queue.Count==0,33);
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="azap"));
        }

        [Test]
        public void AcemiAndUlufelisDiscountFutureOrdersAndPersistActualRefunds()
        {
            var world=Match();
            var barracks=world.Spawn("barracks",0,new Vector2(38,33));
            var foundry=world.Spawn("foundry",0,new Vector2(45,33));
            world.ApplyTechnology(0,World.PalaceIntrigueTechnology);
            world.ApplyTechnology(0,World.NewOrderInfantryTechnology);
            world.ApplyTechnology(0,"veteran_humbaraci");
            Accept(world,Train(barracks,World.NizamFusilier));
            var baseReceipt=barracks.queue.Single().paid;
            Assert.AreEqual(new Cost(60,0,70),baseReceipt);
            world.ApplyTechnology(0,"guard_humbaraci");
            Assert.AreEqual(75,world.UnitCost(0,world.Rules.Entity(World.Humbaraci)).coin);
            Ship(world,World.AcemiOglanTechnology);
            CompleteShipment(world);
            Assert.AreEqual(baseReceipt,barracks.queue.Single().paid);
            Assert.AreEqual(67,world.UnitCost(0,world.Rules.Entity(World.Humbaraci)).coin,.001f);
            Assert.AreEqual(48,world.UnitCost(0,world.Rules.Entity("azap")).food,.001f);
            Accept(world,Train(foundry,World.Humbaraci));
            var discounted=foundry.queue.Single().paid;
            Assert.AreEqual(99,discounted.food,.001f);
            Assert.AreEqual(67,discounted.coin,.001f);
            int barracksId=barracks.id,foundryId=foundry.id;
            world=Restore(world);
            barracks=world.Get(barracksId);foundry=world.Get(foundryId);
            var treasury=world.Players[0].resources;
            Accept(world,new GameCommand{kind=CommandKind.CancelQueue,index=0,actors=new[]{barracks.id}});
            Accept(world,new GameCommand{kind=CommandKind.CancelQueue,index=0,actors=new[]{foundry.id}});
            Assert.AreEqual(treasury+baseReceipt+discounted,world.Players[0].resources);
            Accept(world,Train(barracks,World.NizamFusilier));
            Assert.AreEqual(54,barracks.queue.Single().paid.food,.001f);
            Assert.AreEqual(63,barracks.queue.Single().paid.coin,.001f);
            Assert.AreEqual(1,Restore(world).Get(barracksId).queue.Count);
        }

        [Test]
        public void MatrakciAcceleratesPaidQueuesAndCombatSchoolsKeepTheirOwnTargets()
        {
            var world=Match();
            var barracks=world.Spawn("barracks",0,new Vector2(39,33));
            var janissary=world.Spawn("janissary",0,new Vector2(42,33));
            var abus=world.Spawn("abus",0,new Vector2(44,33));
            var cannon=world.Spawn("cannon",0,new Vector2(46,33));
            var deli=world.Spawn("deli",0,new Vector2(48,33));
            Ship(world,World.MatrakciSchoolTechnology);CompleteShipment(world);
            float before=world.Time;
            Assert.AreEqual(18,world.TrainingSeconds(0,janissary.def,janissary.def.time),.001f);
            Assert.AreEqual(deli.def.time,world.TrainingSeconds(0,deli.def,deli.def.time),.001f);
            Accept(world,Train(barracks,"janissary"));
            Until(world,()=>barracks.queue.Count==0,19);
            Assert.AreEqual(18,world.Time-before,.21f);
            world.ApplyTechnology(0,World.EnderunSchoolTechnology);
            world.ApplyTechnology(0,World.TopcularTechnology);
            Assert.AreEqual(janissary.def.hp*1.2f,world.MaxHp(janissary),.01f);
            Assert.AreEqual(abus.def.hp*1.15f,world.MaxHp(abus),.01f);
            Assert.AreEqual(cannon.def.hp*1.15f,world.MaxHp(cannon),.01f);
            Assert.AreEqual(cannon.def.damage*1.15f,world.Attack(cannon),.01f);
            Assert.AreEqual(deli.def.hp,world.MaxHp(deli),.01f);
        }

        [Test]
        public void LaunchersChangeRangeAndProjectileAndIncendiaryResearchIncreasesBlast()
        {
            var world=Match();
            var foundry=world.Spawn("foundry",0,new Vector2(36,30));
            var bomber=world.Spawn(World.Humbaraci,0,new Vector2(42,40));
            Assert.That(world.ProductionReason(0,foundry,World.IncendiaryGrenadesTechnology,true),Does.Contain("Grenade Launchers"));
            Ship(world,World.GrenadeLaunchersTechnology);CompleteShipment(world);
            Assert.AreEqual(16,world.RangedRange(bomber));
            Assert.AreEqual(16,world.SiegeRange(bomber));
            Assert.AreEqual(19,world.VisionRange(bomber));
            Accept(world,new GameCommand{kind=CommandKind.Research,item=World.IncendiaryGrenadesTechnology,actors=new[]{foundry.id}});
            Until(world,()=>foundry.queue.Count==0,32);
            var building=world.Spawn("house",1,bomber.position+Vector2.right*17);
            world.Fog.Tick(world.Entities);
            Assert.AreEqual(VisibilityState.Visible,world.Fog.At(0,bomber.position+Vector2.right*18));
            Vector2 firingPosition=bomber.position;
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,target=building.id,point=building.position,actors=new[]{bomber.id}});
            Until(world,()=>world.Projectiles.Any(p=>p.source==bomber.id&&p.target==building.id),2);
            var shot=world.Projectiles.Single(p=>p.source==bomber.id&&p.target==building.id);
            Assert.IsTrue(shot.launchedGrenade);
            Assert.AreEqual(57.5f,shot.damage,.01f);
            Assert.AreEqual(0,shot.splash);
            Assert.AreEqual(firingPosition,bomber.position);
            Assert.Less(shot.hitAt-shot.firedAt,Vector2.Distance(shot.start,shot.end)/bomber.def.projectileSpeed);
            Assert.IsTrue(Restore(world).Projectiles.Any(p=>p.source==bomber.id&&p.launchedGrenade));

            var target=world.Spawn("cannon",1,new Vector2(53,43));
            var rider=world.Spawn("hussar",1,new Vector2(53,45.5f));
            Accept(world,new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{rider.id}});
            world.Fog.Tick(world.Entities);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,target=target.id,point=target.position,actors=new[]{bomber.id}});
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==bomber.id&&e.target==rider.id),6);
            Assert.AreEqual(2.25f,world.Events.First(e=>e.kind=="Damage"&&e.entity==bomber.id&&e.target==rider.id).amount,.01f);
        }

        static World Match()
        {
            var world=new World(Catalog.Load(),42,"ottoman","france",5);
            world.Players[0].age=4;world.Players[0].resources=new Cost(9000,9000,9000);
            foreach(var guard in world.Entities.Where(World.Guardian).ToArray())world.Remove(guard);
            for(int i=0;i<4;i++)world.Spawn("house",0,new Vector2(10+i*6,12));
            return world;
        }
        static World Restore(World world)=>World.Restore(world.Rules,JsonUtility.FromJson<WorldSnapshot>(JsonUtility.ToJson(world.CaptureState())));
        static GameCommand Train(EntityState site,string id)=>new GameCommand{kind=CommandKind.Train,item=id,actors=new[]{site.id},count=1};
        static void Ship(World world,string tech)
        {
            var owner=world.Players[0];
            string card="card_"+tech;
            Assert.IsTrue(DeckLibrary.CardAllowed(world.Rules,"ottoman",world.Rules.Card(card)));
            owner.deck.Clear();owner.deck.Add(card);world.AwardXp(0,900,0,"Military school shipment");
            Accept(world,new GameCommand{kind=CommandKind.Ship,item=card});
        }
        static void CompleteShipment(World world)=>Until(world,()=>world.Players[0].shipments.Count==0,38);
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
