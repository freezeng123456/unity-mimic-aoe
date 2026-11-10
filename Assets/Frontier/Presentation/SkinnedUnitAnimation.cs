using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Frontier
{
    // Presentation only: imported clips own the skeleton; the simulation owns time and position.
    public sealed class SkinnedUnitAnimation:MonoBehaviour
    {
        public Transform ModelRoot=>transform;
        public Transform Muzzle { get; private set; }
        public int PoseApplicationCount { get; private set; }
        public float DeathDuration { get; private set; }
        public bool UsingFallbackIdle { get; private set; }
        public UnitPoseState CurrentState=>motions!=null&&current>=0?motions[current].state:UnitPoseState.Idle;
        public SkinnedUnitAsset.Variant CurrentVariant=>motions!=null&&current>=0?motions[current].variant:SkinnedUnitAsset.Variant.Common;

        Animator animator;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] clips;
        SkinnedUnitAsset.Motion[] motions;
        readonly Dictionary<(UnitPoseState,SkinnedUnitAsset.Variant),int> indices=new Dictionary<(UnitPoseState,SkinnedUnitAsset.Variant),int>();
        Transform[] sourceTransforms;
        Vector3[] sourcePositions,sourceScales;
        Quaternion[] sourceRotations;
        float[] weights,blendFrom,phases,enteredAt;
        float blendSeconds,blendStarted,lastTime,lastPhase;
        double loopOffset;
        int current=-1,entityId;
        UnitPoseState requestedState;
        bool initialized,hasApplied,needsEvaluation,requestedMelee;
        static readonly int TeamTint=Shader.PropertyToID("_TeamTint"),TeamTintEnabled=Shader.PropertyToID("_TeamTintEnabled"),TeamMaskEnabled=Shader.PropertyToID("_TeamMaskEnabled");
        readonly List<(Renderer renderer,int slot)> teamSurfaces=new List<(Renderer,int)>();
        MaterialPropertyBlock teamProperties;
        int appearanceOwner=int.MinValue;

        internal void Initialize(SkinnedUnitAsset asset,GameObject instance)
        {
            if(initialized)throw new InvalidOperationException("Playback is already initialized.");
            animator=instance.GetComponent<Animator>();
            animator.runtimeAnimatorController=null;
            animator.applyRootMotion=false;
            animator.fireEvents=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            animator.enabled=true;
            Muzzle=string.IsNullOrEmpty(asset.muzzlePath)?null:instance.transform.Find(asset.muzzlePath);
            foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var materials=renderer.sharedMaterials;
                for(int slot=0;slot<materials.Length;slot++)
                    if(materials[slot]!=null&&materials[slot].HasProperty(TeamMaskEnabled)&&materials[slot].GetFloat(TeamMaskEnabled)>.5f)
                        teamSurfaces.Add((renderer,slot));
            }
            sourceTransforms=instance.GetComponentsInChildren<Transform>(true);
            sourcePositions=new Vector3[sourceTransforms.Length];sourceScales=new Vector3[sourceTransforms.Length];
            sourceRotations=new Quaternion[sourceTransforms.Length];
            for(int i=0;i<sourceTransforms.Length;i++)
            {
                sourcePositions[i]=sourceTransforms[i].localPosition;
                sourceRotations[i]=sourceTransforms[i].localRotation;
                sourceScales[i]=sourceTransforms[i].localScale;
            }
            var configured=new List<SkinnedUnitAsset.Motion>();
            foreach(var motion in asset.motions)
            {
                if(motion==null||motion.clip==null)continue;
                indices.Add((motion.state,motion.variant),configured.Count);
                configured.Add(new SkinnedUnitAsset.Motion{state=motion.state,variant=motion.variant,clip=motion.clip,sampling=motion.sampling,speed=motion.speed});
            }
            motions=configured.ToArray();blendSeconds=asset.blendSeconds;
            weights=new float[motions.Length];blendFrom=new float[motions.Length];
            phases=new float[motions.Length];enteredAt=new float[motions.Length];
            clips=new AnimationClipPlayable[motions.Length];
            if(indices.TryGetValue((UnitPoseState.Death,SkinnedUnitAsset.Variant.Common),out int death))DeathDuration=motions[death].clip.length/motions[death].speed;
            graph=PlayableGraph.Create("Skinned unit / "+asset.name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer=AnimationMixerPlayable.Create(graph,motions.Length);
            for(int i=0;i<motions.Length;i++)
            {
                clips[i]=AnimationClipPlayable.Create(graph,motions[i].clip);
                clips[i].SetSpeed(0);
                clips[i].SetApplyFootIK(false);clips[i].SetApplyPlayableIK(false);
                graph.Connect(clips[i],0,mixer,i);
            }
            AnimationPlayableOutput.Create(graph,"Imported skeleton",animator).SetSourcePlayable(mixer);
            initialized=true;
            ResetPlayback(0,0);
        }

        // Opt-in surfaces only; keep shared imported materials and other owners untouched.
        // The same override is copied when the HUD bakes a still portrait of this instance.
        public void SetOwner(int owner)
        {
            if(!initialized||appearanceOwner==owner)return;
            appearanceOwner=owner;
            if(teamSurfaces.Count==0)return;
            teamProperties??=new MaterialPropertyBlock();
            var color=ProceduralArt.OwnerColor(owner);
            if(QualitySettings.activeColorSpace==ColorSpace.Linear)color=color.linear;
            foreach(var surface in teamSurfaces)
            {
                if(surface.renderer==null)continue;
                teamProperties.Clear();
                surface.renderer.GetPropertyBlock(teamProperties,surface.slot);
                // A slot block takes precedence over a renderer-wide block; preserve
                // existing renderer overrides when creating the first slot override.
                if(teamProperties.isEmpty)surface.renderer.GetPropertyBlock(teamProperties);
                teamProperties.SetVector(TeamTint,color);
                teamProperties.SetFloat(TeamTintEnabled,owner>=0?1:0);
                surface.renderer.SetPropertyBlock(teamProperties,surface.slot);
            }
        }

        public void ResetPlayback(float simulationTime,int entityId)
        {
            CheckTime(simulationTime);
            if(!initialized)return;
            this.entityId=entityId;
            loopOffset=unchecked((uint)entityId*2654435761u)/(double)uint.MaxValue;
            graph.Stop();
            animator.Rebind();
            // Restore the source pose only on pool/replay reset, including unkeyed bones.
            // Normal playback never computes or overwrites procedural joint angles.
            for(int i=0;i<sourceTransforms.Length;i++)if(sourceTransforms[i]!=null)
            {
                sourceTransforms[i].localPosition=sourcePositions[i];
                sourceTransforms[i].localRotation=sourceRotations[i];
                sourceTransforms[i].localScale=sourceScales[i];
            }
            current=indices[(UnitPoseState.Idle,SkinnedUnitAsset.Variant.Common)];requestedState=UnitPoseState.Idle;requestedMelee=false;
            UsingFallbackIdle=false;lastTime=simulationTime;lastPhase=0;blendStarted=simulationTime;
            for(int i=0;i<motions.Length;i++)
            {weights[i]=blendFrom[i]=i==current?1:0;phases[i]=0;enteredAt[i]=simulationTime;}
            hasApplied=false;needsEvaluation=true;
            if(isActiveAndEnabled){graph.Play();Evaluate(simulationTime);}
        }

        public void Apply(AnimationPose pose,float simulationTime)
        {
            CheckTime(simulationTime);
            if(!initialized||!isActiveAndEnabled)return;
            if(simulationTime<lastTime)ResetPlayback(simulationTime,entityId);
            float phase=pose.state==UnitPoseState.Death?pose.death:pose.actionPhase;
            phase=SkinnedUnitAsset.Finite(phase)?Mathf.Clamp01(phase):0;
            // Pauses freeze time, but events may supply a new state, phase or weapon mode.
            if(hasApplied&&simulationTime==lastTime&&pose.state==requestedState&&phase==lastPhase&&pose.melee==requestedMelee&&!needsEvaluation)return;
            bool found=TryGetMotion(pose.state,pose.melee,out int next);
            if(!found)next=indices[(UnitPoseState.Idle,SkinnedUnitAsset.Variant.Common)];
            UsingFallbackIdle=!found;
            UpdateWeights(simulationTime);
            if(!hasApplied)
            {
                current=next;enteredAt[next]=simulationTime;
                for(int i=0;i<motions.Length;i++)weights[i]=blendFrom[i]=i==current?1:0;
                blendStarted=simulationTime;
            }
            else if(next!=current)
            {
                Array.Copy(weights,blendFrom,weights.Length);
                current=next;enteredAt[next]=simulationTime;blendStarted=simulationTime;
            }
            else if(found&&pose.state==requestedState&&phase<lastPhase&&motions[next].sampling==SkinnedUnitAsset.Sampling.Once)
            {
                // A new shot/reload can start between render samples without a state change.
                enteredAt[next]=simulationTime;
            }
            phases[next]=phase;
            UpdateWeights(simulationTime);
            Evaluate(simulationTime);
            requestedState=pose.state;requestedMelee=pose.melee;lastPhase=phase;lastTime=simulationTime;
            hasApplied=true;needsEvaluation=false;PoseApplicationCount++;
        }

        bool TryGetMotion(UnitPoseState state,bool melee,out int index)
        {
            var variant=melee?SkinnedUnitAsset.Variant.Melee:SkinnedUnitAsset.Variant.Ranged;
            return indices.TryGetValue((state,variant),out index)||indices.TryGetValue((state,SkinnedUnitAsset.Variant.Common),out index);
        }

        void UpdateWeights(float simulationTime)
        {
            float alpha=blendSeconds<=0?1:Mathf.Clamp01((simulationTime-blendStarted)/blendSeconds);
            for(int i=0;i<weights.Length;i++)weights[i]=Mathf.Lerp(blendFrom[i],i==current?1:0,alpha);
        }

        void Evaluate(float simulationTime)
        {
            for(int i=0;i<clips.Length;i++)
            {
                var motion=motions[i];double length=motion.clip.length,time;
                switch(motion.sampling)
                {
                    case SkinnedUnitAsset.Sampling.ActionPhase:
                        // Normalized phase already controls the full clip's progress. The caller
                        // may have used DeathDuration (length / speed), so do not apply speed twice.
                        time=phases[i]*length;break;
                    case SkinnedUnitAsset.Sampling.Once:
                        time=Math.Max(0,(double)simulationTime-enteredAt[i])*motion.speed;break;
                    default:
                        time=((double)simulationTime*motion.speed+loopOffset*length)%length;
                        if(time<0)time+=length;
                        break;
                }
                // Avoid wrapping to frame zero when a looping source is sampled as a one-shot.
                if(motion.sampling!=SkinnedUnitAsset.Sampling.Loop)time=Math.Min(time,Math.Max(0,length-.00001));
                clips[i].SetDone(false);clips[i].SetTime(time);mixer.SetInputWeight(i,weights[i]);
            }
            graph.Evaluate(0);
        }

        static void CheckTime(float time)
        {
            if(!SkinnedUnitAsset.Finite(time))throw new ArgumentOutOfRangeException(nameof(time),"Simulation time must be finite.");
        }

        void OnEnable()
        {
            needsEvaluation=true;
            if(graph.IsValid())graph.Play();
        }
        void OnDisable(){needsEvaluation=true;if(graph.IsValid())graph.Stop();}
        void OnDestroy(){if(graph.IsValid())graph.Destroy();}
    }
}
