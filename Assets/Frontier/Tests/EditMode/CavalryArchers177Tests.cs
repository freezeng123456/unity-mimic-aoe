using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class CavalryArchers177Tests
    {
        [TestCase("ottoman")]
        [TestCase("russia")]
        public void FortressStablePaysForCavalryArchersAndGuardAndImperialResearch(string civilization)
        {
            var world=Match(civilization);
            var stable=world.Spawn("stable",0,new Vector2(32,30));
            var player=world.Players[0];
            var unit=world.Rules.Entity(World.CavalryArcher);
            Assert.IsTrue(world.EntityAvailable(0,unit));
            Assert.IsFalse(world.EntityAvailable(1,unit));
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity("dragoon")));
            player.age=2;
            Assert.That(world.ProductionReason(0,stable,unit.id),Does.Contain("Requires age 3"));
            player.age=3;
            var treasury=player.resources;
            Accept(world,new GameCommand{kind=CommandKind.Train,item=unit.id,actors=new[]{stable.id},count=1});
            Assert.AreEqual(new Cost(100,0,60),stable.queue.Single().paid);
            Assert.AreEqual(treasury,new Cost(player.resources.food+100,player.resources.wood,player.resources.coin+60));
            Assert.AreEqual(2,player.reservedPopulation);
            Until(world,()=>stable.queue.Count==0,37);
            var archer=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==unit.id);
            Assert.AreEqual(265,world.MaxHp(archer));
            Assert.AreEqual(0,player.reservedPopulation);
            Assert.IsNotEmpty(world.ProductionReason(0,stable,"guard_cavalry_archer",true));
            player.age=4;
            Accept(world,new GameCommand{kind=CommandKind.Research,item="guard_cavalry_archer",actors=new[]{stable.id}});
            Until(world,()=>player.technologies.Contains("guard_cavalry_archer"),57);
            Assert.AreEqual(344.5f,world.MaxHp(archer),.01f);
            player.age=5;
            Accept(world,new GameCommand{kind=CommandKind.Research,item="imperial_cavalry_archer",actors=new[]{stable.id}});
            Until(world,()=>player.technologies.Contains("imperial_cavalry_archer"),72);
            Assert.AreEqual(477,world.MaxHp(archer),.01f);
        }

        [Test]
        public void PresetsShipTheNewUnitsAndCardsAndApplyOnlyOnArrival()
        {
            var world=Match();
            var player=world.Players[0];
            foreach(string id in new[]{"ottoman_cavalry_archers_3","card_ottoman_akincis","card_ottoman_flight_archery"})
                CollectionAssert.Contains(DeckLibrary.Preset(world.Rules,"ottoman","military"),id);
            player.deck.Clear();
            player.deck.AddRange(new[]{"ottoman_cavalry_archers_3","card_ottoman_akincis","card_ottoman_flight_archery"});
            world.AwardXp(0,10000,0,"Card review");
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item="card_ottoman_flight_archery"}).accepted);
            Ship(world,"ottoman_cavalry_archers_3");
            Until(world,()=>world.Entities.Count(e=>e.owner==0&&e.def.id==World.CavalryArcher)==5,43);
            var def=world.Rules.Entity(World.CavalryArcher);
            Ship(world,"card_ottoman_akincis");
            Assert.AreEqual(36,world.TrainingSeconds(0,def,def.time),.001f);
            world=Restore(world);
            Until(world,()=>world.Players[0].technologies.Contains(World.AkincisTechnology),37);
            Assert.AreEqual(30.6f,world.TrainingSeconds(0,def,def.time),.001f);
            world.Players[0].age=4;
            Ship(world,"card_ottoman_flight_archery");
            Until(world,()=>world.Players[0].technologies.Contains(World.FlightArcheryTechnology),37);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item="card_ottoman_flight_archery"}).accepted);
            var replica=new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world,"archer177","test",1,0));
            var rider=replica.World.Entities.First(e=>e.owner==0&&e.def.id==World.CavalryArcher);
            Assert.AreEqual(14.95f,replica.World.Attack(rider),.001f);
            Assert.AreEqual(.2f,replica.World.WeaponWindup(rider,false),.001f);
        }

        [Test]
        public void RussianDrillsArriveByShipmentAndSeparateMeleeFromBowDamage()
        {
            var world=Match(World.Russian);
            var player=world.Players[0];
            foreach(string id in new[]{World.SovnyaCard,World.ServiceRetinuesCard})
            {
                CollectionAssert.Contains(DeckLibrary.Preset(world.Rules,World.Russian,"military"),id);
                Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules,"ottoman",world.Rules.Card(id)));
            }
            player.deck.Clear();player.deck.AddRange(new[]{World.SovnyaCard,World.ServiceRetinuesCard});
            world.AwardXp(0,10000,0,"Russian shipment review");
            var rider=world.Spawn(World.CavalryArcher,0,new Vector2(40,40));
            var strelet=world.Spawn(World.Strelet,0,new Vector2(34,40));
            var guard=world.Spawn(World.RussianPoleGuard,0,new Vector2(36,40));
            var foreign=world.Spawn(World.CavalryArcher,1,new Vector2(95,96));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.ServiceRetinuesCard}).accepted);
            Ship(world,World.SovnyaCard);
            Assert.IsFalse(world.UsesSovnyaSidearm(rider));
            Assert.AreEqual(13,world.Attack(rider));
            world=Restore(world);
            player=world.Players[0];rider=world.Get(rider.id);strelet=world.Get(strelet.id);
            guard=world.Get(guard.id);foreign=world.Get(foreign.id);
            Until(world,()=>player.technologies.Contains(World.SovnyaDrill),40);
            Assert.IsTrue(world.UsesSovnyaSidearm(rider));
            Assert.IsTrue(world.UsesSovnyaSidearm(strelet));
            Assert.IsFalse(world.UsesSovnyaSidearm(foreign));
            Assert.AreEqual(13,world.Attack(rider));
            Assert.AreEqual(26,world.Attack(guard));
            Accept(world,new GameCommand{kind=CommandKind.ToggleMode,actors=new[]{strelet.id}});
            Assert.AreEqual(9,world.Attack(strelet));
            Accept(world,new GameCommand{kind=CommandKind.ToggleMode,actors=new[]{rider.id}});
            Assert.AreEqual(10.5f,world.Attack(rider));

            var primary=world.Spawn("hussar",1,new Vector2(41.9f,40));
            var collateral=world.Spawn("pike",1,primary.position+Vector2.up);
            var outOfReach=world.Spawn("pike",1,primary.position+Vector2.up*3);
            primary.hold=collateral.hold=outOfReach.hold=true;
            world.Fog.Tick(world.Entities);
            Attack(world,rider,primary);
            Until(world,()=>world.Events.Any(e=>e.kind=="MeleeAreaHit"&&e.entity==rider.id),8);
            Assert.AreEqual(47.25f,world.Events.First(e=>e.kind=="Fire"&&e.entity==rider.id&&e.target==primary.id).amount,.01f);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&e.entity==rider.id&&e.target==collateral.id));
            Assert.IsFalse(world.Events.Any(e=>e.kind=="Damage"&&e.entity==rider.id&&e.target==outOfReach.id));
            world.Remove(primary);world.Remove(collateral);world.Remove(outOfReach);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Stop,actors=new[]{rider.id}});
            player.age=4;
            Ship(world,World.ServiceRetinuesCard);
            Assert.AreEqual(.30f,world.MeleeResistance(rider),.001f);
            Until(world,()=>player.technologies.Contains(World.ServiceRetinues),44);
            Assert.AreEqual(.37f,world.MeleeResistance(rider),.001f);
            Assert.AreEqual(10.5f,world.Attack(rider));
            Accept(world,new GameCommand{kind=CommandKind.ToggleMode,actors=new[]{rider.id}});
            Assert.AreEqual(16.25f,world.Attack(rider));
            Assert.AreEqual(.30f,world.MeleeResistance(foreign),.001f);
            var rangedTarget=world.Spawn("hussar",1,rider.position+Vector2.right*8);
            rangedTarget.hold=true;world.Fog.Tick(world.Entities);
            Attack(world,rider,rangedTarget);
            Until(world,()=>world.Events.Any(e=>e.kind=="Fire"&&e.entity==rider.id&&e.target==rangedTarget.id),8);
            Assert.AreEqual(48.75f,world.Events.First(e=>e.kind=="Fire"&&e.entity==rider.id&&e.target==rangedTarget.id).amount,.01f);
        }

        [Test]
        public void RussianBlockhousePaysForThreePoleGuardsAndCanPromoteThem()
        {
            var world=Match(World.Russian);
            var player=world.Players[0];
            var blockhouse=world.Spawn(World.Blockhouse,0,new Vector2(31,29));
            player.age=2;
            Assert.That(world.ProductionReason(0,blockhouse,World.RussianPoleGuard),Does.Contain("Requires age 3"));
            Assert.IsFalse(world.EntityAvailable(1,world.Rules.Entity(World.RussianPoleGuard)));
            player.age=3;
            var resources=player.resources;
            Accept(world,new GameCommand{kind=CommandKind.Train,actors=new[]{blockhouse.id},item=World.RussianPoleGuard,count=1});
            Assert.AreEqual(new Cost(210,0,105),blockhouse.queue.Single().paid);
            Assert.AreEqual(3,player.reservedPopulation);
            Assert.AreEqual(resources.food-210,player.resources.food,.001f);
            Assert.AreEqual(resources.coin-105,player.resources.coin,.001f);
            Until(world,()=>blockhouse.queue.Count==0,39);
            var guards=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==World.RussianPoleGuard).ToArray();
            Assert.AreEqual(3,guards.Length);
            player.age=4;
            Accept(world,new GameCommand{kind=CommandKind.Research,actors=new[]{blockhouse.id},item="guard_russian_pole_guard"});
            Until(world,()=>player.technologies.Contains("guard_russian_pole_guard"),56);
            Assert.AreEqual(231.25f,world.MaxHp(guards[0]),.001f);
        }

        [TestCase("hussar",false,false,39f)]
        [TestCase("cannon",false,false,26f)]
        [TestCase("villager",false,false,6.5f)]
        [TestCase("villager",true,false,19.5f)]
        [TestCase("villager",true,true,22.425f)]
        [TestCase("house",false,true,9.2f)]
        public void TargetOrdersUseTheCorrectArrowAndRaidingMultipliers(string victim,bool akincis,bool flight,float expected)
        {
            var world=Match();
            if(akincis)world.ApplyTechnology(0,World.AkincisTechnology);
            if(flight)world.ApplyTechnology(0,World.FlightArcheryTechnology);
            var archer=world.Spawn(World.CavalryArcher,0,new Vector2(40,40));
            var target=world.Spawn(victim,1,new Vector2(47,40));
            if(target.def.kind==EntityKind.Unit)
                Accept(world,new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{target.id}});
            world.Fog.Tick(world.Entities);
            Attack(world,archer,target);
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==archer.id&&e.target==target.id),7);
            var shot=world.Events.First(e=>e.kind=="Fire"&&e.entity==archer.id&&e.target==target.id);
            Assert.AreEqual(expected,shot.amount,.001f);
            Assert.AreEqual(victim=="house"?DamageKind.Siege.ToString():DamageKind.Ranged.ToString(),shot.message);
        }

        [Test]
        public void FlightArcheryChangesActualReleaseAndAzapCadenceAndPreservesPendingShotsOnDisk()
        {
            foreach(bool upgraded in new[]{false,true})
            {
                var world=Match();
                if(upgraded)world.ApplyTechnology(0,World.FlightArcheryTechnology);
                var rider=world.Spawn(World.CavalryArcher,0,new Vector2(40,40));
                var target=world.Spawn("house",1,new Vector2(49,40));
                world.Fog.Tick(world.Entities);
                Attack(world,rider,target);
                Until(world,()=>rider.fireAt>world.Time,3);
                float prepared=world.Time;
                float release=rider.fireAt;
                Assert.AreEqual(upgraded?.2f:.9f,release-prepared,.001f);
                world=Restore(world);
                rider=world.Get(rider.id);
                Assert.AreEqual(release,rider.fireAt,.0001f);
                Until(world,()=>world.Events.Any(e=>e.kind=="Fire"&&e.entity==rider.id),3);
                Assert.LessOrEqual(world.Time-release,.11f);
                var shot=world.Events.First(e=>e.kind=="Fire"&&e.entity==rider.id);
                Assert.AreEqual(3,world.WeaponPeriod(rider,false,world.Get(target.id)));
                Assert.AreEqual(upgraded?9.2f:8,shot.amount,.001f);
            }
            var cadence=Match();
            cadence.ApplyTechnology(0,World.FlightArcheryTechnology);
            var azap=cadence.Spawn("azap",0,new Vector2(40,40));
            var building=cadence.Spawn("house",1,new Vector2(48,40));
            cadence.Fog.Tick(cadence.Entities);
            Attack(cadence,azap,building);
            Until(cadence,()=>cadence.Events.Count(e=>e.kind=="Fire"&&e.entity==azap.id)>=2,5);
            var shots=cadence.Events.Where(e=>e.kind=="Fire"&&e.entity==azap.id).ToArray();
            Assert.AreEqual(1.5f,shots[1].time-shots[0].time,.11f);
            Assert.AreEqual(1.5f,cadence.WeaponPeriod(azap,true),.001f);
        }

        [Test]
        public void CavalryAiPaysForTheNewCounterWhenHeavyCavalryIsVisible()
        {
            var world=Match();
            var player=world.Players[0];
            var town=world.Entities.First(e=>e.owner==0&&e.def.id=="town");
            var stable=world.Spawn("stable",0,town.position+new Vector2(8,6));
            world.Spawn("hussar",1,town.position+new Vector2(16,6));
            player.resources=new Cost(160,0,60);
            world.Fog.Tick(world.Entities);
            var ai=new SkirmishAI(world,0);
            ai.Tick(MatchSimulation.StepSeconds);
            Assert.IsTrue(stable.queue.Any(job=>job.item==World.CavalryArcher),"AI should purchase the available ranged cavalry counter");
            Assert.AreEqual(new Cost(100,0,60),stable.queue.Single(job=>job.item==World.CavalryArcher).paid);
        }

        static World Match(string civilization="ottoman")
        {
            var world=new World(Catalog.Load(),42,civilization,"france",5);
            world.Players[0].age=3;
            world.Players[0].resources=new Cost(9000,9000,9000);
            foreach(var guardian in world.Entities.Where(World.Guardian).ToArray())world.Remove(guardian);
            for(int i=0;i<6;i++)world.Spawn("house",0,new Vector2(10+i*4,15));
            return world;
        }
        static void Ship(World world,string card)=>Accept(world,new GameCommand{kind=CommandKind.Ship,item=card});
        static void Attack(World world,EntityState actor,EntityState target)=>Accept(world,new GameCommand{
            kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{actor.id},target=target.id,point=target.position});
        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
        static void Until(World world,Func<bool> condition,float seconds)
        {
            for(int tick=0;tick<Mathf.CeilToInt(seconds*10)&&!condition();tick++)world.Tick();
            Assert.IsTrue(condition(),"Condition was not reached at "+world.Time);
        }
        static World Restore(World world)
        {
            string file=Path.Combine(Path.GetTempPath(),"frontier-cavalry177-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                MatchSaveStore.Write(file,new SavedMatch{matchId="cavalry177",appVersion=Application.version,
                    world=world.CaptureState(),simulation=new MatchSimulation(world).CaptureState()});
                return World.Restore(world.Rules,MatchSaveStore.Read(file,Application.version).world);
            }
            finally {File.Delete(file);}
        }
    }
}
