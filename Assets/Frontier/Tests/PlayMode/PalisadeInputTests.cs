using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class PalisadeInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator BuildMenuPlacesThreeSegmentsAndAnAutomaticGateWithLockControls()
        {
            var world=game.World;
            world.Players[0].resources.wood=500;
            var center=Enumerable.Range(0,10).Select(i=>new Vector2(44+i*4,60))
                .First(p=>world.Navigation.IsAreaFree(p,17,20));
            world.Fog.Reveal(0,center,25);
            var builder=SpawnHere(world.WorkerDefinition(0).id,0,center+new Vector2(0,-6));
            game.Controls.Focus(center);
            game.Controls.Select(builder);
            yield return Ready();
            yield return Press(Key.B);
            yield return Click(ButtonCenter(FindButton("PALISADE LINE")));
            Assert.AreEqual(World.PalisadeWall,game.Controls.BuildingToPlace);
            Vector2 start=center+Vector2.left*5;
            Vector2 end=start+Vector2.right*9;
            var startPixel=ScreenPoint(start,world.SurfaceHeight(start));
            var endPixel=ScreenPoint(end,world.SurfaceHeight(end));
            AssertWorldPoint(startPixel);
            AssertWorldPoint(endPixel);
            yield return Click(startPixel);
            Assert.IsFalse(world.Entities.Any(e=>World.IsPalisade(e.def.id)));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=endPixel});
            yield return Ready();
            var preview=game.Controls.CaptureBuildPlacementPreview079();
            Assert.IsTrue(preview.Valid,preview.Reason);
            Assert.AreEqual(3,preview.Line.Count);
            yield return Click(endPixel);
            var walls=world.Entities.Where(e=>e.Alive&&e.owner==0&&World.IsPalisadeWall(e.def.id)).ToArray();
            Assert.AreEqual(3,walls.Length,game.Notice);
            CollectionAssert.AreEqual(Enumerable.Range(0,3).Select(preview.Line.Center),walls.Select(e=>e.position));
            Assert.AreEqual(440,world.Players[0].resources.wood);
            for(int i=0;i<650&&walls.Any(wall=>!wall.Complete);i++)world.Tick(.1f);
            Assert.IsTrue(walls.All(wall=>wall.Complete),builder.status);

            var centerWall=walls[1];
            game.Controls.Select(centerWall);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BUILD GATE")));
            Assert.IsTrue(World.IsPalisadeGate(centerWall.def.id),game.Notice);
            Assert.AreEqual(PalisadeGatePolicy.Automatic,centerWall.palisadeGatePolicy);
            var pike=SpawnHere("pike",0,centerWall.position+Vector2.down*5);
            var destination=centerWall.position+Vector2.up*5;
            game.Controls.Select(pike);
            yield return Ready();
            var destinationPixel=ScreenPoint(destination,world.SurfaceHeight(destination));
            AssertWorldPoint(destinationPixel);
            yield return Click(destinationPixel,MouseButton.Right);
            for(int i=0;i<120&&!centerWall.palisadeGateOpen;i++)world.Tick(.1f);
            Assert.IsTrue(centerWall.palisadeGateOpen,pike.status);
            Assert.IsFalse(world.Navigation.IsWalkable(centerWall.position,.4f));
            yield return Ready();
            var leaf=session.GetComponentsInChildren<Transform>().Single(t=>t.name=="Left gate leaf");
            Assert.Greater(Quaternion.Angle(leaf.localRotation,Quaternion.identity),80);
            for(int i=0;i<120&&Vector2.Distance(pike.position,destination)>.3f;i++)world.Tick(.1f);
            Assert.Less(Vector2.Distance(pike.position,destination),.3f,pike.status);
            Assert.IsFalse(centerWall.palisadeGateOpen);

            game.Controls.Select(centerWall);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("LOCK GATE")));
            Assert.AreEqual(PalisadeGatePolicy.Locked,centerWall.palisadeGatePolicy,game.Notice);
            Assert.IsFalse(world.NavigationFor(pike).IsWalkable(centerWall.position,.4f));
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("AUTO GATE")));
            Assert.AreEqual(PalisadeGatePolicy.Automatic,centerWall.palisadeGatePolicy,game.Notice);
            Assert.IsTrue(world.NavigationFor(pike).IsWalkable(centerWall.position,.4f));
        }
    }
}
