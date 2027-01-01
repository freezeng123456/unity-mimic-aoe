using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class BattleHistoryTests
    {
        [Test] public void NoOpponentChartBeforeTheResultAndNoStartingCratesCountedAsIncome()
        {
            var w=new World(Catalog.Load(),314159,new[]{"france","ottoman","chinese","indian"},new[]{0,1,0,1},5,MapTopology.ThreeBridges);
            Assert.IsTrue(w.ConfigureMapObjective(World.GrandMobilizationMode).accepted);
            for(int i=0;i<217;i++)w.Tick();
            Assert.IsEmpty(w.BattleHistory());
            var snapshot=w.CaptureState();
            Assert.AreEqual(8,snapshot.battleHistory.Length);
            for(int i=0;i<4;i++)
            {
                var first=snapshot.battleHistory[i];
                Assert.AreEqual(3,first.age);
                Assert.AreEqual(0,first.income);
                Assert.Greater(first.army,0);
                Assert.Greater(first.workers,0);
            }
            var saved=World.Restore(w.Rules,snapshot);
            Assert.IsTrue(saved.Issue(new GameCommand{kind=CommandKind.Resign,player=1}).accepted);
            Assert.IsEmpty(saved.BattleHistory());
            Assert.IsTrue(saved.Issue(new GameCommand{kind=CommandKind.Resign,player=3}).accepted);
            var result=saved.BattleHistory();
            Assert.AreEqual(12,result.Length);
            CollectionAssert.AreEqual(snapshot.battleHistory,result.Take(8).ToArray());
            Assert.AreEqual(saved.Time,result.Last().time);
            Assert.AreEqual(saved.Players[1].losses,result[9].losses);
            snapshot.battleHistory[5].time+=1;
            Assert.Throws<ArgumentException>(()=>World.Restore(w.Rules,snapshot));
        }

        [Test] public void ReloadAndSeekReconstructTheSameForcesFromRecordedOrders()
        {
            var w=new World(Catalog.Load(),314159,"france","ottoman",5,MapTopology.CedarPass);
            Assert.IsTrue(w.ConfigureMapObjective(World.GrandMobilizationMode).accepted);
            var identity=ReplayIdentity.Create(w.Rules,"battle-history","test-335","unity-test");
            var simulation=new MatchSimulation(w);
            using var recorder=new ReplayRecorder(simulation,identity);
            var soldiers=w.Entities.Where(e=>e.owner==0&&World.CanSetFireDiscipline(e)).Select(e=>e.id).ToArray();
            var result=recorder.Issue(new GameCommand{player=0,actors=soldiers,kind=CommandKind.FireDiscipline,index=(int)FireDiscipline.Counter});
            Assert.IsTrue(result.accepted,result.reason);
            for(int i=0;i<430;i++)simulation.Step();
            Assert.IsTrue(recorder.Issue(new GameCommand{kind=CommandKind.Resign,player=1}).accepted);
            var log=recorder.Finish("match_finished");
            var actual=w.BattleHistory();
            Assert.AreEqual(8,actual.Length);
            using var replay=new ReplaySession(w.Rules,log,identity);
            Assert.IsTrue(replay.Seek(333),replay.Error);
            Assert.IsEmpty(replay.World.BattleHistory());
            Assert.AreEqual(FireDiscipline.Counter,replay.World.Get(soldiers[0]).fireDiscipline);
            Assert.Greater(replay.Advance(100),0);
            Assert.IsTrue(replay.Verified,replay.Error);
            CollectionAssert.AreEqual(actual,replay.World.BattleHistory());
        }

        [Test] public void EmptyAndSameTickEndingsGiveOneSamplePerSeat()
        {
            foreach(int ticks in new[]{0,1,200})
            {
                var world=new World(Catalog.Load());
                for(int i=0;i<ticks;i++)world.Tick();
                Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Resign,player=1}).accepted);
                var rows=world.BattleHistory().Where(s=>s.player==0).ToArray();
                Assert.AreEqual(world.Time,rows.Last().time);
                Assert.AreEqual(rows.Length,rows.Select(s=>s.time).Distinct().Count());
            }
        }
    }
}
