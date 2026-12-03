using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class IncaCordThrowerInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator TrainAndSlowMovingFrenchCavalryWithAPointerAttackOrder()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();
            var world=game.World;
            var owner=world.Players[0];
            owner.age=3;
            owner.resources=new Cost(900,500,500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var site=Enumerable.Range(10,8).SelectMany(distance=>Enumerable.Range(0,24)
                .Select(i=>town.position+new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12))*distance))
                .First(point=>world.CanBuild(0,World.IncaReserveHall,point)=="");
            var hall=SpawnHere(World.IncaReserveHall,0,site);
            game.Controls.Select(hall);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Cord Thrower")));
            Assert.AreEqual(World.IncaCordThrower,hall.queue.Single().item);
            for(int i=0;i<330&&hall.queue.Count>0;i++)world.Tick();
            var thrower=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaCordThrower);
            var origin=thrower.position;
            var forward=Enumerable.Range(0,32).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16)))
                .First(direction=>world.Navigation.ClearLine(origin,origin+direction*21,.85f));
            var horse=SpawnHere("cuirassier",1,origin+forward*8);
            horse.attackReadyAt=world.Time+20;
            game.Controls.Focus(origin+forward*5);
            game.Controls.Select(thrower);
            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
            var rightHand=session.GetComponentsInChildren<UnitRig>().Single(rig=>rig.transform.parent.name=="Entity "+thrower.id);
            Assert.IsTrue(rightHand.SlingThrow);
            Assert.AreEqual(3,rightHand.Weapon.GetComponentsInChildren<Transform>().Count(part=>part.name=="Stone weight"));
            var pointer=ScreenPoint(horse.position,world.SurfaceHeight(horse.position)+1.1f);
            AssertWorldPoint(pointer);
            yield return Click(pointer,MouseButton.Right);
            Assert.AreEqual(OrderKind.Attack,thrower.orders.Single().kind,game.Notice);
            Assert.AreEqual(horse.id,thrower.orders.Single().target);
            var move=world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{horse.id},point=origin+forward*21});
            Assert.IsTrue(move.accepted,move.reason);

            bool drewCord=false;
            for(int i=0;i<40&&horse.cordBindUntil<=world.Time;i++)
            {
                world.Tick();
                yield return null;
                if(world.Projectiles.Any(p=>p.source==thrower.id&&p.target==horse.id))
                    drewCord|=session.GetComponentsInChildren<LineRenderer>()
                        .Count(line=>line.name=="Projectile"&&Mathf.Abs(line.widthMultiplier-.062f)<.001f)==3;
            }
            Assert.IsTrue(drewCord,"The weighted cord should fly with three visible spokes");
            Assert.IsTrue(world.Events.Any(e=>e.kind=="CordBind"&&e.entity==thrower.id&&e.target==horse.id));
            Assert.AreEqual(OrderKind.Move,horse.orders.Single().kind);
            var start=horse.position;
            for(int i=0;i<5;i++)world.Tick();
            Assert.That(Vector2.Distance(start,horse.position),Is.InRange(.2f,horse.def.speed*.5f*.84f));
        }
    }
}
