using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Frontier;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

// Adapt the authored Laguna forward stroke to a fixed two-handed long gun.
// Recovery reverses that body motion; it is explicitly not an upstream recovery clip.
public static class BakeMusketMelee138
{
    const string Root="Assets/Review138";
    const string Source=Root+"/Motions/LagunaForwardStroke.fbx";
    const string British="Assets/Review135/British/British_A_LOD0_18k.fbx";
    const float HandSpacing=.28f;
    [Serializable] sealed class Contact { public string clip;public float phase,leftError,rightError,sole;public Vector3 muzzle; }
    [Serializable] sealed class Report
    {
        public string source="human_male_cast_two_handed_melee_4, original frames 1-10 at 24 fps";
        public string adaptation="Authored torso/legs and forward hand midpoint; fixed musket grip with arm contact fitting; reversed source segment for recovery.";
        public List<Contact> samples=new List<Contact>();
    }
    static readonly Report report=new Report();
    public static void Run()
    {
        LagunaImport136.Import(Source);
        var asset=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>("Assets/Review136/Baked/BritishArmed.asset"));
        asset.name="British ranged and melee study";asset.blendSeconds=.08f;
        foreach(var motion in asset.motions)
            if(motion.state==UnitPoseState.PreparingAttack||motion.state==UnitPoseState.Fire||motion.state==UnitPoseState.Reloading)
                motion.variant=SkinnedUnitAsset.Variant.Ranged;
        var prepare=Bake("MeleePrepare",.35f,p=>Mathf.Lerp(0,.36f,p));
        // End before the source's deep final bow: keep a short, recoverable long-gun thrust.
        var strike=Bake("MeleeStrike",.22f,p=>Mathf.Lerp(.36f,.92f,Mathf.Min(1,p/.65f)));
        var recover=Bake("MeleeRecover",.45f,p=>Mathf.Lerp(.92f,.36f,Mathf.SmoothStep(0,1,p)));
        asset.motions=asset.motions.Concat(new[]{
            new SkinnedUnitAsset.Motion{state=UnitPoseState.PreparingAttack,variant=SkinnedUnitAsset.Variant.Melee,clip=prepare,sampling=SkinnedUnitAsset.Sampling.ActionPhase},
            new SkinnedUnitAsset.Motion{state=UnitPoseState.Fire,variant=SkinnedUnitAsset.Variant.Melee,clip=strike,sampling=SkinnedUnitAsset.Sampling.ActionPhase},
            new SkinnedUnitAsset.Motion{state=UnitPoseState.Reloading,variant=SkinnedUnitAsset.Variant.Melee,clip=recover,sampling=SkinnedUnitAsset.Sampling.Once}
        }).ToArray();
        if(!asset.IsUsable(out string reason))throw new Exception(reason);
        string path=Root+"/Baked/BritishComplete.asset";AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(asset,path);AssetDatabase.SaveAssets();
        string output=Environment.GetEnvironmentVariable("FRONTIER_MELEE_OUTPUT");Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output,"bake-contact.json"),JsonUtility.ToJson(report,true));
        Render(asset,output);
        Debug.Log("BAKE_MUSKET138_PASS maxLeft="+report.samples.Max(s=>s.leftError)+" maxRight="+report.samples.Max(s=>s.rightError));
    }
    static AnimationClip Bake(string name,float duration,Func<float,float> sourcePhase)
    {
        var instance=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(British));
        var animator=instance.GetComponent<Animator>();animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.Rebind();
        var gun=new GameObject("Authored musket attachment").transform;gun.SetParent(animator.GetBoneTransform(HumanBodyBones.RightHand),false);
        var originalGun=instance.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name=="Musket");originalGun.enabled=false;
        var gunMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Review136/Baked/Musket.asset");
        gun.gameObject.AddComponent<MeshFilter>().sharedMesh=gunMesh;gun.gameObject.AddComponent<MeshRenderer>().sharedMaterials=originalGun.sharedMaterials;
        var transforms=instance.GetComponentsInChildren<Transform>(true).Where(t=>t!=instance.transform).ToArray();
        var curves=transforms.Select(t=>Enumerable.Range(0,7).Select(_=>new AnimationCurve()).ToArray()).ToArray();
        var source=AssetDatabase.LoadAllAssetsAtPath(Source).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        var graph=PlayableGraph.Create("Laguna melee adaptation");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var motion=AnimationClipPlayable.Create(graph,source);motion.SetSpeed(0);motion.SetApplyFootIK(false);
        AnimationPlayableOutput.Create(graph,"British body",animator).SetSourcePlayable(motion);graph.Play();
        var mesh=new Mesh();int steps=Mathf.CeilToInt(duration*60);
        for(int frame=0;frame<=steps;frame++)
        {
            float phase=frame/(float)steps,time=duration*phase;
            motion.SetTime(source.length*sourcePhase(phase));graph.Evaluate(0);
            Vector3 midpoint=(Palm(animator,true)+Palm(animator,false))*.5f;
            Vector3 rightGoal=midpoint-Vector3.forward*(HandSpacing*.5f);
            // Project the rigid grip pair into both arms' reachable spheres before IK.
            // This preserves the authored body and forward stroke without stretching a wrist.
            for(int pass=0;pass<8;pass++)
            {
                rightGoal=ReachablePalm(animator,rightGoal,true);
                rightGoal=ReachablePalm(animator,rightGoal+Vector3.forward*HandSpacing,false)-Vector3.forward*HandSpacing;
            }
            FitPalm(animator,rightGoal,true);
            gun.position=Palm(animator,true);gun.rotation=Quaternion.identity;
            Vector3 leftGoal=gun.TransformPoint(Vector3.forward*HandSpacing);
            FitPalm(animator,leftGoal,false);
            var shoes=instance.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name=="Shoes");shoes.BakeMesh(mesh);
            float lowest=mesh.vertices.Min(p=>shoes.transform.TransformPoint(p).y);
            animator.GetBoneTransform(HumanBodyBones.Hips).position+=Vector3.up*(.003f-lowest);
            report.samples.Add(new Contact{clip=name,phase=phase,leftError=Vector3.Distance(Palm(animator,false),gun.TransformPoint(Vector3.forward*HandSpacing)),rightError=Vector3.Distance(Palm(animator,true),gun.position),sole=.003f,muzzle=gun.TransformPoint(new Vector3(0,0,gunMesh.bounds.max.z))});
            for(int j=0;j<transforms.Length;j++)
            {
                var p=transforms[j].localPosition;var q=transforms[j].localRotation;
                var values=new[]{p.x,p.y,p.z,q.x,q.y,q.z,q.w};for(int k=0;k<7;k++)curves[j][k].AddKey(time,values[k]);
            }
        }
        graph.Destroy();UnityEngine.Object.DestroyImmediate(mesh);
        var clip=new AnimationClip{name=name,frameRate=60,wrapMode=WrapMode.Once};
        var properties=new[]{"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
        for(int j=0;j<transforms.Length;j++)for(int k=0;k<7;k++)
        {
            var curve=curves[j][k];var keys=curve.keys;
            if(keys.Max(key=>key.value)-keys.Min(key=>key.value)<.000001f)curve=new AnimationCurve(new Keyframe(0,keys[0].value),new Keyframe(duration,keys[0].value));
            for(int key=0;key<curve.length;key++){AnimationUtility.SetKeyLeftTangentMode(curve,key,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,key,AnimationUtility.TangentMode.Linear);}
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(transforms[j],instance.transform),typeof(Transform),properties[k]),curve);
        }
        clip.EnsureQuaternionContinuity();string path=Root+"/Baked/"+name+".anim";AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(clip,path);UnityEngine.Object.DestroyImmediate(instance);return clip;
    }
    static Vector3 Palm(Animator animator,bool right)
    {return Vector3.Lerp(animator.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand).position,animator.GetBoneTransform(right?HumanBodyBones.RightMiddleProximal:HumanBodyBones.LeftMiddleProximal).position,.7f);}
    static Vector3 ReachablePalm(Animator animator,Vector3 goal,bool right)
    {
        var upper=animator.GetBoneTransform(right?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);var lower=animator.GetBoneTransform(right?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);var hand=animator.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
        var center=upper.position+Palm(animator,right)-hand.position;
        float radius=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position)-.003f;
        return center+Vector3.ClampMagnitude(goal-center,radius);
    }
    static void FitPalm(Animator animator,Vector3 palmGoal,bool right)
    {
        var upper=animator.GetBoneTransform(right?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);var lower=animator.GetBoneTransform(right?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);var hand=animator.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
        Quaternion handRotation=hand.rotation;Vector3 goal=palmGoal-(Palm(animator,right)-hand.position);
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
    static void Render(SkinnedUnitAsset asset,string output)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        asset=AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(Root+"/Baked/BritishComplete.asset");
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.42f,.46f,.52f);RenderSettings.ambientEquatorColor=new Color(.27f,.29f,.31f);RenderSettings.ambientGroundColor=new Color(.15f,.14f,.12f);
        var sun=new GameObject("Review light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.color=new Color(1,.94f,.85f);sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(45,145,0);
        var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);plane.transform.localScale=Vector3.one*4;plane.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Review135/Materials/Floor.mat");
        var camera=new GameObject("Camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.6f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.11f,.13f,.14f);
        var rt=new RenderTexture(768,768,24);camera.targetTexture=rt;
        foreach(var motion in asset.motions.Where(m=>m.variant==SkinnedUnitAsset.Variant.Melee))foreach(float phase in new[]{0f,.5f,1f})foreach(bool side in new[]{false,true})
        {
            camera.transform.position=side?new Vector3(6,1.8f,0):new Vector3(2.7f,2.1f,6);camera.transform.LookAt(new Vector3(0,1,.55f));
            var root=new GameObject("Review unit");var actor=asset.Create(root.transform);actor.ResetPlayback(0,0);
            var pose=new AnimationPose{state=motion.state,actionPhase=phase,melee=true};actor.Apply(pose,0);
            if(motion.sampling==SkinnedUnitAsset.Sampling.Once)actor.Apply(pose,phase*motion.clip.length);
            camera.Render();RenderTexture.active=rt;var pixels=new Texture2D(768,768,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,768,768),0,0);pixels.Apply();
            File.WriteAllBytes(Path.Combine(output,motion.state+"-"+Mathf.RoundToInt(phase*100)+(side?"-side":"-front")+".png"),pixels.EncodeToPNG());UnityEngine.Object.DestroyImmediate(pixels);actor.SendMessage("OnDestroy",SendMessageOptions.DontRequireReceiver);UnityEngine.Object.DestroyImmediate(root);
        }
        RenderTexture.active=null;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);
    }
}
