using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class RememberedBuildingsInputTests:NativeInputFixture
    {
        [UnityTest] public IEnumerator LastSeenFoundationStaysFrozenUntilThePlayerRevisits()
        {
            game.PlayerCivilization="france";
            game.OpponentCivilization="ottoman";
            game.StartMatch();
            if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FRONTIER_BUILDING_MEMORY_REVIEW")))
            {
                var light=new GameObject("Review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.type=LightType.Directional;light.intensity=1.55f;light.color=new Color(1,.96f,.87f);
                light.transform.rotation=Quaternion.Euler(50,-35,0);
            }
            var world=game.World;
            Vector2 start=new Vector2(76,25),destination=new Vector2(108,25),site=new Vector2(108,30);
            const float construction=.64f;
            var scout=world.Spawn("explorer",0,start);
            var house=world.Spawn("house",1,site,false);
            house.construction=construction;
            game.Controls.RestoreCamera(site,14);
            game.Controls.enabled=false;
            world.Tick(.1f);
            Assert.AreEqual(VisibilityState.Unexplored,world.Fog.At(0,site));
            yield return new WaitForSecondsRealtime(.4f);
            Assert.IsNull(Ghost());
            var map=game.View.Minimap;
            int samples=map.width/128;
            Color32 Pixel()=>map.GetPixel((int)site.x*samples+2,(int)site.y*samples);
            var unknown=Pixel();

            Move(destination);
            Step(125);
            Assert.IsTrue(world.IsVisible(0,house));
            yield return new WaitForSecondsRealtime(.4f);
            Assert.IsNull(Ghost());
            var liveMarker=Pixel();
            yield return Capture("in-sight");

            Move(start);
            Step(125);
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(0,site));
            yield return new WaitForSecondsRealtime(.4f);
            var remembered=Ghost();
            Assert.IsNotNull(remembered);
            var marker=Pixel();
            Assert.AreNotEqual(unknown,marker);
            Assert.AreNotEqual(liveMarker,marker);
            var architecture=remembered.GetComponentInChildren<ArchitectureModel>();
            Assert.AreEqual(1,architecture.Age);
            Assert.IsFalse(architecture.Roofs.gameObject.activeSelf);
            Assert.IsFalse(remembered.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled));

            world.Players[1].age=3;
            house.construction=1;
            Step(6);
            Assert.AreEqual(1,architecture.Age);
            Assert.IsFalse(architecture.Roofs.gameObject.activeSelf,"Fog cannot show the completed roof");
            Assert.IsTrue(world.Issue(new GameCommand{player=1,kind=CommandKind.Demolish,actors=new[]{house.id}}).accepted);
            Step(6);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.AreSame(remembered,Ghost());
            Assert.AreEqual(marker,Pixel());
            yield return Capture("out-of-sight-after-demolition");

            game.Controls.enabled=true;
            game.Controls.Select(scout);
            var pointer=ScreenPoint(site);
            AssertWorldPoint(pointer);
            yield return Click(pointer,MouseButton.Right);
            Assert.AreEqual(OrderKind.Move,scout.orders.Peek().kind,"A remembered model has no selectable or attackable entity");
            Step(125);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.AreEqual(VisibilityState.Visible,world.Fog.At(0,site));
            Assert.IsNull(Ghost());
            Assert.AreNotEqual(marker,Pixel());
            yield return Capture("rechecked");

            Transform Ghost()=>session.GetComponentsInChildren<Transform>()
                .SingleOrDefault(t=>t.name=="Remembered building "+house.id);
            void Step(int count){for(int i=0;i<count;i++)world.Tick(.1f);}
            void Move(Vector2 point)
            {
                var result=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,
                    order=OrderKind.Move,actors=new[]{scout.id},point=point});
                Assert.IsTrue(result.accepted,result.reason);
            }
        }

        IEnumerator Capture(string phase)
        {
            string output=Environment.GetEnvironmentVariable("FRONTIER_BUILDING_MEMORY_REVIEW");
            if(string.IsNullOrEmpty(output))yield break;
            Directory.CreateDirectory(output);
            var camera=game.GameCamera;
            var target=new RenderTexture(640,360,24);
            var image=new Texture2D(640,360,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                Assert.IsTrue(target.Create());
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                yield return null;
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,640,360),0,0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(output,phase+".png"),image.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(output,phase+"-minimap.png"),game.View.Minimap.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;
                target.Release();
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(image);
            }
        }
    }
}
