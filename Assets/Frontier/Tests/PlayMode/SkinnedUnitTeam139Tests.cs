#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class SkinnedUnitTeam139Tests
    {
        const string MaskEnabled="_TeamMaskEnabled",TintEnabled="_TeamTintEnabled",Tint="_TeamTint";
        const float Tolerance=.0002f;
        static readonly Vector4 SourceTint=new Vector4(.71f,.23f,.82f,1);
        GameObject gameRoot;
        SkinnedUnitCatalog catalog;
        SkinnedUnitAnimation134Tests.SkinFixture worldSkin;

        [UnityTearDown] public IEnumerator DestroyWorld()
        {
            if(gameRoot!=null)Object.Destroy(gameRoot);
            yield return null;
            if(catalog!=null)Object.DestroyImmediate(catalog);
            worldSkin?.Dispose();worldSkin=null;catalog=null;gameRoot=null;
        }

        [Test] public void SharedAssetCreatesIndependentTeamColorsWithoutChangingImportedMaterials()
        {
            using(var skin=new SkinnedUnitAnimation134Tests.SkinFixture(configure:EnableTeamMask))
            {
                var blue=skin.Asset.Create(skin.Actor.transform.parent,0);
                var red=skin.Asset.Create(skin.Actor.transform.parent,1);
                var blueRenderer=Renderer(blue);var redRenderer=Renderer(red);
                AssertTeam(blueRenderer,0,0);AssertTeam(redRenderer,0,1);
                Assert.AreSame(skin.Material,blueRenderer.sharedMaterial);
                Assert.AreSame(skin.Material,redRenderer.sharedMaterial);
                Assert.AreSame(skin.Mesh,blueRenderer.sharedMesh);Assert.AreSame(skin.Mesh,redRenderer.sharedMesh);
                Assert.IsTrue(GlobalBlock(blueRenderer).isEmpty,"Team tint must be scoped to opted-in material slots");
                Assert.IsTrue(GlobalBlock(redRenderer).isEmpty);
                Assert.AreEqual(1,skin.Material.GetFloat(MaskEnabled));
                Assert.AreEqual(0,skin.Material.GetFloat(TintEnabled));
                Near(SourceTint,skin.Material.GetVector(Tint),"Per-instance owner colors must not be written into the source material");
                Assert.AreEqual(0,SlotBlock(Renderer(skin.Actor),0).GetFloat(TintEnabled),"An ownerless instance keeps team tint disabled");
                Assert.IsTrue(SlotBlock(skin.Asset.prefab.GetComponentInChildren<SkinnedMeshRenderer>(true),0).isEmpty,
                    "Creating owned instances must not alter the source renderer's property blocks");
            }
        }

        [Test] public void OwnerChangesTouchOnlyOptedInSlotsAndPreserveOtherInstanceOverrides()
        {
            Material unmasked=null;
            try
            {
                using(var skin=new SkinnedUnitAnimation134Tests.SkinFixture(configure:fixture=>
                {
                    EnableTeamMask(fixture);
                    unmasked=new Material(fixture.Material){name="Test unmasked imported material"};unmasked.SetFloat(MaskEnabled,0);
                    fixture.Mesh.subMeshCount=2;
                    fixture.Mesh.SetTriangles(new[]{0,2,1},0);fixture.Mesh.SetTriangles(new[]{0,3,2},1);
                    fixture.Asset.prefab.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterials=new[]{fixture.Material,unmasked};
                }))
                {
                    var actor=skin.Asset.Create(skin.Actor.transform.parent,0);var renderer=Renderer(actor);
                    AssertTeam(renderer,0,0);Assert.IsTrue(SlotBlock(renderer,1).isEmpty);
                    var maskedBlock=SlotBlock(renderer,0);maskedBlock.SetFloat("_Smoothness",.27f);renderer.SetPropertyBlock(maskedBlock,0);
                    var plainBlock=new MaterialPropertyBlock();var unrelatedTint=new Vector4(.32f,.44f,.56f,.68f);
                    plainBlock.SetFloat("_Smoothness",.73f);plainBlock.SetFloat(TintEnabled,.42f);plainBlock.SetVector(Tint,unrelatedTint);
                    renderer.SetPropertyBlock(plainBlock,1);

                    foreach(int owner in new[]{1,2,-1,0})
                    {
                        actor.SetOwner(owner);
                        var masked=SlotBlock(renderer,0);var plain=SlotBlock(renderer,1);
                        if(owner>=0)AssertTeam(renderer,0,owner);
                        else Assert.AreEqual(0,masked.GetFloat(TintEnabled),"Owner -1 must turn off a previously active team tint");
                        Assert.That(masked.GetFloat("_Smoothness"),Is.EqualTo(.27f).Within(Tolerance));
                        Assert.That(plain.GetFloat("_Smoothness"),Is.EqualTo(.73f).Within(Tolerance));
                        Assert.That(plain.GetFloat(TintEnabled),Is.EqualTo(.42f).Within(Tolerance));
                        Near(unrelatedTint,plain.GetVector(Tint),"A slot without an enabled material mask must retain its existing overrides");
                    }
                    CollectionAssert.AreEqual(new[]{skin.Material,unmasked},renderer.sharedMaterials);
                    Assert.IsTrue(GlobalBlock(renderer).isEmpty);
                    Assert.AreEqual(0,skin.Material.GetFloat(TintEnabled));Near(SourceTint,skin.Material.GetVector(Tint));
                    Assert.AreEqual(0,unmasked.GetFloat(MaskEnabled));Assert.AreEqual(0,unmasked.GetFloat(TintEnabled));
                    Near(SourceTint,unmasked.GetVector(Tint));
                }
            }
            finally{if(unmasked!=null)Object.DestroyImmediate(unmasked);}
        }

        [UnityTest] public IEnumerator WorldViewAssignsBothOwnersAndPreservesTeamColorThroughActualPoolReuse()
        {
            worldSkin=new SkinnedUnitAnimation134Tests.SkinFixture(deathSpeed:2,configure:EnableTeamMask);
            worldSkin.Actor.gameObject.SetActive(false);
            catalog=ScriptableObject.CreateInstance<SkinnedUnitCatalog>();
            catalog.entries=new[]{new SkinnedUnitCatalog.Entry{unitId="musketeer",asset=worldSkin.Asset}};
            gameRoot=new GameObject("Skinned team WorldView integration");var game=gameRoot.AddComponent<GameController>();yield return null;
            game.PlayerCivilization="france";game.OpponentCivilization="coast";game.View.SkinnedUnits=catalog;game.StartMatch();
            var world=game.World;Assert.IsNotNull(world,game.Notice);
            game.enabled=false;game.Controls.enabled=false;world.Paused=true;world.Time=10;
            var own=world.Spawn("musketeer",0,new Vector2(31,30));
            var enemy=world.Spawn("musketeer",1,new Vector2(34,30));world.Fog.Reveal(0,own.position,12);yield return null;
            var blue=FindSkin(game,own.id);var red=FindSkin(game,enemy.id);
            Assert.IsNotNull(blue);Assert.IsNotNull(red);Assert.AreNotSame(blue,red);
            AssertTeam(Renderer(blue),0,0);AssertTeam(Renderer(red),0,1);

            world.Time=20;world.Remove(own,1);yield return null;
            Assert.AreEqual(UnitPoseState.Death,blue.CurrentState);AssertTeam(Renderer(blue),0,0);
            world.Time=22.1f;yield return null;
            Assert.IsFalse(blue.gameObject.activeInHierarchy,"The finished authored death must return its instance to the actual WorldView pool");
            var replacement=world.Spawn("musketeer",0,new Vector2(31,30));yield return null;
            var reused=FindSkin(game,replacement.id);Assert.AreSame(blue,reused);
            Assert.IsTrue(reused.gameObject.activeInHierarchy);AssertTeam(Renderer(reused),0,0);
            Assert.AreEqual(UnitPoseState.Idle,reused.CurrentState);AssertTeam(Renderer(red),0,1);
            Assert.AreSame(worldSkin.Material,Renderer(reused).sharedMaterial);
            Assert.AreEqual(0,worldSkin.Material.GetFloat(TintEnabled));Near(SourceTint,worldSkin.Material.GetVector(Tint));
        }

        static void EnableTeamMask(SkinnedUnitAnimation134Tests.SkinFixture skin)
        {
            var shader=Resources.Load<Shader>("SkinnedTeamLit");Assert.IsNotNull(shader,"The team-mask shader must be available to actual runtime asset loading");
            skin.Material.shader=shader;skin.Material.SetFloat(MaskEnabled,1);
            skin.Material.SetFloat(TintEnabled,0);skin.Material.SetVector(Tint,SourceTint);
        }
        static SkinnedMeshRenderer Renderer(SkinnedUnitAnimation actor)=>actor.GetComponentInChildren<SkinnedMeshRenderer>(true);
        static SkinnedUnitAnimation FindSkin(GameController game,int id)=>game.View.GetComponentsInChildren<SkinnedUnitAnimation>(true)
            .SingleOrDefault(actor=>actor.transform.parent.name=="Entity "+id);
        static MaterialPropertyBlock SlotBlock(Renderer renderer,int slot)
        {var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block,slot);return block;}
        static MaterialPropertyBlock GlobalBlock(Renderer renderer)
        {var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);return block;}
        static void AssertTeam(Renderer renderer,int slot,int owner)
        {
            var block=SlotBlock(renderer,slot);Assert.AreEqual(1,block.GetFloat(TintEnabled));
            var expected=ProceduralArt.OwnerColor(owner).linear;
            Near(new Vector4(expected.r,expected.g,expected.b,expected.a),block.GetVector(Tint),"Owner "+owner+" must use its linear team color");
        }
        static void Near(Vector4 expected,Vector4 actual,string message=null)
        {Assert.That(Vector4.Distance(expected,actual),Is.LessThan(Tolerance),message);}
    }
}
#endif
