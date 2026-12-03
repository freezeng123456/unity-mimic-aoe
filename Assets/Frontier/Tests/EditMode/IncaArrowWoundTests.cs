using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IncaArrowWoundTests
    {
        [Test]
        public void ASecondArrowRefreshesTheDoseWithoutDelayingItsPulseAcrossColdLoad()
        {
            var field=Field("france","pike");
            var (world,archer,target)=field;
            var second=world.Spawn(World.IncaBowman,0,archer.position+Vector2.up*1.4f);
            second.attackReadyAt=100;
            Shoot(world,archer,target);
            Until(world,()=>target.hillsideWound.pulses==4);
            var firstPulse=target.hillsideWound.nextPulse;
            second.attackReadyAt=0;
            Shoot(world,second,target);
            Until(world,()=>world.Projectiles.Any(p=>p.source==second.id));
            world.Remove(archer);
            world=World.Restore(world.Rules,world.CaptureState());
            target=world.Get(target.id);
            Until(world,()=>target.hillsideWound.source==second.id);
            Assert.AreEqual(firstPulse,target.hillsideWound.nextPulse);
            world.Remove(world.Get(second.id));
            Until(world,()=>Pulses(world,target.id).Length==1);
            var deadline=target.hillsideWound.nextPulse;
            world=World.Restore(world.Rules,world.CaptureState());
            target=world.Get(target.id);
            Assert.AreEqual(deadline,target.hillsideWound.nextPulse);
            Until(world,()=>target.hillsideWound.pulses==0);
            var ticks=Pulses(world,target.id);
            Assert.AreEqual(4,ticks.Length);
            Assert.IsTrue(ticks.All(e=>e.amount==World.HillsideWoundDamage&&e.entity==second.id&&e.player==0));
            Assert.That(ticks.Last().time-ticks.First().time,Is.EqualTo(3).Within(.11f));
        }

        [Test]
        public void CareRemovesTheDoseAfterCombatRecoveryEvenWhenPulsesContinue()
        {
            var (world,archer,target)=Field("malta","malta_warden");
            var healerDefinition=world.Rules.entities.Single(d=>d.healer&&d.civilization=="malta");
            var surgeon=world.Spawn(healerDefinition.id,1,Vector2.MoveTowards(target.position,archer.position,1.4f));
            Shoot(world,archer,target);
            Until(world,()=>target.hillsideWound.pulses>0);
            world.Remove(archer);
            world.Fog.Reveal(1,target.position,8);
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Heal,
                actors=new[]{surgeon.id},target=target.id}));
            float ready=target.healingBlockedUntil;
            bool Healed()=>world.Events.Any(e=>e.kind=="Heal"&&e.target==target.id&&e.entity==surgeon.id);
            for(int tick=0;tick<75&&!Healed();tick++)world.Tick();
            Assert.IsTrue(Healed(),surgeon.status+" / "+world.HealingPauseReason(surgeon,target));
            Assert.AreEqual(ready,target.healingBlockedUntil);
            Assert.AreEqual(0,target.hillsideWound.pulses);
            Assert.That(Pulses(world,target.id).Length,Is.InRange(2,3));
            int pulses=Pulses(world,target.id).Length;
            for(int i=0;i<22;i++)world.Tick();
            Assert.AreEqual(pulses,Pulses(world,target.id).Length);
        }

        [TestCase("hussar")]
        [TestCase("villager")]
        [TestCase("cannon")]
        public void TargetsOutsideTheFootSoldierRoleOnlyTakeTheArrowImpact(string id)
        {
            var (world,archer,target)=Field("france",id);
            Shoot(world,archer,target);
            Until(world,()=>world.Events.Any(e=>e.kind=="Impact"&&e.entity==archer.id&&e.target==target.id));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&e.entity==archer.id&&e.target==target.id&&e.message=="Ranged"));
            Assert.AreEqual(0,target.hillsideWound.pulses);
        }

        [Test]
        public void InfantryShelterClearsTheWoundBeforeTheNextPulse()
        {
            var (world,archer,target)=Field("malta","malta_warden");
            var hall=world.Rules.entities.Single(d=>d.civilization=="malta"&&d.kind==EntityKind.Building&&d.name=="Relief Hall");
            var shelter=world.Spawn(hall.id,1,target.position+new Vector2(3.1f,0));
            Shoot(world,archer,target);
            Until(world,()=>target.hillsideWound.pulses>0);
            world.Remove(archer);
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Garrison,
                actors=new[]{target.id},target=shelter.id}));
            Until(world,()=>target.garrisonedIn==shelter.id);
            Assert.AreEqual(0,target.hillsideWound.pulses);
            Assert.AreEqual(0,Pulses(world,target.id).Length);
        }

        [Test]
        public void IndianCeasefireClearsActiveRivalWoundsBeforeAnImmediateSave()
        {
            var (world,archer,target)=Field(World.Indian,"sepoy");
            var taj=world.Spawn(World.TajMahal,1,world.OpeningTownPosition(1)+Vector2.right*8);
            Shoot(world,archer,target);
            Until(world,()=>target.hillsideWound.pulses>0);
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.IndianCeasefire,actors=new[]{taj.id}}));
            Assert.IsTrue(world.CeasefireActive);
            Assert.AreEqual(0,target.hillsideWound.pulses);
            world=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(0,world.Get(target.id).hillsideWound.pulses);
            for(int tick=0;tick<48;tick++)world.Tick();
            Assert.AreEqual(0,Pulses(world,target.id).Length);
        }

        static (World world,EntityState archer,EntityState target) Field(string enemy,string type)
        {
            var world=new World(Catalog.Load(),314159,World.Inca,enemy,5,MapTopology.Frontier);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            foreach(var defender in world.Entities.Where(e=>e.def.damage>0))defender.attackReadyAt=100;
            var line=Enumerable.Range(0,24).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12)))
                .Select(direction=>(origin:town.position+direction*13,direction))
                .First(f=>world.Navigation.ClearLine(f.origin,f.origin+f.direction*9,.85f));
            var archer=world.Spawn(World.IncaBowman,0,line.origin);
            var target=world.Spawn(type,1,line.origin+line.direction*7.2f);
            target.attackReadyAt=100;
            target.hold=true;
            world.Fog.Reveal(0,target.position,9);
            return (world,archer,target);
        }

        static SimEvent[] Pulses(World world,int target)=>world.Events.Where(e=>e.kind=="Damage"&&e.target==target&&
            e.message==World.HillsideWoundReason).ToArray();
        static void Shoot(World world,EntityState archer,EntityState target)=>Accept(world.Issue(
            new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{archer.id},target=target.id}));
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Until(World world,Func<bool> condition)
        {
            for(int tick=0;tick<75&&!condition();tick++)world.Tick();
            Assert.IsTrue(condition(),"Expected combat state did not occur within the tick limit");
        }
    }
}
