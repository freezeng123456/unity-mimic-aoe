using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SpanishReconquistaTests
    {
        [Test]
        public void EnemyArchaicLossesSetCargoAtDispatchAndAMissionTrainsPaidRiders()
        {
            var world=Opening();
            var player=world.Players[0];
            player.age=2;
            var card=world.Rules.Card(World.SpanishReconquistaCard);
            var home=world.OpeningTownPosition(0);
            var enemy=world.Spawn("musketeer",1,new Vector2(90,35));
            var worker=world.Entities.First(unit=>unit.owner==0&&unit.Worker);
            Assert.IsFalse(world.CanConstruct(worker,World.SpanishRecruitmentMission));
            for(int i=0;i<6;i++)world.ApplyDamage(world.Spawn(i%2==0?"pike":"rodelero",0,home+Vector2.up*5),10000,DamageKind.Ranged,1,enemy.id);
            world.Remove(world.Spawn("pike",0,home+Vector2.up*5),0);
            world.Remove(world.Spawn("pike",0,home+Vector2.up*5));
            world.ApplyDamage(world.Spawn("musketeer",0,home+Vector2.up*5),10000,DamageKind.Ranged,1,enemy.id);
            Assert.AreEqual(2,world.ShipmentCargoCount(0,card));
            Ship(world);
            for(int i=0;i<3;i++)world.ApplyDamage(world.Spawn("rodelero",0,home+Vector2.up*5),10000,DamageKind.Ranged,1,enemy.id);
            Assert.AreEqual(2,player.shipments.Single().quotedUnits);
            var snapshot=SnapshotCodec.Clone(world.CaptureState());
            var cold=World.Restore(world.Rules,snapshot);
            snapshot=SnapshotCodec.Clone(world.CaptureState());
            snapshot.players[0].shipments.Single().quotedUnits=3;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,snapshot));
            Advance(cold,()=>cold.HasSpanishReconquista(0),40);
            Assert.AreEqual(2,cold.UnitCountIncludingProduction(0,World.SpanishConquistador));

            var builders=cold.Entities.Where(unit=>unit.owner==0&&unit.Worker&&unit.Alive).ToArray();
            var missionDef=cold.Rules.Entity(World.SpanishRecruitmentMission);
            cold.Players[0].resources=missionDef.cost;
            var site=Enumerable.Range(10,36).SelectMany(x=>Enumerable.Range(14,30).Select(y=>new Vector2(x,y)))
                .OrderBy(p=>(p-builders[0].position).sqrMagnitude).First(p=>cold.CanBuild(0,missionDef.id,p)=="");
            Accept(cold.Issue(new GameCommand{player=0,kind=CommandKind.Build,item=missionDef.id,
                actors=builders.Select(unit=>unit.id).ToArray(),point=site}));
            var mission=cold.Entities.Single(e=>e.def.id==missionDef.id);
            Assert.AreEqual(missionDef.cost,mission.paidConstruction);
            Advance(cold,()=>mission.Complete,60);
            var rider=cold.Rules.Entity(World.SpanishConquistador);
            cold.Players[0].resources=rider.cost;
            Accept(cold.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{mission.id},item=rider.id,count=1}));
            Assert.AreEqual(2,mission.queue.Single().population);
            Assert.AreEqual(rider.cost,mission.queue.Single().paid);
            Advance(cold,()=>cold.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==rider.id)==3,34);
            TestContext.WriteLine($"RECONQUISTA_CARGO losses={cold.Players[0].spanishReconquistaLosses} shipped=2 paid={rider.cost} fielded=3");
        }

        [Test]
        public void ZeroCargoStillUnlocksTheMissionAndThirtyLossesCapTheShipment()
        {
            var empty=Opening();empty.Players[0].age=2;
            Ship(empty);
            Assert.AreEqual(0,empty.Players[0].shipments.Single().quotedUnits);
            Advance(empty,()=>empty.HasSpanishReconquista(0),40);
            Assert.AreEqual(0,empty.UnitCountIncludingProduction(0,World.SpanishConquistador));
            var world=Opening();world.Players[0].age=2;
            for(int i=0;i<34;i++)world.Remove(world.Spawn("pike",0,new Vector2(36,30)),1);
            Ship(world);
            Assert.AreEqual(10,world.Players[0].shipments.Single().quotedUnits);
            var definition=world.Rules.Entity(World.SpanishConquistador);
            Assert.AreEqual(20,world.UnitLimit(0,definition));
        }

        [Test]
        public void RealMountedGunfireCountersCavalry()
        {
            float versusInfantry=FirstHit("musketeer");
            float versusCavalry=FirstHit("hussar");
            Assert.AreEqual(18,versusInfantry,.01f);
            Assert.AreEqual(54,versusCavalry,.01f);
            TestContext.WriteLine($"RECONQUISTA_DAMAGE infantry={versusInfantry:F1} cavalry={versusCavalry:F1}");
        }

        [Test]
        public void StandardAiRespondsToRecentLossesAndPaysToTrainAReplacement()
        {
            var world=Opening(maxAge:2);
            var player=world.Players[0];player.age=2;
            player.resources=new Cost(2400,2400,2400);
            var home=world.OpeningTownPosition(0);
            for(int i=0;i<7;i++)world.Spawn("villager",0,home+new Vector2(i-3,-6));
            for(int i=0;i<6;i++)world.ApplyDamage(world.Spawn("rodelero",0,home+Vector2.right*8),10000,DamageKind.Ranged,1);
            for(int i=0;i<6;i++)world.Spawn("musketeer",0,home+new Vector2(i-3,7));
            world.Spawn("house",0,home+new Vector2(8,-6));
            world.Spawn("barracks",0,home+new Vector2(-8,-6));
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Recovery AI fixture");
            var simulation=new MatchSimulation(world,0);
            for(int step=0;step<3600&&!world.Events.Any(e=>e.player==0&&e.kind=="UnitTrained"&&e.message==World.SpanishConquistador);step++)simulation.Step();
            Assert.IsTrue(world.HasSpanishReconquista(0));
            var cargo=world.Events.First(e=>e.player==0&&e.kind=="ShipmentArrived"&&e.message=="Reconquista arrived");
            var trained=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="UnitTrained"&&e.message==World.SpanishConquistador);
            Assert.AreEqual(2,cargo.amount);
            Assert.IsNotNull(trained,"The AI did not train a paid rider by "+world.Time);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="ProductionQueued"&&e.player==0&&e.message==World.SpanishConquistador+" ×1"));
            TestContext.WriteLine($"RECONQUISTA_AI delivered={cargo.time:F1}s trained={trained.time:F1}s");
        }

        [Test]
        public void StandardSpanishAndFrenchOpeningUsesReconquistaAfterRealCombat()
        {
            var world=Opening();
            var simulation=new MatchSimulation(world,0,1);
            for(int step=0;step<14000&&!world.IsMatchEnded&&!world.HasSpanishReconquista(0);step++)simulation.Step();
            var sent=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="ShipmentSent"&&e.message=="Reconquista");
            var delivered=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="ShipmentArrived"&&e.message=="Reconquista arrived");
            int losses=world.Players[0].spanishReconquistaLosses;
            TestContext.WriteLine($"time={world.Time:F1}s age={world.Players[0].age} qualifying losses={losses} dispatched={sent?.time:F1}s delivered={delivered?.time:F1}s");
            Assert.IsNotNull(sent);
            Assert.IsNotNull(delivered);
            Assert.GreaterOrEqual(delivered.amount,1);
            Assert.AreEqual(losses/World.ReconquistaLossesPerRider,delivered.amount);
            Assert.GreaterOrEqual(world.Entities.Count(e=>e.owner==0&&e.def.id==World.SpanishConquistador),delivered.amount);
            TestContext.WriteLine($"RECONQUISTA_NATURAL losses={losses} dispatched={sent.time:F1}s delivered={delivered.time:F1}s riders={delivered.amount:0}");
        }

        [Test]
        public void APreReconquistaOrdinarySaveKeepsItsDeckAndUnits()
        {
            var old=Opening(CatalogBeforeSpanishReconquista(Catalog.Load()));
            var restored=World.Restore(Catalog.Load(),SnapshotCodec.Clone(old.CaptureState()));
            Assert.AreEqual(0,restored.ReconquistaCargo(0));
            CollectionAssert.AreEqual(old.Players[0].deck,restored.Players[0].deck);
        }

        internal static RuleCatalog CatalogBeforeSpanishReconquista(RuleCatalog rules)
        {
            var older=SpanishCrossbowmenTests.CatalogBeforeSpanishCrossbowmen(rules);
            older.techs=older.techs.Where(t=>t.id!=World.SpanishReconquista).ToArray();
            older.cards=older.cards.Where(c=>c.id!=World.SpanishReconquistaCard).ToArray();
            older.entities=older.entities.Where(e=>e.id is not (World.SpanishConquistador or World.SpanishRecruitmentMission)).ToArray();
            return older;
        }

        private static float FirstHit(string opponent)
        {
            var world=Opening();
            world.Players[0].age=2;world.ApplyTechnology(0,World.SpanishReconquista);
            var rider=world.Spawn(World.SpanishConquistador,0,new Vector2(53,43));
            var target=world.Spawn(opponent,1,new Vector2(62,43));
            target.hold=true;target.attackReadyAt=1000;
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{rider.id},target=target.id}));
            Advance(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==rider.id&&e.target==target.id),10);
            return world.Events.First(e=>e.kind=="Damage"&&e.entity==rider.id&&e.target==target.id).amount;
        }
        private static World Opening(RuleCatalog rules=null,int maxAge=5)=>new World(rules??Catalog.Load(),314159,World.Spanish,"france",maxAge,MapTopology.Frontier);
        private static void Ship(World world)
        {
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Reconquista fixture");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=World.SpanishReconquistaCard}));
        }
        private static void Advance(World world,Func<bool> done,int seconds)
        {
            for(int step=0;step<seconds*10&&!done();step++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition not met at "+world.Time);
        }
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
