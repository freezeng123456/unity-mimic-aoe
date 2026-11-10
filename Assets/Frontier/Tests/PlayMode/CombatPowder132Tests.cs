using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Frontier.Tests
{
    public sealed class CombatPowder132Tests
    {
        private GameObject stage;
        private World world;
        private CombatFeedback feedback;
        [SetUp] public void Setup()
        {
            stage=new GameObject("Powder and impact presentation checks");
            world=new World(Catalog.Load());feedback=stage.AddComponent<CombatFeedback>();feedback.Bind(world,0,stage.transform);
        }
        [UnityTearDown] public IEnumerator Finish(){Object.Destroy(stage);yield return null;}
        private void Fire(string id)
        {
            var source=world.Spawn(id,0,new Vector2(28,28));world.Fog.Reveal(0,source.position,5);
            world.Emit("Fire",0,source.id,"Ranged",1,0,source.position);feedback.Tick();
        }
        private Renderer[] Smoke()=>stage.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Powder smoke"&&r.enabled).ToArray();
        private static Color Tint(Renderer renderer)
        {var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);return block.GetColor("_BaseColor");}

        [UnityTest] public IEnumerator PowderOutlivesFlashDriftsAndFadesWithoutChangingTheMatch()
        {
            Fire("musketeer");Assert.AreEqual(1,feedback.ActiveCount);Assert.AreEqual(3,Smoke().Length);
            var smoke=Smoke()[0];var initial=smoke.transform.position;float initialAlpha=Tint(smoke).a;
            world.Time=.6f;string state=JsonUtility.ToJson(world.CaptureState());feedback.Tick();
            Assert.AreEqual(state,JsonUtility.ToJson(world.CaptureState()),"Visual updates cannot advance or mutate simulation");
            Assert.AreEqual(1,feedback.ActiveCount);Assert.Greater(Vector3.Distance(initial,smoke.transform.position),.1f);
            Assert.IsFalse(stage.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Flash or impact core"&&r.enabled));
            Assert.That(Tint(smoke).a,Is.InRange(.01f,initialAlpha));
            world.Time=1.10f;feedback.Tick();Assert.Less(Tint(smoke).a,.01f);
            world.Time=1.16f;feedback.Tick();Assert.AreEqual(0,feedback.ActiveCount);Assert.AreEqual(1,feedback.PooledCount);
            yield return null;
        }

        [UnityTest] public IEnumerator ArtilleryHasLongerSmokeButCurrentFogStillHidesItImmediately()
        {
            Fire("cannon");world.Time=1.3f;feedback.Tick();Assert.AreEqual(1,feedback.ActiveCount);
            Assert.AreEqual(3,Smoke().Length);Assert.Greater(Smoke().Max(r=>r.bounds.size.x),.6f);
            world.Fog.RestoreState(new int[world.Fog.CaptureState().Length]);feedback.Tick();
            Assert.AreEqual(0,feedback.ActiveCount);Assert.IsEmpty(Smoke());
            yield return null;
        }

        [UnityTest] public IEnumerator NativeSmokeShaderBlendsTransparentEdgesInsteadOfDrawingAnOpaqueSquare()
        {
            Fire("musketeer");var source=Smoke()[0];
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.transform.SetParent(stage.transform);quad.layer=30;
            quad.transform.position=new Vector3(4096,-4096,4096);quad.transform.localScale=Vector3.one*1.6f;
            quad.GetComponent<Renderer>().sharedMaterial=source.sharedMaterial;
            var camera=new GameObject("Smoke alpha acceptance camera").AddComponent<Camera>();camera.transform.SetParent(stage.transform);
            camera.enabled=false;camera.orthographic=true;camera.orthographicSize=1;camera.cullingMask=1<<30;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.28f,.43f);
            camera.transform.position=quad.transform.position+Vector3.forward*3;camera.transform.LookAt(quad.transform.position);
            var rt=new RenderTexture(64,64,24,RenderTextureFormat.ARGB32);rt.Create();
            var image=new Texture2D(64,64,TextureFormat.RGBA32,false);
            try
            {
                yield return null;
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});yield return null;
                var previous=RenderTexture.active;RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,64,64),0,0);image.Apply();RenderTexture.active=previous;
                Color background=image.GetPixel(2,2),insideCorner=image.GetPixel(10,10),center=image.GetPixel(32,32);
                Assert.Less(Vector4.Distance(background,insideCorner),.035f,"Transparent corners inside the quad must preserve the scene behind them");
                Assert.Greater(Vector4.Distance(background,center),.10f,"The smoke cloud must actually contribute pixels");
            }
            finally{rt.Release();Object.Destroy(rt);Object.Destroy(image);}
        }

        [UnityTest] public IEnumerator ImpactUsesSoftDustAndReusesTheSameBoundedResources()
        {
            Fire("musketeer");world.Time=2;feedback.Tick();Assert.AreEqual(1,feedback.PooledCount);
            world.Emit("Impact",0,0,"Projectile impact",1,0,new Vector2(28,28));feedback.Tick();
            Assert.AreEqual(1,feedback.ActiveCount);Assert.AreEqual(0,feedback.PooledCount);
            Assert.AreEqual(3,Smoke().Length);
            Assert.IsFalse(stage.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Flash or impact core"&&r.enabled));
            Assert.AreEqual(2,stage.GetComponentsInChildren<Renderer>(true).Select(r=>r.sharedMaterial).Distinct().Count());
            Assert.IsFalse(stage.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled),"Visual dust cannot block picking or movement");
            world.Time=3;feedback.Tick();Assert.AreEqual(0,feedback.ActiveCount);
            feedback.Bind(new World(Catalog.Load()),0,stage.transform);yield return null;
            Assert.AreEqual(0,stage.transform.childCount);Assert.AreEqual(0,feedback.PooledCount);
        }
    }
}
