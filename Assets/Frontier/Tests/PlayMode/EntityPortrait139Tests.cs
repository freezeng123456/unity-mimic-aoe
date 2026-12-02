#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class EntityPortrait139Tests
    {
        GameObject host;
        EntityPortraits portraits;
        readonly List<Object> owned=new List<Object>();
        readonly List<SkinnedUnitAnimation134Tests.SkinFixture> skins=new List<SkinnedUnitAnimation134Tests.SkinFixture>();
        Texture rendered;

        [UnitySetUp] public IEnumerator SetUp()
        {
            host=new GameObject("Authored portrait render tests");portraits=host.AddComponent<EntityPortraits>();
            yield return null;
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            Object.Destroy(host);yield return null;yield return null;
            foreach(var skin in skins)skin.Dispose();skins.Clear();
            foreach(var value in owned)if(value!=null)Object.DestroyImmediate(value);owned.Clear();
        }

        [UnityTest] public IEnumerator AuthoredTexturesRenderAndCatalogReplacementNeverReturnsAnOldPortrait()
        {
            var first=Skin(Color.red,Color.green);var second=Skin(Color.blue,Color.white);
            var firstCatalog=Catalog(first.Asset);var secondCatalog=Catalog(second.Asset);
            var definition=CatalogDefinition("musketeer");
            yield return Request(definition,"coast",firstCatalog);
            var original=rendered;var originalPixels=Read(original);
            Assert.Greater(Red(originalPixels),80);Assert.Greater(Green(originalPixels),80,"The portrait must retain both halves of the imported albedo texture");
            Assert.AreSame(original,portraits.Request(definition,"coast",2,0,MapTopology.Frontier,firstCatalog));

            Assert.IsNull(portraits.Request(definition,"coast",2,0,MapTopology.Frontier,secondCatalog));
            Assert.IsFalse(((RenderTexture)original).IsCreated(),"Changing the battlefield catalog must release the old cache immediately");
            yield return Request(definition,"coast",secondCatalog);
            Assert.AreNotSame(original,rendered);Assert.Greater(Blue(Read(rendered)),80);
            var blue=rendered;
            secondCatalog.entries[0].asset=first.Asset;secondCatalog.Rebuild();
            Assert.IsNull(portraits.Request(definition,"coast",2,0,MapTopology.Frontier,secondCatalog));
            yield return Request(definition,"coast",secondCatalog);
            Assert.AreNotSame(blue,rendered);AssertPixelsEqual(originalPixels,Read(rendered));
        }

        [UnityTest] public IEnumerator OtherCivilizationsAndUnconfiguredUnitsKeepTheirRenderedLegacyModels()
        {
            var catalog=Catalog(Skin(Color.red,Color.green).Asset);
            foreach(var example in new[]{("musketeer","france"),("pike","coast")})
            {
                var definition=CatalogDefinition(example.Item1);
                yield return Request(definition,example.Item2,null);var legacy=Read(rendered);
                yield return Request(definition,example.Item2,catalog);
                AssertPixelsEqual(legacy,Read(rendered),"Unconfigured portrait must match for "+example);
            }
        }

        [UnityTest] public IEnumerator ImportedSurfaceScaleKeepsSkinAndRigidEquipmentAtTheSameSize()
        {
            var skin=Skin(Color.red,Color.green);
            var surface=skin.Asset.prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            surface.transform.localScale=Vector3.one*100;
            skin.Mesh.vertices=skin.Mesh.vertices.Select(vertex=>vertex*.01f).ToArray();
            skin.Mesh.bindposes=surface.bones.Select(bone=>bone.worldToLocalMatrix*surface.transform.localToWorldMatrix).ToArray();
            skin.Mesh.RecalculateBounds();
            var equipment=GameObject.CreatePrimitive(PrimitiveType.Cube);
            equipment.name="Rigid blue equipment";
            equipment.transform.SetParent(skin.Asset.prefab.transform,false);
            equipment.transform.localPosition=new Vector3(0,1.2f,0);
            equipment.transform.localScale=new Vector3(.3f,.3f,.3f);
            var material=Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            material.SetColor("_BaseColor",Color.blue);
            equipment.GetComponent<Renderer>().sharedMaterial=material;

            var originalVertices=skin.Mesh.vertices;
            yield return Request(CatalogDefinition("musketeer"),"coast",Catalog(skin.Asset));
            var pixels=Read(rendered);
            Assert.Greater(Red(pixels),80,"The imported skin must retain its visible body");
            Assert.Greater(Green(pixels),80,"Both cloth regions must remain visible");
            Assert.Greater(Blue(pixels),40,"A rigid item must remain visible beside the skin, rather than becoming 100 times smaller");
            CollectionAssert.AreEqual(originalVertices,skin.Mesh.vertices,"Portrait baking must not rescale the source mesh");
            Assert.AreEqual(Vector3.one*100,surface.transform.localScale,"Portrait baking must not edit the source import transform");
        }

        [UnityTest] public IEnumerator ProceduralPikemanPortraitShowsTheUniformBelowItsHead()
        {
            if(Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies")==null)
                Assert.Ignore("Installed troop bodies are required for the real portrait regression");
            yield return Request(CatalogDefinition("pike"),"coast",null);
            var pixels=Read(rendered);var background=pixels[0];
            int uniform=pixels.Take(pixels.Length/2).Count(pixel=>
                Mathf.Max(Mathf.Abs(pixel.r-background.r),Mathf.Abs(pixel.g-background.g),Mathf.Abs(pixel.b-background.b))>20);
            Assert.Greater(uniform,pixels.Length*.08f,
                "The lower half must show the Pikeman's uniform, rather than an isolated head and a thin weapon shaft");
        }

        [UnityTest] public IEnumerator OwnerColourChangesOnlyOptedInYellowTrimAndPreservesSourceMaterial()
        {
            // Exact primary yellow matches the strict interior-pixel selector below;
            // Unity's Color.yellow preset contains unequal red/green and a little blue.
            var skin=Skin(Color.red,new Color(1,1,0,1),Color.white);
            var albedo=skin.Material.GetTexture("_BaseMap");
            skin.Material.shader=Resources.Load<Shader>("SkinnedTeamLit");
            Assert.IsNotNull(skin.Material.shader);
            skin.Material.SetTexture("_BaseMap",albedo);skin.Material.SetColor("_BaseColor",Color.white);
            skin.Material.SetColor("_TeamTint",Color.white);skin.Material.SetFloat("_TeamTintEnabled",0);
            skin.Material.SetFloat("_TeamMaskEnabled",1);
            var catalog=Catalog(skin.Asset);var definition=CatalogDefinition("musketeer");
            yield return Request(definition,"coast",catalog,-1);var original=Read(rendered);
            // Compare fully covered interiors; MSAA at a stripe boundary legitimately
            // mixes a neighboring trim sample into the final red or white pixel.
            var trim=Enumerable.Range(0,original.Length).Where(i=>original[i].r>150&&original[i].r==original[i].g&&original[i].b==0).ToArray();
            var red=Enumerable.Range(0,original.Length).Where(i=>original[i].r>150&&original[i].g==0&&original[i].b==0).ToArray();
            var white=Enumerable.Range(0,original.Length).Where(i=>original[i].r>150&&original[i].r==original[i].g&&original[i].r==original[i].b).ToArray();
            Assert.Greater(trim.Length,80,"Yellow trim interior pixel count");
            Assert.Greater(red.Length,80,"Red cloth interior pixel count");
            Assert.Greater(white.Length,80,"White trim interior pixel count");

            yield return Request(definition,"coast",catalog,0);var blueOwner=Read(rendered);
            yield return Request(definition,"coast",catalog,1);var redOwner=Read(rendered);
            Assert.That(trim.Count(i=>blueOwner[i].b>blueOwner[i].g*1.1f&&blueOwner[i].b>blueOwner[i].r*1.5f),Is.GreaterThan(trim.Length*.95f),"The original yellow trim must render in the blue owner's colour");
            Assert.That(trim.Count(i=>redOwner[i].r>redOwner[i].g*1.4f&&redOwner[i].r>redOwner[i].b*1.4f),Is.GreaterThan(trim.Length*.95f),"Changing owner must produce the red owner's trim");
            foreach(var region in new[]{red,white})
            {
                AssertPixelsEqual(region.Select(i=>original[i]).ToArray(),region.Select(i=>blueOwner[i]).ToArray());
                AssertPixelsEqual(region.Select(i=>original[i]).ToArray(),region.Select(i=>redOwner[i]).ToArray());
            }
            Assert.AreEqual(Color.white,skin.Material.GetColor("_TeamTint"));
            Assert.AreEqual(0,skin.Material.GetFloat("_TeamTintEnabled"));Assert.AreEqual(1,skin.Material.GetFloat("_TeamMaskEnabled"));
            Assert.AreSame(albedo,skin.Material.GetTexture("_BaseMap"));

            portraits.Clear();skin.Material.SetFloat("_TeamMaskEnabled",0);
            yield return Request(definition,"coast",catalog,0);
            AssertPixelsEqual(original,Read(rendered),"A surface without material opt-in must keep its original yellow even for a configured owner");
        }

        [UnityTest] public IEnumerator AuthoredMaskColoursOnlyItsPaintedRegionInThePortrait()
        {
            var skin = Skin(Color.red, new Color(1, 1, 0, 1), Color.white);
            var albedo = skin.Material.GetTexture("_BaseMap");
            var mask = Own(new Texture2D(3, 1, TextureFormat.RGBA32, false, true)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp });
            mask.SetPixels(new[] { Color.white, Color.black, Color.black });
            mask.Apply();
            skin.Material.shader = Resources.Load<Shader>("SkinnedTeamLit");
            skin.Material.SetTexture("_BaseMap", albedo);
            skin.Material.SetTexture("_TeamMaskMap", mask);
            skin.Material.SetFloat("_TeamMaskEnabled", 2);
            var catalog = Catalog(skin.Asset);
            var definition = CatalogDefinition("musketeer");

            yield return Request(definition, "coast", catalog, -1);
            var original = Read(rendered);
            var sash = Enumerable.Range(0, original.Length)
                .Where(i => original[i].r > 150 && original[i].g == 0 && original[i].b == 0).ToArray();
            var otherCloth = Enumerable.Range(0, original.Length)
                .Where(i => original[i].r > 150 && original[i].r == original[i].g).ToArray();
            Assert.Greater(sash.Length, 80);
            Assert.Greater(otherCloth.Length, 80);

            yield return Request(definition, "coast", catalog, 0);
            var blueOwner = Read(rendered);
            yield return Request(definition, "coast", catalog, 1);
            var redOwner = Read(rendered);
            Assert.That(sash.Count(i => blueOwner[i].b > blueOwner[i].r * 1.5f), Is.GreaterThan(sash.Length * .95f));
            Assert.That(sash.Count(i => redOwner[i].r > redOwner[i].g * 1.4f), Is.GreaterThan(sash.Length * .95f));
            AssertPixelsEqual(otherCloth.Select(i => original[i]).ToArray(), otherCloth.Select(i => blueOwner[i]).ToArray());
            AssertPixelsEqual(otherCloth.Select(i => original[i]).ToArray(), otherCloth.Select(i => redOwner[i]).ToArray());
            Assert.AreSame(mask, skin.Material.GetTexture("_TeamMaskMap"));
        }

        [UnityTest] public IEnumerator StableIdleSnapshotsLeaveSceneLightingAloneAndReleaseTheirTemporaryResources()
        {
            var skin=Skin(Color.red,Color.green);var catalog=Catalog(skin.Asset);var definition=CatalogDefinition("musketeer");
            var cameraObject=new GameObject("Unchanged main camera");cameraObject.transform.SetParent(host.transform,false);
            var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;camera.tag="MainCamera";
            camera.cullingMask=123;camera.backgroundColor=Color.magenta;camera.transform.position=new Vector3(3,8,4);
            var lightObject=new GameObject("Unchanged world light");lightObject.transform.SetParent(host.transform,false);
            var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.intensity=.37f;light.color=Color.cyan;
            light.cullingMask=246;light.transform.rotation=Quaternion.Euler(19,27,32);
            var cameraPosition=camera.transform.position;var lightRotation=light.transform.rotation;
            var ambient=RenderSettings.ambientLight;var sun=RenderSettings.sun;
            int playbackCount=Resources.FindObjectsOfTypeAll<SkinnedUnitAnimation>().Length;
            yield return Request(definition,"coast",catalog);var first=Read(rendered);
            for(int i=0;i<4;i++)yield return null;
            portraits.Clear();yield return null;
            yield return Request(definition,"coast",catalog);
            AssertPixelsEqual(first,Read(rendered),"An animated Idle clip must always be sampled at the same portrait time");
            Assert.AreEqual(cameraPosition,camera.transform.position);Assert.AreEqual(123,camera.cullingMask);
            Assert.AreEqual(Color.magenta,camera.backgroundColor);Assert.IsNull(camera.targetTexture);Assert.IsFalse(camera.enabled);
            Assert.AreEqual(.37f,light.intensity);Assert.AreEqual(Color.cyan,light.color);Assert.AreEqual(246,light.cullingMask);
            Assert.AreEqual(lightRotation,light.transform.rotation);Assert.AreEqual(ambient,RenderSettings.ambientLight);Assert.AreSame(sun,RenderSettings.sun);
            portraits.Clear();yield return null;yield return null;
            Assert.IsFalse(Resources.FindObjectsOfTypeAll<Mesh>().Any(m=>m.name.StartsWith("Portrait pose /",StringComparison.Ordinal)));
            Assert.IsFalse(Resources.FindObjectsOfTypeAll<Material>().Any(m=>m.name.StartsWith("Portrait /",StringComparison.Ordinal)));
            Assert.IsFalse(Resources.FindObjectsOfTypeAll<RenderTexture>().Any(t=>t.name=="Entity portrait render target"||t.name.StartsWith("Portrait /",StringComparison.Ordinal)));
            Assert.IsFalse(Resources.FindObjectsOfTypeAll<GameObject>().Any(o=>o.name=="Entity portrait stage"));
            Assert.AreEqual(playbackCount,Resources.FindObjectsOfTypeAll<SkinnedUnitAnimation>().Length,"Temporary skinned instances must be destroyed with their manual animation graphs");
            Assert.IsNotNull(skin.Mesh);Assert.IsNotNull(skin.Material);Assert.IsNotNull(skin.Asset.prefab);
        }

        [UnityTest] public IEnumerator SelectedHudPortraitFollowsTheLiveWorldViewCatalog()
        {
            var first=Catalog(Skin(Color.red,Color.green).Asset);var second=Catalog(Skin(Color.blue,Color.white).Asset);
            var gameObject=new GameObject("HUD catalog integration");gameObject.transform.SetParent(host.transform,false);
            var game=gameObject.AddComponent<GameController>();yield return null;
            game.PlayerCivilization="coast";game.View.SkinnedUnits=first;game.StartMatch();
            Assert.IsNotNull(game.World,game.Notice);
            game.enabled=false;game.Controls.enabled=false;game.World.Paused=true;
            var unit=game.World.Spawn("musketeer",0,new Vector2(31,30));game.World.Fog.Reveal(0,unit.position,8);
            game.Controls.RestoreSelection(new[]{unit.id});
            var image=game.Hud.GetComponentsInChildren<RawImage>(true).Single(i=>i.name=="Model portrait"&&i.transform.parent.name=="Object badge");
            for(int i=0;i<120&&image.texture==null;i++)yield return null;
            Assert.IsNotNull(image.texture);Assert.IsTrue(image.enabled);Assert.Greater(Green(Read(image.texture)),80);
            var prior=image.texture;game.View.SkinnedUnits=second;
            for(int i=0;i<120&&(image.texture==null||image.texture==prior);i++)yield return null;
            Assert.IsNotNull(image.texture);Assert.AreNotSame(prior,image.texture);Assert.Greater(Blue(Read(image.texture)),80);
        }

        IEnumerator Request(EntityDef definition,string civilization,SkinnedUnitCatalog catalog,int owner=0)
        {
            rendered=null;
            for(int i=0;i<40&&rendered==null;i++)
            {
                rendered=portraits.Request(definition,civilization,2,owner,MapTopology.Frontier,catalog);
                if(rendered==null)yield return null;
            }
            Assert.IsNotNull(rendered,"An actual portrait render must complete");
        }
        SkinnedUnitAnimation134Tests.SkinFixture Skin(params Color[] colours)
        {
            var skin=new SkinnedUnitAnimation134Tests.SkinFixture();skins.Add(skin);skin.Actor.gameObject.SetActive(false);
            skin.Mesh.vertices=new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(.5f,1,0),new Vector3(-.5f,1,0)};
            skin.Mesh.triangles=new[]{0,1,2,0,2,3};skin.Mesh.RecalculateNormals();skin.Mesh.RecalculateBounds();
            var texture=Own(new Texture2D(colours.Length,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp});
            texture.SetPixels(colours);texture.Apply();skin.Material.SetTexture("_BaseMap",texture);skin.Material.SetColor("_BaseColor",Color.white);
            AnimationUtility.SetEditorCurve(skin.Asset.motions[0].clip,EditorCurveBinding.FloatCurve("Root/Tip",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,2,1));
            // Author the complete position: a partial position binding defaults its
            // other channels to zero, collapsing this two-bone quad during Idle.
            AnimationUtility.SetEditorCurve(skin.Asset.motions[0].clip,EditorCurveBinding.FloatCurve("Root/Tip",typeof(Transform),"m_LocalPosition.y"),AnimationCurve.Constant(0,2,skin.SourceTip.localPosition.y));
            AnimationUtility.SetEditorCurve(skin.Asset.motions[0].clip,EditorCurveBinding.FloatCurve("Root/Tip",typeof(Transform),"m_LocalPosition.z"),AnimationCurve.Constant(0,2,skin.SourceTip.localPosition.z));
            return skin;
        }
        SkinnedUnitCatalog Catalog(SkinnedUnitAsset asset)
        {
            var value=Own(ScriptableObject.CreateInstance<SkinnedUnitCatalog>());
            value.entries=new[]{new SkinnedUnitCatalog.Entry{unitId="musketeer",civilization="coast",asset=asset}};return value;
        }
        static EntityDef CatalogDefinition(string id)=>Frontier.Catalog.Load().entities.Single(e=>e.id==id);
        static Color32[] Read(Texture texture)
        {
            var before=RenderTexture.active;var pixels=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);
            try{RenderTexture.active=(RenderTexture)texture;pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);pixels.Apply();return pixels.GetPixels32();}
            finally{RenderTexture.active=before;Object.DestroyImmediate(pixels);}
        }
        static int Red(Color32[] pixels)=>pixels.Count(p=>p.r>80&&p.r>p.g*1.8f&&p.r>p.b*1.8f);
        static int Green(Color32[] pixels)=>pixels.Count(p=>p.g>80&&p.g>p.r*1.8f&&p.g>p.b*1.8f);
        static int Blue(Color32[] pixels)=>pixels.Count(p=>p.b>80&&p.b>p.r*1.8f&&p.b>p.g*1.8f);
        static void AssertPixelsEqual(Color32[] expected,Color32[] actual,string message=null)
        {
            Assert.AreEqual(expected.Length,actual.Length);
            Assert.That(expected.Zip(actual,(a,b)=>Mathf.Max(Mathf.Abs(a.r-b.r),Mathf.Abs(a.g-b.g),Mathf.Abs(a.b-b.b))).Max(),Is.LessThanOrEqualTo(1),message);
        }
        T Own<T>(T value)where T:Object{owned.Add(value);return value;}
    }
}
#endif
