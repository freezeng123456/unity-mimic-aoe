using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IncaCordThrowerTests
    {
        [Test]
        public void OnlyFortressAgeReserveHallAndCitadelCanTrainCordThrowers()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var definition=world.Rules.Entity(World.IncaCordThrower);
            Assert.AreEqual(3,world.MinimumTrainingAge(0,definition,World.IncaReserveHall));
            Assert.AreEqual(3,world.MinimumTrainingAge(0,definition,World.IncaRidgeCitadel));
            Assert.AreEqual(int.MaxValue,world.MinimumTrainingAge(0,definition,World.IncaLodge));
        }

        [Test]
        public void FlyingCordSurvivesRestoreAndOnlySlowsHostileCavalryUntilTheRefreshedDeadline()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var frame=Enumerable.Range(0,32).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16)))
                .Select(forward=>(start:town.position+forward*8,position:town.position+forward*16,forward))
                .First(f=>world.Navigation.ClearLine(f.start,f.position+f.forward*8,.9f));
            var side=new Vector2(-frame.forward.y,frame.forward.x);
            var first=world.Spawn(World.IncaCordThrower,0,frame.start);
            var second=world.Spawn(World.IncaCordThrower,0,frame.start+side*1.7f);
            var mount=world.Spawn("cuirassier",1,frame.position);
            var neighbor=world.Spawn("hussar",1,frame.position+side*1.8f);
            var foot=world.Spawn("pike",1,frame.position-side*1.55f);
            var ally=world.Spawn("hussar",0,frame.position+frame.forward*1.6f);
            foreach(var e in new[]{second,mount,neighbor,foot,ally})
            {
                e.hold=true;
                e.attackReadyAt=20;
            }
            world.Fog.Reveal(0,mount.position,10);
            void Target(EntityState unit)
            {
                var result=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,
                    actors=new[]{unit.id},target=mount.id});
                Assert.IsTrue(result.accepted,result.reason);
            }
            void Until(System.Func<bool> condition,int limit=40)
            {
                for(int tick=0;tick<limit&&!condition();tick++)world.Tick();
                Assert.IsTrue(condition(),"Expected combat state did not occur within the tick limit");
            }

            float speed=world.Speed(mount),allyHealth=ally.hp,footHealth=foot.hp,neighborHealth=neighbor.hp;
            Target(first);
            Until(()=>world.Projectiles.Any(p=>p.source==first.id&&p.target==mount.id));
            Assert.AreEqual(0,mount.cordBindUntil);
            world=World.Restore(world.Rules,world.CaptureState());
            mount=world.Get(mount.id);
            neighbor=world.Get(neighbor.id);
            foot=world.Get(foot.id);
            ally=world.Get(ally.id);
            second=world.Get(second.id);
            Until(()=>world.Time<mount.cordBindUntil);
            Assert.That(world.Speed(mount),Is.EqualTo(speed*World.CordBoundSpeed).Within(.001f));
            Assert.Less(neighbor.hp,neighborHealth);
            Assert.AreEqual(mount.cordBindUntil,neighbor.cordBindUntil);
            Assert.Less(foot.hp,footHealth);
            Assert.AreEqual(0,foot.cordBindUntil);
            Assert.AreEqual(allyHealth,ally.hp);
            Assert.AreEqual(0,ally.cordBindUntil);

            float deadline=mount.cordBindUntil;
            second.attackReadyAt=world.Time;
            Target(second);
            Until(()=>mount.cordBindUntil>deadline);
            Assert.That(world.Speed(mount),Is.EqualTo(speed*World.CordBoundSpeed).Within(.001f));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="CordBind"&&e.target==mount.id));
            world.Remove(world.Get(first.id));
            world.Remove(second);
            world=World.Restore(world.Rules,world.CaptureState());
            mount=world.Get(mount.id);
            Assert.Less(world.Speed(mount),speed);
            Until(()=>world.Time>=mount.cordBindUntil);
            Assert.AreEqual(speed,world.Speed(mount),.001f);
        }
    }
}
