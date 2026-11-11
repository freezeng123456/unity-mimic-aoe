using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class SkinnedUnitAge143Tests
    {
        readonly List<Object> owned=new List<Object>();
        [TearDown] public void CleanUp()
        {
            for(int i=owned.Count-1;i>=0;i--)if(owned[i]!=null)Object.DestroyImmediate(owned[i]);
            owned.Clear();
        }

        [Test] public void LateFrenchEntryNeverOptsEarlyAgesOrOtherCivilizationsIntoTheModel()
        {
            var late=Asset("Late French");var catalog=Catalog(Entry(late,"france",4));
            foreach(int age in new[]{4,1,5,2,3,4})
                Assert.AreSame(age>=4?late:null,catalog.Resolve("musketeer","france",age));
            Assert.IsNull(catalog.Resolve("musketeer","france"),"The no-age API must not assume an industrial owner");
            Assert.IsNull(catalog.Resolve("musketeer","coast",4));
            Assert.IsNull(catalog.Resolve("musketeer","ottoman",5));
            Assert.IsNull(catalog.Resolve("pike","france",4));
        }

        [TestCase(false)] [TestCase(true)]
        public void CivilizationPriorityThenNarrowerAgeRangeIsIndependentOfEntryOrder(bool reverse)
        {
            var common=Asset("Common age four");var french=Asset("French all ages");var late=Asset("French late");
            var narrow=Asset("French age four");
            var entries=new[]{Entry(common,"",4,4),Entry(french,"france"),Entry(late,"france",4),Entry(narrow,"france",4,4)};
            if(reverse)System.Array.Reverse(entries);
            var catalog=Catalog(entries);
            Assert.AreSame(french,catalog.Resolve("musketeer","france",3));
            Assert.AreSame(narrow,catalog.Resolve("musketeer","france",4));
            Assert.AreSame(late,catalog.Resolve("musketeer","france",5));
            Assert.AreSame(common,catalog.Resolve("musketeer","coast",4));
            catalog.entries=new[]{Entry(common,"",4,4),Entry(french,"france")};catalog.Rebuild();
            Assert.AreSame(french,catalog.Resolve("musketeer","france",4),"Exact civilization outranks a narrower common range");
        }

        [Test] public void InclusiveRangesAndEqualSpecificityRetainLastEntryWins()
        {
            var common=Asset("Common");var first=Asset("First");var last=Asset("Last");
            var catalog=Catalog(Entry(common),Entry(first,"france",2,4),Entry(last,"france",2,4));
            Assert.AreSame(common,catalog.Resolve("musketeer","france",1));
            foreach(int age in new[]{2,3,4})Assert.AreSame(last,catalog.Resolve("musketeer","france",age));
            Assert.AreSame(common,catalog.Resolve("musketeer","france",5));
        }

        [Test] public void OldSerializedEntryWithoutRangeFieldsStillMatchesEveryAgeAndTheOldApi()
        {
            var entry=JsonUtility.FromJson<SkinnedUnitCatalog.Entry>("{\"unitId\":\"musketeer\",\"civilization\":\"france\"}");
            entry.asset=Asset("Existing French");var catalog=Catalog(entry);
            Assert.AreSame(entry.asset,catalog.Resolve("musketeer","france"));
            for(int age=1;age<=5;age++)Assert.AreSame(entry.asset,catalog.Resolve("musketeer","france",age));
        }

        [Test] public void RebuildInvalidatesBothCachedMissesAndPreviouslyMatchingAgeRanges()
        {
            var late=Entry(Asset("Late French"),"france",4);var catalog=Catalog(late);
            Assert.IsNull(catalog.Resolve("musketeer","france",3));
            Assert.AreSame(late.asset,catalog.Resolve("musketeer","france",4));
            late.minAge=3;late.maxAge=3;catalog.Rebuild();
            Assert.AreSame(late.asset,catalog.Resolve("musketeer","france",3));
            Assert.IsNull(catalog.Resolve("musketeer","france",4));
        }

        [Test] public void AnEmptyRangeDoesNotHideAUsableFallback()
        {
            var common=Asset("Common");var catalog=Catalog(Entry(common),Entry(Asset("Invalid range"),"france",4,3));
            Assert.AreSame(common,catalog.Resolve("musketeer","france",4));
        }

        SkinnedUnitCatalog Catalog(params SkinnedUnitCatalog.Entry[] entries)
        {var catalog=Own(ScriptableObject.CreateInstance<SkinnedUnitCatalog>());catalog.entries=entries;return catalog;}
        static SkinnedUnitCatalog.Entry Entry(SkinnedUnitAsset asset,string civilization="",int minAge=0,int maxAge=0)
            =>new SkinnedUnitCatalog.Entry{unitId="musketeer",civilization=civilization,minAge=minAge,maxAge=maxAge,asset=asset};
        SkinnedUnitAsset Asset(string name)
        {
            var source=Own(new GameObject(name));source.AddComponent<Animator>();
            var bone=new GameObject("Bone").transform;bone.SetParent(source.transform,false);
            var skin=source.AddComponent<SkinnedMeshRenderer>();var mesh=Own(new Mesh());
            mesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up};mesh.triangles=new[]{0,1,2};
            var weight=new BoneWeight{boneIndex0=0,weight0=1};
            mesh.boneWeights=new[]{weight,weight,weight};mesh.bindposes=new[]{Matrix4x4.identity};
            skin.sharedMesh=mesh;skin.bones=new[]{bone};skin.rootBone=bone;source.SetActive(false);
            var clip=Own(new AnimationClip{legacy=false});
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("Bone",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,1,.1f));
            var asset=Own(ScriptableObject.CreateInstance<SkinnedUnitAsset>());asset.name=name;asset.prefab=source;
            asset.motions=new[]{new SkinnedUnitAsset.Motion{state=UnitPoseState.Idle,clip=clip},new SkinnedUnitAsset.Motion{state=UnitPoseState.Move,clip=clip}};
            Assert.IsTrue(asset.IsUsable(out string reason),reason);return asset;
        }
        T Own<T>(T value)where T:Object{owned.Add(value);return value;}
    }
}
