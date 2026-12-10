using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class ItalianGalleassInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator NativeMouseTargetsAHostileHullAndFiresRoundelFromTheSameSelection()
        {
            game.PlayerCivilization=World.Italian;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.River;
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            world.Players[0].age=2;
            var ship=world.Spawn(World.Galleass,0,new Vector2(60,18));
            var enemy=world.Spawn("frigate",1,new Vector2(60,26));
            ship.attackReadyAt=enemy.attackReadyAt=1000;
            world.Tick(.1f);

            game.Controls.Focus(new Vector2(60,22));
            yield return Ready();
            var shipScreen=ScreenPoint(ship.position,MapTopology.WaterHeight+1.05f);
            AssertWorldPoint(shipScreen);
            yield return Click(shipScreen);
            Assert.AreEqual(ship.id,game.Controls.FirstSelected?.id);

            var model=GameObject.Find("Entity "+ship.id);
            Assert.IsNotNull(model.GetComponentInChildren<BoatPresentationMotion>());
            var renderers=model.GetComponentsInChildren<MeshRenderer>();
            Assert.IsTrue(renderers.Any(r=>r.name.StartsWith("Galleass long oared hull")));
            Assert.IsTrue(renderers.Any(r=>r.name.StartsWith("Galleass bronze ram")));

            yield return Click(ButtonCenter(FindButton("RAM")));
            Assert.IsTrue(game.Controls.GalleassRamMode);
            yield return new WaitForSecondsRealtime(.26f);
            var enemyScreen=ScreenPoint(enemy.position,MapTopology.WaterHeight+1f);
            AssertWorldPoint(enemyScreen);
            yield return Click(enemyScreen);
            Assert.IsFalse(game.Controls.GalleassRamMode);
            Assert.AreEqual(OrderKind.GalleassRam,ship.orders.Peek().kind);
            Assert.AreEqual(enemy.id,ship.orders.Peek().target);

            for(int i=0;i<100&&ship.orders.Count>0;i++)world.Tick(.1f);
            Assert.That(world.Events.Count(e=>e.kind=="GalleassRamImpact"&&e.target==enemy.id),Is.EqualTo(1));
            Assert.Greater(ship.galleassRamReadyAt,world.Time);
            yield return Ready();
            Assert.IsFalse(FindButton("RAM").interactable);
            Assert.IsTrue(FindButton("ROUNDEL").interactable);
            yield return Click(ButtonCenter(FindButton("ROUNDEL")));
            Assert.AreEqual(16,world.Projectiles.Count(p=>p.galleassRoundel));
            Assert.Greater(ship.galleassRoundelReadyAt,world.Time);

            string captures=Environment.GetEnvironmentVariable("FRONTIER_GALLEASS285_OUTPUT");
            if(!string.IsNullOrEmpty(captures))
            {
                world.Tick(.1f);
                yield return Ready();
                yield return Capture(ship.position,captures);
            }
            TestContext.WriteLine($"GALLEASS_NATIVE selected={ship.id} ram_target={enemy.id} roundel_shots=16 separate_cooldowns=true");
        }

        private IEnumerator Capture(Vector2 point,string destination)
        {
            const int width=768,height=432;
            var subject=new Vector3(point.x,MapTopology.WaterHeight+.84f,point.y);
            var cameraObject=new GameObject("Galleass proof camera");
            var camera=cameraObject.AddComponent<Camera>();
            camera.enabled=false;
            camera.orthographic=true;
            camera.orthographicSize=4.4f;
            camera.aspect=(float)width/height;
            camera.transform.position=subject+new Vector3(-12,14,-17);
            camera.transform.LookAt(subject);
            var target=new RenderTexture(width,height,24);
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            var originalMode=RenderSettings.ambientMode;
            var originalAmbient=RenderSettings.ambientLight;
            var lightObject=new GameObject("Galleass proof daylight");
            var light=lightObject.AddComponent<Light>();
            light.type=LightType.Directional;
            light.intensity=1.45f;
            light.color=new Color(1f,.95f,.87f);
            light.transform.rotation=Quaternion.Euler(47,-36,0);
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.58f,.63f,.68f);
            try
            {
                var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
                Assert.IsTrue(RenderPipeline.SupportsRenderRequest(camera,request));
                RenderPipeline.SubmitRenderRequest(camera,request);
                yield return null;
                RenderPipeline.SubmitRenderRequest(camera,request);
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,width,height),0,0);
                image.Apply(false);
                Assert.IsTrue(image.GetPixels32().Any(pixel=>pixel.g>32));
                Directory.CreateDirectory(destination);
                File.WriteAllBytes(Path.Combine(destination,"italian-galleass-roundel.jpg"),image.EncodeToJPG(88));
            }
            finally
            {
                RenderTexture.active=previous;
                RenderSettings.ambientMode=originalMode;
                RenderSettings.ambientLight=originalAmbient;
                UnityEngine.Object.Destroy(lightObject);
                UnityEngine.Object.Destroy(image);
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(cameraObject);
            }
        }
    }
}
