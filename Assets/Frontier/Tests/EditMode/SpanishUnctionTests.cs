using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SpanishUnctionTests
    {
        [Test]
        public void ShipmentActivatesOnlySpanishFieldTroopsAndGarrisonOrLossEndsTheBonus()
        {
            var world=new World(Catalog.Load(),314159,new[]{World.Spanish,"france","coast","ottoman"},new[]{0,1,0,1},5);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var infantry=Near(world,"musketeer",0,town.position+new Vector2(8,2));
            var cavalry=Near(world,"lancer",0,town.position+new Vector2(9,1));
            var gun=Near(world,"cannon",0,town.position+new Vector2(9,4));
            var ally=Near(world,"musketeer",2,town.position+new Vector2(9,-2));
            var missionary=Near(world,"missionary",0,town.position+new Vector2(5,0));
            var second=Near(world,"missionary",0,town.position+new Vector2(7,-2));
            float baseInfantry=world.Attack(infantry),baseCavalry=world.Attack(cavalry);
            float baseGun=world.Attack(gun),baseAlly=world.Attack(ally);
            var card=world.Rules.Card(World.SpanishUnctionCard);
            CollectionAssert.Contains(world.Players[0].deck,card.id);
            Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules,"coast",card));
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Unction fixture");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=card.id}));
            world.Tick(34);
            Assert.AreEqual(0,world.SpanishUnctionSourceCount(infantry));
            world.Tick(2);
            Assert.IsTrue(world.HasSpanishUnction(0));
            Assert.AreEqual(1,world.Players[0].age);
            Assert.AreEqual(2,world.SpanishUnctionSourceCount(infantry));
            Assert.AreEqual(baseInfantry*Mathf.Pow(1.025f,2),world.Attack(infantry),.001f);
            Assert.AreEqual(baseCavalry*Mathf.Pow(1.025f,2),world.Attack(cavalry),.001f);
            Assert.AreEqual(baseGun,world.Attack(gun));
            Assert.AreEqual(baseAlly,world.Attack(ally));
            var distant=Near(world,"musketeer",0,infantry.position+Vector2.right*23);
            Assert.AreEqual(0,world.SpanishUnctionSourceCount(distant));

            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Garrison,
                actors=new[]{missionary.id},target=town.id}));
            Advance(world,()=>missionary.garrisonedIn==town.id,16);
            Assert.AreEqual(1,world.SpanishUnctionSourceCount(infantry));
            var cold=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual(baseInfantry*1.025f,cold.Attack(cold.Get(infantry.id)),.001f);
            cold.Remove(cold.Get(second.id),1);
            Assert.AreEqual(baseInfantry,cold.Attack(cold.Get(infantry.id)),.001f);
        }

        [TestCase("musketeer",6f)]
        [TestCase("rodelero",1.2f)]
        public void RealHitDamageUsesTheLocalStack(string attacker,float range)
        {
            float plain=FirstHit(attacker,range,0);
            float two=FirstHit(attacker,range,2);
            Assert.Greater(plain,0);
            Assert.AreEqual(plain*Mathf.Pow(1.025f,2),two,.02f);
            TestContext.WriteLine($"UNCTION_HIT {attacker} base={plain:F3} withTwo={two:F3}");
        }

        [Test]
        public void MarchingAiRepositionsAMissionaryWithoutTakingTheArmyOutOfItsOwnOrders()
        {
            var world=NewWorld();
            world.Players[0].age=2;
            world.ApplyTechnology(0,World.SpanishUnction);
            world.Players[0].resources=new Cost();
            var home=world.OpeningTownPosition(0);
            var front=home+new Vector2(31,8);
            var contingent=Enumerable.Range(0,6).Select(i=>Near(world,"musketeer",0,front+new Vector2((i%3-1)*2,(i/3)*2))).ToArray();
            var missionary=Near(world,"missionary",0,home+new Vector2(6,8));
            // Keep the controlled corridor free of neutral treasure encounters.
            foreach(var guardian in world.Entities.Where(e=>e.owner<0&&World.Guardian(e)).ToArray())world.Remove(guardian);
            foreach(var soldier in contingent)
                Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{soldier.id}}));
            world.Fog.Tick(world.Entities);
            world.Fog.Reveal(0,Vector2.Lerp(missionary.position,front,.5f),Mathf.CeilToInt(Vector2.Distance(missionary.position,front)*.5f)+10);
            Assert.IsTrue(contingent.All(unit=>world.SpanishUnctionSourceCount(unit)==0));

            var fixture=new MatchSimulation(world,0).CaptureState();
            var army=fixture.controllers.Single().armyPlan;
            army.phase=AiArmyPhase072.March;
            army.initialWaveSize=contingent.Length;
            army.wave=contingent.Select(unit=>unit.id).ToArray();
            army.destination=new Vector2(90,37);
            army.reviewAt=7;
            var simulation=MatchSimulation.Restore(world,fixture);
            simulation.Step();
            Assert.AreEqual(OrderKind.Move,missionary.orders.Peek().kind);
            Assert.IsTrue(contingent.All(unit=>unit.hold&&unit.orders.Count==0));
            var escort=world.Events.SingleOrDefault(e=>e.kind=="AIMissionaryEscort");
            Assert.IsNotNull(escort,$"Expected the field order from {missionary.position} towards {front}, got {missionary.orders.Peek().point}");
            Assert.That(Vector2.Distance(escort.position,front), Is.InRange(4,World.SpanishUnctionRadius));
            var coldWorld=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            var cold=MatchSimulation.Restore(coldWorld,SnapshotCodec.Clone(simulation.CaptureState()));
            for(int i=0;i<68&&!contingent.All(unit=>world.SpanishUnctionSourceCount(unit)>0);i++)
            {
                Assert.IsTrue(simulation.Step());
                Assert.IsTrue(cold.Step());
            }
            Assert.IsTrue(contingent.All(unit=>world.SpanishUnctionSourceCount(unit)>0));
            foreach(var soldier in contingent)
                Assert.AreEqual(world.SpanishUnctionSourceCount(soldier),coldWorld.SpanishUnctionSourceCount(coldWorld.Get(soldier.id)));
            TestContext.WriteLine($"UNCTION_AI_ESCORT arrival={world.Time:F2}s covered={contingent.Count(unit=>world.SpanishUnctionSourceCount(unit)>0)}");
        }

        [Test]
        public void DefaultSpanishAiShipsTheCardAndPaysForMissionariesFromANormalOpening()
        {
            var world=NewWorld();
            var simulation=new MatchSimulation(world,0,1);
            for(int step=0;step<8200&&!world.IsMatchEnded;step++)
            {
                simulation.Step();
                if(world.HasSpanishUnction(0)&&world.Entities.Any(e=>e.owner==0&&world.SpanishUnctionSource(e))&&
                    world.Events.Any(e=>e.kind=="AIMissionaryEscort"&&e.player==0))break;
            }
            var arrival=world.Events.FirstOrDefault(e=>e.kind=="ShipmentArrived"&&e.player==0&&e.message=="Unction arrived");
            var training=world.Events.FirstOrDefault(e=>e.kind=="ProductionQueued"&&e.player==0&&e.message.StartsWith("missionary ×"));
            var escort=world.Events.FirstOrDefault(e=>e.kind=="AIMissionaryEscort"&&e.player==0);
            Assert.IsNotNull(arrival);
            Assert.IsNotNull(training);
            Assert.IsNotNull(escort);
            Assert.That(escort.time,Is.GreaterThan(training.time));
            TestContext.WriteLine($"UNCTION_NATURAL card={arrival.time:F1}s training={training.time:F1}s escort={escort.time:F1}s");
        }

        internal static RuleCatalog CatalogBeforeSpanishUnction(RuleCatalog rules)
        {
            var old=SpanishTrastamaraTests.CatalogBeforeSpanishTrastamara(rules);
            old.techs=old.techs.Where(t=>t.id!=World.SpanishUnction).ToArray();
            old.cards=old.cards.Where(c=>c.id!=World.SpanishUnctionCard).ToArray();
            return old;
        }

        [Test]
        public void EarlierDeckAndUntouchedAttackLoadWithTheCurrentCatalog()
        {
            var oldRules=CatalogBeforeSpanishUnction(Catalog.Load());
            var old=new World(oldRules,314159,World.Spanish,"france",5);
            var unit=Near(old,"musketeer",0,new Vector2(50,40));
            Near(old,"missionary",0,new Vector2(46,42));
            var restored=World.Restore(Catalog.Load(),SnapshotCodec.Clone(old.CaptureState()));
            CollectionAssert.AreEqual(old.Players[0].deck,restored.Players[0].deck);
            Assert.IsFalse(restored.HasSpanishUnction(0));
            Assert.AreEqual(old.Attack(unit),restored.Attack(restored.Get(unit.id)));
        }

        static World NewWorld()=>new World(Catalog.Load(),314159,World.Spanish,"france",5,MapTopology.Frontier);
        static EntityState Near(World world,string id,int owner,Vector2 point)=>
            world.Spawn(id,owner,world.Navigation.NearestWalkable(point,world.Rules.Entity(id).radius));
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Advance(World world,Func<bool> reached,int seconds)
        {
            for(int step=0;step<seconds*10&&!reached();step++)world.Tick(.1f);
            Assert.IsTrue(reached(),"Condition was not reached at "+world.Time);
        }

        static float FirstHit(string attacker,float range,int missionaries)
        {
            var world=NewWorld();
            var point=new Vector2(53,43);
            var soldier=Near(world,attacker,0,point);
            var target=Near(world,"musketeer",1,point+Vector2.right*range);
            target.hold=true;
            target.attackReadyAt=10000;
            world.ApplyTechnology(0,World.SpanishUnction);
            for(int i=0;i<missionaries;i++)
            {
                var supporter=Near(world,"missionary",0,point+new Vector2(-4-i*1.5f,2));
                supporter.hold=true;
                supporter.attackReadyAt=10000;
            }
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0,target));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{soldier.id},target=target.id}));
            Advance(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==soldier.id&&e.target==target.id),12);
            return world.Events.First(e=>e.kind=="Damage"&&e.entity==soldier.id&&e.target==target.id).amount;
        }
    }
}
