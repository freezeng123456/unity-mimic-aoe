using System.Collections;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Frontier.Tests
{
    public sealed class CombatPresentationTests
    {
        [UnityTest] public IEnumerator ProjectileCannotExposeTheHiddenMiddleOfItsFlight()
        {
            var go=new GameObject("Projectile fog test");
            try
            {
                var game=go.AddComponent<GameController>();yield return null;game.StartMatch();
                var w=game.World;w.Paused=true;w.Time=5;
                Vector2 start=new Vector2(48,32),end=new Vector2(80,32),middle=(start+end)*.5f;
                w.Fog.Reveal(0,start,2);w.Fog.Reveal(0,end,2);
                Assert.AreNotEqual(VisibilityState.Visible,w.Fog.At(0,middle));
                w.Projectiles.Add(new ProjectileState{start=start,end=end,firedAt=0,hitAt=10});yield return null;
                Assert.AreEqual(0,game.View.GetComponentsInChildren<LineRenderer>(true).Count(l=>l.name=="Projectile"&&l.gameObject.activeSelf));
                w.Fog.Reveal(0,middle,3);yield return null;
                Assert.AreEqual(1,game.View.GetComponentsInChildren<LineRenderer>(true).Count(l=>l.name=="Projectile"&&l.gameObject.activeSelf));
            }
            finally{Object.Destroy(go);}
            yield return null;
        }
        [UnityTest] public IEnumerator IncendiaryArrowAndBuildingFireFollowCurrentVisibility()
        {
            var go=new GameObject("Incendiary siege review");
            try
            {
                var cameraObject=new GameObject("Siege camera");cameraObject.transform.SetParent(go.transform);
                cameraObject.tag="MainCamera";
                var camera=cameraObject.AddComponent<Camera>();camera.GetUniversalAdditionalCameraData().renderShadows=true;
                var sunObject=new GameObject("Siege sun");sunObject.transform.SetParent(go.transform);
                sunObject.transform.rotation=Quaternion.Euler(44,-38,0);
                var sun=sunObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.60f;sun.shadows=LightShadows.Soft;
                var game=go.AddComponent<GameController>();game.PlayerCivilization="coast";game.OpponentCivilization="ottoman";
                game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;game.StartMatch();game.enabled=false;game.Controls.enabled=false;
                var world=game.World;
                var feedback=game.View.GetComponentInChildren<CombatFeedback>();
                var archer=world.Spawn("longbow",0,new Vector2(40,34));
                var building=world.Spawn("house",1,new Vector2(54,34));
                world.Fog.Tick(world.Entities);world.ApplyTechnology(0,World.SiegeArcheryTechnology);
                var order=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,
                    actors=new[]{archer.id},target=building.id,point=building.position});
                Assert.IsTrue(order.accepted,order.reason);
                for(int step=0;step<30&&!world.Projectiles.Any(p=>p.target==building.id);step++)
                {world.Tick(.05f);yield return null;}
                var arrow=world.Projectiles.Single(p=>p.target==building.id);
                Assert.IsTrue(arrow.incendiary);
                world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,
                    actors=new[]{archer.id},point=new Vector2(30,34)});
                while(world.Time<Mathf.Lerp(arrow.firedAt,arrow.hitAt,.67f)){world.Tick(.05f);yield return null;}
                var line=game.View.GetComponentsInChildren<LineRenderer>().Single(l=>l.name=="Projectile"&&l.gameObject.activeSelf);
                Assert.AreEqual(5,line.positionCount);
                Capture("fire-arrow.png");
                for(int step=0;step<30&&world.BurningArrows.Count==0;step++){world.Tick(.05f);yield return null;}
                Assert.AreEqual(1,feedback.BurningBuildingCount);
                for(int step=0;step<4;step++){world.Tick(.10f);yield return null;}
                Capture("burning-building.png");

                world.Fog.Tick(new List<EntityState>());
                yield return null;
                Assert.AreEqual(0,feedback.BurningBuildingCount);
                Assert.AreEqual(1,world.BurningArrows.Count,"Visibility changes presentation only");
                world.Fog.Tick(world.Entities);yield return null;
                Assert.AreEqual(1,feedback.BurningBuildingCount);
                for(int step=0;step<115;step++)world.Tick(.1f);
                yield return null;
                Assert.IsEmpty(world.BurningArrows);Assert.AreEqual(0,feedback.BurningBuildingCount);

                void Capture(string filename)
                {
                    string output=System.Environment.GetEnvironmentVariable("FRONTIER_SIEGE164_IMAGES");
                    if(string.IsNullOrEmpty(output))return;
                    Directory.CreateDirectory(output);
                    var focus=new Vector3(51,world.SurfaceHeight(building.position)+1.3f,34);
                    camera.transform.position=focus+new Vector3(5,5.7f,-8);
                    camera.transform.LookAt(focus);camera.orthographic=true;camera.orthographicSize=4.1f;camera.aspect=1280f/720;
                    feedback.Tick();
                    var target=new RenderTexture(1280,720,24);
                    var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
                    var previous=RenderTexture.active;
                    try
                    {
                        var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
                        Assert.IsTrue(RenderPipeline.SupportsRenderRequest(camera,request));
                        RenderPipeline.SubmitRenderRequest(camera,request);
                        RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply(false);
                        File.WriteAllBytes(Path.Combine(output,filename),pixels.EncodeToPNG());
                    }
                    finally{RenderTexture.active=previous;target.Release();Object.Destroy(target);Object.Destroy(pixels);}
                }
            }
            finally{Object.Destroy(go);}
            yield return null;
        }

        [UnityTest] public IEnumerator EventTimeVisibilityPauseAndPoolSurviveMatchReset()
        {
            var go=new GameObject("Feedback test");var feedback=go.AddComponent<CombatFeedback>();
            try
            {
                var w=new World(Catalog.Load());feedback.Bind(w,0,go.transform);
                Vector2 hidden=new Vector2(100,100);w.Emit("Fire",1,0,"Ranged",1,0,hidden);
                w.Fog.Reveal(0,hidden,3);feedback.Tick();
                Assert.AreEqual(0,feedback.ActiveCount,"Revealing a location later must not replay its previously hidden shot");
                Vector2 point=new Vector2(28,28);
                for(int i=0;i<50;i++)w.Emit("Fire",0,0,"Ranged",1,0,point);
                feedback.Tick();Assert.AreEqual(CombatFeedback.Capacity,feedback.ActiveCount);
                w.Paused=true;for(int i=0;i<10;i++)w.Tick(.1f);feedback.Tick();
                Assert.AreEqual(CombatFeedback.Capacity,feedback.ActiveCount);
                w.Paused=false;for(int i=0;i<4;i++)w.Tick(.1f);feedback.Tick();
                Assert.AreEqual(CombatFeedback.Capacity,feedback.ActiveCount,"Powder smoke persists after the brief flash");
                Assert.IsFalse(go.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Flash or impact core"&&r.enabled));
                for(int i=0;i<16;i++)w.Tick(.1f);feedback.Tick();
                Assert.AreEqual(0,feedback.ActiveCount);Assert.AreEqual(CombatFeedback.Capacity,feedback.PooledCount);
                w.Emit("Impact",0,0,"Projectile impact",1,0,point);feedback.Tick();Assert.AreEqual(1,feedback.ActiveCount);
                w.Fog.Tick(new System.Collections.Generic.List<EntityState>());feedback.Tick();Assert.AreEqual(0,feedback.ActiveCount,"Losing current vision must hide existing effects too");
                feedback.Bind(new World(Catalog.Load()),0,go.transform);yield return null;
                Assert.AreEqual(0,feedback.ActiveCount);Assert.AreEqual(0,feedback.PooledCount);
                Assert.AreEqual(0,go.transform.childCount,"Reset releases all effect objects");
            }
            finally{Object.Destroy(go);}
            yield return null;
        }
        [UnityTest] public IEnumerator AudioRoutesMeleeAndNoticesAndRejectsPreviouslyHiddenShots()
        {
            var go=new GameObject("Audio test");
            try
            {
                var game=go.AddComponent<GameController>();yield return null;game.StartMatch();
                var w=game.World;var audio=game.Audio;audio.ResetMatch();
                var source=w.Entities.First(e=>e.owner==0&&(e.def.tags&Tags.Explorer)!=0);
                w.Emit("Fire",0,source.id,"Melee");audio.OnEvent(w.Events.Last());
                Assert.AreEqual(EventAudio.SoundCategory.Melee,audio.LastCategory);Assert.AreEqual(1,audio.PlayedCount);
                w.Emit("Fire",1,0,"Ranged",0,0,new Vector2(100,100));var hidden=w.Events.Last();w.Fog.Reveal(0,hidden.position,3);audio.OnEvent(hidden);
                Assert.AreEqual(1,audio.PlayedCount);
                w.Emit("ShipmentArrived",0,0,"Delivery",0,0,new Vector2(120,120));audio.OnEvent(w.Events.Last());
                Assert.AreEqual(EventAudio.SoundCategory.Notice,audio.LastCategory);Assert.AreEqual(2,audio.PlayedCount,"Own strategic notices must not disappear with camera distance");
                game.ReturnToMenu();Assert.AreEqual(0,audio.PlayedCount);game.StartMatch();
                Assert.AreEqual(12,audio.SourceCount,"Restart reuses the bounded audio pool");
            }
            finally{Object.Destroy(go);}
            yield return null;
        }
    }
}
