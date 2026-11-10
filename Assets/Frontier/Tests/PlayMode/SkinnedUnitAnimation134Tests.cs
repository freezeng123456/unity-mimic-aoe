#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class SkinnedUnitAnimation134Tests
    {
        const float Tolerance=.0002f;

        [Test] public void AuthoredClipDeformsSkinAndPreservesImportedMeshMaterialAndBindings()
        {
            using(var f=new SkinFixture())
            {
                var actor=f.Actor;actor.ResetPlayback(0,0);actor.Apply(Pose(UnitPoseState.Move),0);
                var before=f.Bake(actor);actor.Apply(Pose(UnitPoseState.Move),.5f);var after=f.Bake(actor);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(.5f).Within(Tolerance));
                Assert.That(after[2].x-before[2].x,Is.EqualTo(.5f).Within(Tolerance),"The supplied curve must deform actual skinned vertices");
                Assert.That(Vector3.Distance(after[0],before[0]),Is.LessThan(Tolerance),"The other bone's vertices must stay fixed");
                var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.AreSame(f.Mesh,skin.sharedMesh);Assert.AreSame(f.Material,skin.sharedMaterial);
                CollectionAssert.AreEqual(f.UV,skin.sharedMesh.uv);
                Assert.AreSame(f.Tip(actor),skin.bones[1]);Assert.AreNotSame(f.SourceTip,skin.bones[1]);
                Assert.That(f.SourceTip.localPosition.x,Is.EqualTo(0).Within(Tolerance),"Playing an instance must not mutate its source");
                Assert.AreSame(f.Tip(actor).Find("Muzzle"),actor.Muzzle);
                Assert.IsFalse(actor.GetComponentInChildren<Animator>().applyRootMotion);
            }
        }

        [UnityTest] public IEnumerator RenderFramesAndRepeatedPausedInputDoNotAdvanceClipOrBlend()
        {
            using(var f=new SkinFixture(blendSeconds:1))
            {
                var actor=f.Actor;actor.ResetPlayback(0,0);actor.Apply(Pose(UnitPoseState.Idle),0);
                actor.Apply(Pose(UnitPoseState.Move),1);actor.Apply(Pose(UnitPoseState.Move),1.25f);
                float x=f.Tip(actor).localPosition.x;Assert.That(x,Is.GreaterThan(0).And.LessThan(1.25f));
                var vertices=f.Bake(actor);int count=actor.PoseApplicationCount;
                for(int i=0;i<3;i++){yield return null;actor.Apply(Pose(UnitPoseState.Move),1.25f);}
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(x).Within(Tolerance));
                AssertVerticesEqual(vertices,f.Bake(actor));Assert.AreEqual(count,actor.PoseApplicationCount);
                actor.Apply(Pose(UnitPoseState.Move),1.5f);
                Assert.That(f.Tip(actor).localPosition.x,Is.GreaterThan(x+.05f),"Advancing simulation time must resume the blend");
            }
        }

        [Test] public void NewStateAndNewPhaseAtSameSimulationTimeChangeTheRenderedPose()
        {
            using(var f=new SkinFixture())
            {
                var actor=f.Actor;actor.ResetPlayback(5,0);actor.Apply(Pose(UnitPoseState.Idle),5);
                int count=actor.PoseApplicationCount;
                actor.Apply(Pose(UnitPoseState.Fire,.25f),5);
                Assert.AreEqual(UnitPoseState.Fire,actor.CurrentState);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(1).Within(Tolerance));
                actor.Apply(Pose(UnitPoseState.Fire,.75f),5);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(3).Within(Tolerance));
                Assert.AreEqual(count+2,actor.PoseApplicationCount);
                actor.Apply(Pose(UnitPoseState.Fire,.75f),5);Assert.AreEqual(count+2,actor.PoseApplicationCount);
                actor.Apply(new AnimationPose{state=UnitPoseState.Death,actionPhase=.9f,death=.25f},5);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(2).Within(Tolerance),"Death must use death phase, even when the event arrives at the paused time");
            }
        }

        [TestCase(.5f)] [TestCase(2f)]
        public void NormalizedDeathPhaseControlsTheWholeClipWithoutApplyingSpeedTwice(float speed)
        {
            using(var f=new SkinFixture(deathSpeed:speed))
            {
                var actor=f.Actor;actor.ResetPlayback(8,0);
                Assert.That(actor.DeathDuration,Is.EqualTo(4/speed).Within(Tolerance));
                float elapsed=actor.DeathDuration*.25f;
                actor.Apply(new AnimationPose{state=UnitPoseState.Death,actionPhase=.9f,death=elapsed/actor.DeathDuration},8);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(2).Within(Tolerance));
                actor.Apply(new AnimationPose{state=UnitPoseState.Death,death=.75f},8);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(6).Within(Tolerance));
            }
        }

        [Test] public void TimeRewindAndPoolReuseMatchFreshPlaybackAndRestoreUnkeyedSourceTransforms()
        {
            using(var f=new SkinFixture())
            {
                var actor=f.Actor;actor.ResetPlayback(20,42);actor.Apply(Pose(UnitPoseState.Fire,.75f),20);
                var muzzle=actor.Muzzle;var sourceMuzzle=f.SourceTip.Find("Muzzle");
                muzzle.localPosition=Vector3.one*9;muzzle.localRotation=Quaternion.Euler(90,90,90);
                actor.Apply(Pose(UnitPoseState.Move),4.25f);
                var fresh=f.Create();fresh.ResetPlayback(4.25f,42);fresh.Apply(Pose(UnitPoseState.Move),4.25f);
                AssertVerticesEqual(f.Bake(fresh),f.Bake(actor));
                Assert.That(Vector3.Distance(muzzle.localPosition,sourceMuzzle.localPosition),Is.LessThan(Tolerance));
                Assert.That(Quaternion.Angle(muzzle.localRotation,sourceMuzzle.localRotation),Is.LessThan(.01f));
                actor.Apply(Pose(UnitPoseState.Fire,.9f),9);
                actor.gameObject.SetActive(false);actor.ResetPlayback(4.25f,7);actor.gameObject.SetActive(true);
                actor.Apply(Pose(UnitPoseState.Move),4.25f);
                fresh.ResetPlayback(4.25f,7);fresh.Apply(Pose(UnitPoseState.Move),4.25f);
                AssertVerticesEqual(f.Bake(fresh),f.Bake(actor));
                Assert.AreEqual(UnitPoseState.Move,actor.CurrentState);Assert.IsFalse(actor.UsingFallbackIdle);
            }
        }

        [UnityTest] public IEnumerator DisabledPlaybackDoesNotAdvanceAndReenableRestoresTheSameSample()
        {
            using(var f=new SkinFixture())
            {
                var actor=f.Actor;actor.ResetPlayback(0,0);actor.Apply(Pose(UnitPoseState.Move),.4f);
                var vertices=f.Bake(actor);int count=actor.PoseApplicationCount;
                actor.enabled=false;yield return null;yield return null;
                actor.Apply(Pose(UnitPoseState.Move),1);
                AssertVerticesEqual(vertices,f.Bake(actor));Assert.AreEqual(count,actor.PoseApplicationCount);
                actor.enabled=true;actor.Apply(Pose(UnitPoseState.Move),.4f);
                AssertVerticesEqual(vertices,f.Bake(actor));
                actor.gameObject.SetActive(false);yield return null;actor.gameObject.SetActive(true);
                actor.Apply(Pose(UnitPoseState.Move),.4f);AssertVerticesEqual(vertices,f.Bake(actor));
            }
        }

        [Test] public void OnceClipUsesSpeedHoldsItsEndAndRestartsOnNewActionOrReuse()
        {
            using(var f=new SkinFixture())
            {
                var actor=f.Actor;actor.ResetPlayback(10,0);actor.Apply(Pose(UnitPoseState.Reloading),10);
                actor.Apply(Pose(UnitPoseState.Reloading,.1f),10.25f);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(1).Within(Tolerance));
                actor.Apply(Pose(UnitPoseState.Reloading,.9f),12);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(4).Within(Tolerance));
                actor.Apply(Pose(UnitPoseState.Reloading,.95f),12.5f);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(4).Within(Tolerance));
                actor.Apply(Pose(UnitPoseState.Reloading,.05f),12.5f);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(0).Within(Tolerance));
                actor.ResetPlayback(12.5f,8);actor.Apply(Pose(UnitPoseState.Reloading),12.5f);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(0).Within(Tolerance));
            }
        }

        [Test] public void MissingCombatClipExplicitlyFallsBackToIdleAndInvalidRequiredClipsAreRejected()
        {
            using(var f=new SkinFixture())
            {
                var actor=f.Actor;actor.ResetPlayback(0,0);actor.Apply(Pose(UnitPoseState.Move),.5f);
                actor.Apply(Pose(UnitPoseState.PreparingAttack,.7f),1);
                Assert.IsTrue(actor.UsingFallbackIdle);Assert.AreEqual(UnitPoseState.Idle,actor.CurrentState);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(0).Within(Tolerance));
                actor.Apply(Pose(UnitPoseState.Move),1);
                Assert.IsFalse(actor.UsingFallbackIdle);Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(1).Within(Tolerance));
                f.Asset.motions[1].clip=null;
                Assert.IsFalse(f.Asset.IsUsable(out string reason));StringAssert.Contains("Idle and Move",reason);
            }
        }

        [TestCase(UnitPoseState.PreparingAttack)] [TestCase(UnitPoseState.Fire)] [TestCase(UnitPoseState.Reloading)]
        public void WeaponVariantsDeformSkinAndSwitchAtTheSameTimeStateAndPhase(UnitPoseState state)
        {
            using(var f=new SkinFixture(configure:fixture=>
            {
                fixture.AddMotion(state,SkinnedUnitAsset.Variant.Ranged,8);
                fixture.AddMotion(state,SkinnedUnitAsset.Variant.Melee,-4);
            }))
            {
                var actor=f.Actor;actor.ResetPlayback(5,0);
                actor.Apply(Pose(state,.5f),5);var ranged=f.Bake(actor);
                Assert.AreEqual(SkinnedUnitAsset.Variant.Ranged,actor.CurrentVariant);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(4).Within(Tolerance));
                int count=actor.PoseApplicationCount;
                actor.Apply(Pose(state,.5f,true),5);var melee=f.Bake(actor);
                Assert.AreEqual(state,actor.CurrentState);Assert.AreEqual(SkinnedUnitAsset.Variant.Melee,actor.CurrentVariant);
                Assert.IsFalse(actor.UsingFallbackIdle);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(-2).Within(Tolerance));
                Assert.That(melee[2].x-ranged[2].x,Is.EqualTo(-6).Within(Tolerance),"The chosen authored variant must deform the actual mesh");
                Assert.That(Vector3.Distance(melee[0],ranged[0]),Is.LessThan(Tolerance));
                Assert.AreEqual(count+1,actor.PoseApplicationCount);
                actor.Apply(Pose(state,.5f,true),5);Assert.AreEqual(count+1,actor.PoseApplicationCount);
                actor.Apply(Pose(state,.5f),5);
                AssertVerticesEqual(ranged,f.Bake(actor));Assert.AreEqual(count+2,actor.PoseApplicationCount);
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void MissingRequestedVariantUsesCommonBeforeIdleAndNeverUsesTheOtherMode(bool melee)
        {
            var available=melee?SkinnedUnitAsset.Variant.Ranged:SkinnedUnitAsset.Variant.Melee;
            using(var f=new SkinFixture(configure:fixture=>fixture.AddMotion(UnitPoseState.Fire,available,8)))
            {
                var actor=f.Actor;actor.ResetPlayback(0,0);actor.Apply(Pose(UnitPoseState.Fire,.5f,!melee),0);
                var specific=f.Bake(actor);actor.Apply(Pose(UnitPoseState.Fire,.5f,melee),0);
                Assert.AreEqual(UnitPoseState.Fire,actor.CurrentState);Assert.AreEqual(SkinnedUnitAsset.Variant.Common,actor.CurrentVariant);
                Assert.IsFalse(actor.UsingFallbackIdle);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(2).Within(Tolerance));
                Assert.That(f.Bake(actor)[2].x-specific[2].x,Is.EqualTo(-2).Within(Tolerance));
            }
            using(var f=new SkinFixture(configure:fixture=>fixture.Asset.motions[2].variant=available))
            {
                var actor=f.Actor;actor.ResetPlayback(0,0);actor.Apply(Pose(UnitPoseState.Fire,.5f,melee),0);
                Assert.IsTrue(actor.UsingFallbackIdle);Assert.AreEqual(UnitPoseState.Idle,actor.CurrentState);
                Assert.AreEqual(SkinnedUnitAsset.Variant.Common,actor.CurrentVariant);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(0).Within(Tolerance));
                actor.Apply(Pose(UnitPoseState.Fire,.5f,!melee),0);
                Assert.IsFalse(actor.UsingFallbackIdle);Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(2).Within(Tolerance));
            }
        }

        [UnityTest] public IEnumerator VariantBlendUsesOnlySimulationTimeAndStaysFrozenWhilePaused()
        {
            using(var f=new SkinFixture(blendSeconds:1,configure:fixture=>
            {
                fixture.AddMotion(UnitPoseState.Fire,SkinnedUnitAsset.Variant.Ranged,8);
                fixture.AddMotion(UnitPoseState.Fire,SkinnedUnitAsset.Variant.Melee,-4);
            }))
            {
                var actor=f.Actor;actor.ResetPlayback(5,0);actor.Apply(Pose(UnitPoseState.Fire,.5f),5);
                actor.Apply(Pose(UnitPoseState.Fire,.5f,true),5);
                Assert.AreEqual(SkinnedUnitAsset.Variant.Melee,actor.CurrentVariant);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(4).Within(Tolerance),"New input starts a blend without advancing paused time");
                var before=f.Bake(actor);int count=actor.PoseApplicationCount;
                for(int i=0;i<3;i++){yield return null;actor.Apply(Pose(UnitPoseState.Fire,.5f,true),5);}
                AssertVerticesEqual(before,f.Bake(actor));Assert.AreEqual(count,actor.PoseApplicationCount);
                actor.Apply(Pose(UnitPoseState.Fire,.5f,true),5.5f);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(1).Within(Tolerance));
                actor.Apply(Pose(UnitPoseState.Fire,.5f,true),6);
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(-2).Within(Tolerance));
            }
        }

        [Test] public void VariantResetAndRewindClearPreviousModeAndKeepCommonDeathDuration()
        {
            using(var f=new SkinFixture(deathSpeed:2,configure:fixture=>
            {
                fixture.AddMotion(UnitPoseState.Fire,SkinnedUnitAsset.Variant.Ranged,8);
                fixture.AddMotion(UnitPoseState.Fire,SkinnedUnitAsset.Variant.Melee,-4);
            }))
            {
                var actor=f.Actor;actor.ResetPlayback(5,7);actor.Apply(Pose(UnitPoseState.Fire,.5f,true),5);
                actor.Apply(new AnimationPose{state=UnitPoseState.Death,melee=true,death=.25f},6);
                Assert.AreEqual(SkinnedUnitAsset.Variant.Common,actor.CurrentVariant);
                Assert.That(actor.DeathDuration,Is.EqualTo(2).Within(Tolerance));
                Assert.That(f.Tip(actor).localPosition.x,Is.EqualTo(2).Within(Tolerance));
                actor.gameObject.SetActive(false);actor.ResetPlayback(5,7);actor.gameObject.SetActive(true);
                Assert.AreEqual(UnitPoseState.Idle,actor.CurrentState);Assert.AreEqual(SkinnedUnitAsset.Variant.Common,actor.CurrentVariant);
                actor.Apply(Pose(UnitPoseState.Fire,.5f),5);
                var fresh=f.Create();fresh.ResetPlayback(5,7);fresh.Apply(Pose(UnitPoseState.Fire,.5f),5);
                AssertVerticesEqual(f.Bake(fresh),f.Bake(actor));
                actor.Apply(Pose(UnitPoseState.Fire,.75f,true),7);actor.Apply(Pose(UnitPoseState.Fire,.5f),4);
                fresh.ResetPlayback(4,7);fresh.Apply(Pose(UnitPoseState.Fire,.5f),4);
                AssertVerticesEqual(f.Bake(fresh),f.Bake(actor));
            }
        }

        static AnimationPose Pose(UnitPoseState state,float phase=0,bool melee=false)=>new AnimationPose{state=state,actionPhase=phase,melee=melee};
        static void AssertVerticesEqual(Vector3[] expected,Vector3[] actual)
        {
            Assert.AreEqual(expected.Length,actual.Length);
            for(int i=0;i<expected.Length;i++)Assert.That(Vector3.Distance(expected[i],actual[i]),Is.LessThan(Tolerance),"Vertex "+i);
        }

        internal sealed class SkinFixture:IDisposable
        {
            public readonly SkinnedUnitAsset Asset;
            public readonly SkinnedUnitAnimation Actor;
            public readonly Mesh Mesh;
            public readonly Material Material;
            public readonly Vector2[] UV={Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            public readonly Transform SourceTip;
            readonly GameObject container;
            readonly List<Object> resources=new List<Object>();

            public SkinFixture(float blendSeconds=0,float deathSpeed=1,Action<SkinFixture> configure=null)
            {
                container=new GameObject("Test-only skinned clip fixture");
                var source=new GameObject("Source skin");source.transform.SetParent(container.transform,false);
                var animator=source.AddComponent<Animator>();
                var root=new GameObject("Root").transform;root.SetParent(source.transform,false);
                SourceTip=new GameObject("Tip").transform;SourceTip.SetParent(root,false);SourceTip.localPosition=Vector3.up;
                var muzzle=new GameObject("Muzzle").transform;muzzle.SetParent(SourceTip,false);
                muzzle.localPosition=new Vector3(.2f,.1f,0);muzzle.localRotation=Quaternion.Euler(3,7,11);
                var surface=new GameObject("Test skin");surface.transform.SetParent(source.transform,false);
                var renderer=surface.AddComponent<SkinnedMeshRenderer>();
                Mesh=Own(new Mesh{name="Test-only two-bone mesh"});
                Mesh.vertices=new[]{new Vector3(-.1f,0,0),new Vector3(.1f,0,0),new Vector3(.1f,1,0),new Vector3(-.1f,1,0)};
                Mesh.triangles=new[]{0,2,1,0,3,2};Mesh.uv=UV;
                Mesh.boneWeights=new[]{Weight(0),Weight(0),Weight(1),Weight(1)};
                Mesh.bindposes=new[]{root.worldToLocalMatrix*surface.transform.localToWorldMatrix,SourceTip.worldToLocalMatrix*surface.transform.localToWorldMatrix};
                Mesh.RecalculateNormals();Mesh.RecalculateBounds();
                Material=Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
                renderer.sharedMesh=Mesh;renderer.sharedMaterial=Material;renderer.rootBone=root;
                renderer.bones=new[]{root,SourceTip};renderer.updateWhenOffscreen=true;
                animator.avatar=Own(AvatarBuilder.BuildGenericAvatar(source,"Root"));
                source.SetActive(false);
                Asset=Own(ScriptableObject.CreateInstance<SkinnedUnitAsset>());
                Asset.name="Test-only skinned unit";Asset.prefab=source;Asset.blendSeconds=blendSeconds;
                Asset.muzzlePath="Root/Tip/Muzzle";
                Asset.motions=new[]{
                    Motion(UnitPoseState.Idle,Clip("Idle",2,0),SkinnedUnitAsset.Sampling.Loop),
                    Motion(UnitPoseState.Move,Clip("Move",2,2),SkinnedUnitAsset.Sampling.Loop),
                    Motion(UnitPoseState.Fire,Clip("Fire",2,4),SkinnedUnitAsset.Sampling.ActionPhase),
                    Motion(UnitPoseState.Death,Clip("Death",4,8),SkinnedUnitAsset.Sampling.ActionPhase,deathSpeed),
                    Motion(UnitPoseState.Reloading,Clip("Reload",2,4),SkinnedUnitAsset.Sampling.Once,2)
                };
                configure?.Invoke(this);
                Assert.IsTrue(Asset.IsUsable(out string reason),reason);Actor=Create();
            }

            public void AddMotion(UnitPoseState state,SkinnedUnitAsset.Variant variant,float end)
            {
                var motions=new List<SkinnedUnitAsset.Motion>(Asset.motions);
                motions.Add(new SkinnedUnitAsset.Motion{state=state,variant=variant,clip=Clip(state+" "+variant,2,end),sampling=SkinnedUnitAsset.Sampling.ActionPhase});
                Asset.motions=motions.ToArray();
            }
            public SkinnedUnitAnimation Create()=>Asset.Create(container.transform);
            public Transform Tip(SkinnedUnitAnimation actor)=>actor.GetComponentInChildren<SkinnedMeshRenderer>().bones[1];
            public Vector3[] Bake(SkinnedUnitAnimation actor)
            {
                var result=new Mesh();
                try{actor.GetComponentInChildren<SkinnedMeshRenderer>().BakeMesh(result);return result.vertices;}
                finally{Object.DestroyImmediate(result);}
            }
            AnimationClip Clip(string name,float duration,float end)
            {
                var clip=Own(new AnimationClip{name="Authored test "+name,legacy=false,frameRate=30});
                // Editor-authored curves exercise the real nonlegacy AnimationClipPlayable path.
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("Root/Tip",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,duration,end));
                return clip;
            }
            static BoneWeight Weight(int index)=>new BoneWeight{boneIndex0=index,weight0=1};
            static SkinnedUnitAsset.Motion Motion(UnitPoseState state,AnimationClip clip,SkinnedUnitAsset.Sampling sampling,float speed=1)
                =>new SkinnedUnitAsset.Motion{state=state,clip=clip,sampling=sampling,speed=speed};
            T Own<T>(T value)where T:Object{resources.Add(value);return value;}
            public void Dispose()
            {
                Object.DestroyImmediate(container);
                for(int i=resources.Count-1;i>=0;i--)if(resources[i]!=null)Object.DestroyImmediate(resources[i]);
            }
        }
    }
}
#endif
