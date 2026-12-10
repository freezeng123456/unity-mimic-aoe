using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AllyNavalAttack251Tests
    {
        const int Ally=2;
        static readonly Vector2 Site=new Vector2(64,104);

        static World Battle(string civilization="france")
        {
            var world=new World(Catalog.Load(),4702,new[]{"coast","coast",civilization,"ottoman"},
                new[]{0,1,0,1},5,MapTopology.River);
            world.Players[Ally].age=2;
            world.Players[Ally].resources=new Cost();
            return world;
        }

        static GameCommand Request(Vector2 site,int donor=Ally,AllyTactic tactic=AllyTactic.NavalAttack)
            =>new GameCommand{player=0,target=donor,index=(int)tactic,point=site,kind=CommandKind.RequestAllyTactic};

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static AllyNavalAttackSnapshot ActiveAttack(MatchSimulation match)
            =>match.CaptureState().controllers.Single(ai=>ai.player==Ally).waterEconomy.allyNavalAttacks.SingleOrDefault();

        static void Chart(World world,Vector2 point)
        {
            world.Fog.Reveal(0,point,1);
            world.Fog.Tick(world.Entities);
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(0,point));
        }

        [TestCase("gunboat",64)]
        [TestCase("dock",73)]
        public void ShipsSailIntoTheMarkedSectorAndDamageARealTarget(string enemyId,int enemyX)
        {
            var world=Battle();
            var first=world.Spawn("gunboat",Ally,new Vector2(64,18));
            var second=world.Spawn("gunboat",Ally,new Vector2(64,24));
            var enemy=world.Spawn(enemyId,1,new Vector2(enemyX,106));
            enemy.hold=true;
            Chart(world,Site);
            Assert.IsFalse(world.IsVisible(Ally,enemy));
            var match=new MatchSimulation(world,Ally);
            Accept(match.Issue(Request(Site)));
            var mission=ActiveAttack(match);
            Assert.AreEqual(2,mission.ships.Length);
            CollectionAssert.AreEquivalent(new[]{first.id,second.id},mission.ships.Select(ship=>ship.id));
            var receipt=world.Events.Single(e=>e.kind=="AllyNavalAttackAccepted");
            Assert.AreEqual((1<<Ally)|1,receipt.visibilityMask);
            Assert.AreEqual(0,receipt.target,"The water order must not disclose an unobserved entity");
            Assert.IsTrue(match.Step());
            Assert.AreEqual(OrderKind.AttackMove,first.orders.Peek().kind);
            Assert.AreEqual(OrderKind.AttackMove,second.orders.Peek().kind);
            float hp=enemy.hp;
            for(int i=0;i<780&&enemy.hp>=hp;i++)
            {
                Assert.IsTrue(match.Step());
                Assert.IsTrue(world.IsWater(first.position));
                Assert.IsTrue(world.IsWater(second.position));
            }
            Assert.Less(enemy.hp,hp);
            Assert.Less(Mathf.Min(Vector2.Distance(first.position,Site),Vector2.Distance(second.position,Site)),24);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&e.player==Ally&&e.target==enemy.id));
        }

        [Test] public void UnchartedWaterAndDisconnectedOrUnarmedFleetsCannotStartAnAttack()
        {
            var world=Battle();
            var match=new MatchSimulation(world,Ally);
            StringAssert.Contains("Chart",match.Issue(Request(Site)).reason);
            Assert.IsFalse(match.Issue(Request(new Vector2(64,40))).accepted);
            Assert.IsFalse(match.Issue(Request(Site,1)).accepted);
            Chart(world,Site);
            world.Spawn("fishing_boat",Ally,new Vector2(64,24));
            world.Spawn("transport_ship",Ally,new Vector2(64,18));
            StringAssert.Contains("armed ships",match.Issue(Request(Site)).reason);
            var gunboat=world.Spawn("gunboat",Ally,new Vector2(66,20));
            var original=gunboat.position;
            for(int x=0;x<128;x++)world.WaterNavigation.SetBlocked(new Vector2(x,56),0,true);
            StringAssert.Contains("cannot reach",match.Issue(Request(Site)).reason);
            Assert.IsNull(ActiveAttack(match));
            Assert.IsEmpty(gunboat.orders);
            Assert.AreEqual(original,gunboat.position);
        }

        [Test] public void WarshipWithPassengersContinuesItsTransportInsteadOfJoiningTheAttack()
        {
            var world=Battle("river");
            var fluyt=world.Spawn(World.Fluyt,Ally,new Vector2(64,24));
            var passenger=world.Spawn("musketeer",Ally,new Vector2(55,25));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{player=Ally,kind=CommandKind.Embark,actors=new[]{passenger.id},target=fluyt.id,
                point=new Vector2(55,25)}));
            for(int i=0;i<600&&passenger.garrisonedIn==0;i++)world.Tick();
            Assert.AreEqual(fluyt.id,passenger.garrisonedIn);
            var gunboat=world.Spawn("gunboat",Ally,new Vector2(64,31));
            Chart(world,Site);
            var match=new MatchSimulation(world,Ally);
            Accept(match.Issue(Request(Site)));
            Assert.AreEqual(gunboat.id,ActiveAttack(match).ships.Single().id);
            Assert.IsTrue(match.Step());
            Assert.AreEqual(fluyt.id,passenger.garrisonedIn);
            Assert.IsFalse(fluyt.orders.Any(order=>order.kind==OrderKind.AttackMove));
        }

        [Test] public void NavalAssistanceReleasesItsShipsAfterTheReviewWindow()
        {
            var world=Battle();
            world.Spawn("gunboat",Ally,new Vector2(64,30));
            Chart(world,Site);
            var match=new MatchSimulation(world,Ally);
            Accept(match.Issue(Request(Site)));
            float expires=ActiveAttack(match).endsAt;
            Assert.IsFalse(match.Issue(Request(Site)).accepted);
            for(int i=0;i<930;i++)Assert.IsTrue(match.Step());
            Assert.IsNull(ActiveAttack(match));
            var ended=world.Events.Single(e=>e.kind=="AllyNavalAttackEnded");
            Assert.GreaterOrEqual(ended.time,expires);
        }

        [Test] public void AStoredSortieReplaysItsShipsAndWaterStations()
        {
            var world=Battle();
            world.Spawn("gunboat",Ally,new Vector2(64,31));
            Chart(world,Site);
            var match=new MatchSimulation(world,Ally);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","ally-naval-test","ally-naval-test-engine");
            using var recorder=new ReplayRecorder(match,identity,segmentId:"ally-naval-251",anchorInterval:20);
            Accept(recorder.Issue(Request(Site)));
            for(int i=0;i<35;i++)Assert.IsTrue(match.Step());
            string savePath=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".json");
            string replayPath=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".replay.json");
            try
            {
                MatchSaveStore.Write(savePath,new SavedMatch{world=world.CaptureState(),simulation=match.CaptureState(),matchId="naval-251"});
                var save=MatchSaveStore.Read(savePath);
                var restored=MatchSimulation.Restore(World.Restore(world.Rules,save.world),save.simulation);
                Assert.AreEqual(JsonUtility.ToJson(ActiveAttack(match)),JsonUtility.ToJson(ActiveAttack(restored)));
                for(int i=0;i<10;i++){Assert.IsTrue(match.Step());Assert.IsTrue(restored.Step());}
                Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(restored.World,restored));
                ReplayStore.Write(replayPath,recorder.Capture(),world.Rules,identity);
                using var replay=new ReplaySession(world.Rules,ReplayStore.Read(replayPath,world.Rules,identity),identity);
                replay.Advance(50);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(replay.World,replay.Simulation));
            }
            finally{File.Delete(savePath);File.Delete(replayPath);}
        }
    }
}
