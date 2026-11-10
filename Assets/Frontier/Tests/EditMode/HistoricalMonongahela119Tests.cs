using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HistoricalMonongahela119Tests
    {
        [Test]
        public void WithdrawalUsesTheBridgeAndOnlyCountsDesignatedUnitsAfterRestore()
        {
            var rules=Catalog.Load();
            using var opening=GuidedPlaySession.Start(rules,HistoricalMonongahela119.Id);
            var world=opening.World;
            Assert.AreEqual("coast",world.Players[0].civilization);
            Assert.AreEqual("france",world.Players[1].civilization);
            Assert.AreEqual(1,world.Layout.Bridges.Length);
            Assert.AreEqual(HistoricalMonongahela119.Screen,opening.Stage.Id);
            Assert.AreEqual("locked",Goal(world,HistoricalMonongahela119.Evacuate).status);

            Vector2 aid=Point(world,HistoricalMonongahela119.Evacuate);
            Order(opening,new[]{world.ScenarioEntity("start-0-explorer").id},OrderKind.Move,aid);
            Order(opening,world.ScenarioEntities(HistoricalMonongahela119.ArmyGroup),OrderKind.AttackMove,Point(world,HistoricalMonongahela119.Screen));
            Advance(opening,HistoricalMonongahela119.Evacuate,60);
            Assert.AreEqual("completed",Goal(world,HistoricalMonongahela119.Screen).status);
            Assert.AreEqual(0,Goal(world,HistoricalMonongahela119.Evacuate).progress);
            Assert.AreEqual(1,world.ScenarioState.triggerStates.Single(trigger=>trigger.id=="woods-pursuit").fires);
            Assert.AreEqual(1,world.ScenarioState.triggerStates.Single(trigger=>trigger.id=="crossing-pursuit").fires);
            Assert.AreEqual(3,world.ScenarioEntities("woods-rifles").Length);
            Assert.AreEqual(2,world.ScenarioEntities("crossing-riders").Length);

            var cold=World.Restore(rules,world.CaptureState());
            using var resumed=GuidedPlaySession.Restore(cold,MatchSimulation.Restore(cold,opening.Simulation.CaptureState()),opening.CaptureState());
            Order(resumed,cold.ScenarioEntities(HistoricalMonongahela119.Evacuees),OrderKind.Move,aid);
            Advance(resumed,HistoricalMonongahela119.Withdraw,105);
            Assert.GreaterOrEqual(Goal(cold,HistoricalMonongahela119.Evacuate).progress,3);
            Assert.GreaterOrEqual(cold.ScenarioEntities(HistoricalMonongahela119.Evacuees)
                .Count(id=>cold.Get(id).Alive&&cold.Get(id).position.x<42),3);

            Order(resumed,cold.ScenarioEntities(HistoricalMonongahela119.ArmyGroup).Where(id=>cold.Get(id).Alive).ToArray(),
                OrderKind.Move,Point(cold,HistoricalMonongahela119.Withdraw));
            Advance(resumed,null,165);
            Assert.AreEqual(GuidedPlayStatus.Completed,resumed.Status);
            Assert.AreEqual(0,cold.Winner);
            Assert.AreEqual(3,cold.Events.Count(e=>e.kind=="GuidedStageCompleted"));
            Assert.AreEqual(1,cold.ScenarioState.triggerStates.Single(trigger=>trigger.id=="crossing-pursuit").fires);
        }

        [TestCase(HistoricalMonongahela119.Evacuees,2,"wounded-loss")]
        [TestCase(HistoricalMonongahela119.ArmyGroup,6,"rear-guard-loss")]
        public void LossOfEnoughDesignatedActorsEndsTheMission(string group,int losses,string triggerId)
        {
            using var session=GuidedPlaySession.Start(Catalog.Load(),HistoricalMonongahela119.Id);
            var world=session.World;
            var members=world.ScenarioEntities(group);
            foreach(int id in members.Take(losses-1))world.Remove(world.Get(id),1);
            Assert.IsTrue(session.Simulation.Step());
            Assert.AreEqual(GuidedPlayStatus.Running,session.Status);
            world.Remove(world.Get(members[losses-1]),1);
            Assert.IsTrue(session.Simulation.Step());
            Assert.AreEqual(GuidedPlayStatus.Failed,session.Status);
            Assert.AreEqual(1,world.Winner);
            Assert.AreEqual(1,world.ScenarioState.triggerStates.Single(trigger=>trigger.id==triggerId).fires);
        }

        static ScenarioObjectiveState Goal(World world,string stage)
            =>world.ScenarioObjectiveStates.Single(objective=>objective.id==stage);

        static Vector2 Point(World world,string stage)
        {
            var document=world.ScenarioDocument;
            string region=document.objectives.Single(objective=>objective.id==stage).regionId;
            return document.regions.Single(candidate=>candidate.id==region).center;
        }

        static void Order(GuidedPlaySession session,int[] actors,OrderKind kind,Vector2 point)
        {
            var result=session.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=actors,order=kind,point=point});
            Assert.IsTrue(result.accepted,result.reason);
        }

        static void Advance(GuidedPlaySession session,string stage,float until)
        {
            while(session.Status==GuidedPlayStatus.Running&&session.Stage?.Id!=stage&&session.World.Time<until)
                Assert.IsTrue(session.Simulation.Step());
            Assert.AreEqual(stage,session.Stage?.Id,"Scenario stopped at "+session.World.Time+": "+session.Status);
        }
    }
}
