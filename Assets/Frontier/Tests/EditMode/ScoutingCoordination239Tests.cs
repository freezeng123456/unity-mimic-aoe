using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ScoutingCoordination239Tests
    {
        private static readonly Vector2 Field=new Vector2(37,57);

        [Test]
        public void AlliedScoutsDivideTheSameFrontierAndShareTheResultingVision()
        {
            var (world,first,second)=AlliedScouts();
            int before=Explored(world,0);
            Assign(world,first);
            Assign(world,second);
            world.Tick();
            var a=first.orders.Peek();
            var b=second.orders.Peek();
            Assert.IsTrue(a.hasResolvedPoint&&b.hasResolvedPoint);
            float separation=Vector2.Distance(a.resolvedPoint,b.resolvedPoint);
            for(int i=0;i<300;i++)world.Tick();
            int revealed=Explored(world,0)-before;
            Debug.Log($"SCOUT_COORDINATION separation={separation:F2} newlyExplored={revealed} observer1={Explored(world,2)-before}");
            Assert.That(separation,Is.GreaterThan(14),"Both allies start near the same frontier and should cover different sectors.");
            Assert.Greater(revealed,0);
            Assert.AreEqual(Explored(world,0),Explored(world,2));
        }

        [Test]
        public void ResumedScoutsWithTheSameDestinationDeconflictWithoutDroppingTheEarlierLeg()
        {
            var (world,first,second)=AlliedScouts();
            Assign(world,first);
            Assign(world,second);
            world.Tick();
            var firstLeg=first.orders.Peek();
            var secondLeg=second.orders.Peek();
            var committed=firstLeg.resolvedPoint;
            secondLeg.resolvedPoint=committed;
            secondLeg.destinationRetryAt=world.Time;
            var cold=World.Restore(world.Rules,world.CaptureState());
            var earlier=cold.Get(first.id);
            var later=cold.Get(second.id);
            cold.Tick();

            Assert.AreEqual(committed,earlier.orders.Peek().resolvedPoint);
            Assert.That(Vector2.Distance(committed,later.orders.Peek().resolvedPoint),Is.GreaterThan(14));
            Assert.IsTrue(later.orders.Peek().hasResolvedPoint);
        }

        [Test]
        public void RetreatUsesKnownGroundAndRestoresItsPurpose()
        {
            var (world,first,_)=AlliedScouts();
            var attacker=world.Spawn("musketeer",1,first.position+Vector2.up*7);
            attacker.attackReadyAt=100;
            attacker.hold=true;
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0,attacker));
            Assign(world,first);
            world.Tick();

            var order=first.orders.Peek();
            Assert.IsTrue(order.hasResolvedPoint);
            Assert.IsTrue(order.scoutRetreat);
            Assert.AreNotEqual(VisibilityState.Unexplored,world.Fog.At(0,order.resolvedPoint));
            Assert.Greater(Vector2.Distance(order.resolvedPoint,attacker.position),Vector2.Distance(first.position,attacker.position));
            var cold=World.Restore(world.Rules,world.CaptureState());
            Assert.IsTrue(cold.Get(first.id).orders.Peek().scoutRetreat);
        }

        private static (World world,EntityState first,EntityState second) AlliedScouts()
        {
            var world=new World(Catalog.Load(),314159,new[]{"france","ottoman","coast","river"},new[]{0,1,0,1},5,MapTopology.Frontier);
            foreach(var e in world.Entities.Where(e=>e.def.id!="town"))world.Remove(e);
            var first=world.Spawn("explorer",0,Field+Vector2.left);
            var second=world.Spawn("native_scout",2,Field+Vector2.right);
            world.Fog.Tick(world.Entities);
            return (world,first,second);
        }

        private static void Assign(World world,EntityState scout)
        {
            var order=world.Issue(new GameCommand{player=scout.owner,kind=CommandKind.Order,order=OrderKind.Scout,actors=new[]{scout.id}});
            Assert.IsTrue(order.accepted,order.reason);
        }

        private static int Explored(World world,int observer)
        {
            var fog=world.Fog.CaptureState();
            int area=128*128;
            return fog.Skip(observer*area).Take(area).Count(cell=>cell!=(int)VisibilityState.Unexplored);
        }
    }
}
