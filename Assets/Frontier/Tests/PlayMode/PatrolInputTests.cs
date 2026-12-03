using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class PatrolInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator CommandTileAndShiftClickBuildALoopAndStopRemovesItsMarks()
        {
            var world=game.World;
            var center=Enumerable.Range(0,10).Select(i=>new Vector2(44+i*4,60))
                .First(p=>world.Navigation.IsAreaFree(p,16,20));
            game.Controls.Focus(center);
            var soldier=SpawnHere("musketeer",0,center+new Vector2(-5,-5));
            world.Fog.Reveal(0,center,30);
            game.Controls.Select(soldier);
            yield return Ready();

            yield return Click(ButtonCenter(FindButton("PATROL [P]")));
            Assert.IsTrue(game.Controls.PatrolMode);
            var firstClick=ScreenPoint(center,world.SurfaceHeight(center));
            AssertWorldPoint(firstClick);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift));
            yield return Ready();
            yield return Click(firstClick);
            Assert.AreEqual(2,soldier.orders.Count,game.Notice);
            Assert.IsTrue(game.Controls.PatrolMode);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return Ready();
            var second=center+new Vector2(5,3);
            var secondClick=ScreenPoint(second,world.SurfaceHeight(second));
            AssertWorldPoint(secondClick);
            yield return Click(secondClick);
            Assert.IsFalse(game.Controls.PatrolMode,game.Notice);
            Assert.AreEqual(3,soldier.orders.Count);
            Assert.IsTrue(soldier.orders.All(order=>World.IsPatrolOrder(order.kind)));
            Assert.AreEqual(OrderKind.PatrolOrigin,soldier.orders.Last().kind);
            Assert.IsTrue(soldier.orders.All(order=>world.Fog.At(0,order.point)!=VisibilityState.Unexplored));
            yield return Ready();
            Assert.AreEqual(3,session.GetComponentsInChildren<LineRenderer>().Count(line=>line.name=="Patrol waypoint"));

            yield return Press(Key.S);
            Assert.AreEqual(0,soldier.orders.Count);
            yield return Ready();
            Assert.IsFalse(session.GetComponentsInChildren<LineRenderer>().Any(line=>line.name=="Patrol waypoint"));
            yield return Press(Key.P);
            Assert.IsTrue(game.Controls.PatrolMode);
            yield return Click(firstClick,MouseButton.Right);
            Assert.IsFalse(game.Controls.PatrolMode);
            Assert.AreEqual(0,soldier.orders.Count);
        }
    }
}
