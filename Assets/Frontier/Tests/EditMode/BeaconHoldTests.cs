using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class BeaconHoldTests
    {
        [TestCase(MapTopology.Frontier,2)]
        [TestCase(MapTopology.Winding,2)]
        [TestCase(MapTopology.Highlands,4)]
        public void StandardMapOffersAccessibleDryCaptureGround(string map,int players)
        {
            var world=NewWorld(map,players);
            Start(world);
            var center=world.MapObjective.center;
            Assert.IsFalse(world.IsWater(center));
            Assert.IsTrue(world.Navigation.IsWalkable(center,2.5f));
            world.Players[0].resources=new Cost(999,999,999);
            StringAssert.Contains("capture ground",world.CanBuild(0,"house",center));
            for(int slot=0;slot<players;slot++)
            {
                Assert.IsTrue(world.TryAiObjectiveDestination(slot,out var destination));
                Assert.AreEqual(center,destination);
            }
        }

        [Test]
        public void SeparatedIslandsRejectACommonLandObjective()
        {
            var world=NewWorld(MapTopology.GeneratedStrait,2);
            Assert.IsTrue(world.Layout.RequiresTransport);
            Assert.IsFalse(world.ConfigureMapObjective(World.BeaconHoldMode).accepted);
            Assert.AreEqual("elimination",world.MapObjective.mode);
        }

        [Test]
        public void AlliedHandoffAndContestationSurviveRestoreBeforeRivalVictory()
        {
            var world=NewWorld(MapTopology.Frontier,4);
            Start(world);
            var state=world.MapObjective;
            world.Spawn("villager",0,state.center);
            world.Tick(1);
            Assert.AreEqual(-1,state.player,"Villagers cannot claim the beacon.");
            var blue=HoldPike(world,0,Vector2.left*3);
            world.Tick(12);
            Assert.AreEqual(12,state.progress,.01f);
            world.Remove(blue);
            var green=HoldPike(world,2,Vector2.left*3);
            world.Tick(3);
            Assert.AreEqual(2,state.player);
            Assert.AreEqual(15,state.progress,.01f,"A teammate holds the same clock.");
            var red=HoldPike(world,1,Vector2.right*3);
            world.Tick(9);
            Assert.IsTrue(state.contested);
            Assert.AreEqual(15,state.progress,.01f);

            world=World.Restore(world.Rules,world.CaptureState());
            state=world.MapObjective;
            Assert.AreEqual(2,state.player);
            Assert.IsTrue(state.contested);
            world.Remove(world.Get(green.id));
            world.Tick(1);
            Assert.AreEqual(1,state.player);
            Assert.IsFalse(state.contested);
            Assert.AreEqual(1,state.progress,.01f,"The other team starts its own full clock.");
            Assert.IsTrue(world.Get(red.id).Alive);
            for(int i=0;i<World.BeaconHoldSeconds&&!world.IsMatchEnded;i++)world.Tick(1);

            Assert.AreEqual(1,world.Winner);
            Assert.AreEqual("won",state.status);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="MapObjectiveWon"));
            Assert.AreEqual(World.BeaconHoldSeconds,state.progress);
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()));
        }

        [Test]
        public void EmptyBeaconLosesItsClockAndEliminationStillEndsTheMatch()
        {
            var world=NewWorld(MapTopology.Frontier,2);
            Start(world);
            var soldier=HoldPike(world,0,Vector2.left);
            world.Tick(8);
            Assert.AreEqual(8,world.MapObjective.progress);
            world.Remove(soldier);
            world.Tick(2);
            Assert.AreEqual(0,world.MapObjective.progress);
            Assert.AreEqual(-1,world.MapObjective.player);
            Assert.IsTrue(world.Issue(new GameCommand{player=1,kind=CommandKind.Resign}).accepted);
            Assert.AreEqual(0,world.Winner);
            Assert.AreEqual("ended",world.MapObjective.status);
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()));
        }

        [Test]
        public void FrenchAndOttomanAiReachTheBeaconFromAnUnmodifiedOpening()
        {
            var world=NewWorld(MapTopology.Frontier,2);
            Start(world);
            var simulation=new MatchSimulation(world,0,1);
            for(int step=0;step<7500&&!world.IsMatchEnded;step++)
            {
                simulation.Step();
                if(world.Events.Any(e=>e.kind=="MapObjectiveContest"&&e.message=="Signal beacon contested"))break;
            }
            var control=world.Events.FirstOrDefault(e=>e.kind=="MapBeaconControl"&&e.player>=0);
            var contest=world.Events.FirstOrDefault(e=>e.kind=="MapObjectiveContest"&&e.message=="Signal beacon contested");
            Assert.IsNotNull(control,"A real AI army must move onto the objective.");
            Assert.IsNotNull(contest,"Both AI armies must actually arrive and contest the beacon.");
            Debug.Log($"BEACON_AI center={world.MapObjective.center} first=P{control.player+1}@{control.time:F1}s contest={contest.time:F1}s");
        }

        private static World NewWorld(string map,int count)
        {
            var civs=new[]{"france","ottoman","coast","river"}.Take(count).ToArray();
            return new World(Catalog.Load(),314159,civs,new[]{0,1,0,1}.Take(count).ToArray(),5,map);
        }

        private static void Start(World world)
        {
            var result=world.ConfigureMapObjective(World.BeaconHoldMode);
            Assert.IsTrue(result.accepted,result.reason);
            Assert.AreEqual(-1,world.MapObjective.player);
        }

        private static EntityState HoldPike(World world,int player,Vector2 offset)
        {
            var unit=world.Spawn("pike",player,world.MapObjective.center+offset);
            unit.hold=true;
            unit.attackReadyAt=10000;
            return unit;
        }
    }
}
