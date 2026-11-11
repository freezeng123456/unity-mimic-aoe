using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class SkinnedWorker149AssetTests
    {
        readonly List<Object> owned=new List<Object>();
        [TearDown] public void CleanUp()
        {for(int i=owned.Count-1;i>=0;i--)if(owned[i]!=null)Object.DestroyImmediate(owned[i]);owned.Clear();}

        [TestCase(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Axe)]
        [TestCase(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Pick)]
        [TestCase(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Basket)]
        [TestCase(UnitPoseState.Build,SkinnedUnitAsset.Variant.Hammer)]
        [TestCase(UnitPoseState.Repair,SkinnedUnitAsset.Variant.Hammer)]
        public void WorkerCanConfigureDistinctActionsWithoutReplacingExistingMotions(UnitPoseState state,SkinnedUnitAsset.Variant variant)
        {
            var asset=Asset();var motions=new List<SkinnedUnitAsset.Motion>(asset.motions)
            {new SkinnedUnitAsset.Motion{state=state,variant=variant,clip=asset.motions[0].clip}};
            asset.motions=motions.ToArray();
            Assert.IsTrue(asset.IsUsable(out string reason),reason);
            Assert.AreEqual(0,(int)SkinnedUnitAsset.Variant.Common);
            Assert.AreEqual(1,(int)SkinnedUnitAsset.Variant.Ranged);
            Assert.AreEqual(2,(int)SkinnedUnitAsset.Variant.Melee);
        }

        [TestCase(UnitPoseState.Idle,SkinnedUnitAsset.Variant.Axe)]
        [TestCase(UnitPoseState.Fire,SkinnedUnitAsset.Variant.Pick)]
        [TestCase(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Hammer)]
        [TestCase(UnitPoseState.Build,SkinnedUnitAsset.Variant.Basket)]
        [TestCase(UnitPoseState.Repair,SkinnedUnitAsset.Variant.Axe)]
        public void MisassignedWorkVariantIsRejectedBeforeCatalogInstallation(UnitPoseState state,SkinnedUnitAsset.Variant variant)
        {
            var asset=Asset();var motions=new List<SkinnedUnitAsset.Motion>(asset.motions)
            {new SkinnedUnitAsset.Motion{state=state,variant=variant,clip=asset.motions[0].clip}};
            asset.motions=motions.ToArray();Assert.IsFalse(asset.IsUsable(out string reason));
            StringAssert.Contains("work variant",reason);
        }

        [TestCase("missing")][TestCase("duplicate-tool")][TestCase("same-node")][TestCase("nested")]
        [TestCase("root")][TestCase("parent-path")][TestCase("bone")][TestCase("skin")][TestCase("unknown-tool")]
        public void EquipmentCannotHideSkeletonsOrShareConflictingRoots(string problem)
        {
            var asset=Asset();
            var first=new SkinnedUnitAsset.EquipmentBinding{tool=WorkerTool.Axe,path="Bone/Axe"};
            var second=new SkinnedUnitAsset.EquipmentBinding{tool=WorkerTool.Pick,path="Bone/Pick"};
            if(problem=="missing")second.path="Bone/Missing";
            if(problem=="duplicate-tool")second.tool=WorkerTool.Axe;
            if(problem=="same-node")second.path=first.path;
            if(problem=="nested")second.path="Bone/Axe/Blade";
            if(problem=="root")second.path="";
            if(problem=="parent-path")second.path="Bone/../Bone/Pick";
            if(problem=="bone")second.path="Bone";
            if(problem=="skin")second.path="Body";
            if(problem=="unknown-tool")second.tool=(WorkerTool)99;
            asset.equipment=problem=="bone"?new[]{second}:new[]{first,second};
            Assert.IsFalse(asset.IsUsable(out string reason));StringAssert.Contains("equipment",reason.ToLowerInvariant());
        }

        [Test] public void DistinctEquipmentSubtreesAllowCarriedWeaponAndAnInactiveTool()
        {
            var asset=Asset();asset.prefab.transform.Find("Bone/Pick").gameObject.SetActive(false);
            asset.equipment=new[]{
                new SkinnedUnitAsset.EquipmentBinding{tool=WorkerTool.None,path="Bone/Axe"},
                new SkinnedUnitAsset.EquipmentBinding{tool=WorkerTool.Pick,path="Bone/Pick"}};
            Assert.IsTrue(asset.IsUsable(out string reason),reason);
            asset.equipment=null;Assert.IsTrue(asset.IsUsable(out reason),reason);
        }

        SkinnedUnitAsset Asset()
        {
            var source=Own(new GameObject("Worker asset fixture"));source.AddComponent<Animator>();
            var bone=new GameObject("Bone").transform;bone.SetParent(source.transform,false);
            var axe=new GameObject("Axe").transform;axe.SetParent(bone,false);
            new GameObject("Blade").transform.SetParent(axe,false);
            new GameObject("Pick").transform.SetParent(bone,false);
            var body=new GameObject("Body");body.transform.SetParent(source.transform,false);
            var skin=body.AddComponent<SkinnedMeshRenderer>();var mesh=Own(new Mesh());
            mesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up};mesh.triangles=new[]{0,1,2};
            var weight=new BoneWeight{boneIndex0=0,weight0=1};mesh.boneWeights=new[]{weight,weight,weight};
            mesh.bindposes=new[]{Matrix4x4.identity};skin.sharedMesh=mesh;skin.bones=new[]{bone};skin.rootBone=bone;
            var clip=Own(new AnimationClip{legacy=false});
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("Bone",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,1,.1f));
            var asset=Own(ScriptableObject.CreateInstance<SkinnedUnitAsset>());asset.prefab=source;
            asset.motions=new[]{new SkinnedUnitAsset.Motion{state=UnitPoseState.Idle,clip=clip},new SkinnedUnitAsset.Motion{state=UnitPoseState.Move,clip=clip}};
            source.SetActive(false);return asset;
        }
        T Own<T>(T value)where T:Object{owned.Add(value);return value;}
    }
}
