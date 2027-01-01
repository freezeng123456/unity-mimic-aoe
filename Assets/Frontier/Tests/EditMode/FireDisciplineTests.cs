using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FireDisciplineTests
    {
        World world;
        EntityState rifle,near,horse,gun;

        [SetUp] public void Setup()
        {
            world=new World(Catalog.Load(),314159,"france","ottoman",5,MapTopology.Frontier);
            foreach(var guardian in world.Entities.Where(e=>e.Alive&&World.Guardian(e)).ToArray())world.Remove(guardian);
            // The normal opening explorer can walk into this patrol lane.
            foreach(var scout in world.Entities.Where(e=>e.owner==0&&(e.def.tags&Tags.Explorer)!=0))
                scout.fireDiscipline=FireDiscipline.Silent;
            rifle=world.Spawn("dragoon",0,new Vector2(33,47));
            near=world.Spawn("villager",1,new Vector2(37,47));
            horse=world.Spawn("hussar",1,new Vector2(40,48));
            gun=world.Spawn("cannon",1,new Vector2(43,45));
            horse.hold=gun.hold=true;
            world.Fog.Tick(world.Entities);
        }

        CommandResult Set(FireDiscipline mode,params int[] actors)=>world.Issue(new GameCommand
            {kind=CommandKind.FireDiscipline,player=0,index=(int)mode,actors=actors.Length>0?actors:new[]{rifle.id}});
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        void Tick(int steps)
        {
            for(int i=0;i<steps;i++)world.Tick(.1f);
        }

        [TestCase(FireDiscipline.Automatic,"villager")]
        [TestCase(FireDiscipline.Counter,"hussar")]
        [TestCase(FireDiscipline.ArtilleryFirst,"cannon")]
        public void PicksTheFirstShotFromLegalTargets(FireDiscipline mode,string wanted)
        {
            Accept(Set(mode));
            Tick(4);
            Assert.AreEqual(wanted,world.Get(rifle.attackTarget)?.def.id);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==rifle.id&&e.target==rifle.attackTarget));
        }

        [Test] public void AnUnreachableGunCannotPullTheShooterPastAnExposedEnemy()
        {
            gun.position=new Vector2(53,47);
            world.Fog.Tick(world.Entities);
            Accept(Set(FireDiscipline.ArtilleryFirst));
            Tick(4);
            Assert.AreEqual(near.id,rifle.attackTarget);
        }

        [Test] public void SilenceStopsUnfiredShotsButNeverRefundsTheReloadOrCancelsPatrol()
        {
            Tick(1);
            Assert.Greater(rifle.fireAt,world.Time);
            float until=rifle.attackReadyAt;
            Accept(Set(FireDiscipline.Silent));
            Assert.Less(rifle.fireAt,0);
            Assert.AreEqual(until,rifle.attackReadyAt);
            var origin=rifle.position;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,actors=new[]{rifle.id},player=0,
                order=OrderKind.Patrol,point=new Vector2(48,47)}));
            Tick(35);
            Assert.Greater(Vector2.Distance(origin,rifle.position),1);
            Assert.AreEqual(0,rifle.attackTarget);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="AttackPrepared"&&e.entity==rifle.id));
            Assert.AreEqual(near.def.hp,near.hp);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ManualFocusOverridesSilenceAndPersistsDuringWindup(bool building)
        {
            var target=building?world.Spawn("house",1,new Vector2(40,52)):horse;
            world.Fog.Tick(world.Entities);
            float hp=target.hp;
            Accept(Set(FireDiscipline.Silent));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,player=0,actors=new[]{rifle.id},
                order=OrderKind.Attack,target=target.id,point=target.position}));
            Tick(1);
            Accept(Set(FireDiscipline.ArtilleryFirst));
            Accept(Set(FireDiscipline.Silent));
            Assert.AreEqual(target.id,rifle.attackTarget);
            Tick(22);
            Assert.Less(target.hp,hp);
            Assert.AreEqual(near.def.hp,near.hp);
        }

        [Test] public void AttackMoveOverridesSilenceAndStopsWhenOrdered()
        {
            Accept(Set(FireDiscipline.Silent));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,player=0,actors=new[]{rifle.id},
                order=OrderKind.AttackMove,point=new Vector2(47,46)}));
            Tick(15);
            Assert.Less(near.hp,near.def.hp);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,player=0,actors=new[]{rifle.id},order=OrderKind.Stop}));
            int seen=world.Events.Count;
            Tick(38);
            Assert.IsFalse(world.Events.Skip(seen).Any(e=>e.kind=="AttackPrepared"&&e.entity==rifle.id));
        }

        [Test] public void WarshipsCanPatrolSilently()
        {
            world=new World(world.Rules,314159,"france","ottoman",5,MapTopology.River);
            var ship=world.Spawn("gunboat",0,new Vector2(64,24));
            var enemy=world.Spawn("gunboat",1,new Vector2(64,42));
            world.Fog.Tick(world.Entities);
            Accept(Set(FireDiscipline.Silent,ship.id));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,actors=new[]{ship.id},player=0,
                order=OrderKind.Patrol,point=new Vector2(64,32)}));
            Tick(20);
            Assert.IsTrue(enemy.Alive);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==ship.id));
            Assert.Greater(ship.position.y,25);
        }

        [Test] public void SelectionAuthorityAndSnapshotIntegrity()
        {
            var villager=world.Spawn("villager",0,new Vector2(32,51));
            Assert.IsFalse(Set(FireDiscipline.Silent,gun.id,villager.id).accepted);
            Assert.IsFalse(Set((FireDiscipline)(-1)).accepted);
            Accept(Set(FireDiscipline.Counter,gun.id,rifle.id,villager.id));
            Assert.AreEqual(FireDiscipline.Automatic,gun.fireDiscipline);
            Assert.AreEqual(FireDiscipline.Automatic,villager.fireDiscipline);
            var state=world.CaptureState();
            var copy=World.Restore(world.Rules,state);
            Assert.AreEqual(FireDiscipline.Counter,copy.Get(rifle.id).fireDiscipline);
            state.entities.Single(s=>s.state.id==rifle.id).state.fireDiscipline=(FireDiscipline)17;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,state));
        }
    }
}
