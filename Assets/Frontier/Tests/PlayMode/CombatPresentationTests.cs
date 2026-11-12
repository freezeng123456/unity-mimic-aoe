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
                    CaptureCamera(camera,Path.Combine(output,filename));
                }
            }
            finally{Object.Destroy(go);}
            yield return null;
        }

        [UnityTest] public IEnumerator BritishRangerChangesTheVisibleModelOnShipmentArrival()
        {
            string output=System.Environment.GetEnvironmentVariable("FRONTIER_RANGERS165_IMAGES");
            var go=new GameObject("British Ranger battle review");
            try
            {
                var game=go.AddComponent<GameController>();
                game.PlayerCivilization="coast";game.OpponentCivilization="ottoman";
                game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;
                game.StartMatch();game.enabled=false;game.Controls.enabled=false;
                var world=game.World;
                var player=world.Players[0];player.age=4;player.shipmentTokens=1;
                player.deck.Clear();player.deck.AddRange(DeckLibrary.Preset(game.Rules,"coast","military"));
                var field=Enumerable.Range(0,24).Select(i=>new Vector2(42+i%4*3,40+i/4*3)).First(point=>
                    world.Layout.LandRegion(point)!=0&&world.Entities.All(entity=>
                        !entity.Alive||Vector2.SqrMagnitude(entity.position-point)>25));
                var archer=world.Spawn("longbow",0,field-Vector2.right);
                var musketeer=world.Spawn("musketeer",0,field+Vector2.right);
                archer.facing=new Vector2(0,-1);musketeer.facing=archer.facing;
                world.Fog.Tick(world.Entities);
                var lightObject=new GameObject("Rifle company afternoon light");lightObject.transform.SetParent(go.transform);
                lightObject.transform.rotation=Quaternion.Euler(42,-36,0);
                var sun=lightObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.65f;
                var camera=game.GameCamera;camera.aspect=1280f/720;
                var focus=new Vector3(field.x,world.SurfaceHeight(field)+1.05f,field.y);
                camera.transform.position=focus+new Vector3(0,2,-7);camera.transform.LookAt(focus);
                camera.orthographicSize=1.75f;
                for(int frame=0;frame<8;frame++)yield return null;
                var oldModel=game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+archer.id);
                if(!string.IsNullOrEmpty(output))
                {
                    Directory.CreateDirectory(output);CaptureCamera(camera,Path.Combine(output,"before-rangers.png"));
                }
                var sent=world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=World.BritishRangersCard});
                Assert.IsTrue(sent.accepted,sent.reason);
                // Advance the actual shipment while keeping the comparison camera
                // clear of unrelated units moving through the field.
                world.TickEconomy(game.Rules.Card(World.BritishRangersCard).travel+.1f);
                for(int frame=0;frame<8;frame++)yield return null;
                var updated=game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+archer.id);
                Assert.AreNotSame(oldModel,updated);
                Assert.AreEqual(World.BritishRanger,archer.def.id);
                if(!string.IsNullOrEmpty(output))
                {
                    var asset=game.View.SkinnedUnits.Resolve(World.BritishRanger,"coast",4);
                    Assert.IsNotNull(asset,"Run the installed Ranger art preparation before native visual acceptance");
                    Assert.IsTrue(updated.GetComponentsInChildren<Renderer>(true).Any(renderer=>
                        renderer.sharedMaterials.Any(material=>material!=null&&material.HasProperty("_RifleGreen")&&
                            material.GetFloat("_RifleGreen")>.5f)));
                    CaptureCamera(camera,Path.Combine(output,"guard-ranger.png"));
                }
            }
            finally{Object.Destroy(go);}
            yield return null;
        }

        static void CaptureCamera(Camera camera,string path)
        {
            var target=new RenderTexture(1280,720,24);
            var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
                Assert.IsTrue(RenderPipeline.SupportsRenderRequest(camera,request));
                RenderPipeline.SubmitRenderRequest(camera,request);
                RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply(false);
                File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally{RenderTexture.active=previous;target.Release();Object.Destroy(target);Object.Destroy(pixels);}
        }

        [UnityTest] public IEnumerator BlackWatchAndTavernUseTheirOwnBattlefieldModels()
        {
            var session=new GameObject("British tavern visual review");
            try
            {
                var game=session.AddComponent<GameController>();
                game.PlayerCivilization="coast";game.OpponentCivilization="ottoman";
                game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;
                game.StartMatch();game.enabled=false;game.Controls.enabled=false;
                var world=game.World;
                world.Players[0].age=3;
                var center=Enumerable.Range(0,60).Select(i=>new Vector2(42+i%5*3,44+i/5*3)).First(point=>
                    world.Layout.LandRegion(point)!=0&&world.Entities.All(entity=>
                        !entity.Alive||Vector2.SqrMagnitude(entity.position-point)>64));
                var tavern=world.Spawn(World.BritishTavern,0,center+new Vector2(1.2f,1));
                var soldier=world.Spawn(World.BlackWatchHighlander,0,center+new Vector2(-1.6f,-1));
                soldier.facing=new Vector2(0,-1);
                world.Fog.Tick(world.Entities);
                var sun=new GameObject("Tavern sunlight").AddComponent<Light>();
                sun.transform.SetParent(session.transform);
                sun.transform.rotation=Quaternion.Euler(46,-32,0);
                sun.type=LightType.Directional;sun.intensity=1.5f;sun.shadows=LightShadows.Soft;
                var camera=game.GameCamera;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+1.5f,center.y);
                camera.aspect=1280f/720;camera.orthographicSize=3.6f;
                camera.transform.position=focus+new Vector3(-.7f,4.5f,-8);camera.transform.LookAt(focus);
                for(int frame=0;frame<8;frame++)yield return null;
                var tavernView=game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+tavern.id);
                Assert.IsTrue(tavernView.GetComponentsInChildren<Transform>().Any(t=>t.name.Contains("Tavern hanging tankard")));
                var soldierView=game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+soldier.id);
                Assert.IsNotNull(soldierView.GetComponentInChildren<UnitRig>());
                string output=System.Environment.GetEnvironmentVariable("FRONTIER_CHURCH166_IMAGES");
                if(!string.IsNullOrEmpty(output))
                {
                    Assert.IsNotNull(game.View.SkinnedUnits.Resolve(World.BritishRanger,"coast",2));
                    Directory.CreateDirectory(output);
                    CaptureCamera(camera,Path.Combine(output,"black-watch-tavern.png"));
                }
            }
            finally{Object.Destroy(session);}
            yield return null;
        }

        [UnityTest] public IEnumerator InstalledOttomanFusilierUsesDistinctCoatAndHeadwear()
        {
            string output=System.Environment.GetEnvironmentVariable("FRONTIER_PALACE167_IMAGES");
            if(string.IsNullOrEmpty(output))yield break;
            var go=new GameObject("Ottoman new order visual review");
            try
            {
                var game=go.AddComponent<GameController>();
                game.PlayerCivilization="ottoman";game.OpponentCivilization="coast";
                game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;
                game.StartMatch();game.enabled=false;game.Controls.enabled=false;
                var world=game.World;world.Players[0].age=3;
                var center=Enumerable.Range(0,60).Select(i=>new Vector2(42+i%5*3,44+i/5*3)).First(point=>
                    world.Layout.LandRegion(point)!=0&&world.Entities.All(entity=>
                        !entity.Alive||Vector2.SqrMagnitude(entity.position-point)>64));
                var janissary=world.Spawn("janissary",0,center-Vector2.right);
                var fusilier=world.Spawn(World.NizamFusilier,0,center+Vector2.right);
                fusilier.facing=janissary.facing=new Vector2(0,-1);
                world.Fog.Tick(world.Entities);
                var sun=new GameObject("Ottoman infantry comparison light").AddComponent<Light>();
                sun.transform.SetParent(go.transform);sun.transform.rotation=Quaternion.Euler(44,-32,0);
                sun.type=LightType.Directional;sun.intensity=1.55f;
                var camera=game.GameCamera;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+1.06f,center.y);
                camera.aspect=1280f/720;camera.orthographicSize=1.5f;
                camera.transform.position=focus+new Vector3(0,1.7f,-8);camera.transform.LookAt(focus);
                for(int frame=0;frame<8;frame++)yield return null;
                var visual=game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+fusilier.id);
                Assert.IsTrue(visual.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.sharedMesh.name=="NizamCap"));
                Assert.IsTrue(visual.GetComponentsInChildren<Renderer>().Any(r=>r.sharedMaterials.Any(m=>m!=null&&m.name=="NizamCloth")));
                Directory.CreateDirectory(output);
                CaptureCamera(camera,Path.Combine(output,"janissary-and-nizam.png"));
            }
            finally{Object.Destroy(go);}
            yield return null;
        }

        [UnityTest] public IEnumerator OttomanRosterShowsBowHalberdSabreAndGrenade()
        {
            string output=System.Environment.GetEnvironmentVariable("FRONTIER_ROSTER168_IMAGES");
            var go=new GameObject("Ottoman roster visual review");
            try
            {
                var game=go.AddComponent<GameController>();
                game.PlayerCivilization="ottoman";game.OpponentCivilization="france";
                game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;
                game.StartMatch();game.enabled=false;game.Controls.enabled=false;
                var world=game.World;world.Players[0].age=2;
                var center=Enumerable.Range(0,60).Select(i=>new Vector2(42+i%5*3,44+i/5*3)).First(point=>
                    world.Layout.LandRegion(point)!=0&&world.Entities.All(entity=>
                        !entity.Alive||Vector2.SqrMagnitude(entity.position-point)>64));
                var bow=world.Spawn("azap",0,center-Vector2.right*3.1f);
                var halberd=world.Spawn("azap",0,center-Vector2.right*1.1f);
                var deli=world.Spawn("deli",0,center+Vector2.right*1.1f);
                var humbaraci=world.Spawn("humbaraci",0,center+Vector2.right*3.3f);
                foreach(var entity in new[]{bow,halberd,deli,humbaraci})entity.facing=new Vector2(.48f,-.87f);
                Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.ToggleMode,actors=new[]{halberd.id}}).accepted);
                bow.fireAt=world.Time+.12f;
                humbaraci.fireAt=world.Time+.16f;
                world.Fog.Tick(world.Entities);

                var sun=new GameObject("Ottoman roster comparison light").AddComponent<Light>();
                sun.transform.SetParent(go.transform);sun.transform.rotation=Quaternion.Euler(44,-32,0);
                sun.type=LightType.Directional;sun.intensity=1.5f;
                var camera=game.GameCamera;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+1.4f,center.y);
                camera.aspect=1280f/720;camera.orthographicSize=2.65f;
                camera.transform.position=focus+new Vector3(0,2.15f,-11);camera.transform.LookAt(focus);
                for(int frame=0;frame<8;frame++)yield return null;

                UnitRig Rig(EntityState unit)=>game.View.GetComponentsInChildren<Transform>()
                    .Single(t=>t.name=="Entity "+unit.id).GetComponentInChildren<UnitRig>();
                var archer=Rig(bow);var pike=Rig(halberd);
                Assert.IsTrue(archer.Weapon.gameObject.activeInHierarchy);
                Assert.IsFalse(archer.MeleeWeapon.gameObject.activeInHierarchy);
                Assert.IsTrue(pike.MeleeWeapon.gameObject.activeInHierarchy);
                Assert.IsFalse(pike.Weapon.gameObject.activeInHierarchy);
                Assert.IsNotNull(Rig(deli).LeftHorseLeg);
                Assert.IsTrue(Rig(humbaraci).GrenadeThrow);
                if(!string.IsNullOrEmpty(output))
                {
                    Directory.CreateDirectory(output);
                    CaptureCamera(camera,Path.Combine(output,"ottoman-commerce-roster.png"));
                }
            }
            finally{Object.Destroy(go);}
            yield return null;
        }

        [UnityTest] public IEnumerator OttomanYorukAndBashibozukUseTheInstalledWorkerAndLevyArt()
        {
            string output=System.Environment.GetEnvironmentVariable("FRONTIER_LEVIES169_IMAGES");
            if(string.IsNullOrEmpty(output))yield break;
            var go=new GameObject("Town defense visual review");
            try
            {
                var game=go.AddComponent<GameController>();
                game.PlayerCivilization="ottoman";game.OpponentCivilization="france";
                game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;
                game.StartMatch();game.enabled=false;game.Controls.enabled=false;
                var world=game.World;
                var center=Enumerable.Range(0,60).Select(i=>new Vector2(42+i%5*3,44+i/5*3)).First(point=>
                    world.Layout.LandRegion(point)!=0&&world.Entities.All(entity=>
                        !entity.Alive||Vector2.SqrMagnitude(entity.position-point)>64));
                var worker=world.Spawn(World.Yoruk,0,center-Vector2.right*1.7f);
                var levy=world.Spawn(World.Bashibozuk,0,center);
                var militia=world.Spawn(World.Militiaman,0,center+Vector2.right*1.7f);
                worker.facing=levy.facing=militia.facing=new Vector2(.38f,-.93f);
                world.Fog.Tick(world.Entities);

                var sun=new GameObject("Town defense comparison light").AddComponent<Light>();
                sun.transform.SetParent(go.transform);sun.transform.rotation=Quaternion.Euler(44,-32,0);
                sun.type=LightType.Directional;sun.intensity=1.55f;
                var camera=game.GameCamera;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+1.02f,center.y);
                camera.aspect=1280f/720;camera.orthographicSize=1.7f;
                camera.transform.position=focus+new Vector3(0,1.7f,-9);camera.transform.LookAt(focus);
                for(int frame=0;frame<8;frame++)yield return null;

                Transform Visual(EntityState unit)=>game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+unit.id);
                Assert.IsNotEmpty(Visual(worker).GetComponentsInChildren<SkinnedMeshRenderer>());
                var skins=Visual(levy).GetComponentsInChildren<SkinnedMeshRenderer>();
                Assert.IsTrue(skins.Any(r=>r.sharedMesh.name=="LevyCap"));
                Assert.IsTrue(skins.Any(r=>r.sharedMaterials.Any(m=>m!=null&&m.name=="LevyCloth")));
                Assert.IsNotNull(Visual(militia).GetComponentInChildren<UnitRig>());
                Directory.CreateDirectory(output);
                CaptureCamera(camera,Path.Combine(output,"yoruk-bashibozuk-militiaman.png"));
            }
            finally{Object.Destroy(go);}
            yield return null;
        }

        [UnityTest] public IEnumerator OttomanHandMortarReplacesTheThrownGrenadeOnTheExistingRig()
        {
            string output=System.Environment.GetEnvironmentVariable("FRONTIER_SCHOOLS170_IMAGES");
            var go=new GameObject("Humbaracı weapon comparison");
            try
            {
                var game=go.AddComponent<GameController>();
                game.PlayerCivilization="ottoman";game.OpponentCivilization="ottoman";
                game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;
                game.StartMatch();game.enabled=false;game.Controls.enabled=false;
                var world=game.World;
                var center=Enumerable.Range(0,60).Select(i=>new Vector2(42+i%5*3,44+i/5*3)).First(point=>
                    world.Layout.LandRegion(point)!=0&&world.Entities.All(entity=>
                        !entity.Alive||Vector2.SqrMagnitude(entity.position-point)>64));
                var launcher=world.Spawn(World.Humbaraci,0,center+Vector2.right*1.1f);
                var hand=world.Spawn(World.Humbaraci,1,center-Vector2.right*1.1f);
                launcher.facing=hand.facing=new Vector2(.42f,-.91f);
                launcher.fireAt=hand.fireAt=world.Time+.16f;
                world.Fog.Tick(world.Entities);
                var sun=new GameObject("Humbaracı comparison light").AddComponent<Light>();
                sun.transform.SetParent(go.transform);sun.transform.rotation=Quaternion.Euler(44,-32,0);
                sun.type=LightType.Directional;sun.intensity=1.55f;
                var camera=game.GameCamera;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+1.1f,center.y);
                camera.aspect=1280f/720;camera.orthographicSize=1.45f;
                camera.transform.position=focus+new Vector3(0,1.7f,-8);camera.transform.LookAt(focus);
                for(int frame=0;frame<8;frame++)yield return null;

                UnitRig Rig(EntityState unit)=>game.View.GetComponentsInChildren<Transform>()
                    .Single(t=>t.name=="Entity "+unit.id).GetComponentInChildren<UnitRig>();
                var rig=Rig(launcher);
                Assert.IsTrue(rig.Weapon.gameObject.activeInHierarchy);
                Assert.IsFalse(rig.GrenadeLauncher.gameObject.activeInHierarchy);
                world.ApplyTechnology(0,World.GrenadeLaunchersTechnology);
                for(int frame=0;frame<8;frame++)yield return null;
                Assert.AreSame(rig,Rig(launcher));
                Assert.IsTrue(rig.GrenadeLauncher.gameObject.activeInHierarchy);
                Assert.IsFalse(rig.Weapon.gameObject.activeInHierarchy);
                Assert.IsTrue(Rig(hand).Weapon.gameObject.activeInHierarchy);
                if(!string.IsNullOrEmpty(output))
                {
                    Directory.CreateDirectory(output);
                    CaptureCamera(camera,Path.Combine(output,"humbaraci-grenade-and-hand-mortar.png"));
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
