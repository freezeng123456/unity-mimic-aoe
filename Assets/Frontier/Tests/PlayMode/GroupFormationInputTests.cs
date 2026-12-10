using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class GroupFormationInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator CompactFormationToggleChangesMouseMoveAndAttackMoveSlots()
        {
            var world=game.World;
            var center=Enumerable.Range(0,10).Select(i=>new Vector2(44+i*4,60))
                .First(p=>world.Navigation.IsAreaFree(p,16,20));
            game.Controls.Focus(center);
            var army=Enumerable.Range(0,4).Select(i=>SpawnHere("pike",0,center+new Vector2((i-1.5f)*2,-7))).ToArray();
            foreach(var unit in army)game.Controls.Select(unit,true);
            yield return Ready();

            yield return Click(ButtonCenter(FindButton("FORMATION: AUTOMATIC")));
            Assert.AreEqual(MovementFormation.Line,game.Controls.Formation);
            var screen=ScreenPoint(center,world.SurfaceHeight(center));
            AssertWorldPoint(screen);
            yield return Click(screen,MouseButton.Right);
            Assert.IsTrue(army.All(e=>e.orders.Peek().kind==OrderKind.Move));
            Assert.Greater(army[0].orders.Peek().formationGroup,0);
            Assert.AreEqual(1,army.Select(e=>e.orders.Peek().formationGroup).Distinct().Count());
            var line=army.Select(e=>e.orders.Peek().point).ToArray();
            Assert.That(line.Max(p=>p.x)-line.Min(p=>p.x),Is.GreaterThan(5));
            Assert.That(line.Max(p=>p.y)-line.Min(p=>p.y),Is.LessThan(.8f));

            yield return Click(ButtonCenter(FindButton("FORMATION: LINE")));
            Assert.AreEqual(MovementFormation.Loose,game.Controls.Formation);
            yield return Press(Key.A);
            Assert.IsTrue(game.Controls.AttackMode);
            yield return Click(screen);
            Assert.IsTrue(army.All(e=>e.orders.Peek().kind==OrderKind.AttackMove));
            Assert.Greater(army[0].orders.Peek().formationGroup,0);
            var loose=army.Select(e=>e.orders.Peek().point).ToArray();
            for(int i=0;i<loose.Length;i++)
                for(int j=i+1;j<loose.Length;j++)
                    Assert.That(Vector2.Distance(loose[i],loose[j]),Is.GreaterThan(3));
        }
    }
}
