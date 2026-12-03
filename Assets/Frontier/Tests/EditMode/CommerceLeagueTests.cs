using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class CommerceLeagueTests
    {
        static World Fixture(int cap=3)
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",cap);
            Accept(world.ConfigureMapObjective(World.CommerceLeagueMode));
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
    }
}
