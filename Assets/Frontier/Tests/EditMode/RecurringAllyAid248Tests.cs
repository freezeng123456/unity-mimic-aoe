using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class RecurringAllyAid248Tests
    {
        World world;
        MatchSimulation simulation;

        [SetUp] public void SetUp()
        {
            world=new World(Catalog.Load(),314159,new[]{"coast","river","france","ottoman"},
                new[]{0,1,0,1},5,MapTopology.Frontier);
            world.Players[2].age=2;
            simulation=new MatchSimulation(world,2);
        }

        static GameCommand Start(ResourceKind resource,int ally=2)
            =>new GameCommand{player=0,target=ally,index=(int)resource,kind=CommandKind.StartRecurringAllyAid};

        static GameCommand Cancel()
            =>new GameCommand{player=0,target=2,kind=CommandKind.CancelRecurringAllyAid};

        static void RunTo(MatchSimulation match,int step)
        {
            while(match.StepCount<step)Assert.IsTrue(match.Step());
        }

        [Test] public void MissedPaymentsDoNotAccumulateAndPauseDoesNotAdvanceTheReview()
        {
            Assert.IsTrue(simulation.Issue(Start(ResourceKind.Wood)).accepted);
            RunTo(simulation,599);
            Assert.IsEmpty(world.Events.Where(e=>e.kind=="AllyAidReceived"));
            world.Paused=true;
            Assert.AreEqual(0,simulation.AdvanceFrame(30));
            Assert.AreEqual(599,simulation.StepCount);
            world.Paused=false;
            world.Players[2].resources.wood=0;
            Assert.IsTrue(simulation.Step());
            Assert.IsEmpty(world.Events.Where(e=>e.kind=="AllyAidReceived"));
            Assert.AreEqual(1200,simulation.CaptureState().recurringAllyAid.Single().nextReviewStep);

            world.Players[2].resources=new Cost(5000,5000,5000);
            RunTo(simulation,1199);
            Assert.IsEmpty(world.Events.Where(e=>e.kind=="AllyAidReceived"));
            Assert.IsTrue(simulation.Step());
            var received=world.Events.Single(e=>e.kind=="AllyAidReceived");
            var sent=world.Events.Single(e=>e.kind=="AllyAidSent");
            int amount=World.AllyAidArrival(100,world.Players[2].age);
            Assert.AreEqual(0,received.player);
            Assert.AreEqual(2,sent.player);
            Assert.AreEqual(amount,received.economy.balanceAfter.wood-received.economy.balanceBefore.wood);
            Assert.AreEqual(100,sent.economy.balanceBefore.wood-sent.economy.balanceAfter.wood);
            Assert.AreEqual(1800,simulation.CaptureState().recurringAllyAid.Single().nextReviewStep);
        }

        [Test] public void ResourceChangesKeepTheReviewTimeAndCancellationSurvivesDiskSave()
        {
            Assert.IsTrue(simulation.Issue(Start(ResourceKind.Food)).accepted);
            RunTo(simulation,30);
            Assert.IsTrue(simulation.Issue(Start(ResourceKind.Food)).accepted);
            Assert.IsTrue(simulation.Issue(Start(ResourceKind.Coin)).accepted);
            string file=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".json");
            try
            {
                MatchSaveStore.Write(file,new SavedMatch{world=world.CaptureState(),simulation=simulation.CaptureState(),matchId="aid-248"});
                var saved=MatchSaveStore.Read(file);
                var restored=MatchSimulation.Restore(World.Restore(world.Rules,saved.world),saved.simulation);
                var plan=restored.CaptureState().recurringAllyAid.Single();
                Assert.AreEqual(600,plan.nextReviewStep);
                Assert.AreEqual(ResourceKind.Coin,plan.resource);
                RunTo(restored,599);
                Assert.IsTrue(restored.Issue(Cancel()).accepted);
                Assert.IsEmpty(restored.CaptureState().recurringAllyAid);
                restored.World.Players[2].resources=new Cost(5000,5000,5000);
                Assert.IsTrue(restored.Step());
                Assert.IsEmpty(restored.World.Events.Where(e=>e.kind=="AllyAidReceived"));

                var continued=MatchSimulation.Restore(World.Restore(world.Rules,saved.world),saved.simulation);
                RunTo(continued,599);
                continued.World.Players[2].resources=new Cost(5000,5000,5000);
                Assert.IsTrue(continued.Step());
                var receipt=continued.World.Events.Single(e=>e.kind=="AllyAidReceived");
                Assert.AreEqual(World.AllyAidArrival(100,continued.World.Players[2].age),receipt.economy.requestedDelta.coin);
            }
            finally{File.Delete(file);}
        }

        [Test] public void ValidatesAiAlliesAndRestoresOlderSnapshotsWithoutASchedule()
        {
            world.Players[2].age=1;
            Assert.IsFalse(simulation.Issue(Start(ResourceKind.Food)).accepted);
            world.Players[2].age=2;
            Assert.IsFalse(new MatchSimulation(world).Issue(Start(ResourceKind.Wood)).accepted);
            Assert.IsFalse(simulation.Issue(Start(ResourceKind.Wood,1)).accepted);
            Assert.IsFalse(simulation.Issue(Start(ResourceKind.None)).accepted);
            world.Paused=true;
            Assert.IsFalse(simulation.Issue(Start(ResourceKind.Wood)).accepted);
            world.Paused=false;
            Assert.IsTrue(simulation.Issue(Start(ResourceKind.Wood)).accepted);
            var state=simulation.CaptureState();
            var invalid=state.recurringAllyAid[0];
            state.recurringAllyAid=new[]{invalid,invalid};
            Assert.Throws<ArgumentException>(()=>MatchSimulation.Restore(world,state));
            state.recurringAllyAid=null;
            Assert.IsEmpty(MatchSimulation.Restore(world,state).CaptureState().recurringAllyAid);
            Assert.IsTrue(simulation.Issue(new GameCommand{player=2,kind=CommandKind.Resign}).accepted);
            Assert.IsEmpty(simulation.CaptureState().recurringAllyAid);
        }

        [Test] public void SharedTreasuryRejectsRecurringAid()
        {
            world.EnableTeamResources();
            Assert.IsFalse(simulation.Issue(Start(ResourceKind.Wood)).accepted);
            Assert.IsEmpty(simulation.CaptureState().recurringAllyAid);
        }

        [Test] public void RecordingReplaysAutomaticPaymentsAndCancelAtTheSameSteps()
        {
            world.Players[2].resources=new Cost(10000,10000,10000);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","recurring-aid-test","recurring-aid-test-engine");
            using var recorder=new ReplayRecorder(simulation,identity,segmentId:"recurring-aid-248");
            Assert.IsTrue(recorder.Issue(Start(ResourceKind.Coin)).accepted);
            RunTo(simulation,601);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="AllyAidReceived"));
            Assert.IsTrue(recorder.Issue(Cancel()).accepted);
            RunTo(simulation,605);
            using var replay=new ReplaySession(world.Rules,recorder.Capture(),identity);
            replay.Advance(610);
            Assert.IsTrue(replay.Verified,replay.Error);
            Assert.AreEqual(ReplayDigest.Compute(world,simulation),ReplayDigest.Compute(replay.World,replay.Simulation));
        }
    }
}
