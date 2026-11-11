using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [CreateAssetMenu(menuName="Frontier/Skinned unit asset")]
    public sealed class SkinnedUnitAsset:ScriptableObject
    {
        public enum Sampling { Loop,ActionPhase,Once }
        public enum Variant { Common=0,Ranged=1,Melee=2,Axe=3,Pick=4,Hammer=5,Basket=6 }

        [Serializable]
        public sealed class Motion
        {
            public UnitPoseState state;
            // Zero preserves the behavior of assets authored before variants existed.
            public Variant variant;
            public AnimationClip clip;
            public Sampling sampling;
            public float speed=1;
        }

        [Serializable]
        public sealed class EquipmentBinding
        {
            public WorkerTool tool;
            // A separate rigid equipment subtree, relative to the prefab root.
            // None is the carried firearm; bones and skinned body parts are never toggled.
            public string path;
        }

        public GameObject prefab;
        public Vector3 localPosition,localEuler;
        public float scale=1,blendSeconds=.2f;
        public Motion[] motions=Array.Empty<Motion>();
        public EquipmentBinding[] equipment=Array.Empty<EquipmentBinding>();
        [Tooltip("Optional path from the original prefab root to its muzzle attachment.")]
        public string muzzlePath;

        public string CacheKey=>"skinned:"+GetEntityId()+":"+(prefab!=null?prefab.GetEntityId().ToString():"none");

        public bool IsUsable(out string reason)
        {
            if(prefab==null){reason="A skinned prefab is required.";return false;}
            var animator=prefab.GetComponent<Animator>();
            if(animator==null){reason="The prefab must have an Animator on its root.";return false;}
            bool hasMesh=false;
            foreach(var skin in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if(skin.sharedMesh!=null&&skin.sharedMesh.vertexCount>0){hasMesh=true;break;}
            if(!hasMesh)
            {reason="The prefab must contain a SkinnedMeshRenderer with a nonempty mesh.";return false;}
            if(!Finite(scale)||scale<=0||!Finite(localPosition)||!Finite(localEuler))
            {reason="Placement must be finite and scale must be greater than zero.";return false;}
            if(!Finite(blendSeconds)||blendSeconds<0)
            {reason="Blend duration must be finite and nonnegative.";return false;}
            var states=new HashSet<(UnitPoseState,Variant)>();
            if(motions!=null)foreach(var motion in motions)
            {
                // An empty optional slot deliberately falls back to Idle.
                if(motion==null||motion.clip==null)continue;
                if(!Enum.IsDefined(typeof(Variant),motion.variant))
                {reason=motion.state+" has an invalid motion variant.";return false;}
                // Weapon variants belong only to combat actions. Common locomotion and death
                // retain their existing fallback and WorldView death-lifetime contracts.
                if((motion.variant==Variant.Ranged||motion.variant==Variant.Melee)&&motion.state!=UnitPoseState.PreparingAttack&&motion.state!=UnitPoseState.Fire&&motion.state!=UnitPoseState.Reloading)
                {reason=motion.state+" only supports the Common variant; Ranged and Melee are limited to PreparingAttack, Fire and Reloading.";return false;}
                if((motion.variant==Variant.Axe||motion.variant==Variant.Pick||motion.variant==Variant.Hammer||motion.variant==Variant.Basket)&&!AllowsWorkVariant(motion.state,motion.variant))
                {reason=motion.state+" does not support the "+motion.variant+" work variant; Gather uses Axe, Pick or Basket, and Build/Repair use Hammer.";return false;}
                if(!states.Add((motion.state,motion.variant)))
                {reason="More than one clip is assigned to "+motion.state+" ("+motion.variant+").";return false;}
                if(motion.clip.legacy||!Finite(motion.clip.length)||motion.clip.length<=0)
                {reason=motion.state+" requires a nonlegacy clip with a positive duration.";return false;}
                if(!Finite(motion.speed)||motion.speed<=0||!Enum.IsDefined(typeof(Sampling),motion.sampling))
                {reason=motion.state+" has an invalid sampling mode or speed.";return false;}
                if(motion.clip.humanMotion&&(animator.avatar==null||!animator.avatar.isValid||!animator.avatar.isHuman))
                {reason=motion.state+" is humanoid and requires a valid humanoid Avatar.";return false;}
            }
            if(!states.Contains((UnitPoseState.Idle,Variant.Common))||!states.Contains((UnitPoseState.Move,Variant.Common)))
            {reason="Both Idle and Move clips are required in the Common variant; other states may fall back to Idle.";return false;}
            if(!TryResolveEquipment(prefab.transform,out _,out reason))return false;
            reason=null;return true;
        }

        internal static bool AllowsWorkVariant(UnitPoseState state,Variant variant)
            =>state==UnitPoseState.Gather&&(variant==Variant.Axe||variant==Variant.Pick||variant==Variant.Basket)
                ||(state==UnitPoseState.Build||state==UnitPoseState.Repair)&&variant==Variant.Hammer;

        internal static Variant WorkVariant(UnitPoseState state,WorkerTool tool)
        {
            var variant=tool switch
            {
                WorkerTool.Axe=>Variant.Axe,WorkerTool.Pick=>Variant.Pick,
                WorkerTool.Hammer=>Variant.Hammer,WorkerTool.Basket=>Variant.Basket,
                _=>Variant.Common
            };
            return AllowsWorkVariant(state,variant)?variant:Variant.Common;
        }

        // Resolve once on the prefab for authoring validation and again on its instance
        // at initialization. Playback only uses the cached instance references.
        internal bool TryResolveEquipment(Transform root,out Transform[] targets,out string reason)
        {
            targets=Array.Empty<Transform>();reason=null;
            if(equipment==null||equipment.Length==0)return true;
            targets=new Transform[equipment.Length];
            var tools=new HashSet<WorkerTool>();var nodes=new HashSet<Transform>();
            var skins=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for(int i=0;i<equipment.Length;i++)
            {
                var binding=equipment[i];
                if(binding==null||!Enum.IsDefined(typeof(WorkerTool),binding.tool))
                {reason="Equipment requires a valid tool binding.";return false;}
                if(!tools.Add(binding.tool))
                {reason="More than one equipment binding uses "+binding.tool+".";return false;}
                if(string.IsNullOrWhiteSpace(binding.path)||binding.path.StartsWith("/",StringComparison.Ordinal))
                {reason="Equipment requires a nonempty prefab-relative path.";return false;}
                foreach(string segment in binding.path.Split('/'))if(segment==""||segment=="."||segment=="..")
                {reason="Equipment requires a direct prefab-relative path: "+binding.path;return false;}
                var target=root.Find(binding.path);
                if(target==null||target==root)
                {reason="Equipment path was not found: "+binding.path;return false;}
                if(!nodes.Add(target))
                {reason="Equipment paths must refer to distinct nodes: "+binding.path;return false;}
                for(int j=0;j<i;j++)if(target.IsChildOf(targets[j])||targets[j].IsChildOf(target))
                {reason="Equipment subtrees must not be nested: "+binding.path;return false;}
                if(target.GetComponentInChildren<SkinnedMeshRenderer>(true)!=null||target.GetComponentInChildren<Animator>(true)!=null)
                {reason="Equipment must not contain a skinned body or Animator: "+binding.path;return false;}
                foreach(var skin in skins)
                {
                    if(skin.rootBone!=null&&skin.rootBone.IsChildOf(target))
                    {reason="Equipment must not contain skeleton bones: "+binding.path;return false;}
                    foreach(var bone in skin.bones)if(bone!=null&&bone.IsChildOf(target))
                    {reason="Equipment must not contain skeleton bones: "+binding.path;return false;}
                }
                targets[i]=target;
            }
            return true;
        }

        public SkinnedUnitAnimation Create(Transform parent,int owner=-1)
        {
            if(!IsUsable(out string reason))throw new InvalidOperationException(name+": "+reason);
            var wrapper=new GameObject(name+" skinned model");
            wrapper.transform.SetParent(parent,false);
            try
            {
                // Keep import-axis/scale correction outside the animation binding hierarchy.
                var placement=new GameObject("Asset placement").transform;
                placement.SetParent(wrapper.transform,false);
                placement.localPosition=localPosition;placement.localRotation=Quaternion.Euler(localEuler);
                placement.localScale=Vector3.one*scale;
                var instance=Instantiate(prefab,placement,false);
                instance.SetActive(true);
                var playback=wrapper.AddComponent<SkinnedUnitAnimation>();
                playback.Initialize(this,instance);
                playback.SetOwner(owner);
                return playback;
            }
            catch
            {
                if(Application.isPlaying)Destroy(wrapper);else DestroyImmediate(wrapper);
                throw;
            }
        }

        internal static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static bool Finite(Vector3 value)=>Finite(value.x)&&Finite(value.y)&&Finite(value.z);
    }
}
