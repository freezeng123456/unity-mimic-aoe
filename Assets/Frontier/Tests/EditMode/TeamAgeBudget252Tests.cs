using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TeamAgeBudget252Tests
    {
        const int Player=0,Ally=2;

        static World Battle(bool shared=true,int seed=314159)
        {
            var world=new World(Catalog.Load(),seed,new[]{"coast","coast","france","ottoman"},
                new[]{0,1,0,1},5,MapTopology.GeneratedRiver);
            if(shared)world.EnableTeamResources();
            return world;
        }

        static EntityState Town(World world,int player)=>world.Entities.Single(e=>e.owner==player&&e.def.id=="town");
        static bool QueuedWorker(World world)=>Town(world,Ally).queue.Any(job=>job.item==world.WorkerDefinition(Ally).id);
        static GameCommand Reserve(int player=Player,int index=1)
            =>new GameCommand{player=player,kind=CommandKind.SetTeamAgeBudget,index=index};
        static GameCommand Advance(World world)=>new GameCommand{player=Player,kind=CommandKind.AdvanceAge,
            actors=new[]{Town(world,Player).id},choice=world.AgeChoices(Player,2).First().id};

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        [Test] public void ReservingPreventsAnAiWorkerPurchaseThenFundsTheActualAge()
        {
            var control=Battle();
            control.Players[Player].resources=control.AgeCommitmentCost(Player,2);
            Assert.IsTrue(new MatchSimulation(control,Ally).Step());
            Assert.IsTrue(QueuedWorker(control));
            Assert.Less(control.Players[Player].resources.food,control.AgeCommitmentCost(Player,2).food);

            var world=Battle();
            var cost=world.AgeCommitmentCost(Player,2);
            world.Players[Player].resources=cost;
            var match=new MatchSimulation(world,Ally);
            Accept(match.Issue(Reserve()));
            Assert.AreEqual(cost,world.Players[Player].resources);
            Assert.IsTrue(match.Step());
            Assert.IsFalse(QueuedWorker(world));
            Assert.GreaterOrEqual(world.Players[Player].resources.food,cost.food);
            Accept(match.Issue(Advance(world)));
            Assert.AreEqual("Age",Town(world,Player).queue.Single().kind);
            Assert.IsEmpty(match.CaptureState().teamAgeBudgets);
            Accept(match.Issue(new GameCommand{player=Player,kind=CommandKind.CancelQueue,actors=new[]{Town(world,Player).id}}));
            Assert.IsEmpty(match.CaptureState().teamAgeBudgets,"A cancelled upgrade does not reactivate the old request");
        }

        [Test] public void AiKeepsTrainingFromSurplusWhileTheAgeIsReserved()
        {
            var world=Battle();
            var ageCost=world.AgeCommitmentCost(Player,2);
            world.Players[Player].resources=ageCost+world.UnitCost(Ally,world.WorkerDefinition(Ally));
            var match=new MatchSimulation(world,Ally);
            Accept(match.Issue(Reserve()));
            Assert.IsTrue(match.Step());
            Assert.IsTrue(QueuedWorker(world));
            Assert.GreaterOrEqual(world.Players[Player].resources.food,ageCost.food);
            Accept(match.Issue(Advance(world)));
        }

        [Test] public void AnAiAllyCanReplaceItsLostWorkforceDuringAReservation()
        {
            var world=Battle();
            foreach(var worker in world.Entities.Where(e=>e.owner==Ally&&e.Worker))worker.hp=0;
            world.Players[Player].resources=world.AgeCommitmentCost(Player,2);
            var match=new MatchSimulation(world,Ally);
            Accept(match.Issue(Reserve()));
            Assert.IsTrue(match.Step());
            Assert.IsTrue(QueuedWorker(world));
            Assert.Less(world.Players[Player].resources.food,world.AgeCommitmentCost(Player,2).food);
            Assert.AreEqual(2,match.CaptureState().teamAgeBudgets.Single().age);
        }

        [Test] public void AnAiAllyCanPayForACavalryCounterDuringAVisibleBowRaid()
        {
            var world=Battle();
            var ally=world.Players[Ally];
            ally.age=2;
            var home=Town(world,Ally).position;
            for(int i=0;i<10;i++)world.Spawn(world.WorkerDefinition(Ally).id,Ally,home+new Vector2(-5+i,6));
            world.Spawn("barracks",Ally,home+new Vector2(-8,8));
            var stable=world.Spawn("stable",Ally,home+new Vector2(8,8));
            world.Spawn("market",Ally,home+new Vector2(8,15));
            var bow=world.Spawn("longbow",1,home+new Vector2(4,-8));
            world.Fog.Reveal(Ally,bow.position,8);
            var ageCost=world.AgeCommitmentCost(Player,2);
            var cavalryCost=world.UnitCost(Ally,world.Rules.Entity("hussar"));
            world.Players[Player].resources=ageCost+new Cost(0,0,cavalryCost.coin);
            var match=new MatchSimulation(world,Ally);
            Accept(match.Issue(Reserve()));
            Assert.IsTrue(match.Step());
            Assert.AreEqual("hussar",stable.queue.Single().item);
            Assert.Less(ally.resources.food,ageCost.food);
            Assert.AreEqual(2,match.CaptureState().teamAgeBudgets.Single().age);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AutomaticSavingsRespectTheEarlierAiPlanOnlyInNewMatches(bool coordinates)
        {
            var world=Battle();
            var home=Town(world,Player).position;
            for(int i=0;i<6;i++)world.Spawn(world.WorkerDefinition(Player).id,Player,home+new Vector2(-3+i,5));
            world.Players[Player].resources=world.AgeCommitmentCost(Player,2);
            var saved=new MatchSimulation(world,Player,Ally).CaptureState();
            saved.coordinatesTeamAgeBudgets=coordinates;
            var plan=saved.controllers.Single(ai=>ai.player==Player).agePlan;
            plan.targetAge=2;
            plan.saving=true;
            var match=MatchSimulation.Restore(world,saved);
            Assert.IsTrue(match.Step());
            Assert.AreEqual(!coordinates,QueuedWorker(world));
            Assert.AreEqual(coordinates,Town(world,Player).queue.Any(job=>job.kind=="Age"));
        }

        [Test] public void ARequestExpiresInGameTimeAndRequiresARealAiAlly()
        {
            Assert.IsFalse(new MatchSimulation(Battle(false),Ally).Issue(Reserve()).accepted);
            Assert.IsFalse(new MatchSimulation(Battle(),1).Issue(Reserve()).accepted);
            var world=Battle();
            var match=new MatchSimulation(world,Ally);
            Assert.IsFalse(match.Issue(Reserve(Ally)).accepted);
            Accept(match.Issue(Reserve()));
            var expires=match.CaptureState().teamAgeBudgets.Single().expiresAt;
            world.Paused=true;
            Assert.IsFalse(match.Step());
            Assert.IsFalse(match.Issue(Reserve(index:0)).accepted);
            Assert.AreEqual(expires,match.CaptureState().teamAgeBudgets.Single().expiresAt);
            world.Paused=false;
            world.Time=expires;
            world.Players[Player].resources=world.AgeCommitmentCost(Player,2);
            Assert.IsTrue(match.Step());
            Assert.IsTrue(QueuedWorker(world));
            Assert.IsEmpty(match.CaptureState().teamAgeBudgets);
        }

        [Test] public void ARunningReservationSurvivesSaveAndFileBackedReplay()
        {
            var world=Battle();
            var match=new MatchSimulation(world,Ally);
            world.Players[Player].resources=world.AgeCommitmentCost(Player,2);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","team-budget-test","team-budget-test-engine");
            using var recorder=new ReplayRecorder(match,identity,segmentId:"team-age-budget-252",anchorInterval:20);
            Accept(recorder.Issue(Reserve()));
            for(int i=0;i<30;i++)Assert.IsTrue(match.Step());
            string savePath=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".json");
            string replayPath=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".replay.json");
            try
            {
                MatchSaveStore.Write(savePath,new SavedMatch{world=world.CaptureState(),simulation=match.CaptureState(),matchId="team-budget-252"});
                var save=MatchSaveStore.Read(savePath);
                var resumed=MatchSimulation.Restore(World.Restore(world.Rules,save.world),save.simulation);
                Assert.AreEqual(match.CaptureState().teamAgeBudgets.Single(),resumed.CaptureState().teamAgeBudgets.Single());
                for(int i=0;i<12;i++){Assert.IsTrue(match.Step());Assert.IsTrue(resumed.Step());}
                Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(resumed.World,resumed));
                ReplayStore.Write(replayPath,recorder.Capture(),world.Rules,identity);
                using var replay=new ReplaySession(world.Rules,ReplayStore.Read(replayPath,world.Rules,identity),identity);
                replay.Advance(50);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(replay.World,replay.Simulation));
            }
            finally{File.Delete(savePath);File.Delete(replayPath);}
        }

        [Test] public void LegacySharedReplayWithoutBudgetFieldsKeepsExistingSpending()
        {
            var world=Battle();
            world.Players[Player].resources=world.AgeCommitmentCost(Player,2);
            var state=new MatchSimulation(world,Ally).CaptureState();
            state.coordinatesTeamAgeBudgets=false;
            var oldMatch=MatchSimulation.Restore(world,state);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","team-budget-legacy","team-budget-test-engine");
            using var recorder=new ReplayRecorder(oldMatch,identity,segmentId:"team-budget-legacy");
            Assert.IsTrue(oldMatch.Step());
            Assert.IsTrue(QueuedWorker(world));
            string payload=JsonUtility.ToJson(recorder.Capture()).Replace(",\"coordinatesTeamAgeBudgets\":false","")
                .Replace(",\"teamAgeBudgets\":[]","");
            StringAssert.DoesNotContain("\"coordinatesTeamAgeBudgets\"",payload);
            StringAssert.DoesNotContain("\"teamAgeBudgets\"",payload);
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".replay.json");
            try
            {
                File.WriteAllText(path,JsonUtility.ToJson(new SaveEnvelope{schema=1,payload=payload,sha256=SnapshotCodec.Hash(payload)}));
                using var replay=new ReplaySession(world.Rules,ReplayStore.Read(path,world.Rules,identity),identity);
                replay.Advance(2);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.IsTrue(QueuedWorker(replay.World));
                Assert.IsFalse(replay.Simulation.CaptureState().coordinatesTeamAgeBudgets);
            }
            finally{File.Delete(path);}
        }
    }
}
