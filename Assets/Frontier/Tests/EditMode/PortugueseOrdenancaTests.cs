using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PortugueseOrdenancaTests
    {
        [Test]
        public void CommerceCrossbowsUseTheBarracksAndThreeCivilizationsStayDistinct()
        {
            var world=Opening();
            var player=world.Players[0];
            player.age=2;
            var barracks=Barracks(world);
            player.resources=new Cost(40,40,0);
            Assert.IsFalse(Train(world,barracks,World.PortugueseOrdinanceRifleman).accepted);
            Assert.IsFalse(Train(world,barracks,World.SpanishCrossbowman).accepted);
            Assert.IsFalse(Train(world,barracks,"consulate_besteiro").accepted);
            Accept(Train(world,barracks,World.PortugueseCrossbowman));
            Assert.AreEqual(new Cost(40,40,0),barracks.queue.Single().paid);
            Assert.AreEqual(1,barracks.queue.Single().population);
            Assert.AreEqual(27,barracks.queue.Single().duration);
            Advance(world,()=>Count(world,World.PortugueseCrossbowman)==1,28);
            Assert.IsFalse(world.HasPortugueseOrdenanca(0));
        }

        [Test]
        public void PaidReformModernizesTheSameUnitsOrdersQueuesAndCargo()
        {
            var world=Opening();
            var player=world.Players[0];
            player.age=3;
            var church=Church(world);
            var barracks=Barracks(world);
            var home=world.OpeningTownPosition(0);
            var archer=world.Spawn(World.PortugueseCrossbowman,0,home+new Vector2(-5,5));
            var pike=world.Spawn("pike",0,home+new Vector2(5,5));
            Assert.IsFalse(Research(world,church,World.PortugueseOrdenanca).accepted);
            Ship(world,World.PortugueseTordesillasCard);
            world.Tick(36);
            Assert.IsTrue(world.HasPortugueseTordesillas(0));
            Assert.IsFalse(Research(world,church,World.PortugueseOrdenanca).accepted);
            player.age=4;
            archer.hp=50;
            var rally=home+new Vector2(-10,5);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Patrol,player=0,
                actors=new[]{archer.id},point=rally}));
            Accept(Train(world,barracks,World.PortugueseCrossbowman));
            int incoming=barracks.queue.Single().population;
            Ship(world,World.PortugueseCrossbowShipment);
            Accept(Research(world,church,World.PortugueseOrdenanca));
            Assert.AreEqual(new Cost(2000,0,0),church.queue.Single().paid);
            Assert.AreEqual(15,church.queue.Single().duration);
            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.entities.Single(e=>e.state.id==church.id).queue.Single().paid=new Cost();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));
            world=Reload(world);
            player=world.Players[0];
            barracks=world.Get(barracks.id);archer=world.Get(archer.id);pike=world.Get(pike.id);
            Advance(world,()=>world.HasPortugueseOrdenanca(0),16);
            Assert.AreEqual(World.PortugueseOrdinanceRifleman,archer.def.id);
            Assert.AreEqual(80,archer.hp,.001f);
            Assert.AreEqual(160,world.MaxHp(archer),.001f);
            Assert.AreEqual(270,world.MaxHp(pike),.001f);
            Assert.That(archer.orders.Any(order=>order.kind==OrderKind.Patrol&&order.point==rally));
            Assert.AreEqual(World.PortugueseCrossbowman,barracks.queue.Single().item);
            Assert.AreEqual(incoming,barracks.queue.Single().population);
            Assert.AreEqual(new Cost(40,40,0),barracks.queue.Single().paid);
            Assert.IsFalse(Train(world,barracks,World.PortugueseCrossbowman).accepted);
            Assert.AreEqual(18.9,world.TrainingSeconds(0,archer.def,archer.def.time),.001);
            Assert.AreEqual(15.4,world.TrainingSeconds(0,pike.def,pike.def.time),.001);
            Assert.AreEqual("8 Ordinance Riflemen",world.ShipmentName(0,world.Rules.Card(World.PortugueseCrossbowShipment)));
            Assert.AreEqual(8,world.ShipmentPopulation(0,world.Rules.Card(World.PortugueseCrossbowShipment)));
            world=Reload(world);
            Advance(world,()=>Count(world,World.PortugueseOrdinanceRifleman)==10,35);
            Assert.AreEqual(0,Count(world,World.PortugueseCrossbowman));
            Assert.AreEqual(160,world.Entities.Where(e=>e.def.id==World.PortugueseOrdinanceRifleman).Max(e=>e.hp),.001f);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="UnitTrained"&&e.message==World.PortugueseOrdinanceRifleman));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="ShipmentArrived"&&e.message=="8 Ordinance Riflemen arrived"));
            TestContext.WriteLine("ORDENANCA_CONVERT live=1 carried_hp=80/160 queue=1 shipment=8 price=40f40w pike=15.4s rifle=18.9s");
        }

        [Test]
        public void ReformRefundsOverlappingPaidResearchAndDoesNotRepeat()
        {
            var world=Opening();
            world.Players[0].age=4;
            var church=Church(world);
            var barracks=Barracks(world);
            Ship(world,World.PortugueseTordesillasCard);
            world.Tick(36);
            Accept(Research(world,barracks,World.PortugueseCrossbowVeteran));
            Accept(Research(world,church,World.PortugueseOrdenanca));
            Advance(world,()=>world.HasPortugueseOrdenanca(0),16);
            Assert.AreEqual(new Cost(0,200,200),world.Players[0].refunded);
            Assert.IsEmpty(barracks.queue);
            Assert.IsFalse(Research(world,church,World.PortugueseOrdenanca).accepted);
            Assert.IsFalse(Research(world,barracks,World.PortugueseCrossbowGuard).accepted);
            world.Players[0].age=5;
            Accept(Research(world,barracks,World.PortugueseCrossbowImperial));
            Advance(world,()=>barracks.queue.Count==0,71);
            Assert.AreEqual(210,world.Spawn(World.PortugueseOrdinanceRifleman,0,new Vector2(46,35)).hp,.001f);
            var noTreaty=SnapshotCodec.Clone(world.CaptureState());
            noTreaty.players[0].sentCards=Array.Empty<string>();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,noTreaty));
            TestContext.WriteLine("ORDENANCA_REFUND wood=200 coin=200 imperial_hp=210");
        }

        [Test]
        public void ReformedRiflesDealDoubleDamageToHeavyInfantryInActualCombat()
        {
            float before=FirstHit(false,"musketeer");
            float after=FirstHit(true,"musketeer");
            float cavalry=FirstHit(true,"hussar");
            Assert.AreEqual(20,before,.001f);
            Assert.AreEqual(51.2,after,.001f);
            Assert.AreEqual(15.36,cavalry,.001f);
            TestContext.WriteLine($"ORDENANCA_DAMAGE crossbow={before:F2} rifle={after:F2} heavy_cavalry={cavalry:F2}");
        }

        [Test]
        public void TechnologyDeckAndAiCanUseReformAndEarlierCatalogSavesLoad()
        {
            var world=Opening(maxAge:4);
            Accept(world.ConfigureMapObjective("treaty_10"));
            var player=world.Players[0];
            player.age=4;
            var home=world.OpeningTownPosition(0);
            player.deck.Clear();
            player.deck.AddRange(DeckLibrary.Preset(world.Rules,World.Portuguese,"military"));
            CollectionAssert.Contains(player.deck,World.PortugueseTordesillasCard);
            CollectionAssert.Contains(DeckLibrary.Preset(world.Rules,World.Portuguese,"technology"),World.PortugueseTordesillasCard);
            world.AwardXp(0,world.ShipmentXpThreshold(0)*6,0,"Reform strategy fixture");
            for(int i=0;i<12;i++)world.Spawn("villager",0,home+new Vector2(i-6,-6));
            for(int i=0;i<5;i++)world.Spawn(World.PortugueseCrossbowman,0,home+new Vector2(i-3,6));
            world.Spawn("house",0,home+new Vector2(-8,-9));
            Barracks(world);
            var simulation=new MatchSimulation(world,0);
            for(int i=0;i<1800&&!world.HasPortugueseOrdenanca(0)&&!world.IsMatchEnded;i++)simulation.Step();
            Assert.IsTrue(world.HasPortugueseOrdenanca(0),
                $"At {world.Time:F1}s treaty={world.HasPortugueseTordesillas(0)} churches={world.Entities.Count(e=>e.owner==0&&e.def.id=="church")}");
            var result=world.Events.Single(e=>e.kind=="PortugueseOrdenancaConverted");
            Assert.GreaterOrEqual(result.amount,5);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Payment"&&e.player==0&&e.message.Contains("Ordenança")));
            var old=Opening(CatalogBeforeOrdenanca(Catalog.Load()));
            var restored=World.Restore(Catalog.Load(),SnapshotCodec.Clone(old.CaptureState()));
            CollectionAssert.AreEqual(old.Players[0].deck,restored.Players[0].deck);
            TestContext.WriteLine($"ORDENANCA_AI completed={result.time:F1}s converted={result.amount:0}");
        }

        internal static RuleCatalog CatalogBeforeOrdenanca(RuleCatalog rules)
        {
            var old=PortugueseGalleonTests.CatalogBeforeGalleon(rules);
            old.entities=old.entities.Where(e=>e.id is not (World.PortugueseCrossbowman or World.PortugueseOrdinanceRifleman)).ToArray();
            old.techs=old.techs.Where(t=>t.id is not (World.PortugueseTordesillas or World.PortugueseOrdenanca or World.PortugueseCrossbowVeteran or World.PortugueseCrossbowGuard or World.PortugueseCrossbowImperial)).ToArray();
            old.cards=old.cards.Where(c=>c.id is not (World.PortugueseTordesillasCard or World.PortugueseCrossbowShipment)).ToArray();
            return old;
        }

        private static float FirstHit(bool reformed,string targetId)
        {
            var world=Opening();
            var archer=world.Spawn(World.PortugueseCrossbowman,0,new Vector2(53,42));
            if(reformed)
            {
                Ship(world,World.PortugueseTordesillasCard);
                world.Tick(36);
                Accept(Research(world,Church(world),World.PortugueseOrdenanca));
                world.Tick(16);
            }
            var target=world.Spawn(targetId,1,new Vector2(64,42));
            target.hold=true;target.attackReadyAt=1000;
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,player=0,actors=new[]{archer.id},target=target.id}));
            bool Hit(SimEvent ev)=>ev.kind=="Damage"&&ev.entity==archer.id&&ev.target==target.id;
            Advance(world,()=>world.Events.Any(Hit),5);
            return world.Events.First(Hit).amount;
        }

        private static World Opening(RuleCatalog rules=null,int maxAge=5)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Portuguese,"france",maxAge,MapTopology.Frontier);
            world.Players[0].age=4;
            world.Players[0].resources=new Cost(6500,3500,3500);
            return world;
        }

        private static EntityState Church(World world)=>world.Spawn("church",0,world.OpeningTownPosition(0)+new Vector2(7,-6));
        private static EntityState Barracks(World world)=>world.Spawn("barracks",0,world.OpeningTownPosition(0)+new Vector2(-7,-6));
        private static World Reload(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        private static int Count(World world,string id)=>world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==id);
        private static CommandResult Train(World world,EntityState barracks,string id)
            =>world.Issue(new GameCommand{kind=CommandKind.Train,player=0,actors=new[]{barracks.id},item=id,count=1});
        private static CommandResult Research(World world,EntityState producer,string id)
            =>world.Issue(new GameCommand{kind=CommandKind.Research,player=0,actors=new[]{producer.id},item=id});
        private static void Ship(World world,string card)
        {
            var p=world.Players[0];
            if(p.shipmentTokens==0)world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Portuguese reform fixture");
            if(!p.deck.Contains(card))
            {
                if(p.deck.Count>=world.Rules.deckCapacity)p.deck.RemoveAt(p.deck.Count-1);
                p.deck.Add(card);
            }
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,player=0,item=card}));
        }
        private static void Advance(World world,Func<bool> done,int seconds)
        {
            for(int i=0;i<seconds*10&&!done();i++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition not reached at "+world.Time);
        }
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
