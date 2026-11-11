#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class SkinnedUnitAgeWorld143Tests
    {
        SkinnedUnitAnimation134Tests.SkinFixture common,late;
        SkinnedUnitCatalog catalog;
        GameObject gameRoot;
        GameController game;
        World world;

        [UnitySetUp] public IEnumerator SetUp()
        {
            common=Skin("Common all ages",Color.green);late=Skin("French industrial",Color.blue);
            catalog=ScriptableObject.CreateInstance<SkinnedUnitCatalog>();
            catalog.entries=new[]{new SkinnedUnitCatalog.Entry{unitId="musketeer",asset=common.Asset},LateEntry()};
            gameRoot=new GameObject("Age-aware unit integration");game=gameRoot.AddComponent<GameController>();yield return null;
            game.PlayerCivilization="france";game.OpponentCivilization="coast";game.View.SkinnedUnits=catalog;game.StartMatch();
            world=game.World;Assert.IsNotNull(world,game.Notice);
            game.enabled=false;game.Controls.enabled=false;world.Paused=true;world.Time=10;
            world.Players[0].age=3;world.Players[1].age=4;
            yield return null;
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if(gameRoot!=null)Object.Destroy(gameRoot);yield return null;yield return null;
            if(catalog!=null)Object.DestroyImmediate(catalog);
            common?.Dispose();late?.Dispose();common=null;late=null;catalog=null;gameRoot=null;game=null;world=null;
        }

        [UnityTest] public IEnumerator LateOnlyCatalogLeavesEarlyFranceAndOtherCivilizationsOnTheirLegacyModels()
        {
            catalog.entries=new[]{LateEntry()};catalog.Rebuild();
            var french=Spawn(0,31);var british=Spawn(1,34);yield return null;
            Assert.IsNull(FindSkin(french.id));Assert.IsNull(FindSkin(british.id));
            Assert.IsNotNull(FindRig(french.id));Assert.IsNotNull(FindRig(british.id));
            var oldRig=FindRig(french.id);world.Players[0].age=4;yield return null;yield return null;
            Assert.IsTrue(oldRig==null,"The replaced procedural rig must be destroyed");
            AssertSkin(FindSkin(french.id),late);Assert.IsNotNull(FindRig(british.id));
        }

        [UnityTest] public IEnumerator FirstAcquisitionUsesTheActualOwnerAgeInsteadOfTheObserversAge()
        {
            world.Players[0].civilization="coast";world.Players[0].age=1;
            world.Players[1].civilization="france";world.Players[1].age=4;
            catalog.Rebuild();
            var observer=Spawn(0,31);var french=Spawn(1,34);yield return null;
            AssertSkin(FindSkin(observer.id),common);AssertSkin(FindSkin(french.id),late);
            Assert.AreEqual(1,world.Players[0].age);Assert.AreEqual(4,world.Players[1].age);
        }

        [UnityTest] public IEnumerator AgeFourReplacesTheSameEntityAndKeepsOldAndNewPoolResourcesSeparate()
        {
            var french=Spawn(0,31);var british=Spawn(1,34);var retired=Spawn(0,37);yield return null;
            var old=FindSkin(french.id);var other=FindSkin(british.id);var oldPooled=FindSkin(retired.id);
            AssertSkin(old,common);AssertSkin(other,common);
            world.Time=20;world.Remove(retired,1);yield return null;
            world.Time=22.1f;yield return null;
            Assert.IsFalse(oldPooled.gameObject.activeInHierarchy);
            int id=french.id;float hp=french.hp;var position=french.position;var definition=french.def;
            var fog=world.Fog.CaptureState();var earlyClip=common.Asset.motions[0].clip;

            world.Players[0].age=4;yield return null;yield return null;
            var upgraded=FindSkin(id);AssertSkin(upgraded,late);
            Assert.IsTrue(old==null,"Replacing the model must destroy its old animation instance");
            Assert.AreSame(french,world.Get(id));Assert.AreSame(definition,french.def);
            Assert.AreEqual(hp,french.hp);Assert.AreEqual(position,french.position);Assert.AreEqual(22.1f,world.Time);
            CollectionAssert.AreEqual(fog,world.Fog.CaptureState(),"An art refresh must not change simulation visibility");
            Assert.AreSame(other,FindSkin(british.id));AssertSkin(other,common);
            var fresh=Spawn(0,40);yield return null;
            AssertSkin(FindSkin(fresh.id),late);Assert.AreNotSame(oldPooled,FindSkin(fresh.id));
            Assert.IsFalse(oldPooled.gameObject.activeInHierarchy,"The early-model pool must not be reused for industrial units");
            Assert.IsTrue(earlyClip!=null);Assert.IsTrue(common.Mesh!=null);Assert.IsTrue(common.Material!=null);
            Assert.AreEqual(Color.green,common.Material.GetColor("_BaseColor"));
            Assert.AreEqual(Color.blue,late.Material.GetColor("_BaseColor"));

            world.Time=30;world.Remove(french,1);yield return null;
            Assert.AreEqual(UnitPoseState.Death,upgraded.CurrentState);
            world.Time=31;yield return null;Assert.IsTrue(upgraded.gameObject.activeInHierarchy);
            world.Time=32.1f;yield return null;Assert.IsFalse(upgraded.gameObject.activeInHierarchy);
            var replacement=Spawn(0,31);yield return null;
            Assert.AreSame(upgraded,FindSkin(replacement.id));AssertSkin(upgraded,late);
            Assert.AreEqual(UnitPoseState.Idle,upgraded.CurrentState);
            Assert.IsFalse(upgraded.UsingFallbackIdle);Assert.IsTrue(late.Asset.motions[0].clip!=null);
        }

        [UnityTest] public IEnumerator SelectedPortraitChangesWithOwnerAgeAndOtherCivilizationsKeepTheirColours()
        {
            var french=Spawn(0,31);var british=Spawn(1,34);
            game.Controls.RestoreSelection(new[]{french.id});
            var image=game.Hud.GetComponentsInChildren<RawImage>(true)
                .Single(i=>i.name=="Model portrait"&&i.transform.parent.name=="Object badge");
            yield return WaitForPortrait(image,null);var early=image.texture;
            Assert.Greater(ColourPixels(early,false),80,"Age three must render the common green material");
            world.Players[0].age=4;
            yield return WaitForPortrait(image,early);var industrial=image.texture;
            Assert.Greater(ColourPixels(industrial,true),80,"The selected entity's portrait must switch to the late blue material");
            AssertSkin(FindSkin(french.id),late);

            game.Controls.RestoreSelection(new[]{british.id});
            yield return WaitForPortrait(image,industrial);
            Assert.Greater(ColourPixels(image.texture,false),80,"Another age-four civilization must retain its own model");
            var portraits=game.Hud.GetComponent<EntityPortraits>();Assert.IsNotNull(portraits);
            portraits.Clear();
            Assert.IsFalse(((RenderTexture)early).IsCreated());Assert.IsFalse(((RenderTexture)industrial).IsCreated());
            Assert.IsTrue(common.Mesh!=null);Assert.IsTrue(late.Mesh!=null);
        }

        EntityState Spawn(int owner,float x)
        {
            var entity=world.Spawn("musketeer",owner,new Vector2(x,30));world.Fog.Reveal(0,entity.position,8);return entity;
        }
        SkinnedUnitCatalog.Entry LateEntry()=>new SkinnedUnitCatalog.Entry
            {unitId="musketeer",civilization="france",minAge=4,asset=late.Asset};
        SkinnedUnitAnimation FindSkin(int id)=>game.View.GetComponentsInChildren<SkinnedUnitAnimation>(true)
            .SingleOrDefault(actor=>actor.transform.parent.name=="Entity "+id);
        UnitRig FindRig(int id)=>game.View.GetComponentsInChildren<UnitRig>(true)
            .SingleOrDefault(rig=>rig.transform.parent.name=="Entity "+id);
        static void AssertSkin(SkinnedUnitAnimation actor,SkinnedUnitAnimation134Tests.SkinFixture expected)
        {
            Assert.IsNotNull(actor);var renderer=actor.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.AreSame(expected.Mesh,renderer.sharedMesh);Assert.AreSame(expected.Material,renderer.sharedMaterial);
        }
        static SkinnedUnitAnimation134Tests.SkinFixture Skin(string name,Color colour)
        {
            var fixture=new SkinnedUnitAnimation134Tests.SkinFixture(deathSpeed:2,configure:skin=>
            {
                skin.Asset.name=name;skin.Material.SetColor("_BaseColor",colour);
                skin.Mesh.vertices=new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(.5f,1,0),new Vector3(-.5f,1,0)};
                skin.Mesh.triangles=new[]{0,1,2,0,2,3};skin.Mesh.RecalculateNormals();skin.Mesh.RecalculateBounds();
                // Full position bindings keep the portrait quad from collapsing on an absent Y/Z curve.
                var idle=skin.Asset.motions[0].clip;
                AnimationUtility.SetEditorCurve(idle,EditorCurveBinding.FloatCurve("Root/Tip",typeof(Transform),"m_LocalPosition.y"),AnimationCurve.Constant(0,2,1));
                AnimationUtility.SetEditorCurve(idle,EditorCurveBinding.FloatCurve("Root/Tip",typeof(Transform),"m_LocalPosition.z"),AnimationCurve.Constant(0,2,0));
            });
            fixture.Actor.gameObject.SetActive(false);return fixture;
        }
        static IEnumerator WaitForPortrait(RawImage image,Texture previous)
        {
            for(int i=0;i<120&&(image.texture==null||image.texture==previous);i++)yield return null;
            Assert.IsNotNull(image.texture);Assert.AreNotSame(previous,image.texture);Assert.IsTrue(image.enabled);
        }
        static int ColourPixels(Texture texture,bool blue)
        {
            var before=RenderTexture.active;var pixels=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);
            try
            {
                RenderTexture.active=(RenderTexture)texture;pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);pixels.Apply();
                return pixels.GetPixels32().Count(p=>blue?p.b>80&&p.b>p.r*1.8f&&p.b>p.g*1.8f:p.g>80&&p.g>p.r*1.8f&&p.g>p.b*1.8f);
            }
            finally{RenderTexture.active=before;Object.DestroyImmediate(pixels);}
        }
    }
}
#endif
