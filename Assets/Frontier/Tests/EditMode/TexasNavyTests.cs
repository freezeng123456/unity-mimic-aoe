using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class TexasNavyTests
    {
        internal static void RemoveNavyCards(RuleCatalog rules)
        {
            TexasSteamerTests.RemoveSteamer(rules);
            rules.cards=rules.cards.Where(card=>card.id is not (World.TexasNavyCard or World.TexasIroncladCard)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id is not (World.TexasNavyPermit or World.TexasImperialFrigates or World.TexasImperialIronclads)).ToArray();
            rules.entities=rules.entities.Where(unit=>unit.id!=World.TexasIronclad).ToArray();
            var route=rules.revolutions.Single(revolt=>revolt.id==World.TexasRevolt);
            route.cards=route.cards.Where(id=>id is not (World.TexasNavyCard or World.TexasIroncladCard)).ToArray();
        }

        internal static World Revolt(World world)
        {
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasNavyCard}).accepted);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{Town(world).id}}));
            world.Tick(15.1f);
            return world;
        }
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static CommandResult Train(World world,int dock)=>
            world.Issue(new GameCommand{kind=CommandKind.Train,item=World.TexasIronclad,actors=new[]{dock}});
        static CommandResult Research(World world,int dock,string tech)=>
            world.Issue(new GameCommand{kind=CommandKind.Research,item=tech,actors=new[]{dock}});
        static CommandResult Ship(World world)=>world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasIroncladCard});
        static CommandResult Bombard(World world,int ship,int target)=>world.Issue(new GameCommand{
            kind=CommandKind.IroncladBombardment,actors=new[]{ship},target=target});

        static void Until(World world,Func<bool> done,int ticks)
        {
            for(int i=0;i<ticks&&!done();i++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition not reached at "+world.Time);
        }

        [Test]
        public void DockOrdersAndRepeatableShipmentsReserveTheSameIroncladSlot()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            Assert.IsFalse(Ship(world).accepted);
            var dock=world.Spawn("dock",0,new Vector2(55,28));
            Accept(Train(world,dock.id));
            Assert.AreEqual(new Cost(0,500,600),dock.queue.Single().paid);
            StringAssert.Contains("limit",Ship(world).reason);
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{dock.id}}));
            Accept(Ship(world));
            StringAssert.Contains("limit",Train(world,dock.id).reason);
            StringAssert.Contains("limit",Ship(world).reason);
            world=Reload(world);
            world.Tick(world.Rules.Card(World.TexasIroncladCard).travel+.1f);
            var ship=world.Entities.Single(e=>e.Alive&&e.def.id==World.TexasIronclad);
            Assert.IsTrue(world.IsWater(ship.position));
            Assert.IsTrue(world.WaterNavigation.IsWalkable(ship.position,ship.def.radius));
            Assert.AreEqual(36,ship.def.transportCapacity);
            StringAssert.Contains("limit",Train(world,dock.id).reason);
            Assert.IsFalse(Ship(world).accepted);
            world.ApplyDamage(ship,10000,DamageKind.Siege,1);
            Accept(Ship(world));
            world=Reload(world);
            Assert.AreEqual(World.TexasIroncladCard,world.Players[0].shipments.Single().card);
        }

        [Test]
        public void NavyOpensTwoFreeDockResearchOrdersThatUpgradeCurrentAndFutureShips()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            var first=world.Spawn("dock",0,new Vector2(55,28));
            var second=world.Spawn("dock",0,new Vector2(55,44));
            var frigate=world.Spawn("frigate",0,new Vector2(65,31));
            var ironclad=world.Spawn(World.TexasIronclad,0,new Vector2(65,42));
            var gunboat=world.Spawn("gunboat",0,new Vector2(64,57));
            StringAssert.Contains("Requires",Research(world,first.id,World.TexasImperialFrigates).reason);
            Deliver(world,World.TexasNavyCard);
            Assert.AreEqual(1200,world.MaxHp(frigate));
            Assert.AreEqual(1450,world.MaxHp(ironclad));

            var funds=world.Players[0].resources;
            Accept(Research(world,first.id,World.TexasImperialFrigates));
            Assert.IsFalse(Research(world,second.id,World.TexasImperialFrigates).accepted);
            Accept(Research(world,second.id,World.TexasImperialIronclads));
            Assert.AreEqual(default(Cost),first.queue.Single().paid);
            Assert.AreEqual(default(Cost),second.queue.Single().paid);
            Assert.AreEqual(funds,world.Players[0].resources);
            frigate.hp=world.MaxHp(frigate)*.6f;
            ironclad.hp=world.MaxHp(ironclad)*.7f;
            world.Tick(20);
            world=Reload(world);
            world.Tick(40.1f);
            frigate=world.Get(frigate.id);
            ironclad=world.Get(ironclad.id);
            Assert.AreEqual(1800,world.MaxHp(frigate),.001f);
            Assert.AreEqual(2175,world.MaxHp(ironclad),.001f);
            Assert.AreEqual(.6f,frigate.hp/world.MaxHp(frigate),.001f);
            Assert.AreEqual(.7f,ironclad.hp/world.MaxHp(ironclad),.001f);
            Assert.AreEqual(78,world.Attack(frigate),.001f);
            Assert.AreEqual(102,world.Attack(ironclad),.001f);
            Assert.AreEqual(450,world.MaxHp(world.Get(gunboat.id)));
            var later=world.Spawn("frigate",0,new Vector2(65,63));
            Assert.AreEqual(world.MaxHp(frigate),later.hp,.001f);
        }

        [Test]
        public void BombardmentHitsASpecifiedCoastalBuildingBeyondOrdinaryRangeAndRestoresInFlight()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            var ship=world.Spawn(World.TexasIronclad,0,new Vector2(64,28));
            var tower=world.Spawn("tower",1,new Vector2(89,34));
            var other=world.Spawn("pike",1,tower.position+new Vector2(1,1));
            var friendly=world.Spawn(World.TexasVolunteer,0,tower.position+new Vector2(-1.1f,1.3f));
            var far=world.Spawn("tower",1,new Vector2(108,34));
            other.hold=friendly.hold=ship.hold=true;
            other.attackReadyAt=friendly.attackReadyAt=1000;
            world.Fog.Reveal(0,tower.position,24);
            Assert.Greater(Vector2.Distance(ship.position,tower.position)-4,world.RangedRange(ship,tower));
            StringAssert.Contains("beyond",Bombard(world,ship.id,far.id).reason);
            Assert.IsFalse(Bombard(world,ship.id,other.id).accepted);
            float hp=tower.hp,otherHp=other.hp;
            float friendHp=friendly.hp;
            Accept(Bombard(world,ship.id,tower.id));
            Assert.IsTrue(world.Projectiles.Single().ironcladBombard);
            float readyAt=ship.ironcladBombardReadyAt;
            StringAssert.Contains("recharging",Bombard(world,ship.id,tower.id).reason);
            world=Reload(world);
            Until(world,()=>world.Events.Any(e=>e.kind=="Impact"&&e.entity==ship.id&&e.target==tower.id),30);
            Assert.AreEqual(hp-400,world.Get(tower.id).hp,.001f);
            Assert.AreEqual(otherHp-80,world.Get(other.id).hp,.001f);
            Assert.AreEqual(friendHp,world.Get(friendly.id).hp,.001f);
            Assert.AreEqual(readyAt,world.Get(ship.id).ironcladBombardReadyAt,.001f);
            Assert.AreEqual(ship.position,world.Get(ship.id).position);
        }

        [Test]
        public void IroncladCarriesAndLandsTheSameInfantry()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            var ship=world.Spawn(World.TexasIronclad,0,new Vector2(64,28));
            float radius=world.Rules.Entity(World.TexasRegular).radius;
            Assert.IsTrue(world.TryTransportShore(ship,new Vector2(55,28),radius,out Vector2 shore,out _));
            var unit=world.Spawn(World.TexasRegular,0,world.Navigation.NearestWalkable(shore+Vector2.left*4,radius));
            world.Fog.Reveal(0,ship.position,30);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Embark,actors=new[]{unit.id},target=ship.id,point=shore}));
            Until(world,()=>unit.garrisonedIn==ship.id,420);
            world=Reload(world);
            Assert.IsTrue(world.TryTransportShore(world.Get(ship.id),new Vector2(73,28),radius,out Vector2 otherShore,out _));
            world.Fog.Reveal(0,otherShore,22);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Disembark,actors=new[]{ship.id},point=otherShore}));
            Until(world,()=>world.Get(unit.id).garrisonedIn==0,480);
            Assert.IsFalse(world.IsWater(world.Get(unit.id).position));
            Assert.AreEqual(world.Layout.LandRegion(otherShore),world.Layout.LandRegion(world.Get(unit.id).position));
            Assert.IsTrue(world.IsWater(world.Get(ship.id).position));
        }

        [Test]
        public void Candidate298WaterSaveGainsTheNavyCharterAndIroncladRoute()
        {
            var rules=Catalog.Load();
            var previous=SnapshotCodec.Clone(rules);
            RemoveNavyCards(previous);
            var world=Revolt(Opening(map:MapTopology.River,rules:previous));
            world.Spawn("dock",0,new Vector2(55,28));
            world=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            Deliver(world,World.TexasNavyCard);
            Deliver(world,World.TexasIroncladCard);
            Assert.IsTrue(world.HasTexasNavy(0));
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.def.id==World.TexasIronclad));
            var land=Revolt(Opening());
            StringAssert.Contains("water map",land.ShipmentReason(0,World.TexasNavyCard));
        }
    }
}
