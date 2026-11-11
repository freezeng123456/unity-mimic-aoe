#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using SkinFixture=Frontier.Tests.SkinnedUnitAnimation134Tests.SkinFixture;

namespace Frontier.Tests
{
    public sealed class SkinnedWorker149PlaybackTests
    {
        const float Tolerance=.0002f;

        [Test] public void PausedGatherToolChangeSelectsItsClipAndDeformsActualSkin()
        {
            using(var f=Worker())
            {
                var actor=f.Actor;actor.ResetPlayback(5,0);
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Axe),5);var axe=f.Bake(actor);
                Assert.AreEqual(SkinnedUnitAsset.Variant.Axe,actor.CurrentVariant);AssertTool(actor,WorkerTool.Axe);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(2).Within(Tolerance));
                int count=actor.PoseApplicationCount;
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),5);var pick=f.Bake(actor);
                Assert.AreEqual(SkinnedUnitAsset.Variant.Pick,actor.CurrentVariant);AssertTool(actor,WorkerTool.Pick);
                Assert.That(pick[2].x-axe[2].x,Is.EqualTo(2).Within(Tolerance));
                Assert.That(Vector3.Distance(pick[0],axe[0]),Is.LessThan(Tolerance));
                Assert.AreEqual(count+1,actor.PoseApplicationCount);Assert.IsFalse(actor.UsingFallbackIdle);
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),5);Assert.AreEqual(count+1,actor.PoseApplicationCount);
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Basket),5);
                Assert.AreEqual(SkinnedUnitAsset.Variant.Basket,actor.CurrentVariant);AssertTool(actor,WorkerTool.Basket);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(6).Within(Tolerance));
            }
        }

        [TestCase(UnitPoseState.Build,8f)] [TestCase(UnitPoseState.Repair,10f)]
        public void ConstructionAndRepairUseTheirOwnHammerActions(UnitPoseState state,float expected)
        {
            using(var f=Worker())
            {
                f.Actor.Apply(Pose(state,WorkerTool.Hammer),3);
                Assert.AreEqual(state,f.Actor.CurrentState);Assert.AreEqual(SkinnedUnitAsset.Variant.Hammer,f.Actor.CurrentVariant);
                AssertTool(f.Actor,WorkerTool.Hammer);Assert.IsFalse(f.Actor.UsingFallbackIdle);
                Assert.That(f.Tip(f.Actor).localPosition.x,Is.EqualTo(expected).Within(Tolerance));
            }
        }

        [UnityTest] public IEnumerator ToolBlendAdvancesOnlyWithSimulationTime()
        {
            using(var f=Worker(1))
            {
                var actor=f.Actor;actor.ResetPlayback(5,0);
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Axe),5);
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),5);
                AssertTool(actor,WorkerTool.Pick);Assert.AreEqual(SkinnedUnitAsset.Variant.Pick,actor.CurrentVariant);
                var before=f.Bake(actor);int count=actor.PoseApplicationCount;
                for(int i=0;i<3;i++){yield return null;actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),5);}
                AssertVertices(before,f.Bake(actor));Assert.AreEqual(count,actor.PoseApplicationCount);
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),5.5f);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(3).Within(Tolerance));
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),6);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(4).Within(Tolerance));
            }
        }

        [Test] public void RewindAndPoolResetRestoreEquipmentWithoutMutatingAnotherActorOrSharedMaterials()
        {
            using(var f=Worker())
            {
                var actor=f.Actor;var other=f.Create();var originalColor=f.Material.color;
                actor.ResetPlayback(5,7);other.ResetPlayback(5,7);
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Axe),5);other.Apply(Pose(UnitPoseState.Gather,WorkerTool.Basket),5);
                AssertTool(actor,WorkerTool.Axe);AssertTool(other,WorkerTool.Basket);
                foreach(var binding in f.Asset.equipment)
                {
                    Assert.IsTrue(f.Asset.prefab.transform.Find(binding.path).gameObject.activeSelf,"Source equipment is unchanged");
                    Assert.AreSame(f.Material,Tool(actor,binding.tool).GetComponent<MeshRenderer>().sharedMaterial);
                    Assert.AreSame(f.Material,Tool(other,binding.tool).GetComponent<MeshRenderer>().sharedMaterial);
                }
                actor.Apply(Pose(UnitPoseState.Build,WorkerTool.Hammer),8);
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),3);
                var fresh=f.Create();fresh.ResetPlayback(3,7);fresh.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),3);
                AssertVertices(f.Bake(fresh),f.Bake(actor));AssertTool(actor,WorkerTool.Pick);AssertTool(other,WorkerTool.Basket);
                actor.gameObject.SetActive(false);actor.ResetPlayback(3,9);actor.gameObject.SetActive(true);
                AssertTool(actor,WorkerTool.None);Assert.AreEqual(UnitPoseState.Idle,actor.CurrentState);
                actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),3);
                AssertTool(actor,WorkerTool.Pick);Assert.AreEqual(SkinnedUnitAsset.Variant.Pick,actor.CurrentVariant);
                Assert.AreEqual(originalColor,f.Material.color);
            }
        }

        [Test] public void MissingRequestedWorkActionUsesCommonThenIdleNeverAnotherToolClip()
        {
            using(var f=new SkinFixture(configure:fixture=>
            {
                ConfigureEquipment(fixture);fixture.AddMotion(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Common,2);
                fixture.AddMotion(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Axe,4);
            }))
            {
                f.Actor.Apply(Pose(UnitPoseState.Gather,WorkerTool.Pick),1);
                Assert.AreEqual(SkinnedUnitAsset.Variant.Common,f.Actor.CurrentVariant);Assert.AreEqual(UnitPoseState.Gather,f.Actor.CurrentState);
                Assert.IsFalse(f.Actor.UsingFallbackIdle);Assert.That(f.Tip(f.Actor).localPosition.x,Is.EqualTo(1).Within(Tolerance));AssertTool(f.Actor,WorkerTool.Pick);
                f.Actor.Apply(Pose(UnitPoseState.Build,WorkerTool.Hammer),1);
                Assert.IsTrue(f.Actor.UsingFallbackIdle);Assert.AreEqual(UnitPoseState.Idle,f.Actor.CurrentState);AssertTool(f.Actor,WorkerTool.Hammer);
            }
        }

        [Test] public void ExistingNineMilitarySlotsKeepTheirNumericIdsSelectionAndActualPoses()
        {
            using(var f=new SkinFixture(configure:fixture=>
            {
                fixture.Asset.motions=fixture.Asset.motions.Where(m=>m.state==UnitPoseState.Idle||m.state==UnitPoseState.Move||m.state==UnitPoseState.Death).ToArray();
                foreach(var state in new[]{UnitPoseState.PreparingAttack,UnitPoseState.Fire,UnitPoseState.Reloading})
                {fixture.AddMotion(state,SkinnedUnitAsset.Variant.Ranged,8);fixture.AddMotion(state,SkinnedUnitAsset.Variant.Melee,-4);}
            }))
            {
                Assert.AreEqual(9,f.Asset.motions.Length);Assert.IsEmpty(f.Asset.equipment);
                foreach(var state in new[]{UnitPoseState.PreparingAttack,UnitPoseState.Fire,UnitPoseState.Reloading})
                {
                    f.Actor.Apply(new AnimationPose{state=state,actionPhase=.5f},5);
                    Assert.AreEqual(SkinnedUnitAsset.Variant.Ranged,f.Actor.CurrentVariant);Assert.That(f.Tip(f.Actor).localPosition.x,Is.EqualTo(4).Within(Tolerance));
                    f.Actor.Apply(new AnimationPose{state=state,actionPhase=.5f,melee=true,tool=WorkerTool.Axe},5);
                    Assert.AreEqual(SkinnedUnitAsset.Variant.Melee,f.Actor.CurrentVariant);Assert.That(f.Tip(f.Actor).localPosition.x,Is.EqualTo(-2).Within(Tolerance));
                }
                f.Actor.ResetPlayback(0,0);f.Actor.Apply(new AnimationPose{state=UnitPoseState.Move},.5f);
                Assert.That(f.Tip(f.Actor).localPosition.x,Is.EqualTo(.5f).Within(Tolerance));
                f.Actor.Apply(new AnimationPose{state=UnitPoseState.Death,death=.25f},1);
                Assert.AreEqual(SkinnedUnitAsset.Variant.Common,f.Actor.CurrentVariant);Assert.That(f.Tip(f.Actor).localPosition.x,Is.EqualTo(2).Within(Tolerance));
                f.Actor.Apply(new AnimationPose{state=UnitPoseState.Idle},1);
                Assert.That(f.Tip(f.Actor).localPosition.x,Is.EqualTo(0).Within(Tolerance));
            }
        }

        static SkinFixture Worker(float blendSeconds=0)=>new SkinFixture(blendSeconds:blendSeconds,configure:f=>
        {
            ConfigureEquipment(f);
            f.AddMotion(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Axe,4);
            f.AddMotion(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Pick,8);
            f.AddMotion(UnitPoseState.Gather,SkinnedUnitAsset.Variant.Basket,12);
            f.AddMotion(UnitPoseState.Build,SkinnedUnitAsset.Variant.Hammer,16);
            f.AddMotion(UnitPoseState.Repair,SkinnedUnitAsset.Variant.Hammer,20);
        });
        static void ConfigureEquipment(SkinFixture f)
        {
            var tools=new[]{WorkerTool.None,WorkerTool.Axe,WorkerTool.Pick,WorkerTool.Hammer,WorkerTool.Basket};
            f.Asset.equipment=tools.Select(tool=>
            {
                var node=new GameObject("Equipment "+tool);node.transform.SetParent(f.SourceTip,false);
                node.AddComponent<MeshFilter>().sharedMesh=f.Mesh;node.AddComponent<MeshRenderer>().sharedMaterial=f.Material;
                return new SkinnedUnitAsset.EquipmentBinding{tool=tool,path="Root/Tip/Equipment "+tool};
            }).ToArray();
        }
        static Transform Tool(SkinnedUnitAnimation actor,WorkerTool tool)=>actor.GetComponentInChildren<Animator>(true).transform.Find("Root/Tip/Equipment "+tool);
        static void AssertTool(SkinnedUnitAnimation actor,WorkerTool expected)
        {
            foreach(var tool in new[]{WorkerTool.None,WorkerTool.Axe,WorkerTool.Pick,WorkerTool.Hammer,WorkerTool.Basket})
                Assert.AreEqual(tool==expected,Tool(actor,tool).gameObject.activeSelf,tool+" equipment visibility");
        }
        static AnimationPose Pose(UnitPoseState state,WorkerTool tool)=>new AnimationPose{state=state,tool=tool,actionPhase=.5f};
        static void AssertVertices(Vector3[] expected,Vector3[] actual)
        {Assert.AreEqual(expected.Length,actual.Length);for(int i=0;i<expected.Length;i++)Assert.That(Vector3.Distance(expected[i],actual[i]),Is.LessThan(Tolerance),"Vertex "+i);}
    }
}
#endif
