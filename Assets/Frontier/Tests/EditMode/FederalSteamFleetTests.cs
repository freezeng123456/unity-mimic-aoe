using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;
using static Frontier.Tests.TexasNavyTests;

namespace Frontier.Tests
{
    public sealed class FederalSteamFleetTests
    {
        internal static void RemoveAmericanFleet(RuleCatalog rules)
        {
            EarlyFederalFleetTests.RemoveEarlyFleet(rules);
            rules.entities=rules.entities.Where(unit=>unit.id is not (World.AmericanSteamer or World.AmericanIronclad)).ToArray();
            rules.cards=rules.cards.Where(card=>card.id is not (World.MississippiSteamersCard or World.AmericanDualFleetCard)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id!=World.MississippiSteamers).ToArray();
        }

        static World FederalOpening(RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.UnitedStates,"france",5,MapTopology.River);
            var p=world.Players[0];
            p.age=2;
            p.resources=new Cost(4500,4500,4500);
            world.AwardXp(0,3000,0,"Federal fleet test");
            var town=Town(world);
            for(int i=0;i<3;i++)world.Spawn("house",0,town.position+new Vector2(-9,-12+i*7));
            return world;
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static CommandResult Train(World world,EntityState from,string definition)=>
            world.Issue(new GameCommand{kind=CommandKind.Train,item=definition,actors=new[]{from.id}});

        static CommandResult Engage(World world,params int[] hulls)=>
            world.Issue(new GameCommand{kind=CommandKind.FullSteam,actors=hulls});

        static EntityState Dock(World world)=>world.Spawn("dock",0,new Vector2(55,28));

        [Test]
        public void FederalHarborTrainsSteamersAtThreeAndIroncladsAtFour()
        {
            var world=FederalOpening();
            var dock=Dock(world);
            StringAssert.Contains("age 3",Train(world,dock,World.AmericanSteamer).reason);
            world.Players[0].age=3;
            StringAssert.Contains("age 4",Train(world,dock,World.AmericanIronclad).reason);
            Assert.IsFalse(Train(world,dock,World.TexasSteamer).accepted);
            Accept(Train(world,dock,World.AmericanSteamer));
            Assert.AreEqual(new Cost(0,250,650),dock.queue.Single().paid);
            world=Reload(world);
            world.Tick(world.Rules.Entity(World.AmericanSteamer).time+.1f);
            var ship=world.Entities.Single(e=>e.Alive&&e.def.id==World.AmericanSteamer);
            Assert.IsTrue(world.IsWater(ship.position));
            Assert.AreEqual(24,ship.def.transportCapacity);
            var shore=new Vector2(61.8f,34);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{ship.id},point=shore}));
            for(int i=0;i<100&&ship.orders.Count>0;i++)world.Tick(.1f);
            Assert.AreEqual(0,ship.orders.Count,"Steamer reached the open bank beyond the quay");
            Assert.IsTrue(world.FindSpawnPositions(ship,1,world.Rules.Entity(World.AmericanRegular),out _),
                "Dry recruitment point beside "+ship.position);
            Assert.IsFalse(Train(world,ship,World.TexasRegular).accepted);
            Assert.IsFalse(Train(world,ship,"pike").accepted);
            Accept(Train(world,ship,World.AmericanRegular));
            Assert.IsFalse(Engage(world,ship.id).accepted);
            world=Reload(world);
            world.Tick(world.Rules.Entity(World.AmericanRegular).time+.1f);
            var recruit=world.Entities.Single(e=>e.Alive&&e.def.id==World.AmericanRegular);
            Assert.IsFalse(world.IsWater(recruit.position));
            world.Players[0].age=4;
            dock=world.Get(dock.id);
            Accept(Train(world,dock,World.AmericanIronclad));
            Assert.AreEqual(new Cost(0,500,600),dock.queue.Single().paid);
        }

        [Test]
        public void MississippiShipmentUpgradesCurrentAndFutureFederalSteamersAndKeepsHealthRatio()
        {
            var world=FederalOpening();
            var owner=world.Players[0];
            owner.deck.Clear();
            owner.deck.Add(World.MississippiSteamersCard);
            var steamer=world.Spawn(World.AmericanSteamer,0,new Vector2(64,31));
            var gunboat=world.Spawn("gunboat",0,new Vector2(64,45));
            steamer.hp=world.MaxHp(steamer)*.4f;
            float gunboatHp=world.MaxHp(gunboat);
            float gunboatRange=world.RangedRange(gunboat);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.MississippiSteamersCard}).accepted);
            owner.age=3;
            Deliver(world,World.MississippiSteamersCard);
            world=Reload(world);
            steamer=world.Get(steamer.id);
            gunboat=world.Get(gunboat.id);
            Assert.AreEqual(steamer.def.hp*1.35f,world.MaxHp(steamer),.001f);
            Assert.AreEqual(world.MaxHp(steamer)*.4f,steamer.hp,.001f);
            Assert.AreEqual(steamer.def.range+2,world.RangedRange(steamer),.001f);
            Assert.AreEqual(steamer.def.vision+2,world.VisionRange(steamer),.001f);
            Assert.AreEqual(gunboatHp,world.MaxHp(gunboat),.001f);
            Assert.AreEqual(gunboatRange,world.RangedRange(gunboat),.001f);
            var fresh=world.Spawn(World.AmericanSteamer,0,new Vector2(64,56));
            Assert.AreEqual(world.MaxHp(steamer),fresh.hp,.001f);
            var target=world.Spawn("fishing_boat",1,new Vector2(64,64));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{fresh.id},target=target.id}));
            for(int i=0;i<20&&!world.Projectiles.Any(p=>p.source==fresh.id);i++)world.Tick(.1f);
            var shot=world.Projectiles.Single(p=>p.source==fresh.id);
            Assert.AreEqual(fresh.def.damage*1.35f,shot.baseDamage,.001f);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FullSteamKeepsTheExistingCourseAndPersistsAcrossReload(bool texas)
        {
            var world=texas?Revolt(Opening(map:MapTopology.River)):FederalOpening();
            world.Players[0].age=4;
            var ship=world.Spawn(texas?World.TexasSteamer:World.AmericanSteamer,0,new Vector2(64,23));
            var enemy=world.Spawn("gunboat",1,new Vector2(64,79));
            var goal=new Vector2(64,62);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{ship.id},point=goal}));
            float baseSpeed=world.Speed(ship);
            Accept(Engage(world,ship.id,ship.id,enemy.id));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="FullSteam"));
            Assert.AreEqual(baseSpeed*1.4f,world.Speed(ship),.001f);
            Assert.AreEqual(goal,ship.orders.Peek().point);
            for(int i=0;i<20;i++)world.Tick(.1f);

            float oldTimer=ship.fullSteamReadyAt;
            world=Reload(world);
            ship=world.Get(ship.id);
            Assert.AreEqual(oldTimer,ship.fullSteamReadyAt);
            Assert.IsTrue(World.FullSteamActive(ship,world.Time));
            Assert.Greater(ship.position.y,23+2*baseSpeed);
            Assert.AreEqual(goal,ship.orders.Peek().point);
            Assert.IsFalse(Engage(world,ship.id).accepted);
            world.Tick(World.FullSteamDuration);
            Assert.IsFalse(World.FullSteamActive(ship,world.Time));
            Assert.AreEqual(baseSpeed,world.Speed(ship),.001f);
            Assert.IsFalse(Engage(world,ship.id).accepted);
            world.Tick(World.FullSteamCooldown);
            Accept(Engage(world,ship.id));
            world.Remove(ship);
            Assert.AreEqual(0,ship.fullSteamReadyAt);
            Assert.DoesNotThrow(()=>Reload(world));
        }

        [Test]
        public void FederalPairReservesBothHullTypesAndIroncladCanBombardAfterArrival()
        {
            var world=FederalOpening();
            var owner=world.Players[0];
            owner.deck.Clear();
            owner.deck.Add(World.AmericanDualFleetCard);
            owner.age=4;
            var dock=Dock(world);
            Accept(Train(world,dock,World.AmericanSteamer));
            Accept(Train(world,dock,World.AmericanSteamer));
            int tokens=owner.shipmentTokens;
            var funds=owner.resources;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.AmericanDualFleetCard}));
            Assert.AreEqual(tokens-1,owner.shipmentTokens);
            Assert.AreEqual(funds,owner.resources);
            Assert.AreEqual(10,world.ShipmentPopulation(0,world.Rules.Card(World.AmericanDualFleetCard)));
            StringAssert.Contains("limit",Train(world,dock,World.AmericanSteamer).reason);
            StringAssert.Contains("limit",Train(world,dock,World.AmericanIronclad).reason);
            world=Reload(world);
            world.Tick(world.Rules.Card(World.AmericanDualFleetCard).travel+.1f);
            var ironclad=world.Entities.Single(e=>e.Alive&&e.def.id==World.AmericanIronclad);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.def.id==World.AmericanSteamer));
            var tower=world.Spawn("tower",1,new Vector2(86,28));
            world.Fog.Reveal(0,tower.position,8);
            Accept(world.Issue(new GameCommand{kind=CommandKind.IroncladBombardment,actors=new[]{ironclad.id},target=tower.id}));
            world=Reload(world);
            world.Tick(2.1f);
            tower=world.Get(tower.id);
            Assert.AreEqual(world.MaxHp(tower)-400,tower.hp,.01f);
        }

        [Test]
        public void PreviousRulesThatAlreadyContainTexasSteamersCanLoadTheNewFederalFleet()
        {
            var next=Catalog.Load();
            var prior=SnapshotCodec.Clone(next);
            RemoveAmericanFleet(prior);
            var world=FederalOpening(prior);
            world=World.Restore(next,SnapshotCodec.Clone(world.CaptureState()));
            world.Players[0].age=3;
            var dock=Dock(world);
            Accept(Train(world,dock,World.AmericanSteamer));
        }
    }
}
