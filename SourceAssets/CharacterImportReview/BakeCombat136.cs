using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using Frontier;

public static class BakeCombat136
{
    const string Root="Assets/Review136";
    const string British="Assets/Review135/British/British_A_LOD0_18k.fbx";
    static Vector3 weaponLocalPosition;static Quaternion weaponLocalRotation;
    static Vector3 aimedWeaponPosition;static Quaternion aimedWeaponRotation;
    static Vector3 aimedHandFromShoulder,buttContact;
    static string AimFamily=>Environment.GetEnvironmentVariable("FRONTIER_AIM_FAMILY")??"Rifle";
    static bool GroundContacts=>Environment.GetEnvironmentVariable("FRONTIER_GROUND_CONTACTS")=="1";
    static bool ShoulderContact=>Environment.GetEnvironmentVariable("FRONTIER_SHOULDER_CONTACT")=="1";
    static AnimationClip Clip(string name)=>AssetDatabase.LoadAllAssetsAtPath(Root+"/Motions/"+name+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
    sealed class Layered:IDisposable
    {
        public PlayableGraph graph;AnimationClipPlayable main,hold,hands;AvatarMask armsMask,handsMask;
        public Layered(Animator animator,AnimationClip source,bool carry,bool fingerGrip=true)
        {
            animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.Rebind();
            graph=PlayableGraph.Create("Authored arms and finger layers");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var layers=AnimationLayerMixerPlayable.Create(graph,3);
            main=AnimationClipPlayable.Create(graph,source);hold=AnimationClipPlayable.Create(graph,carry?Clip("HumanM@WeaponHold_Rifle01"):source);hands=AnimationClipPlayable.Create(graph,fingerGrip?Clip("Human@ObjectGripHands01"):source);
            var inputs=new[]{main,hold,hands};for(int i=0;i<inputs.Length;i++){inputs[i].SetSpeed(0);inputs[i].SetApplyFootIK(false);graph.Connect(inputs[i],0,layers,i);layers.SetInputWeight(i,(i==1&&!carry)||(i==2&&!fingerGrip)?0:1);}
            armsMask=Mask(AvatarMaskBodyPart.LeftArm,AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.LeftFingers,AvatarMaskBodyPart.RightFingers);
            handsMask=Mask(AvatarMaskBodyPart.LeftFingers,AvatarMaskBodyPart.RightFingers);
            layers.SetLayerMaskFromAvatarMask(1,armsMask);layers.SetLayerMaskFromAvatarMask(2,handsMask);
            AnimationPlayableOutput.Create(graph,"British skeleton",animator).SetSourcePlayable(layers);graph.Play();
        }
        static AvatarMask Mask(params AvatarMaskBodyPart[] active)
        {
            var mask=new AvatarMask();for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,active.Contains((AvatarMaskBodyPart)i));return mask;
        }
        public void Sample(float time){main.SetTime(time);hold.SetTime(.1);hands.SetTime(.1);graph.Evaluate(0);}
        public void Dispose(){graph.Destroy();UnityEngine.Object.DestroyImmediate(armsMask);UnityEngine.Object.DestroyImmediate(handsMask);}
    }
    sealed class ReloadSource
    {
        [Serializable] sealed class Frame
        {
            public float seconds;
            public Vector3 grip,forward,up,rightWrist,rightMiddle,rightIndex,rightLittle,leftWrist,leftMiddle;
        }
        [Serializable] sealed class Track
        {
            public float duration,sourceLength,sourceGripToMuzzle;
            public Frame[] frames;
        }
        readonly Track track;
        public ReloadSource()
        {
            track=JsonUtility.FromJson<Track>(File.ReadAllText(Root+"/Motions/LagunaReloadTrajectory.json"));
            if(track.frames.Length<2||track.sourceLength<=0)throw new Exception("Invalid authored weapon trajectory");
        }
        static Quaternion HandFrame(Vector3 wrist,Vector3 middle,Vector3 index,Vector3 little)
        {
            var forward=(middle-wrist).normalized;
            return Quaternion.LookRotation(forward,Vector3.Cross(index-little,forward).normalized);
        }
        public void Sample(float time,Animator target,Transform gun)
        {
            float index=Mathf.Clamp01(time/track.duration)*(track.frames.Length-1);
            int lower=Mathf.FloorToInt(index),upper=Mathf.Min(lower+1,track.frames.Length-1);float alpha=index-lower;
            var a=track.frames[lower];var b=track.frames[upper];
            Vector3 Mix(Vector3 x,Vector3 y)=>Vector3.Lerp(x,y,alpha);
            var sourceWrist=Mix(a.rightWrist,b.rightWrist);var sourceMiddle=Mix(a.rightMiddle,b.rightMiddle);
            var sourceFrame=HandFrame(sourceWrist,sourceMiddle,Mix(a.rightIndex,b.rightIndex),Mix(a.rightLittle,b.rightLittle));
            var sourceOrientation=Quaternion.Slerp(Quaternion.LookRotation(a.forward,a.up),Quaternion.LookRotation(b.forward,b.up),alpha);
            var targetHand=target.GetBoneTransform(HumanBodyBones.RightHand);
            var targetMiddle=target.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var targetFrame=HandFrame(targetHand.position,targetMiddle.position,target.GetBoneTransform(HumanBodyBones.RightIndexProximal).position,target.GetBoneTransform(HumanBodyBones.RightLittleProximal).position);
            float handRatio=Vector3.Distance(targetHand.position,targetMiddle.position)/Vector3.Distance(sourceWrist,sourceMiddle);
            var sourceGrip=Mix(a.grip,b.grip);
            gun.rotation=targetFrame*Quaternion.Inverse(sourceFrame)*sourceOrientation;
            Vector3 reloadGrip=targetHand.position+targetFrame*(Quaternion.Inverse(sourceFrame)*(sourceGrip-sourceWrist))*handRatio;
            Vector3 sourceLeftPalm=Vector3.Lerp(Mix(a.leftWrist,b.leftWrist),Mix(a.leftMiddle,b.leftMiddle),.7f);
            Vector3 relativeLeftPalm=Quaternion.Inverse(sourceOrientation)*(sourceLeftPalm-sourceGrip);
            var bounds=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Baked/Musket.asset").bounds;
            float ratio=bounds.size.z/track.sourceLength;
            // Reload holds the stock farther forward than the firing trigger grip.
            float gripOffset=bounds.max.z-track.sourceGripToMuzzle*ratio;
            gun.position=reloadGrip-gun.forward*gripOffset;
            FitLeftPalm(target,reloadGrip+gun.rotation*(relativeLeftPalm*ratio));
        }
    }
    static AnimationClip Bake(string name,string input,bool carry,bool loop)
    {
        var instance=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(British));
        var source=Clip(input);int steps=Mathf.RoundToInt(source.length*30);
        var animator=instance.GetComponent<Animator>();
        bool aimed=input.Contains("Rifle_Aim");
        var weapon=new GameObject("Authored musket attachment").transform;weapon.SetParent(animator.GetBoneTransform(HumanBodyBones.RightHand),false);weapon.localPosition=aimed?aimedWeaponPosition:weaponLocalPosition;weapon.localRotation=aimed?aimedWeaponRotation:weaponLocalRotation;
        var transforms=instance.GetComponentsInChildren<Transform>(true).Where(t=>t!=instance.transform).ToArray();
        var curves=transforms.Select(t=>Enumerable.Range(0,7).Select(_=>new AnimationCurve()).ToArray()).ToArray();
        bool historicalReload=input.StartsWith("Laguna");var reloadSource=historicalReload?new ReloadSource():null;
        var groundMesh=GroundContacts?new Mesh():null;
        using(var graph=new Layered(animator,source,carry,!historicalReload))
        for(int frame=0;frame<=steps;frame++)
        {
            float time=Mathf.Min(frame/30f,source.length);graph.Sample(time);
            if(aimed&&ShoulderContact)FitShoulderContact(animator,weapon);
            else if(carry||aimed)FitLeftSupport(animator,weapon);
            reloadSource?.Sample(time,animator,weapon);
            if(GroundContacts)FitGround(instance,animator,groundMesh,name=="Death");
            for(int j=0;j<transforms.Length;j++)
            {
                var p=transforms[j].localPosition;var q=transforms[j].localRotation;
                var values=new[]{p.x,p.y,p.z,q.x,q.y,q.z,q.w};for(int k=0;k<7;k++)curves[j][k].AddKey(time,values[k]);
            }
        }
        if(groundMesh!=null)UnityEngine.Object.DestroyImmediate(groundMesh);
        var clip=new AnimationClip{name=name,frameRate=30,wrapMode=loop?WrapMode.Loop:WrapMode.Once};
        var properties=new[]{"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
        for(int j=0;j<transforms.Length;j++)for(int k=0;k<7;k++)
        {
            var curve=curves[j][k];var keys=curve.keys;
            if(keys.Max(key=>key.value)-keys.Min(key=>key.value)<.000001f)curve=new AnimationCurve(new Keyframe(0,keys[0].value),new Keyframe(source.length,keys[0].value));
            for(int key=0;key<curve.length;key++){AnimationUtility.SetKeyLeftTangentMode(curve,key,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,key,AnimationUtility.TangentMode.Linear);}
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(transforms[j],instance.transform),typeof(Transform),properties[k]),curve);
        }
        clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);
        string path=Root+"/Baked/"+name+".anim";AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(clip,path);UnityEngine.Object.DestroyImmediate(instance);return clip;
    }
    static Vector3 PrincipalAxis(Vector3[] points)
    {
        Vector3 mean=points.Aggregate(Vector3.zero,(a,p)=>a+p)/points.Length;var axis=new Vector3(.31f,.53f,.79f);
        for(int i=0;i<24;i++){Vector3 sum=Vector3.zero;foreach(var p in points){var d=p-mean;sum+=d*Vector3.Dot(d,axis);}axis=sum.normalized;}
        float min=points.Min(p=>Vector3.Dot(p-mean,axis)),max=points.Max(p=>Vector3.Dot(p-mean,axis));
        Func<bool,float> radius=positive=>points.Where(p=>positive?Vector3.Dot(p-mean,axis)>max-.08f:Vector3.Dot(p-mean,axis)<min+.08f).Average(p=>Vector3.ProjectOnPlane(p-mean,axis).sqrMagnitude);
        return radius(true)<radius(false)?axis:-axis;
    }
    static Vector3 Palm(Animator animator,bool right)
    {
        var wrist=animator.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
        var middle=animator.GetBoneTransform(right?HumanBodyBones.RightMiddleProximal:HumanBodyBones.LeftMiddleProximal);
        return Vector3.Lerp(wrist.position,middle.position,.7f);
    }
    static void FitLeftSupport(Animator animator,Transform weapon)
    {FitLeftPalm(animator,weapon.TransformPoint(new Vector3(0,0,.28f)));}
    static void FitLeftPalm(Animator animator,Vector3 palmGoal)
    {FitPalm(animator,palmGoal,false);}
    static void FitPalm(Animator animator,Vector3 palmGoal,bool right)
    {
        var upper=animator.GetBoneTransform(right?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);var lower=animator.GetBoneTransform(right?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);var hand=animator.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
        Quaternion handRotation=hand.rotation;Vector3 palmOffset=Palm(animator,right)-hand.position;
        Vector3 goal=palmGoal-palmOffset;
        Vector3 start=upper.position,elbow=lower.position,wrist=hand.position;
        float a=Vector3.Distance(start,elbow),b=Vector3.Distance(elbow,wrist),distance=Mathf.Clamp(Vector3.Distance(start,goal),Mathf.Abs(a-b)+.0001f,a+b-.0001f);
        Vector3 direction=(goal-start).normalized,bend=Vector3.ProjectOnPlane(elbow-start,direction).normalized;
        if(bend.sqrMagnitude<.5f)bend=Vector3.ProjectOnPlane(-Vector3.up,direction).normalized;
        float along=(a*a+distance*distance-b*b)/(2*distance);
        Vector3 desiredElbow=start+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        upper.rotation=Quaternion.FromToRotation(elbow-start,desiredElbow-start)*upper.rotation;
        lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,start+direction*distance-lower.position)*lower.rotation;
        hand.rotation=handRotation;
    }
    static void FitShoulderContact(Animator animator,Transform weapon)
    {
        Vector3 shoulder=animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
        Vector3 authoredRecoil=Palm(animator,true)-shoulder-aimedHandFromShoulder;
        Vector3 pocket=shoulder+Vector3.forward*.035f-Vector3.up*.025f;
        Vector3 grip=pocket-weapon.rotation*buttContact+authoredRecoil;
        FitPalm(animator,grip,true);
        FitLeftPalm(animator,weapon.TransformPoint(new Vector3(0,0,.20f)));
    }
    static void FitGround(GameObject instance,Animator animator,Mesh scratch,bool falling)
    {
        // Keep the authored relative joint pose. Only correct the vertical placement
        // of the skeleton against the ground; during a fall, use the whole body.
        float lowest=float.PositiveInfinity;
        foreach(var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if(skin.name=="Musket"||(!falling&&skin.name!="Shoes"))continue;
            skin.BakeMesh(scratch);
            foreach(var point in scratch.vertices)lowest=Mathf.Min(lowest,skin.transform.TransformPoint(point).y);
        }
        if(!float.IsFinite(lowest))throw new Exception("No contact geometry for "+instance.name);
        animator.GetBoneTransform(HumanBodyBones.Hips).position+=Vector3.up*(.003f-lowest);
    }
    public static void Run()
    {
        Directory.CreateDirectory(Root+"/Baked");AssetDatabase.Refresh();
        var instance=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(British));
        var animator=instance.GetComponent<Animator>();animator.Rebind();
        var skin=instance.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name=="Musket");var mesh=new Mesh();skin.BakeMesh(mesh);
        var vertices=mesh.vertices.Select(p=>skin.transform.TransformPoint(p)).ToArray();var axis=PrincipalAxis(vertices);
        var up=Vector3.ProjectOnPlane(Vector3.up,axis).normalized;var side=Vector3.Cross(up,axis).normalized;up=Vector3.Cross(axis,side).normalized;
        Vector3 mean=vertices.Aggregate(Vector3.zero,(a,p)=>a+p)/vertices.Length;
        float minimum=vertices.Min(p=>Vector3.Dot(p-mean,axis));
        // The source bind grip is a carry grip, about 26 cm ahead of the trigger.
        // The author's actual stock/trigger inspection locates the firing grip 28.5 cm from the butt.
        Vector3 grip=mean+axis*(minimum+.285f);
        Func<Vector3,Vector3> local=p=>new Vector3(Vector3.Dot(p,side),Vector3.Dot(p,up),Vector3.Dot(p,axis));
        mesh.vertices=vertices.Select(p=>local(p-grip)).ToArray();mesh.normals=mesh.normals.Select(n=>local(skin.transform.TransformDirection(n)).normalized).ToArray();
        if(mesh.tangents.Length>0)mesh.tangents=mesh.tangents.Select(t=>{var v=local(skin.transform.TransformDirection(new Vector3(t.x,t.y,t.z))).normalized;return new Vector4(v.x,v.y,v.z,t.w);}).ToArray();
        mesh.boneWeights=Array.Empty<BoneWeight>();mesh.bindposes=Array.Empty<Matrix4x4>();mesh.RecalculateBounds();mesh.name="Original musket with trigger grip origin";
        var buttVertices=mesh.vertices.Where(p=>p.z<mesh.bounds.min.z+.015f).ToArray();
        buttContact=buttVertices.Aggregate(Vector3.zero,(sum,p)=>sum+p)/buttVertices.Length;
        AssetDatabase.DeleteAsset(Root+"/Baked/Musket.asset");AssetDatabase.CreateAsset(mesh,Root+"/Baked/Musket.asset");
        using(var reference=new Layered(animator,Clip("HumanM@Rifle_Aim01"),false))reference.Sample(Clip("HumanM@Rifle_Aim01").length*.5f);
        var rightHand=animator.GetBoneTransform(HumanBodyBones.RightHand);Vector3 rightPalm=Palm(animator,true),leftPalm=Palm(animator,false);
        var weapon=new GameObject("Authored musket attachment");weapon.transform.position=rightPalm;weapon.transform.rotation=Quaternion.LookRotation(Vector3.forward,Vector3.up);weapon.transform.SetParent(rightHand,true);
        weaponLocalPosition=weapon.transform.localPosition;weaponLocalRotation=weapon.transform.localRotation;
        using(var reference=new Layered(animator,Clip("HumanM@"+AimFamily+"_Aim01"),false))reference.Sample(Clip("HumanM@"+AimFamily+"_Aim01").length*.5f);
        aimedWeaponPosition=rightHand.InverseTransformPoint(Palm(animator,true));aimedWeaponRotation=Quaternion.Inverse(rightHand.rotation);
        aimedHandFromShoulder=Palm(animator,true)-animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
        weapon.AddComponent<MeshFilter>().sharedMesh=mesh;weapon.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;skin.enabled=false;
        var muzzle=new GameObject("Muzzle").transform;muzzle.SetParent(weapon.transform,false);muzzle.localPosition=new Vector3(0,0,vertices.Max(p=>Vector3.Dot(p-grip,axis)));
        var support=new GameObject("ForeEnd").transform;support.SetParent(weapon.transform,false);support.localPosition=new Vector3(0,0,.28f);
        string muzzlePath=AnimationUtility.CalculateTransformPath(muzzle,instance.transform);
        animator.avatar=null;animator.runtimeAnimatorController=null;
        string prefabPath=Root+"/Baked/BritishArmed.prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(instance,prefabPath);UnityEngine.Object.DestroyImmediate(instance);
        var idle=Bake("ArmedIdle","HumanM@Idle01",true,true);var walk=Bake("ArmedWalk","HumanM@Walk01_Forward",true,true);
        var aim=Bake("Aim","HumanM@"+AimFamily+"_Aim01",false,true);var fire=Bake("Fire","HumanM@"+AimFamily+"_Aim01_Shoot01",false,false);
        var reload=Bake("HistoricalReload","LagunaMusketReload-original-rig",false,false);var death=Bake("Death","HumanM@Death01",false,false);
        var asset=ScriptableObject.CreateInstance<SkinnedUnitAsset>();asset.name="British authored combat study";asset.prefab=prefab;asset.blendSeconds=.18f;asset.muzzlePath=muzzlePath;
        asset.motions=new[]{
            new SkinnedUnitAsset.Motion{state=UnitPoseState.Idle,clip=idle},new SkinnedUnitAsset.Motion{state=UnitPoseState.Move,clip=walk},
            new SkinnedUnitAsset.Motion{state=UnitPoseState.PreparingAttack,clip=aim},new SkinnedUnitAsset.Motion{state=UnitPoseState.Fire,clip=fire,sampling=SkinnedUnitAsset.Sampling.ActionPhase},
            new SkinnedUnitAsset.Motion{state=UnitPoseState.Reloading,clip=reload,sampling=SkinnedUnitAsset.Sampling.ActionPhase},new SkinnedUnitAsset.Motion{state=UnitPoseState.Death,clip=death,sampling=SkinnedUnitAsset.Sampling.ActionPhase}};
        AssetDatabase.DeleteAsset(Root+"/Baked/BritishArmed.asset");AssetDatabase.CreateAsset(asset,Root+"/Baked/BritishArmed.asset");AssetDatabase.SaveAssets();
        RenderSamples(asset);
        Debug.Log("BAKE_COMBAT136_PASS");
    }
    static void RenderSamples(SkinnedUnitAsset asset)
    {
        string output=Environment.GetEnvironmentVariable("FRONTIER_COMBAT_OUTPUT");Directory.CreateDirectory(output);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        asset=AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(Root+"/Baked/BritishArmed.asset");
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.42f,.46f,.52f);RenderSettings.ambientEquatorColor=new Color(.27f,.29f,.31f);RenderSettings.ambientGroundColor=new Color(.15f,.14f,.12f);
        var sun=new GameObject("Review light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.color=new Color(1,.94f,.85f);sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(45,145,0);
        var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);plane.transform.localScale=Vector3.one*4;plane.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Review135/Materials/Floor.mat");
        var camera=new GameObject("Camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.6f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.11f,.13f,.14f);camera.transform.position=new Vector3(2.7f,2.1f,6);camera.transform.LookAt(new Vector3(0,1,0));var rt=new RenderTexture(768,768,24);camera.targetTexture=rt;
        foreach(var motion in asset.motions)foreach(float phase in new[]{.15f,.32f,.36f,.5f,.85f})
        {
            var root=new GameObject("Review unit");var playback=asset.Create(root.transform);playback.ResetPlayback(0,0);
            playback.Apply(new AnimationPose{state=motion.state,actionPhase=phase,death=phase},phase*motion.clip.length);
            camera.Render();RenderTexture.active=rt;var pixels=new Texture2D(768,768,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,768,768),0,0);pixels.Apply();
            File.WriteAllBytes(Path.Combine(output,motion.state+"-"+Mathf.RoundToInt(phase*100)+".png"),pixels.EncodeToPNG());UnityEngine.Object.DestroyImmediate(pixels);playback.SendMessage("OnDestroy",SendMessageOptions.DontRequireReceiver);UnityEngine.Object.DestroyImmediate(root);
        }
        RenderTexture.active=null;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);
    }
}
