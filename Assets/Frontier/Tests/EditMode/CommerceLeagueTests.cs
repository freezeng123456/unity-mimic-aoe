using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class CommerceLeagueTests
    {
        static World Fixture(int cap=3,string mode=World.CommerceLeagueMode)
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",cap);
            Accept(world.ConfigureMapObjective(mode));
            return world;
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static EntityState Town(World world,int player)=>world.Entities.First(e=>e.Alive&&e.owner==player&&e.def.id=="town");
        static EntityState Market(World world,int player)=>world.Spawn("market",player,Town(world,player).position+new Vector2(0,9));
        static CommandResult Fund(World world,int player,EntityState market,string item="food")=>world.Issue(new GameCommand
            {player=player,kind=CommandKind.FundCommerceContract,actors=new[]{market.id},item=item});
        static void Step(World world,int seconds)
        {for(int i=0;i<seconds&&!world.IsMatchEnded;i++)world.Tick(1);}

        [Test] public void TruceBlocksDirectAndAutomaticEnemyAttacksAndKeepsOtherModesSeparate()
        {
            var world=Fixture();
            var position=Town(world,0).position+new Vector2(0,13);
            var soldier=world.Spawn("musketeer",0,position);
            var rival=world.Spawn("musketeer",1,position+Vector2.right*4);
            world.Fog.Reveal(0,rival.position,8);
            var order=new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{soldier.id},target=rival.id};
            Assert.IsTrue(world.TreatyActive);
            Assert.IsFalse(world.Issue(order).accepted);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.AttackMove,
                actors=new[]{soldier.id},point=position+Vector2.right*2}));
            world.Tick(.1f);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==soldier.id&&e.target==rival.id));
            var ordinary=new World(world.Rules,civ0:"france",civ1:"ottoman");
            Assert.IsFalse(ordinary.TreatyActive);
            Assert.IsFalse(Fund(ordinary,0,Market(ordinary,0)).accepted);
            var earlierJson=JsonUtility.ToJson(ordinary.CaptureState()).Replace(",\"commerceLedgers\":[]","");
            var earlier=JsonUtility.FromJson<WorldSnapshot>(earlierJson);
            Assert.AreEqual("elimination",World.Restore(world.Rules,earlier).MapObjective.mode);
        }

        [Test] public void ActualGatheringProducesScoreWithoutCountingOpeningStockOrUncollectedCrates()
        {
            var world=Fixture();
            var player=world.Players[0];
            var worker=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            var crate=world.Entities.First(e=>e.Alive&&e.owner==0&&e.def.id=="crate_food");
            world.Fog.Reveal(0,crate.position,10);
            Assert.AreEqual(0,world.CommercePlayerScore(0));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{worker.id},target=crate.id}));
            for(int i=0;i<350&&player.gathered.food<20;i++)world.Tick(.1f);
            Assert.GreaterOrEqual(player.gathered.food,20);
            Assert.AreEqual(Mathf.FloorToInt(player.gathered.food*.25f),world.CommercePlayerScore(0));
        }

        [Test] public void ContractDebitsOnceAndItsQuoteRecoversAfterColdRestore()
        {
            var world=Fixture();
            var player=world.Players[0];
            var market=Market(world,0);
            player.resources=new Cost(2000,1000,1000);
            Assert.IsFalse(Fund(world,0,market).accepted);
            player.age=2;
            Assert.IsFalse(Fund(world,0,market,"oil").accepted);
            Assert.IsFalse(Fund(world,0,Market(world,1)).accepted);
            Accept(Fund(world,0,market));
            Assert.AreEqual(1600,player.resources.food);
            Assert.AreEqual(800,world.CommercePlayerScore(0));
            Assert.AreEqual(315,world.CommerceContractQuote(0,ResourceKind.Food));
            Assert.AreEqual(400,world.CommerceContractQuote(0,ResourceKind.Wood));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="CommerceContractFunded"));
            var cold=World.Restore(world.Rules,world.CaptureState());
            Step(cold,40);
            Assert.AreEqual(359,cold.CommerceContractQuote(0,ResourceKind.Food));
            Accept(Fund(cold,0,cold.Get(market.id)));
            Assert.AreEqual(1200,cold.Players[0].resources.food);
            Assert.AreEqual(1159,cold.CommercePlayerScore(0));
        }

        [Test] public void SameStepMilestonesShareFirstPlaceAndAreSettledOnlyOnce()
        {
            var world=Fixture();
            world.Players[0].gathered=new Cost(1200,900,0);
            world.Players[1].gathered=new Cost(1200,0,0);
            world.Tick(.1f);
            Assert.AreEqual(World.CommerceFirstAward,world.CommerceMilestoneAward(0,ResourceKind.Food));
            Assert.AreEqual(World.CommerceFirstAward,world.CommerceMilestoneAward(1,ResourceKind.Food));
            world.Players[1].tradeIncome=new Cost(0,900,0);
            world.Tick(.1f);
            Assert.AreEqual(World.CommerceFinishAward,world.CommerceMilestoneAward(1,ResourceKind.Wood));
            var cold=World.Restore(world.Rules,world.CaptureState());
            Step(cold,3);
            Assert.AreEqual(4,cold.Events.Count(e=>e.kind=="CommerceMilestone"));
        }

        [Test] public void EarlyVictoryRequiresFinalAgeAndAContinuousLead()
        {
            var world=Fixture(2);
            world.Players[0].gathered=new Cost(12000,0,0);
            Step(world,5);
            Assert.AreEqual(-1,world.MapObjective.player,"A substantial lead alone cannot start the clock");
            world.Players[0].age=2;
            Step(world,45);
            Assert.AreEqual(0,world.MapObjective.player);
            Assert.That(world.MapObjective.progress,Is.InRange(43,45));
            world.Players[1].gathered=new Cost(8000,0,0);
            Step(world,1);
            Assert.AreEqual(0,world.MapObjective.progress);
            Assert.AreEqual(-1,world.MapObjective.player);
            world.Players[0].gathered=new Cost(16000,0,0);
            Step(world,45);
            Assert.AreEqual(-1,world.Winner);
            var cold=World.Restore(world.Rules,world.CaptureState());
            Step(cold,47);
            Assert.AreEqual(0,cold.Winner);
            Assert.AreEqual(World.CommerceLeadSeconds,cold.MapObjective.progress);
            Assert.AreEqual("Commerce League lead secured",cold.MapObjective.reason);
        }

        [Test] public void DeadlineUsesPerSeatTeamScoresAndCanDraw()
        {
            var world=new World(Catalog.Load(),314159,new[]{"france","ottoman","portuguese"},new[]{0,0,1},3,MapTopology.GeneratedRiver);
            Accept(world.ConfigureMapObjective(World.CommerceLeagueMode));
            world.Players[0].gathered=new Cost(2000,0,0);
            world.Players[1].gathered=new Cost(2000,0,0);
            world.Players[2].gathered=new Cost(4600,0,0);
            world.Time=World.CommerceLeagueSeconds-.5f;
            world.Tick(.5f);
            Assert.AreEqual(2,world.Winner,"A two-player team sums to more points but has a lower score per seat");
            Assert.AreEqual("Commerce League time limit",world.MapObjective.reason);
            Assert.AreEqual(2,World.Restore(world.Rules,world.CaptureState()).Winner);

            var tied=Fixture();
            tied.Time=World.CommerceLeagueSeconds-.5f;
            tied.Tick(.5f);
            Assert.AreEqual(-2,tied.Winner);
            Assert.IsTrue(tied.TreatyActive,"The truce must include the terminal tick");
        }

        [Test] public void PublishedPresetsAreAvailableAndUnknownRulesAreRejected()
        {
            CollectionAssert.AreEqual(new[]{10,20,30,40,60},World.CommerceLeagueRules.Where(rule=>rule.Minutes>0).Select(rule=>rule.Minutes));
            CollectionAssert.AreEqual(new[]{10000,30000,100000,250000,500000,750000},
                World.CommerceLeagueRules.Where(rule=>rule.ScoreTarget>0).Select(rule=>rule.ScoreTarget));
            var ordinary=new World(Catalog.Load());
            foreach(var rule in World.CommerceLeagueRules)
                Assert.AreEqual("",ordinary.MapObjectiveAvailability(rule.Id),rule.Id);
            Assert.IsFalse(ordinary.ConfigureMapObjective("commerce_score_0").accepted);
            Assert.IsFalse(ordinary.ConfigureMapObjective("commerce_time_12").accepted);
            Assert.AreEqual("elimination",ordinary.MapObjective.mode);
        }

        [TestCase(10)]
        [TestCase(30)]
        [TestCase(60)]
        public void ConfiguredClockDeterminesVictoryAfterAFreshRestore(int minutes)
        {
            string mode=World.CommerceLeagueRules.Single(rule=>rule.Minutes==minutes).Id;
            var world=Fixture(mode:mode);
            int deadline=minutes*60;
            world.Players[0].gathered=new Cost(1500,0,0);
            world.Time=deadline-1;
            world.Tick(.5f);
            Assert.IsFalse(world.IsMatchEnded);
            Assert.AreEqual(.5f,world.TreatyRemainingSeconds);
            var restored=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(mode,restored.MapObjective.mode);
            restored.Tick(.5f);
            Assert.AreEqual(0,restored.Winner);
            Assert.AreEqual(deadline,restored.MapObjective.elapsed);
            Assert.AreEqual("Commerce League time limit",restored.MapObjective.reason);
        }

        [Test] public void AScoreTieContinuesUntilAPaidContractBreaksItAndReplaysTheResult()
        {
            const int target=10000;
            string mode=World.CommerceLeagueRules.Single(rule=>rule.ScoreTarget==target).Id;
            var world=Fixture(mode:mode);
            foreach(var player in world.Players)
            {
                player.age=2;
                player.gathered=new Cost((target-400-World.CommerceFirstAward)*4,0,0);
            }
            var market=Market(world,0);
            world.Players[0].resources=new Cost(400,0,0);
            world.Tick(.1f);
            world.Time=World.CommerceLeagueSeconds+5;
            world.Tick(.1f);
            Assert.IsTrue(world.TreatyActive);
            Assert.IsTrue(float.IsPositiveInfinity(world.TreatyRemainingSeconds));
            Assert.IsFalse(world.IsMatchEnded);
            Assert.AreEqual(target,world.CommerceTeamScore(0));
            Assert.AreEqual(target,world.CommerceTeamScore(1));

            var match=new MatchSimulation(world);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","league-preset-test","league-preset-test-engine");
            using var recorder=new ReplayRecorder(match,identity,segmentId:"league-preset-253");
            Accept(recorder.Issue(new GameCommand{player=0,kind=CommandKind.FundCommerceContract,actors=new[]{market.id},item="food"}));
            Assert.AreEqual(0,world.Players[0].resources.food);
            Assert.IsTrue(match.Step());
            Assert.AreEqual(0,world.Winner);
            Assert.AreEqual("Commerce League score target reached",world.MapObjective.reason);
            var save=world.CaptureState();
            Assert.AreEqual(0,World.Restore(world.Rules,save).Winner);
            save.players[0].state.gathered=default;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,save));

            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".replay.json");
            try
            {
                ReplayStore.Write(path,recorder.Capture(),world.Rules,identity);
                using var replay=new ReplaySession(world.Rules,ReplayStore.Read(path,world.Rules,identity),identity);
                replay.Advance(5);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.AreEqual(mode,replay.World.MapObjective.mode);
                Assert.AreEqual(0,replay.World.Winner);
                Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(replay.World,replay.Simulation));
            }
            finally{File.Delete(path);}
        }

        [TestCase(180f,500)]
        [TestCase(180.5f,250)]
        [TestCase(285.5f,125)]
        [TestCase(390.5f,0)]
        public void AFirstPlaceFoodFinishUsesTheBestTierStillOpen(float finish,int expected)
        {
            var world=Fixture();
            world.Time=finish-.5f;
            world.Players[0].gathered=new Cost(World.CommerceMilestoneTarget(ResourceKind.Food),0,0);
            world.Tick(.5f);
            Assert.AreEqual(expected,world.CommerceMilestoneAward(0,ResourceKind.Food));
            Assert.AreEqual(expected>0?1:0,world.CommerceMilestonePlace(0,ResourceKind.Food));
            Assert.AreEqual(expected>0?finish:0,world.CommerceMilestoneTime(0,ResourceKind.Food));
            Assert.AreEqual(300+expected,world.CommercePlayerScore(0));
        }

        [Test] public void TiedFirstPlacesSkipSecondAndLeaveOneThirdPlace()
        {
            var world=new World(Catalog.Load(),314159,new[]{"france","ottoman","portuguese","coast"},
                new[]{0,1,0,1},3,MapTopology.GeneratedRiver);
            Accept(world.ConfigureMapObjective(World.CommerceLeagueMode));
            for(int player=0;player<2;player++)world.Players[player].gathered=new Cost(0,900,0);
            world.Tick(.1f);
            for(int player=0;player<2;player++)
            {
                Assert.AreEqual(1,world.CommerceMilestonePlace(player,ResourceKind.Wood));
                Assert.AreEqual(500,world.CommerceMilestoneAward(player,ResourceKind.Wood));
            }
            world=World.Restore(world.Rules,world.CaptureState());
            world.Players[2].gathered=new Cost(0,900,0);
            world.Tick(.1f);
            Assert.AreEqual(3,world.CommerceMilestonePlace(2,ResourceKind.Wood));
            Assert.AreEqual(125,world.CommerceMilestoneAward(2,ResourceKind.Wood));
            world.Players[3].gathered=new Cost(0,900,0);
            world.Tick(.1f);
            Assert.AreEqual(0,world.CommerceMilestoneAward(3,ResourceKind.Wood));
            Assert.AreEqual(3,world.Events.Count(e=>e.kind=="CommerceMilestone"));
            var invalid=world.CaptureState();
            invalid.mapObjective.commerceLedgers[2].milestoneAwards=new Cost(0,500,0);
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,invalid));
        }

        [Test] public void RealGatheringCompletesARankedChallengeDuringFileBackedReplay()
        {
            var world=Fixture();
            var worker=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            var crate=world.Entities.First(e=>e.Alive&&e.owner==0&&e.def.id=="crate_food");
            world.Fog.Reveal(0,crate.position,10);
            world.Players[0].gathered=new Cost(1190,0,0);
            var match=new MatchSimulation(world);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","commerce-milestone","commerce-milestone-test-engine");
            using var recorder=new ReplayRecorder(match,identity,segmentId:"commerce-milestone-254",anchorInterval:20);
            Accept(recorder.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Gather,
                actors=new[]{worker.id},target=crate.id}));
            for(int i=0;i<350&&world.CommerceMilestoneAward(0,ResourceKind.Food)==0;i++)Assert.IsTrue(match.Step());
            Assert.AreEqual(500,world.CommerceMilestoneAward(0,ResourceKind.Food));
            float time=world.CommerceMilestoneTime(0,ResourceKind.Food);
            Assert.Greater(time,0);
            Assert.AreEqual(time,World.Restore(world.Rules,world.CaptureState()).CommerceMilestoneTime(0,ResourceKind.Food));
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".replay.json");
            try
            {
                ReplayStore.Write(path,recorder.Capture(),world.Rules,identity);
                using var replay=new ReplaySession(world.Rules,ReplayStore.Read(path,world.Rules,identity),identity);
                replay.Advance(match.StepCount+1);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.AreEqual(time,replay.World.CommerceMilestoneTime(0,ResourceKind.Food));
                Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(replay.World,replay.Simulation));
            }
            finally{File.Delete(path);}
        }

        [Test] public void LegacyReplaysStillAwardTheirFirstPrizeAfterTheNewDeadline()
        {
            var world=Fixture();
            var old=world.CaptureState();
            old.mapObjective.commerceMilestoneTimes=Array.Empty<float>();
            world=World.Restore(world.Rules,old);
            world.Time=500;
            world.Tick(.1f);
            world.Players[0].gathered=new Cost(1200,0,0);
            var match=new MatchSimulation(world);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","legacy-commerce-awards","commerce-milestone-test-engine");
            using var recorder=new ReplayRecorder(match,identity,segmentId:"legacy-commerce-awards");
            Assert.IsTrue(match.Step());
            Assert.AreEqual(World.CommerceFirstAward,world.CommerceMilestoneAward(0,ResourceKind.Food));

            string payload=JsonUtility.ToJson(recorder.Capture()).Replace(",\"commerceMilestoneTimes\":[]","");
            StringAssert.DoesNotContain("\"commerceMilestoneTimes\"",payload);
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".replay.json");
            try
            {
                File.WriteAllText(path,JsonUtility.ToJson(new SaveEnvelope{schema=1,payload=payload,sha256=SnapshotCodec.Hash(payload)}));
                using var replay=new ReplaySession(world.Rules,ReplayStore.Read(path,world.Rules,identity),identity);
                replay.Advance(2);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.IsFalse(replay.World.RankedCommerceMilestones);
                Assert.AreEqual(World.CommerceFirstAward,replay.World.CommerceMilestoneAward(0,ResourceKind.Food));
            }
            finally{File.Delete(path);}
        }
    }
}
