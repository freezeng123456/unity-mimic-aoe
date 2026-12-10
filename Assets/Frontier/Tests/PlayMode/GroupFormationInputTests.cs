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
        public IEnumerator FleetControlsOfferNavalPatternsAndDoNotCarryThemOntoLand()
        {
            game.ReturnToMenu();
            game.SelectedMap=MapTopology.Estuary;
            game.StartMatch();
            var world=game.World;
            var target=new Vector2(61,113);
            game.Controls.Focus(target);
            var ships=Enumerable.Range(0,4).Select(i=>SpawnHere("gunboat",0,
                world.WaterNavigation.NearestWalkable(new Vector2(52+3.1f*i,105),1))).ToArray();
            foreach(var ship in ships)game.Controls.Select(ship,true);
            var transport=SpawnHere("transport_ship",0,world.WaterNavigation.NearestWalkable(new Vector2(61,101),1.1f));
            game.Controls.Select(transport,true);
            yield return Ready();
            foreach(string label in new[]{"AUTOMATIC","LINE","LOOSE","COLUMN","FLANK","SQUARE"})
                yield return Click(ButtonCenter(FindButton("FORMATION: "+label)));
            Assert.AreEqual(MovementFormation.Ring,game.Controls.Formation);
            var point=ScreenPoint(target,world.SurfaceHeight(target));
            AssertWorldPoint(point);
            yield return Click(point,MouseButton.Right);
            Assert.IsTrue(ships.All(ship=>ship.orders.Peek().kind==OrderKind.Move));
            Assert.IsTrue(ships.All(ship=>Vector2.Distance(ship.orders.Peek().point,target)>3));
            Assert.AreEqual(1,ships.Select(ship=>ship.orders.Peek().formationGroup).Distinct().Count());
            Assert.That(Vector2.Distance(transport.orders.Peek().point,target),Is.LessThan(.5f));

            yield return Press(Key.A);
            Assert.IsTrue(game.Controls.AttackMode);
            yield return Click(point);
            Assert.IsTrue(ships.All(ship=>ship.orders.Peek().kind==OrderKind.AttackMove));
            Assert.AreEqual(OrderKind.Move,transport.orders.Peek().kind);
            Assert.AreEqual(ships[0].orders.Peek().formationGroup,transport.orders.Peek().formationGroup);

            game.Controls.Select(SpawnHere("pike",0,new Vector2(25,25)));
            game.Controls.Select(SpawnHere("pike",0,new Vector2(28,25)),true);
            yield return Ready();
            Assert.AreEqual(MovementFormation.Automatic,game.Controls.Formation);
            yield return Click(ButtonCenter(FindButton("FORMATION: AUTOMATIC")));
            Assert.AreEqual(MovementFormation.Line,game.Controls.Formation);
        }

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
