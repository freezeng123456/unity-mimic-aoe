using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class MeleeSnareInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator OnlyExistingHealthBarsShowTheRelationshipToTheObserver()
        {
            var world=game.World;
            var ally=SpawnHere("musketeer",0,site);
            var rival=SpawnHere("musketeer",1,site+Vector2.right*3);
            world.Fog.Reveal(0,site,12);
            yield return Ready();
            Transform Bar(EntityState unit)=>session.transform.Find(
                "Simulation Entity Views/Entity "+unit.id+"/Health/Health remaining");
            var enemyBar=Bar(rival);
            Assert.IsFalse(enemyBar.gameObject.activeInHierarchy);
            ally.hp=world.MaxHp(ally)*.67f;
            rival.hp=world.MaxHp(rival)*.67f;
            yield return Ready();
            Color Ink(Transform bar)
            {
                Assert.IsTrue(bar.gameObject.activeInHierarchy);
                var properties=new MaterialPropertyBlock();
                bar.GetComponent<Renderer>().GetPropertyBlock(properties);
                return properties.GetColor("_BaseColor");
            }
            var friend=Ink(Bar(ally));
            var other=Ink(enemyBar);
            Assert.Greater(friend.g,friend.r);
            Assert.Greater(other.r,other.g);
            Assert.AreEqual(Bar(ally).localScale.x,enemyBar.localScale.x,.001f);
            rival.hp=world.MaxHp(rival);
            yield return Ready();
            Assert.IsFalse(enemyBar.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator SelectedUnitShowsTheSlowAndAcceptsARetreatThroughTheNormalInput()
        {
            var world=game.World;
            var target=SpawnHere("musketeer",0,site);
            var attacker=SpawnHere("hussar",1,site-Vector2.right*1.7f);
            target.hold=true;
            target.attackReadyAt=100;
            world.Fog.Reveal(1,target.position,12);
            var attack=world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{attacker.id},target=target.id});
            Assert.IsTrue(attack.accepted,attack.reason);
            game.Controls.Select(target);
            for(int step=0;step<110&&world.MeleeSnareRemaining(target)==0;step++)world.Tick();
            Assert.Greater(world.MeleeSnareRemaining(target),0);
            yield return Ready();

            var visual=session.transform.Find("Simulation Entity Views/Entity "+target.id);
            Assert.IsNotNull(visual);
            var bar=visual.Find("Health/Health remaining").GetComponent<Renderer>();
            var properties=new MaterialPropertyBlock();
            bar.GetPropertyBlock(properties);
            Color active=properties.GetColor("_BaseColor");
            Assert.Greater(active.b,active.g);
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Slowed")));

            world.Remove(attacker);
            var retreat=world.Navigation.NearestWalkable(site+Vector2.right*9,target.def.radius);
            var screen=ScreenPoint(retreat,world.SurfaceHeight(retreat));
            AssertWorldPoint(screen);
            yield return Click(screen,MouseButton.Right);
            Assert.AreEqual(OrderKind.Move,target.orders.Peek().kind);
            for(int i=0;i<32;i++)world.Tick();
            yield return Ready();
            Assert.Zero(world.MeleeSnareRemaining(target));
            bar.GetPropertyBlock(properties);
            Assert.AreNotEqual(active,properties.GetColor("_BaseColor"));
            Assert.IsFalse(session.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Slowed")));
        }
    }
}
