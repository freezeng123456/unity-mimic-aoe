using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AllyStrategy250Tests
    {
        const int Ally=2;

        static World CreateWorld(string civilization="france")
        {
            var world=new World(Catalog.Load(),4702,new[]{"coast","coast",civilization,"ottoman"},
                new[]{0,1,0,1},5,MapTopology.Frontier);
            world.Players[Ally].age=2;
            world.Players[Ally].resources=new Cost();
            foreach(var guardian in world.Entities.Where(World.Guardian).ToArray())world.Remove(guardian);
            world.Fog.Reveal(Ally,world.OpeningTownPosition(Ally),30);
            return world;
        }

        static GameCommand Strategy(AllyStrategy strategy,int ally=Ally)
            =>new GameCommand{player=0,target=ally,index=(int)strategy,kind=CommandKind.SetAllyStrategy};

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static AiArmyPlan072Snapshot Army(MatchSimulation match)
            =>match.CaptureState().controllers.Single(ai=>ai.player==Ally).armyPlan;

        static MatchSimulation Stage(World world,int count)
        {
            var match=new MatchSimulation(world,Ally);
            Assert.IsTrue(match.Step());
            var plan=Army(match);
            Assert.IsTrue(plan.hasStage,"Fixture needs the AI's reachable rally point");
            AddStagedSoldiers(world,plan.stage,count);
            return match;
        }

        static void AddStagedSoldiers(World world,Vector2 stage,int count)
        {
            var slots=world.Navigation.FormationSlots(stage,count,1.85f);
            Assert.AreEqual(count,slots.Count);
            int[] ids=slots.Select(p=>world.Spawn("musketeer",Ally,p).id).ToArray();
            Accept(world.Issue(new GameCommand{player=Ally,kind=CommandKind.Order,actors=ids,order=OrderKind.Hold}));
            world.Fog.Tick(world.Entities);
        }

        [TestCase(AllyStrategy.Rush,4,7)]
        [TestCase(AllyStrategy.Balanced,6,6)]
        public void RushSendsThreeWaitingReinforcementsAfterSettingAsideTwoGuards(AllyStrategy strategy,int firstWave,int reinforced)
        {
            var world=CreateWorld();
            var match=Stage(world,firstWave);
            Accept(match.Issue(Strategy(strategy)));
            var expedition=NextReview(match);
            Assert.AreEqual(firstWave,expedition.wave.Length);
            AddStagedSoldiers(world,expedition.stage,5);
            var later=NextReview(match);
            Assert.AreEqual(2,later.guards.Length);
            Assert.AreEqual(reinforced,later.wave.Length);
            Assert.AreEqual(reinforced>firstWave,world.Events.Any(e=>e.player==Ally&&e.kind=="AIArmyReinforcement"&&e.amount==3));
        }

        static AiArmyPlan072Snapshot NextReview(MatchSimulation match)
        {
            float boundary=Army(match).reviewAt;
            for(int step=0;step<180;step++)
            {
                Assert.IsTrue(match.Step());
                var state=Army(match);
                if(state.reviewAt>boundary)return state;
            }
            Assert.Fail("AI did not reach the next army review");
            return null;
        }

        [TestCase(AllyStrategy.Rush,4,4,0)]
        [TestCase(AllyStrategy.Balanced,4,0,0)]
        [TestCase(AllyStrategy.Balanced,6,6,0)]
        [TestCase(AllyStrategy.Turtle,6,0,0)]
        [TestCase(AllyStrategy.Turtle,10,6,4)]
        public void FirstDepartureAndRetainedGuardsFollowTheRequestedStrategy(AllyStrategy strategy,int assembled,int dispatched,int guards)
        {
            var world=CreateWorld();
            var match=Stage(world,assembled);
            Accept(match.Issue(Strategy(strategy)));
            var result=NextReview(match);
            Assert.AreEqual(dispatched,result.wave.Length);
            Assert.AreEqual(guards,result.guards.Length);
            Assert.AreEqual(dispatched==0?AiArmyPhase072.Muster:AiArmyPhase072.March,result.phase);
            Assert.AreEqual(dispatched>0,world.Events.Any(e=>e.player==Ally&&e.kind=="Command"&&e.message.StartsWith("AttackMove")));
            if(dispatched>0)
                Assert.IsTrue(result.wave.All(id=>world.Get(id).orders.Peek().kind==OrderKind.AttackMove));
            Assert.IsTrue(result.guards.All(id=>world.Get(id).hold),"Local guards stay at the rally point");
        }

        [Test] public void AVisibleHomeRaidRecallsARushAndATreatyBlocksItsDeparture()
        {
            var world=CreateWorld();
            var rushed=Stage(world,4);
            Accept(rushed.Issue(Strategy(AllyStrategy.Rush)));
            Assert.AreEqual(AiArmyPhase072.March,NextReview(rushed).phase);
            float next=Army(rushed).reviewAt;
            while(world.Time<next-.2f)Assert.IsTrue(rushed.Step());
            var home=world.OpeningTownPosition(Ally);
            var town=world.Entities.Single(e=>e.Alive&&e.owner==Ally&&e.def.id=="town");
            var raiders=Enumerable.Range(0,4).Select(i=>world.Spawn("musketeer",1,
                world.Navigation.NearestWalkable(home+new Vector2(-8,-3+i*2)))).ToArray();
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,actors=raiders.Select(e=>e.id).ToArray(),order=OrderKind.Hold}));
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(raiders.Any(raider=>world.IsVisible(Ally,raider)&&world.CanAttackTarget(raider,town)));
            Assert.AreEqual(AiArmyPhase072.Defend,NextReview(rushed).phase);
            Assert.IsTrue(world.Events.Any(e=>e.player==Ally&&e.kind=="AIArmyPhase"&&e.message.Contains("Visible military")));

            var treaty=CreateWorld();
            Accept(treaty.ConfigureMapObjective("treaty_10"));
            var preparing=Stage(treaty,6);
            Accept(preparing.Issue(Strategy(AllyStrategy.Rush)));
            Assert.AreEqual(AiArmyPhase072.Muster,NextReview(preparing).phase);
            Assert.IsFalse(treaty.Events.Any(e=>e.player==Ally&&e.kind=="Command"&&e.message.StartsWith("AttackMove")));
        }

        [Test] public void TurtlePaysForAndCompletesTwoWatchtowersWhileRushUsesNoTowerBudget()
        {
            var fortified=CreateWorld();
            var rushed=World.Restore(fortified.Rules,fortified.CaptureState());
            var turtle=new MatchSimulation(fortified,Ally);
            var rush=new MatchSimulation(rushed,Ally);
            fortified.Players[Ally].resources=rushed.Players[Ally].resources=new Cost(2000,2500,2000);
            Accept(turtle.Issue(Strategy(AllyStrategy.Turtle)));
            Accept(rush.Issue(Strategy(AllyStrategy.Rush)));
            for(int i=0;i<1300;i++)
            {
                Assert.IsTrue(turtle.Step());
                Assert.IsTrue(rush.Step());
            }
            var defenses=fortified.Entities.Where(s=>s.Alive&&s.owner==Ally&&s.def.id=="tower").ToArray();
            Assert.AreEqual(2,defenses.Length);
            Assert.IsTrue(defenses.All(s=>s.Complete));
            Assert.AreEqual(2,fortified.Events.Count(e=>e.player==Ally&&e.kind=="Payment"&&e.message.StartsWith("Foundation Watchtower")));
            Assert.IsTrue(defenses.All(s=>fortified.Events.Any(e=>e.kind=="BuildingComplete"&&e.entity==s.id)));
            Assert.IsFalse(rushed.Events.Any(e=>e.player==Ally&&e.kind=="Payment"&&e.message.StartsWith("Foundation Watchtower")));
        }

        [Test] public void StrategyRejectsExplorationAgeHumanEnemiesAndPausedCommands()
        {
            var world=CreateWorld();
            var match=new MatchSimulation(world,Ally,1);
            Assert.IsFalse(match.Issue(Strategy(AllyStrategy.Rush,1)).accepted);
            Assert.IsFalse(new MatchSimulation(world,1).Issue(Strategy(AllyStrategy.Rush)).accepted);
            Assert.IsFalse(match.Issue(Strategy((AllyStrategy)99)).accepted);
            world.Players[Ally].age=1;
            Assert.IsFalse(match.Issue(Strategy(AllyStrategy.Turtle)).accepted);
            world.Players[Ally].age=2;
            world.Paused=true;
            Assert.IsFalse(match.Issue(Strategy(AllyStrategy.Turtle)).accepted);
            world.Paused=false;
            Accept(match.Issue(Strategy(AllyStrategy.Rush)));
            Accept(match.Issue(Strategy(AllyStrategy.Turtle)));
            Assert.AreEqual(AllyStrategy.Turtle,Army(match).allyStrategy);
            Accept(match.Issue(Strategy(AllyStrategy.Balanced)));
            Assert.AreEqual(AllyStrategy.Balanced,Army(match).allyStrategy);
        }

        [Test] public void SavesAndReplaysKeepThePolicyAndItsExistingExpedition()
        {
            var world=CreateWorld();
            var match=Stage(world,4);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","ally-strategy-test","ally-strategy-engine");
            using var recorder=new ReplayRecorder(match,identity,segmentId:"ally-strategy-250",anchorInterval:20);
            Accept(recorder.Issue(Strategy(AllyStrategy.Rush)));
            var dispatched=NextReview(match);
            Assert.AreEqual(4,dispatched.wave.Length);
            Accept(recorder.Issue(Strategy(AllyStrategy.Turtle)));
            string file=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".json");
            try
            {
                MatchSaveStore.Write(file,new SavedMatch{world=world.CaptureState(),simulation=match.CaptureState(),matchId="ally-strategy"});
                var save=MatchSaveStore.Read(file);
                var restored=MatchSimulation.Restore(World.Restore(world.Rules,save.world),save.simulation);
                var ongoing=NextReview(restored);
                Assert.AreEqual(AllyStrategy.Turtle,ongoing.allyStrategy);
                CollectionAssert.AreEqual(dispatched.wave,ongoing.wave);
                NextReview(match);
                using var replay=new ReplaySession(world.Rules,recorder.Capture(),identity);
                replay.Advance(370);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(replay.World,replay.Simulation));
            }
            finally{File.Delete(file);}
        }
    }
}
