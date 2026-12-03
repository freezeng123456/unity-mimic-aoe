using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class MeleeSnareTests
    {
        private static readonly Vector2 Field=new Vector2(39,57);

        [Test]
        public void CavalryContactReducesRetreatDistanceAndTheOriginalOrderFinishesAfterRestore()
        {
            var world=Battlefield();
            var attacker=world.Spawn("hussar",1,Field);
            var defender=world.Spawn("musketeer",0,Field+Vector2.right*1.8f);
            defender.hold=true;
            defender.attackReadyAt=100;
            Attack(world,attacker,defender);
            Until(world,()=>world.MeleeSnareRemaining(defender)>0);
            Assert.AreEqual(World.MeleeSnareSeconds,world.MeleeSnareRemaining(defender),.01f);
            Assert.AreEqual(World.MeleeSnaredSpeed*defender.def.speed,world.Speed(defender),.01f);
            world.Remove(attacker);
            Vector2 destination=Field+Vector2.right*15;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{defender.id},point=destination}));

            var snapshot=world.CaptureState();
            var restored=World.Restore(world.Rules,snapshot);
            var reference=World.Restore(world.Rules,snapshot);
            var slowed=restored.Get(defender.id);
            var normal=reference.Get(defender.id);
            normal.meleeSnareUntil=0; // Same impact and order, with only the speed penalty removed.
            var start=slowed.position;
            for(int i=0;i<20;i++){restored.Tick();reference.Tick();}

            float slowedDistance=Vector2.Distance(start,slowed.position);
            float referenceDistance=Vector2.Distance(start,normal.position);
            Assert.That(slowedDistance,Is.EqualTo(5.6f).Within(.15f));
            Assert.That(referenceDistance,Is.EqualTo(8f).Within(.15f));
            Assert.AreEqual(OrderKind.Move,slowed.orders.Peek().kind);
            Assert.AreEqual(destination,slowed.orders.Peek().point);
            Debug.Log($"MELEE_RETREAT_DISTANCE slowed={slowedDistance:F2} control={referenceDistance:F2}");

            Until(restored,()=>restored.MeleeSnareRemaining(slowed)==0);
            Assert.AreEqual(slowed.def.speed,restored.Speed(slowed),.01f);
            Until(restored,()=>slowed.orders.Count==0);
            Assert.That(Vector2.Distance(slowed.position,destination),Is.LessThan(.06f));
        }

        [Test]
        public void RepeatedContactRefreshesTheTimerWhileWeightedCordKeepsItsOwnStrongerSlow()
        {
            var world=Battlefield();
            var attacker=world.Spawn("hussar",1,Field);
            var defender=world.Spawn("hussar",0,Field+Vector2.right*1.9f);
            defender.hold=true;
            defender.attackReadyAt=100;
            Attack(world,attacker,defender);
            Until(world,()=>world.MeleeSnareRemaining(defender)>0);
            float firstExpiry=defender.meleeSnareUntil;
            Until(world,()=>defender.meleeSnareUntil>firstExpiry);
            Assert.AreEqual(World.MeleeSnareSeconds,world.MeleeSnareRemaining(defender),.01f);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="MeleeSnare"&&e.target==defender.id));
            defender.cordBindUntil=world.Time+World.CordBindDuration;
            Assert.AreEqual(defender.def.speed*World.CordBoundSpeed,world.Speed(defender),.01f);
        }

        [Test]
        public void RifleImpactAndSecondaryMeleeSplashDoNotSlackenAnotherUnitsMovement()
        {
            var world=Battlefield(World.Inca);
            var marksman=world.Spawn("skirmisher",1,Field+Vector2.left*9);
            var target=world.Spawn("musketeer",0,Field);
            target.attackReadyAt=100;
            target.hold=true;
            Attack(world,marksman,target);
            Until(world,()=>target.hp<world.MaxHp(target));
            Assert.Zero(world.MeleeSnareRemaining(target));
            world.Remove(marksman);
            world.Remove(target);

            var maulguard=world.Spawn(World.IncaMaulguard,0,Field);
            var primary=world.Spawn("pike",1,Field+Vector2.right*1.6f);
            var neighbor=world.Spawn("pike",1,Field+new Vector2(2.5f,.7f));
            foreach(var unit in new[]{primary,neighbor}){unit.hold=true;unit.attackReadyAt=100;}
            Attack(world,maulguard,primary);
            Until(world,()=>neighbor.hp<world.MaxHp(neighbor));
            Assert.Greater(world.MeleeSnareRemaining(primary),0);
            Assert.Zero(world.MeleeSnareRemaining(neighbor));
        }

        [Test]
        public void RavineSprintClearsTheSlowAndBlocksNewSlowsDuringTheBurst()
        {
            var world=Battlefield(World.Inca);
            var runner=world.Spawn(World.IncaRavineRunner,0,Field);
            var attacker=world.Spawn("hussar",1,Field+Vector2.right*1.7f);
            runner.hold=true;
            runner.attackReadyAt=100;
            Attack(world,attacker,runner);
            Until(world,()=>runner.meleeSnareUntil>0);

            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.RavineSprint,actors=new[]{runner.id}}));
            Assert.Zero(world.MeleeSnareRemaining(runner));
            Assert.AreEqual(runner.def.speed+World.RavineSprintSpeed,world.Speed(runner),.01f);
            float hp=runner.hp;
            Until(world,()=>runner.hp<hp);
            Assert.IsTrue(World.RavineSprintActive(runner,world.Time));
            Assert.Zero(world.MeleeSnareRemaining(runner));
        }

        private static World Battlefield(string faction="france")
        {
            var world=new World(Catalog.Load(),314159,faction,"ottoman",5,MapTopology.Frontier);
            foreach(var e in world.Entities.Where(e=>e.def.id!="town"))world.Remove(e);
            return world;
        }

        private static void Attack(World world,EntityState attacker,EntityState target)
        {
            world.Fog.Reveal(attacker.owner,target.position,15);
            Accept(world.Issue(new GameCommand{player=attacker.owner,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{attacker.id},target=target.id}));
        }

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static void Until(World world,Func<bool> condition)
        {
            for(int i=0;i<150&&!condition();i++)world.Tick();
            Assert.IsTrue(condition(),"The normal simulation did not reach the expected state.");
        }
    }
}
