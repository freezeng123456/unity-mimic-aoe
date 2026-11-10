using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class SkinnedUnitCatalog134Tests
    {
        readonly List<Object> owned=new List<Object>();

        [TearDown] public void CleanUp()
        {
            for(int i=owned.Count-1;i>=0;i--)if(owned[i]!=null)Object.DestroyImmediate(owned[i]);
            owned.Clear();
        }

        [TestCase(false)] [TestCase(true)]
        public void ExactCivilizationWinsRegardlessOfEntryOrder(bool genericFirst)
        {
            var common=Asset("Common infantry");var french=Asset("French infantry");var british=Asset("British infantry");
            var generic=Entry(common);var exact=Entry(french,"france");
            var catalog=Catalog(genericFirst?new[]{generic,exact,Entry(british,"coast")}:new[]{exact,Entry(british,"coast"),generic});
            Assert.AreSame(french,catalog.Resolve("musketeer","france"));
            Assert.AreSame(british,catalog.Resolve("musketeer","coast"));
            Assert.AreSame(common,catalog.Resolve("musketeer","ottoman"));
        }

        [TestCase(null)] [TestCase("")] [TestCase("ottoman")]
        public void GenericEntryWorksWithoutAMatchingCivilization(string civilization)
        {
            var common=Asset("Common infantry");var french=Asset("French infantry");
            var catalog=Catalog(new[]{Entry(french,"france"),Entry(common,null)});
            Assert.AreSame(common,catalog.Resolve("musketeer",civilization));
        }

        [Test] public void UnconfiguredUnitsAndCivilizationsKeepTheOriginalPath()
        {
            var catalog=Catalog(new[]{Entry(Asset("French infantry"),"france")});
            Assert.IsNull(catalog.Resolve("musketeer","coast"),"An exact entry must not leak into another civilization");
            Assert.IsNull(catalog.Resolve("janissary","france"));
            Assert.IsNull(catalog.Resolve(null,"france"));
            Assert.IsNull(catalog.Resolve("","france"));
        }

        [TestCase("prefab")] [TestCase("animator")] [TestCase("move")]
        [TestCase("mesh")] [TestCase("empty_mesh")]
        public void InvalidAssetCannotReplaceTheOriginalPath(string missing)
        {
            var invalid=Asset("Invalid infantry");Invalidate(invalid,missing);
            var catalog=Catalog(new[]{Entry(invalid,"france"),Entry(invalid)});
            ExpectSkipped(invalid);catalog.Rebuild();
            Assert.IsNull(catalog.Resolve("musketeer","france"));
            Assert.IsNull(catalog.Resolve("musketeer","coast"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test] public void InvalidExactEntryDoesNotHideAUsableGenericEntry()
        {
            var common=Asset("Common infantry");var invalid=Asset("Invalid French infantry");Invalidate(invalid,"move");
            var catalog=Catalog(new[]{Entry(common),Entry(invalid,"france")});
            ExpectSkipped(invalid);
            Assert.AreSame(common,catalog.Resolve("musketeer","france"));
            Assert.AreSame(common,catalog.Resolve("musketeer","coast"));
        }

        [Test] public void EmptySlotsAndAnEmptyCatalogDoNotOptUnitsIntoSkinnedPlayback()
        {
            var catalog=Catalog(new[]{null,new SkinnedUnitCatalog.Entry{unitId="musketeer",civilization="france"}});
            Assert.IsNull(catalog.Resolve("musketeer","france"));
            catalog.entries=null;catalog.Rebuild();
            Assert.IsNull(catalog.Resolve("musketeer","france"));
        }

        [TestCase(UnitPoseState.PreparingAttack)] [TestCase(UnitPoseState.Fire)] [TestCase(UnitPoseState.Reloading)]
        public void CombatStateAcceptsCommonRangedAndMeleeTogether(UnitPoseState state)
        {
            var asset=Asset("Combat variants");var motions=new List<SkinnedUnitAsset.Motion>(asset.motions);
            foreach(var variant in new[]{SkinnedUnitAsset.Variant.Common,SkinnedUnitAsset.Variant.Ranged,SkinnedUnitAsset.Variant.Melee})
                motions.Add(new SkinnedUnitAsset.Motion{state=state,variant=variant,clip=asset.motions[0].clip});
            asset.motions=motions.ToArray();
            Assert.AreEqual(SkinnedUnitAsset.Variant.Common,asset.motions[0].variant,"Existing assets default to Common");
            Assert.IsTrue(asset.IsUsable(out string reason),reason);
        }

        [TestCase(SkinnedUnitAsset.Variant.Common)] [TestCase(SkinnedUnitAsset.Variant.Ranged)] [TestCase(SkinnedUnitAsset.Variant.Melee)]
        public void DuplicateStateAndVariantIsRejected(SkinnedUnitAsset.Variant variant)
        {
            var asset=Asset("Duplicate combat variant");var motions=new List<SkinnedUnitAsset.Motion>(asset.motions);
            for(int i=0;i<2;i++)motions.Add(new SkinnedUnitAsset.Motion{state=UnitPoseState.Fire,variant=variant,clip=asset.motions[0].clip});
            asset.motions=motions.ToArray();
            Assert.IsFalse(asset.IsUsable(out string reason));
            StringAssert.Contains("More than one clip",reason);StringAssert.Contains("Fire ("+variant+")",reason);
        }

        [TestCase(UnitPoseState.Idle,SkinnedUnitAsset.Variant.Ranged)]
        [TestCase(UnitPoseState.Move,SkinnedUnitAsset.Variant.Melee)]
        [TestCase(UnitPoseState.Death,SkinnedUnitAsset.Variant.Melee)]
        [TestCase(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Ranged)]
        public void NoncombatStatesOnlyAcceptCommon(UnitPoseState state,SkinnedUnitAsset.Variant variant)
        {
            var asset=Asset("Invalid noncombat variant");var motions=new List<SkinnedUnitAsset.Motion>(asset.motions)
            {new SkinnedUnitAsset.Motion{state=state,variant=variant,clip=asset.motions[0].clip}};
            asset.motions=motions.ToArray();
            Assert.IsFalse(asset.IsUsable(out string reason));
            StringAssert.Contains(state+" only supports the Common variant",reason);
        }

        [Test] public void UndefinedMotionVariantIsRejected()
        {
            var asset=Asset("Undefined variant");asset.motions[0].variant=(SkinnedUnitAsset.Variant)99;
            Assert.IsFalse(asset.IsUsable(out string reason));StringAssert.Contains("invalid motion variant",reason);
        }

        SkinnedUnitCatalog Catalog(SkinnedUnitCatalog.Entry[] entries)
        {
            var catalog=Own(ScriptableObject.CreateInstance<SkinnedUnitCatalog>());catalog.entries=entries;return catalog;
        }
        static SkinnedUnitCatalog.Entry Entry(SkinnedUnitAsset asset,string civilization="")
            =>new SkinnedUnitCatalog.Entry{unitId="musketeer",civilization=civilization,asset=asset};

        SkinnedUnitAsset Asset(string name)
        {
            // The catalog only validates resources. Use an actual tiny skin and editor-authored
            // clips, without creating a playable graph or depending on imported character files.
            var source=Own(new GameObject(name+" source"));source.AddComponent<Animator>();
            var bone=new GameObject("Bone").transform;bone.SetParent(source.transform,false);
            var skin=source.AddComponent<SkinnedMeshRenderer>();
            var mesh=Own(new Mesh{name="Catalog test skin"});
            mesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up};mesh.triangles=new[]{0,1,2};
            mesh.boneWeights=new[]{Weight(),Weight(),Weight()};mesh.bindposes=new[]{Matrix4x4.identity};
            skin.sharedMesh=mesh;skin.bones=new[]{bone};skin.rootBone=bone;source.SetActive(false);
            var clip=Own(new AnimationClip{name="Catalog test clip",legacy=false,frameRate=30});
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("Bone",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,1,.1f));
            var asset=Own(ScriptableObject.CreateInstance<SkinnedUnitAsset>());asset.name=name;asset.prefab=source;
            asset.motions=new[]{new SkinnedUnitAsset.Motion{state=UnitPoseState.Idle,clip=clip},new SkinnedUnitAsset.Motion{state=UnitPoseState.Move,clip=clip}};
            Assert.IsTrue(asset.IsUsable(out string reason),reason);return asset;
        }
        static BoneWeight Weight()=>new BoneWeight{boneIndex0=0,weight0=1};
        static void Invalidate(SkinnedUnitAsset asset,string missing)
        {
            if(missing=="prefab")asset.prefab=null;
            else if(missing=="animator")Object.DestroyImmediate(asset.prefab.GetComponent<Animator>());
            else if(missing=="mesh")asset.prefab.GetComponent<SkinnedMeshRenderer>().sharedMesh=null;
            else if(missing=="empty_mesh")asset.prefab.GetComponent<SkinnedMeshRenderer>().sharedMesh.Clear();
            else asset.motions[1].clip=null;
        }
        static void ExpectSkipped(SkinnedUnitAsset asset)
        {
            Assert.IsFalse(asset.IsUsable(out string reason));
            LogAssert.Expect(LogType.Warning,"Skinned unit asset '"+asset.name+"' was skipped: "+reason);
        }
        T Own<T>(T value)where T:Object{owned.Add(value);return value;}
    }
}
