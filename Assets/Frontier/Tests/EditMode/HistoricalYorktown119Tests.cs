using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HistoricalYorktown119Tests
    {
        [Test]
        public void DeployedGunsBreachBothRedoubtsAndBritishSortieSurvivesADiskRestore()
        {
            var rules=Catalog.Load();
            using var opening=GuidedPlaySession.Start(rules,HistoricalYorktown119.Id);
            var world=opening.World;
            Assert.AreEqual("france",world.Players[0].civilization);
            Assert.AreEqual("coast",world.Players[1].civilization);
            Assert.AreEqual(HistoricalYorktown119.Deployment,opening.Stage.Id);
            Assert.AreEqual("locked",Goal(opening,HistoricalYorktown119.Ten).status);
            var guns=world.ScenarioEntities(HistoricalYorktown119.Guns);
            var infantry=world.ScenarioEntities(HistoricalYorktown119.ArmyGroup);
            var nine=world.ScenarioEntity(HistoricalYorktown119.FirstTarget);
            var ten=world.ScenarioEntity(HistoricalYorktown119.SecondTarget);
            Assert.AreEqual(2,guns.Length);
            Issue(opening,infantry,OrderKind.AttackMove,new Vector2(69,62));
            Issue(opening,guns,OrderKind.Move,opening.ObjectivePoint);
            AdvanceUntil(opening,()=>opening.Stage?.Id==HistoricalYorktown119.Nine,30);
            Assert.AreEqual(HistoricalYorktown119.Nine,opening.Stage?.Id);
            Assert.IsTrue(world.IsVisible(0,nine));
            Issue(opening,guns,OrderKind.Attack,nine.position,nine.id);
            AdvanceUntil(opening,()=>opening.Stage?.Id==HistoricalYorktown119.Ten,85);
            Assert.AreEqual(HistoricalYorktown119.Ten,opening.Stage?.Id);
            Assert.IsFalse(nine.Alive);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&guns.Contains(e.entity)&&e.target==nine.id));
            Assert.AreEqual(4,world.ScenarioEntities("sortie-infantry").Length);
            Assert.AreEqual(2,world.ScenarioEntities("sortie-cavalry").Length);
            Assert.AreEqual(1,SortieFires(world));

            string directory=Path.Combine(Path.GetTempPath(),"frontier-yorktown119-"+Guid.NewGuid().ToString("N"));
            try
            {
                string path=MatchSaveStore.SlotPath(directory,1);
                MatchSaveStore.Write(path,new SavedMatch{matchId=opening.AttemptId,appVersion=Application.version,
                    world=world.CaptureState(),simulation=opening.Simulation.CaptureState(),guided=opening.CaptureState()});
                var saved=MatchSaveStore.Read(path,Application.version);
                var restored=World.Restore(rules,saved.world);
                using var resumed=GuidedPlaySession.Restore(restored,MatchSimulation.Restore(restored,saved.simulation),saved.guided);
                Assert.AreEqual(HistoricalYorktown119.Ten,resumed.Stage?.Id);
                Assert.AreEqual(1,SortieFires(restored));
                int[] sortie=restored.ScenarioEntities("sortie-infantry").Concat(restored.ScenarioEntities("sortie-cavalry")).ToArray();
                Assert.IsTrue(sortie.Any(id=>restored.Get(id).orders.Any(order=>order.kind==OrderKind.AttackMove)));

                var target=restored.Get(ten.id);
                Issue(resumed,infantry,OrderKind.AttackMove,new Vector2(70,54));
                Issue(resumed,guns,OrderKind.Move,new Vector2(67,47));
                AdvanceUntil(resumed,()=>restored.IsVisible(0,target),28);
                Assert.IsTrue(restored.IsVisible(0,target));
                Issue(resumed,guns,OrderKind.Attack,target.position,target.id);
                AdvanceUntil(resumed,()=>resumed.Status!=GuidedPlayStatus.Running,125);
                Assert.AreEqual(GuidedPlayStatus.Completed,resumed.Status);
                Assert.AreEqual(0,restored.Winner);
                Assert.IsFalse(target.Alive);
                Assert.IsTrue(restored.Events.Any(e=>e.kind=="Damage"&&guns.Contains(e.entity)&&e.target==target.id));
                Assert.AreEqual(1,SortieFires(restored));
            }
            finally
            {
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
        }

        [Test]
        public void OneLostGunIsRecoverableButLosingBothEndsTheMission()
        {
            using var session=GuidedPlaySession.Start(Catalog.Load(),HistoricalYorktown119.Id);
            var world=session.World;
            var guns=world.ScenarioEntities(HistoricalYorktown119.Guns);
            world.ApplyDamage(world.Get(guns[0]),10000,DamageKind.Siege,1);
            Assert.IsTrue(session.Simulation.Step());
            Assert.AreEqual(GuidedPlayStatus.Running,session.Status);
            world.ApplyDamage(world.Get(guns[1]),10000,DamageKind.Siege,1);
            Assert.IsTrue(session.Simulation.Step());
            Assert.AreEqual(GuidedPlayStatus.Failed,session.Status);
            Assert.AreEqual(1,world.Winner);
            Assert.AreEqual(1,world.ScenarioState.triggerStates.Single(trigger=>trigger.id=="battery-lost").fires);
        }

        private static ScenarioObjectiveState Goal(GuidedPlaySession session,string id)
            =>session.World.ScenarioObjectiveStates.Single(objective=>objective.id==id);

        private static int SortieFires(World world)
            =>world.ScenarioState.triggerStates.Single(trigger=>trigger.id=="british-sortie").fires;

        private static void Issue(GuidedPlaySession session,int[] actors,OrderKind order,Vector2 point,int target=0)
        {
            var result=session.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=actors,order=order,point=point,target=target});
            Assert.IsTrue(result.accepted,$"{order} at {session.World.Time:0.0}s toward {point}, target {target}, "+
                $"{actors.Count(id=>session.World.Get(id)?.Alive==true)} of {actors.Length} actors alive. {result.reason}");
        }

        private static void AdvanceUntil(GuidedPlaySession session,Func<bool> predicate,float seconds)
        {
            float end=session.World.Time+seconds;
            while(session.Status==GuidedPlayStatus.Running&&!predicate()&&session.World.Time<end)
                Assert.IsTrue(session.Simulation.Step());
        }
    }
}
