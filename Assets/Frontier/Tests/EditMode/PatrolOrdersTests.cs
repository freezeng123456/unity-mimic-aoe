using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PatrolOrdersTests
    {
        static World Fixture(string map=MapTopology.Frontier)
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",5,map);
            // Keep landmark battles separate from tests of route cycling and
            // the two deliberate contacts on the combat fixture.
            foreach(var guardian in world.Entities.Where(e=>e.Alive&&World.Guardian(e)).ToArray())world.Remove(guardian);
            return world;
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static CommandResult Patrol(World world,EntityState unit,Vector2 point,bool append=false)=>world.Issue(new GameCommand
            {player=unit.owner,kind=CommandKind.Order,order=OrderKind.Patrol,actors=new[]{unit.id},point=point,append=append});

        static void StepUntil(World world,EntityState unit,System.Func<bool> done,float seconds=25)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds/.1f)&&!done()&&!world.IsMatchEnded;i++)world.Tick(.1f);
            string orders=string.Join(", ",unit.orders.Select(order=>order.kind+" "+order.point));
            Assert.IsTrue(done(),$"Patrol condition not reached at {world.Time:0.0}s. Actor {unit.position} {unit.status}; target {unit.attackTarget}; path {unit.path.Count} to {unit.pathGoal}; next {orders}");
        }

        [Test] public void MultiWaypointPatrolReturnsToOriginAndRestartsAcrossSave()
        {
            var world=Fixture();
            var unit=world.Spawn("musketeer",0,new Vector2(32,46));
            var origin=unit.position;
            Accept(Patrol(world,unit,new Vector2(46,46)));
            var first=unit.orders.Peek().point;
            Accept(Patrol(world,unit,new Vector2(47,57),append:true));
            var second=unit.orders.ElementAt(1).point;
            CollectionAssert.AreEqual(new[]{first,second,origin},unit.orders.Select(order=>order.point));
            Assert.IsFalse(Patrol(world,unit,second,append:true).accepted);
            StepUntil(world,unit,()=>unit.orders.Peek().point==second);
            var saved=world.CaptureState();
            var restored=World.Restore(world.Rules,saved);
            var copy=restored.Get(unit.id);
            StepUntil(restored,copy,()=>copy.orders.Peek().kind==OrderKind.PatrolOrigin);
            StepUntil(restored,copy,()=>copy.orders.Peek().point==first);
            Assert.That(Vector2.Distance(copy.position,origin),Is.LessThan(1.3f));
            StepUntil(restored,copy,()=>copy.orders.Peek().point==second);
            Assert.That(Vector2.Distance(copy.position,first),Is.LessThan(1.3f));
            Accept(restored.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Stop,actors=new[]{copy.id},append=true}));
            Assert.AreEqual(0,copy.orders.Count);

            // A route segment without its origin must never restore as a patrol.
            saved.entities.Single(e=>e.state.id==unit.id).orders=saved.entities.Single(e=>e.state.id==unit.id)
                .orders.Where(order=>order.kind!=OrderKind.PatrolOrigin).ToArray();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,saved));
        }

        [Test] public void PatrolReengagesOnTheReturnLegAndResumesAfterCombat()
        {
            var world=Fixture();
            var unit=world.Spawn("musketeer",0,new Vector2(33,47));
            Vector2 origin=unit.position;
            Accept(Patrol(world,unit,new Vector2(49,47)));
            Vector2 far=unit.orders.Peek().point;
            var ambusher=world.Spawn("villager",1,new Vector2(43,49));
            ambusher.hp=10;
            world.Fog.Tick(world.Entities);
            StepUntil(world,unit,()=>!ambusher.Alive);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==unit.id&&e.target==ambusher.id));
            StepUntil(world,unit,()=>unit.orders.Peek().kind==OrderKind.PatrolOrigin);
            var follower=world.Spawn("villager",1,new Vector2(41,48));
            follower.hp=10;
            world.Fog.Tick(world.Entities);
            StepUntil(world,unit,()=>!follower.Alive);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==unit.id&&e.target==follower.id));
            StepUntil(world,unit,()=>unit.orders.Peek().point==far);
            Assert.That(Vector2.Distance(unit.position,origin),Is.LessThan(1.3f));
        }

        [Test] public void PatrolLeavesEnemiesOutsideItsRouteForAnExplicitAttack()
        {
            var world=Fixture();
            var unit=world.Spawn("pike",0,new Vector2(32,46));
            var distant=world.Spawn("villager",1,new Vector2(39,56));
            distant.hp=10;
            Accept(Patrol(world,unit,new Vector2(46,46)));
            bool observed=false;
            for(int i=0;i<120;i++)
            {
                world.Tick(.1f);
                observed|=world.IsVisible(0,distant);
            }
            Assert.IsTrue(observed,"The patrol had an opportunity to see the enemy");
            Assert.IsTrue(distant.Alive);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==unit.id&&e.target==distant.id));
            world.Fog.Reveal(0,distant.position,2);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{unit.id},target=distant.id}));
            StepUntil(world,unit,()=>!distant.Alive);
        }

        [Test] public void QueuedMoveTakesOverAfterCurrentPatrolLeg()
        {
            var world=Fixture();
            var unit=world.Spawn("musketeer",0,new Vector2(33,47));
            Accept(Patrol(world,unit,new Vector2(48,47)));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{unit.id},point=new Vector2(44,57),append=true}));
            var worldCopy=World.Restore(world.Rules,world.CaptureState());
            var copy=worldCopy.Get(unit.id);
            StepUntil(worldCopy,copy,()=>copy.orders.Peek().kind==OrderKind.Move);
            Assert.AreEqual(1,copy.orders.Count);
            StepUntil(worldCopy,copy,()=>copy.orders.Count==0);
        }

        [Test] public void NavalPatrolUsesWaterAndMixedSelectionOnlyOrdersCompatibleActors()
        {
            var world=Fixture(MapTopology.River);
            var ship=world.Spawn("gunboat",0,new Vector2(64,24));
            var soldier=world.Spawn("musketeer",0,new Vector2(32,45));
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            Assert.IsFalse(Patrol(world,ship,new Vector2(32,42)).accepted);
            Assert.IsFalse(Patrol(world,worker,new Vector2(32,42)).accepted);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Patrol,
                actors=new[]{soldier.id,worker.id,ship.id},point=new Vector2(64,32),formation=MovementFormation.Column}));
            Assert.AreEqual(0,soldier.orders.Count);
            Assert.AreEqual(0,worker.orders.Count);
            Assert.AreEqual(2,ship.orders.Count);
            Assert.IsTrue(ship.orders.All(order=>world.IsWater(order.point)));
            StepUntil(world,ship,()=>ship.orders.Peek().kind==OrderKind.PatrolOrigin);
            StepUntil(world,ship,()=>ship.orders.Peek().kind==OrderKind.Patrol);
        }

        [Test] public void FormationPatrolAssignsSeparateOriginAndDestinationPerSoldier()
        {
            var world=Fixture();
            var units=Enumerable.Range(0,4).Select(i=>world.Spawn("musketeer",0,new Vector2(34,41+i*2))).ToArray();
            var origins=units.Select(unit=>unit.position).ToArray();
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Patrol,
                actors=units.Select(unit=>unit.id).ToArray(),point=new Vector2(47,44),formation=MovementFormation.Line}));
            Assert.AreEqual(units.Length,units.Select(unit=>unit.orders.Peek().point).Distinct().Count());
            CollectionAssert.AreEqual(origins,units.Select(unit=>unit.orders.Last().point));
        }
    }
}
