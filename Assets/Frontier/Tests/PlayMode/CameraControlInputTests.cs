using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Frontier.Tests
{
    public sealed class CameraControlInputTests : NativeInputFixture
    {
        [UnityTest] public IEnumerator CornersKeepTheirTargetAndNeverExposeTheCameraClearBuffer()
        {
            var camera=game.GameCamera;
            var original=camera.backgroundColor;
            var previous=RenderTexture.active;
            var frame=new RenderTexture(360,200,24);
            var read=new Texture2D(360,200,TextureFormat.RGBA32,false);
            try
            {
                foreach(var map in new[]{MapTopology.TwinTrails,MapTopology.CoralIsles,MapTopology.Highlands})
                {
                    game.SelectedMap=map;game.StartMatch();game.enabled=false;
                    camera.backgroundColor=Color.magenta;
                    yield return Ready();
                    for(int corner=0;corner<4;corner++)
                    {
                        var focus=new Vector2((corner&1)==0?7:121,(corner&2)==0?7:121);
                        camera.aspect=corner==2?2.35f:corner==1?4f/3:16f/9;
                        var orbit=new Vector2(new[]{0,45,134,-71}[corner],corner==3?22:-12);
                        game.Controls.RestoreCamera(focus,corner==0?26:corner==1?12:47,orbit);
                        var target=camera.WorldToViewportPoint(new Vector3(focus.x,game.World.SurfaceHeight(focus),focus.y));
                        Assert.That(target.x,Is.InRange(.16f,.84f),map);
                        Assert.That(target.y,Is.InRange(.24f,.84f),map);
                        RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=frame});
                        yield return null;
                        RenderTexture.active=frame;read.ReadPixels(new Rect(0,0,360,200),0,0);read.Apply();
                        RenderTexture.active=previous;
                        var capture=System.Environment.GetEnvironmentVariable("FRONTIER_EDGE_CAPTURE");
                        if(!string.IsNullOrEmpty(capture))
                            System.IO.File.WriteAllBytes(System.IO.Path.Combine(capture,map+"-"+corner+".png"),read.EncodeToPNG());
                        var pixels=read.GetPixels32();
                        Assert.IsFalse(pixels.Any(c=>c.r>210&&c.g<50&&c.b>210),map+" clear pixels "+corner);
                        Assert.IsTrue(pixels.Any(c=>c.g>55&&c.b>30),map+" empty frame "+corner);
                    }
                }
            }
            finally
            {
                camera.ResetAspect();camera.backgroundColor=original;RenderTexture.active=previous;
                frame.Release();Object.Destroy(frame);Object.Destroy(read);
            }
        }

        [UnityTest] public IEnumerator EdgeHoverRespectsButtonsAndMinimapButNotPassiveHudPanels()
        {
            yield return Ready();
            var pause=ButtonCenter(FindButton("II"));Assert.IsTrue(game.Hud.BlocksCameraEdgePan(pause));
            var mini=session.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Interactive minimap");
            var point=RectTransformUtility.WorldToScreenPoint(null,mini.TransformPoint(mini.rect.center));Assert.IsTrue(game.Hud.BlocksCameraEdgePan(point));
            var bar=session.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Economy readouts");
            point=RectTransformUtility.WorldToScreenPoint(null,bar.TransformPoint(bar.rect.center));
            Assert.IsTrue(game.Hud.BlocksWorldInput(point));Assert.IsFalse(game.Hud.BlocksCameraEdgePan(point));
        }

        [UnityTest] public IEnumerator HeldArrowPansUnexploredGroundAndPauseStopsIt()
        {
            var start=new Vector2(80,70);game.Controls.Focus(start);
            Assert.AreEqual(VisibilityState.Unexplored,game.World.Fog.At(0,start));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.RightArrow));yield return Ready();
            Assert.Greater(game.Controls.CameraFocus.x,start.x);
            Assert.AreEqual(VisibilityState.Unexplored,game.World.Fog.At(0,start));
            game.TogglePause();var stopped=game.Controls.CameraFocus;yield return Ready();
            Assert.AreEqual(stopped,game.Controls.CameraFocus);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Ready();game.TogglePause();yield return Ready();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftArrow));yield return Ready();
            Assert.Less(game.Controls.CameraFocus.x,stopped.x);
        }

        [UnityTest] public IEnumerator HomeCityAndMainMenuBlockHeldCameraArrows()
        {
            game.Controls.Focus(new Vector2(80,70));game.Hud.ShowHomeCity();yield return Ready();var before=game.Controls.CameraFocus;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.RightArrow));yield return Ready();Assert.AreEqual(before,game.Controls.CameraFocus);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Ready();game.ReturnToMenu();yield return Ready();before=game.Controls.CameraFocus;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.UpArrow));yield return Ready();Assert.AreEqual(before,game.Controls.CameraFocus);
        }

        [UnityTest] public IEnumerator OptionArrowsOrbitTheFocusAndPlainArrowsPanInScreenDirection()
        {
            var focus=new Vector2(64,64);
            var camera=game.GameCamera;
            game.Controls.RestoreCamera(focus,19);
            var pivot=new Vector3(focus.x,0,focus.y);
            var originalScreen=camera.WorldToViewportPoint(pivot);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftAlt,Key.RightArrow,Key.UpArrow));
            yield return new WaitForSecondsRealtime(.35f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Ready();

            var orbit=game.Controls.CameraOrbit;
            Assert.Greater(orbit.x,12);
            Assert.Less(orbit.y,-3);
            Assert.AreEqual(focus,game.Controls.CameraFocus);
            var projected=camera.WorldToViewportPoint(pivot);
            Assert.Less(Vector2.Distance(originalScreen,projected),.001f);
            Assert.AreEqual(19,camera.orthographicSize);

            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.UpArrow));
            yield return new WaitForSecondsRealtime(.16f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Ready();
            var panned=game.Controls.CameraFocus;
            var screenForward=Quaternion.Euler(0,orbit.x,0)*Vector3.forward;
            Assert.Greater(Vector2.Distance(panned,focus),.1f);
            Assert.Greater(Vector2.Dot((panned-focus).normalized,new Vector2(screenForward.x,screenForward.z)),.999f);

            // Release both keys before dispatch, as on a fast physical tap.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftAlt,Key.Digit0));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Ready();
            Assert.AreEqual(Vector2.zero,game.Controls.CameraOrbit);
            Assert.AreEqual(panned,game.Controls.CameraFocus);
            Assert.AreEqual(19,camera.orthographicSize);
            Assert.That(Quaternion.Angle(camera.transform.rotation,Quaternion.Euler(50,0,0)),Is.LessThan(.01f));
        }

        [UnityTest] public IEnumerator RotatedCameraCanDragSelectAndRightClickAnEnemy()
        {
            game.Controls.RestoreCamera(site,19,new Vector2(68,-7));
            var a=SpawnHere("musketeer",0,site+new Vector2(-2,-1));
            var b=SpawnHere("pike",0,site+new Vector2(2,1));
            var enemy=SpawnHere("musketeer",1,site+Vector2.up*9);
            yield return Ready();

            Vector2 first=ScreenPoint(a.position,1),second=ScreenPoint(b.position,1);
            Vector2 lower=Vector2.Min(first,second)-Vector2.one*9,upper=Vector2.Max(first,second)+Vector2.one*9;
            AssertWorldPoint(lower);AssertWorldPoint(upper);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=lower}.WithButton(MouseButton.Left));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=upper}.WithButton(MouseButton.Left));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=upper});yield return Ready();
            CollectionAssert.AreEquivalent(new[]{a.id,b.id},game.Controls.Selected);

            var target=ScreenPoint(enemy.position,1);
            AssertWorldPoint(target);yield return Click(target,MouseButton.Right);
            foreach(var unit in new[]{a,b})
            {
                Assert.AreEqual(OrderKind.Attack,unit.orders.Single().kind);
                Assert.AreEqual(enemy.id,unit.orders.Single().target);
            }
        }

        [UnityTest] public IEnumerator RotatedBridgePickingAndMinimapUseTheirWorldCoordinates()
        {
            game.SelectedMap=MapTopology.Winding;game.StartMatch();game.enabled=false;
            var bridge=game.World.Layout.Bridges[0];
            var orbit=new Vector2(72,9);
            game.Controls.RestoreCamera(bridge.Center,18,orbit);
            yield return new WaitForSecondsRealtime(.45f);yield return Ready();

            var deck=bridge.Point(1,1);
            var click=ScreenPoint(deck,game.World.SurfaceHeight(deck));
            AssertWorldPoint(click);
            Assert.Less(Vector2.Distance(deck,game.Controls.GroundPoint(click)),.025f);

            var plane=new Plane(Vector3.up,Vector3.zero);
            var ray=game.GameCamera.ViewportPointToRay(new Vector3(.03f,.25f,0));
            Assert.IsTrue(plane.Raycast(ray,out float distance));
            var corner=ray.GetPoint(distance);
            int x=Mathf.FloorToInt(corner.x*2+.5f),y=Mathf.FloorToInt(corner.z*2+.5f);
            Assert.That(x,Is.InRange(0,255));Assert.That(y,Is.InRange(0,255));
            Assert.AreEqual(new Color32(225,225,192,255),(Color32)game.View.Minimap.GetPixel(x,y));

            var map=session.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Interactive minimap");
            var mapPoint=RectTransformUtility.WorldToScreenPoint(null,map.TransformPoint(map.rect.center));
            yield return Click(mapPoint);
            Assert.Less(Vector2.Distance(new Vector2(64,64),game.Controls.CameraFocus),.25f);
            Assert.AreEqual(orbit,game.Controls.CameraOrbit);
        }
    }
}
