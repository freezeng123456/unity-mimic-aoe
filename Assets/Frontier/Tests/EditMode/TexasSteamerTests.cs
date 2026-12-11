using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;
using static Frontier.Tests.TexasNavyTests;

namespace Frontier.Tests
{
    public sealed class TexasSteamerTests
    {
        internal static void RemoveSteamer(RuleCatalog rules)
        {
            FederalSteamFleetTests.RemoveAmericanFleet(rules);
            rules.entities=rules.entities.Where(unit=>unit.id!=World.TexasSteamer).ToArray();
            rules.cards=rules.cards.Where(card=>card.id!=World.TexasDualFleetCard).ToArray();
            var texas=rules.revolutions.Single(route=>route.id==World.TexasRevolt);
            texas.cards=texas.cards.Where(id=>id!=World.TexasDualFleetCard).ToArray();
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static EntityState Dock(World world)=>world.Spawn("dock",0,new Vector2(55,28));

        static CommandResult Ship(World world,string card=World.TexasDualFleetCard)=>
            world.Issue(new GameCommand{kind=CommandKind.Ship,item=card});

        static CommandResult Train(World world,EntityState from,string unit)=>
            world.Issue(new GameCommand{kind=CommandKind.Train,item=unit,actors=new[]{from.id}});

        static void Until(World world,Func<bool> done,int ticks)
        {
            for(int i=0;i<ticks&&!done();i++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition not reached at "+world.Time);
        }

        [Test]
        public void PairUsesOneTokenAndWaitsForBothBerthsThroughSaveAndReload()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            Assert.IsFalse(Ship(world).accepted);
            var dock=Dock(world);
            var player=world.Players[0];
            var hull=world.Rules.Entity(World.TexasIronclad);
            var reserve=player.resources;
            int tokens=player.shipmentTokens;
            Accept(Ship(world));
            Assert.AreEqual(tokens-1,player.shipmentTokens);
            Assert.AreEqual(reserve,player.resources);
            Assert.AreEqual(10,world.ShipmentPopulation(0,world.Rules.Card(World.TexasDualFleetCard)));
            while(world.FindSpawnPositions(dock,2,hull,out var berths))
                world.Spawn("fishing_boat",1,berths[1]);
            Assert.IsTrue(world.FindSpawnPositions(dock,1,hull,out _));
            world.Tick(world.Rules.Card(World.TexasDualFleetCard).travel+.1f);
            Assert.AreEqual("Two clear harbor berths needed",player.shipments.Single().waiting);
            Assert.IsFalse(world.Entities.Any(e=>e.def.id is World.TexasIronclad or World.TexasSteamer));

            world=Reload(world);
            var backup=world.Spawn("dock",0,new Vector2(55,64));
            world.Tick(.2f);
            var ironclad=world.Entities.Single(e=>e.Alive&&e.def.id==World.TexasIronclad);
            var steamer=world.Entities.Single(e=>e.Alive&&e.def.id==World.TexasSteamer);
            Assert.IsTrue(world.WaterNavigation.IsWalkable(ironclad.position,ironclad.def.radius));
            Assert.IsTrue(world.WaterNavigation.IsWalkable(steamer.position,steamer.def.radius));
            Assert.AreEqual(0,world.Players[0].shipments.Count);
            var arrival=world.Events.Single(e=>e.kind=="ShipmentArrived");
            Assert.AreEqual(backup.id,arrival.entity);
            Assert.AreEqual(2,arrival.amount);
            world.Remove(ironclad);
            StringAssert.Contains("Already sent",Ship(world).reason);
        }

        [Test]
        public void PairReservesBothKindsOfHullAgainstOtherShipmentsAndDockQueues()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            var dock=Dock(world);
            var other=world.Spawn("dock",0,new Vector2(55,44));
            Accept(Ship(world,World.TexasIroncladCard));
            StringAssert.Contains("limit",Ship(world).reason);
            world.Tick(world.Rules.Card(World.TexasIroncladCard).travel+.1f);
            var lone=world.Entities.Single(e=>e.def.id==World.TexasIronclad);
            world.Remove(lone);

            for(int i=0;i<3;i++)Accept(Train(world,dock,World.TexasSteamer));
            StringAssert.Contains("limit",Ship(world).reason);
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{dock.id},index=2}));
            Accept(Ship(world));
            StringAssert.Contains("limit",Train(world,other,World.TexasSteamer).reason);
            StringAssert.Contains("limit",Train(world,other,World.TexasIronclad).reason);
            world=Reload(world);
            Assert.AreEqual(2,world.Get(dock.id).queue.Count);
            Assert.AreEqual(new Cost(0,250,650),world.Get(dock.id).queue[0].paid);
            Assert.AreEqual(World.TexasDualFleetCard,world.Players[0].shipments.Single().card);
        }

        [Test]
        public void SteamerFishesAndPaysForTexasInfantryThatAppearsOnDryShore()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            var steamer=world.Spawn(World.TexasSteamer,0,new Vector2(61.8f,29));
            var fish=world.Spawn("fish",-1,new Vector2(65,29));
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.CanGather(steamer,fish));
            float food=world.Players[0].resources.food;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{steamer.id},target=fish.id}));
            Until(world,()=>world.Players[0].resources.food>food,150);
            Assert.IsFalse(Train(world,steamer,World.TexasRegular).accepted,"Stop fishing before recruitment");
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Stop,actors=new[]{steamer.id}}));
            Assert.IsFalse(Train(world,steamer,World.TexasIronclad).accepted);

            steamer.position=new Vector2(61.8f,29);
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.FindSpawnPositions(steamer,1,world.Rules.Entity(World.TexasRegular),out _));
            Accept(Train(world,steamer,World.TexasRegular));
            Assert.AreEqual(world.Rules.Entity(World.TexasRegular).cost,steamer.queue.Single().paid);
            Assert.IsFalse(world.CanGather(steamer,fish),"Recruitment anchors the ship");
            world=Reload(world);
            world.Tick(world.Rules.Entity(World.TexasRegular).time+.1f);
            var recruit=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.TexasRegular);
            Assert.IsFalse(world.IsWater(recruit.position));
            Assert.Less(Vector2.Distance(recruit.position,steamer.position),12);
        }

        [Test]
        public void SteamerPaysForAndBuildsADockOnTheOppositeBankWithoutLeavingWater()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            var ship=world.Spawn(World.TexasSteamer,0,new Vector2(64,23));
            var point=new Vector2(73,28);
            world.Fog.Reveal(0,point,20);
            var bank=world.BuildPoint(0,"dock",point);
            Assert.AreEqual("",world.CanBuild(0,"dock",bank));
            Assert.IsTrue(world.CanConstruct(ship,"dock"));
            Assert.IsFalse(world.CanConstruct(ship,World.FishTrap));
            var before=world.Players[0].resources;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,item="dock",actors=new[]{ship.id},point=point}));
            var dock=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="dock");
            Assert.AreEqual(world.EntityCost(0,dock.def).wood,before.wood-world.Players[0].resources.wood,.001f);
            Assert.IsFalse(dock.Complete);
            world=Reload(world);
            ship=world.Get(ship.id);
            dock=world.Get(dock.id);
            Until(world,()=>{Assert.IsTrue(world.IsWater(ship.position));return dock.Complete;},1100);
            Assert.AreEqual("",world.ProductionReason(0,dock,World.TexasSteamer));
        }

        [Test]
        public void SaveMadeWithIroncladsBeforeSteamersCanStillUseTheNewCard()
        {
            var rules=Catalog.Load();
            var prior=SnapshotCodec.Clone(rules);
            RemoveSteamer(prior);
            var world=Revolt(Opening(map:MapTopology.River,rules:prior));
            Dock(world);
            world=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            Deliver(world,World.TexasDualFleetCard);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.def.id==World.TexasSteamer));
        }
    }
}
