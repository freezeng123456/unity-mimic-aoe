using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class IncaArrowWoundInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator AVisibleArrowWoundsInfantryAsBothSidesDisengageAfterThePointerAttack()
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
            owner.age=2;
            owner.resources=new Cost(900,500,500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var site=Enumerable.Range(10,8).SelectMany(distance=>Enumerable.Range(0,24)
                .Select(i=>town.position+new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12))*distance))
                .First(point=>world.CanBuild(0,World.IncaLodge,point)=="");
            var lodge=SpawnHere(World.IncaLodge,0,site);
            game.Controls.Select(lodge);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Hillside Archer")));
            Assert.AreEqual(World.IncaBowman,lodge.queue.Single().item);
            for(int tick=0;tick<285&&lodge.queue.Count>0;tick++)world.Tick();
            var archer=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaBowman);
            foreach(var defender in world.Entities.Where(e=>e.id!=archer.id&&e.def.damage>0))defender.attackReadyAt=world.Time+20;
            var origin=archer.position;
            var forward=Enumerable.Range(0,32).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16)))
                .First(d=>world.Navigation.ClearLine(origin,origin+d*19,.85f)&&
                    world.Navigation.ClearLine(origin,origin-d*3+new Vector2(-d.y,d.x)*4,.65f));
            Vector2 retreat=origin-forward*3+new Vector2(-forward.y,forward.x)*4;
            var soldier=SpawnHere("musketeer",1,origin+forward*8);
            soldier.attackReadyAt=world.Time+20;
            game.Controls.Focus(origin+forward*2);
            game.Controls.Select(archer);
            yield return new WaitForSecondsRealtime(.26f);
            yield return Ready();
            var target=ScreenPoint(soldier.position,world.SurfaceHeight(soldier.position)+.64f);
            AssertWorldPoint(target);
            yield return Click(target,MouseButton.Right);
            Assert.AreEqual(OrderKind.Attack,archer.orders.Single().kind,game.Notice);
            Assert.AreEqual(soldier.id,archer.orders.Single().target);
            bool sawArrow=false;
            for(int tick=0;tick<25&&soldier.hillsideWound.pulses==0;tick++)
            {
                world.Tick();
                yield return null;
                if(world.Projectiles.Any(p=>p.source==archer.id&&p.target==soldier.id))
                    sawArrow|=session.GetComponentsInChildren<LineRenderer>().Any(line=>line.name=="Projectile"&&
                        line.positionCount==5&&Mathf.Abs(line.startColor.g-.83f)<.02f);
            }
            Assert.IsTrue(sawArrow);
            Assert.AreEqual(4,soldier.hillsideWound.pulses);
            yield return Ready();
            var bar=session.GetComponentsInChildren<Renderer>().Single(x=>x.name=="Health remaining"&&
                x.transform.parent.parent.name=="Entity "+soldier.id);
            var tint=new MaterialPropertyBlock();
            bar.GetPropertyBlock(tint);
            Assert.That(tint.GetColor("_BaseColor").r,Is.EqualTo(.91f).Within(.02f));

            var ground=ScreenPoint(retreat,world.SurfaceHeight(retreat));
            AssertWorldPoint(ground);
            yield return Click(ground,MouseButton.Right);
            Assert.AreEqual(OrderKind.Move,archer.orders.Single().kind,game.Notice);
            var move=world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{soldier.id},point=origin+forward*19});
            Assert.IsTrue(move.accepted,move.reason);
            float initialGap=Vector2.Distance(soldier.position,archer.position);
            float health=soldier.hp;
            for(int tick=0;tick<16&&soldier.hillsideWound.pulses==4;tick++)world.Tick();
            Assert.That(soldier.hp,Is.EqualTo(health-World.HillsideWoundDamage).Within(.01f));
            Assert.Greater(Vector2.Distance(soldier.position,archer.position),initialGap+2);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="Fire"&&e.entity==archer.id&&e.target==soldier.id));
            Assert.AreEqual(3,soldier.hillsideWound.pulses);
        }
    }
}
