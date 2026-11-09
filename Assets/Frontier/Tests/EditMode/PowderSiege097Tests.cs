using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PowderSiege097Tests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void ActualPowderDemolitionControlsTheArtilleryWaveAfterADiskRestore(bool destroyPowder)
        {
            var rules=Catalog.Load();
            using var opening=GuidedPlaySession.Start(rules,PowderSiege097.Id);
            var world=opening.World;
            Assert.AreEqual("france",world.Players[0].civilization);
            Assert.AreEqual("ottoman",world.Players[1].civilization);
            Assert.AreEqual("hold",opening.Stage.Id);
            var road=world.ScenarioDocument.regions.Single(region=>region.id=="roadblock");
            Order(opening,PowderSiege097.ArmyGroup,OrderKind.AttackMove,road.center);
            var powder=world.ScenarioEntity(PowderSiege097.Powder);
            if(destroyPowder)
            {
                Assert.IsTrue(world.IsVisible(0,powder),"The opening scout must reveal the actual foundry");
                Order(opening,"siege-guns",OrderKind.Attack,powder.position,powder.id);
                Order(opening,"flank-cavalry",OrderKind.AttackMove,powder.position+new Vector2(-1,5));
            }
            Advance(opening,45);
            Assert.AreEqual(GuidedPlayStatus.Running,opening.Status);
            Assert.AreEqual(destroyPowder?"completed":"active",Goal(opening,"powder").status);
            Assert.AreEqual(!destroyPowder,powder.Alive);
            Assert.AreEqual(0,world.ScenarioEntities("relief-guns").Length);

            string directory=Path.Combine(Path.GetTempPath(),"frontier-powder097-"+Guid.NewGuid().ToString("N"));
            try
            {
                string path=MatchSaveStore.SlotPath(directory,1);
                var snapshot=world.CaptureState();
                MatchSaveStore.Write(path,new SavedMatch{matchId=opening.AttemptId,appVersion=Application.version,world=snapshot,
                    simulation=opening.Simulation.CaptureState(),guided=opening.CaptureState()});
                var saved=MatchSaveStore.Read(path,Application.version);
                var cold=World.Restore(rules,saved.world);
                using var resumed=GuidedPlaySession.Restore(cold,MatchSimulation.Restore(cold,saved.simulation),saved.guided);
                Assert.AreEqual(JsonUtility.ToJson(snapshot),JsonUtility.ToJson(cold.CaptureState()));
                Advance(resumed,PowderSiege097.PowderDeadline+25);
                Assert.GreaterOrEqual(cold.Time,PowderSiege097.PowderDeadline);
                Assert.AreEqual(destroyPowder?"completed":"failed",Goal(resumed,"powder").status);
                var guns=cold.ScenarioEntities("relief-guns");
                Assert.AreEqual(destroyPowder?0:2,guns.Length);
                Assert.AreEqual(destroyPowder?0:1,cold.ScenarioState.triggerStates.Single(trigger=>trigger.id=="artillery-relief").fires);
                if(destroyPowder)
                    Assert.IsTrue(cold.Events.Any(e=>e.kind=="Damage"&&e.player==0&&e.target==powder.id));
                else
                    Assert.IsTrue(cold.Events.Any(e=>e.kind=="Damage"&&e.player==1&&guns.Contains(e.entity)),
                        "Intact powder must produce cannon that actually attack in the resumed scenario");
            }
            finally
            {
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
        }

        private static ScenarioObjectiveState Goal(GuidedPlaySession session,string id)
            =>session.World.ScenarioObjectiveStates.Single(objective=>objective.id==id);

        private static void Order(GuidedPlaySession session,string group,OrderKind kind,Vector2 point,int target=0)
        {
            var result=session.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=session.World.ScenarioEntities(group),
                order=kind,point=point,target=target});
            Assert.IsTrue(result.accepted,result.reason);
        }

        private static void Advance(GuidedPlaySession session,float time)
        {
            while(session.Status==GuidedPlayStatus.Running&&session.World.Time<time)
                Assert.IsTrue(session.Simulation.Step());
        }
    }
}
