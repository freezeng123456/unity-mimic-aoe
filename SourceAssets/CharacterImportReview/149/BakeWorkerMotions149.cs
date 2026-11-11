#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Review-only authored-motion conversion. Run in the warm import project after
// ImportWorkerMotion149. Sources and the installed game are never modified.
public static class BakeWorkerMotions149
{
    const string Target = "Assets/Review135/British/British_A_LOD0_18k.fbx";
    const string FinalCharacter = "Assets/Review149/Coureur149.prefab";
    const string Inputs = "Assets/Review149/Motions/";
    const string Output = "Assets/Review149/WorkerBaked/";
    const string FingerSource = "Assets/Review136/Motions/Human@ObjectGripHands01.fbx";
    const float Fps = 30f, GroundY = .003f;

    [Serializable] public sealed class Bone { public string name, path; public float[] world; }
    [Serializable] public sealed class Frame { public string state, variant, clip; public float phase, sourceSeconds; public Bone[] bones; }
    [Serializable] public sealed class Poses { public string source; public Bone[] rest; public List<Frame> frames = new List<Frame>(); }
    [Serializable] public sealed class Result
    {
        public string name, asset, source, sourceSha256, sourceClip, state, variant, adaptation;
        public float sourceLength, sourceStart, sourceEnd, duration, frameRate, blendSeconds;
        public bool loop, rawSourceUntouched, genericClip;
        public int samples, skinBones, transformBindings;
        public Vector3 constantWorldXZRemoved;
        public float groundCorrectionMin, groundCorrectionMax, seamPositionMax, seamRotationDegreesMax;
        public string footConstraint;
        public int finalShoeVertexCount;
        public float footConstraintMaxDegrees, footConstraintMaxAnkleDisplacement, readbackSoleMinimum, readbackSoleMaximum, sampledWorldMotionMax;
    }
    [Serializable] public sealed class Report
    {
        public string status, target, finalCharacter, finalCharacterSha256, referencePose, fingerSource, fingerSourceSha256, poseOutput;
        public bool finalCharacterUnchanged;
        public string grounding = "Final Coureur prefab foot-weighted vertices in lowest 0.20 m of source-reference pose; BakeMesh minimum to 0.003 m each sample; whole-cycle mean foot-bone XZ removed once";
        public string footConstraint = "Basket only: source foot yaw preserved, shoe sole made horizontal by foot rotations; ankle positions and authored hips/upper/lower-leg rotations retained";
        public string poseReadback = "Evaluate actual saved position/quaternion curves directly onto transforms after removing source Animator; no Generic-on-Humanoid SampleAnimation";
        public string fingerLayer = "Kevin Iglesias ObjectGripHands01 at 0.1 s, LeftFingers and RightFingers only";
        public string body = "Full source Humanoid retarget; no procedural body motion, arm IK, or tool curves";
        public List<Result> clips = new List<Result>();
    }
    sealed class Spec
    {
        public string name, file, state, variant, note;
        public float first, last, anchorFirst, anchorLast, blend;
        public bool loop;
        public Spec(string n, string f, string s, string v, float a, float b, bool l, float blendSeconds, string explanation,
            float anchorA = -1, float anchorB = -1)
        { name=n; file=f; state=s; variant=v; first=a; last=b; loop=l; blend=blendSeconds; note=explanation;
          anchorFirst=anchorA<0?a:anchorA; anchorLast=anchorB<0?b:anchorB; }
    }
    sealed class Pose
    {
        public float time;
        public Vector3[] position;
        public Quaternion[] rotation;
    }
    sealed class SourceGraph : IDisposable
    {
        readonly PlayableGraph graph;
        readonly AnimationClipPlayable main, fingers;
        readonly AvatarMask mask;
        public SourceGraph(Animator animator, AnimationClip source, AnimationClip grip)
        {
            animator.runtimeAnimatorController=null; animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate; animator.enabled=true; animator.Rebind();
            graph=PlayableGraph.Create("Worker149 authored body and fingers");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var mixer=AnimationLayerMixerPlayable.Create(graph,2);
            main=AnimationClipPlayable.Create(graph,source); fingers=AnimationClipPlayable.Create(graph,grip);
            var clips=new[]{main,fingers};
            for(int i=0;i<clips.Length;i++)
            { clips[i].SetSpeed(0); clips[i].SetApplyFootIK(false); clips[i].SetApplyPlayableIK(false);
              graph.Connect(clips[i],0,mixer,i); mixer.SetInputWeight(i,1); }
            mask=new AvatarMask();
            for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,i==(int)AvatarMaskBodyPart.LeftFingers||i==(int)AvatarMaskBodyPart.RightFingers);
            mixer.SetLayerMaskFromAvatarMask(1,mask);
            AnimationPlayableOutput.Create(graph,"Shared 67 bone target",animator).SetSourcePlayable(mixer);
            graph.Play();
        }
        public void Sample(float seconds) { main.SetTime(seconds); fingers.SetTime(.1); graph.Evaluate(0); }
        public void Dispose() { if(graph.IsValid())graph.Destroy(); UnityEngine.Object.DestroyImmediate(mask); }
    }
    static Spec[] Specs() => new[]
    {
        new Spec("GatherAxe","80_71-source149.fbx","Gather","Axe",642f/60f,748f/60f,true,.10f,
            "CMU 80_71 chopping wood, AMC frames 643-749; final 0.10 s blended to first pose"),
        new Spec("GatherPick","80_05-source149.fbx","Gather","Pick",554f/60f,722f/60f,true,.12f,
            "CMU 80_05 digging a hole, AMC frames 555-723, adapted for pick work; not original pickaxe capture"),
        new Spec("GatherBasket","LagunaGather149.fbx","Gather","Basket",0,.75f,true,0,
            "Laguna human_male_gathering, original frames 1-19 at 24 fps; native source cycle with exact final closure"),
        new Spec("BuildHammer","80_07-source149.fbx","Build","Hammer",624f/60f,651f/60f,true,.05f,
            "CMU 80_07 hanging picture, early right-hand tapping cycle AMC frames 625-652"),
        new Spec("AxeMeleePrepare","80_71-source149.fbx","PreparingAttack","Melee",642f/60f,720f/60f,false,0,
            "Same chopping cycle: low hands to measured two-hand height peak, AMC 643-721",642f/60f,748f/60f),
        new Spec("AxeMeleeStrike","80_71-source149.fbx","Fire","Melee",720f/60f,740f/60f,false,0,
            "Same chopping cycle: high hands through fast downstroke, AMC 721-741; no captured tool contact event",642f/60f,748f/60f),
        new Spec("AxeMeleeRecover","80_71-source149.fbx","Reloading","Melee",740f/60f,748f/60f,false,0,
            "Same chopping cycle: decelerating low-hand recovery, AMC 741-749",642f/60f,748f/60f)
    };
    static string RequiredOutput(string name)
    {
        string value=Environment.GetEnvironmentVariable(name);
        if(string.IsNullOrWhiteSpace(value))throw new InvalidOperationException("Set "+name+" to an absolute JSON path");
        if(!Path.IsPathRooted(value))throw new InvalidOperationException(name+" must be absolute");
        return value;
    }
    static AnimationClip Clip(string path)
    {
        var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
        if(clips.Length!=1||!clips[0].humanMotion)throw new InvalidOperationException("Expected one humanoid source clip: "+path);
        return clips[0];
    }
    static string Sha(string path)
    { using(var algorithm=SHA256.Create())using(var file=File.OpenRead(path))return BitConverter.ToString(algorithm.ComputeHash(file)).Replace("-","").ToLowerInvariant(); }
    static float[] Times(float duration)
    {
        int steps=Mathf.CeilToInt(duration*Fps-.00001f);
        return Enumerable.Range(0,steps+1).Select(i=>Mathf.Min(i/Fps,duration)).ToArray();
    }
    static Pose Capture(Transform[] bones,float time) => new Pose{time=time,position=bones.Select(t=>t.localPosition).ToArray(),rotation=bones.Select(t=>t.localRotation).ToArray()};
    static void Apply(Transform[] bones,Pose pose)
    { for(int i=0;i<bones.Length;i++){bones[i].localPosition=pose.position[i];bones[i].localRotation=pose.rotation[i];} }
    static float[] Matrix(Matrix4x4 m)
    { var values=new float[16];for(int r=0;r<4;r++)for(int c=0;c<4;c++)values[r*4+c]=m[r,c];return values; }
    static Bone[] CaptureWorld(Transform[] bones,Transform root) => bones.Select(t=>new Bone{name=t.name,path=AnimationUtility.CalculateTransformPath(t,root),world=Matrix(t.localToWorldMatrix)}).ToArray();
    sealed class FinalSoles : IDisposable
    {
        sealed class Contact { public SkinnedMeshRenderer skin; public int[] indices; }
        readonly GameObject instance;
        readonly Transform[] targetTracks;
        readonly List<Contact> contacts = new List<Contact>();
        readonly Mesh scratch = new Mesh();
        public int VertexCount => contacts.Sum(c=>c.indices.Length);
        public FinalSoles(Transform sourceRoot,Transform[] sourceTracks,Pose rest)
        {
            instance=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(FinalCharacter));
            try
            {
                foreach(var animator in instance.GetComponentsInChildren<Animator>(true))UnityEngine.Object.DestroyImmediate(animator);
                targetTracks=sourceTracks.Select(t=>instance.transform.Find(AnimationUtility.CalculateTransformPath(t,sourceRoot))).ToArray();
                if(targetTracks.Any(t=>t==null))throw new InvalidOperationException("Final Coureur bone paths differ from the target skeleton");
                Apply(targetTracks,rest);
                for(int i=0;i<sourceTracks.Length;i++)
                    if(Vector3.Distance(sourceTracks[i].position,targetTracks[i].position)>.0001f)
                        throw new InvalidOperationException("Final Coureur reference bone coordinates differ: "+sourceTracks[i].name);
                var skins=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var points=new Dictionary<SkinnedMeshRenderer,Vector3[]>();
                foreach(var skin in skins)
                {
                    skin.BakeMesh(scratch,true);
                    if(scratch.vertexCount!=skin.sharedMesh.vertexCount)throw new InvalidOperationException("Final character vertex order changed");
                    points.Add(skin,scratch.vertices.Select(v=>skin.transform.TransformPoint(v)).ToArray());
                }
                float maximumRestY=points.Values.SelectMany(v=>v).Min(v=>v.y)+.20f;
                foreach(var skin in skins)
                {
                    var feet=new HashSet<int>(Enumerable.Range(0,skin.bones.Length).Where(i=>skin.bones[i].name=="foot_l"||skin.bones[i].name=="foot_r"));
                    if(feet.Count==0)continue;
                    var selected=new List<int>();
                    using(var counts=skin.sharedMesh.GetBonesPerVertex())
                    using(var weights=skin.sharedMesh.GetAllBoneWeights())
                    {
                        if(counts.Length!=points[skin].Length)throw new InvalidOperationException("Final character skin weight count changed");
                        int cursor=0;
                        for(int i=0;i<counts.Length;i++)
                        {
                            float weight=0;
                            for(int j=0;j<counts[i];j++){var influence=weights[cursor++];if(feet.Contains(influence.boneIndex))weight+=influence.weight;}
                            if(weight>=.5f&&points[skin][i].y<=maximumRestY)selected.Add(i);
                        }
                        if(cursor!=weights.Length)throw new InvalidOperationException("Final character skin weights are incomplete");
                    }
                    if(selected.Count>0)contacts.Add(new Contact{skin=skin,indices=selected.ToArray()});
                }
                if(VertexCount<100)throw new InvalidOperationException("Final character has too few measured shoe vertices");
            }
            catch {Dispose();throw;}
        }
        public float Minimum(Pose pose)
        {
            Apply(targetTracks,pose);float minimum=float.PositiveInfinity;
            foreach(var contact in contacts)
            {
                contact.skin.BakeMesh(scratch,true);var vertices=scratch.vertices;
                foreach(int index in contact.indices)minimum=Mathf.Min(minimum,contact.skin.transform.TransformPoint(vertices[index]).y);
            }
            if(float.IsNaN(minimum)||float.IsInfinity(minimum))throw new InvalidOperationException("No finite final shoe geometry");
            return minimum;
        }
        public float Fit(Transform[] sourceTracks,Transform hips)
        {
            float correction=GroundY-Minimum(Capture(sourceTracks,0));hips.position+=Vector3.up*correction;
            if(Mathf.Abs(Minimum(Capture(sourceTracks,0))-GroundY)>.0001f)
                throw new InvalidOperationException("Final shoe contact did not follow the shared pelvis translation");
            return correction;
        }
        public void Dispose(){UnityEngine.Object.DestroyImmediate(scratch);if(instance!=null)UnityEngine.Object.DestroyImmediate(instance);}
    }
    sealed class HorizontalBasketFeet
    {
        readonly Transform[] feet;
        readonly Quaternion[] referenceRotation;
        public float MaxRotation,MaxAnkleDisplacement;
        public HorizontalBasketFeet(Transform left,Transform right)
        {feet=new[]{left,right};referenceRotation=feet.Select(t=>t.rotation).ToArray();}
        public void Fit()
        {
            for(int i=0;i<feet.Length;i++)
            {
                var foot=feet[i];var ankle=foot.position;var original=foot.rotation;
                // The authored soft shoes are flat and face +Z in the measured
                // reference pose. Retain the captured heading around world Y.
                var forward=original*(Quaternion.Inverse(referenceRotation[i])*Vector3.forward);
                var heading=Vector3.ProjectOnPlane(forward,Vector3.up);
                if(heading.sqrMagnitude<.000001f)heading=Vector3.forward;
                float yaw=Mathf.Atan2(heading.x,heading.z)*Mathf.Rad2Deg;
                foot.rotation=Quaternion.AngleAxis(yaw,Vector3.up)*referenceRotation[i];
                MaxRotation=Mathf.Max(MaxRotation,Quaternion.Angle(original,foot.rotation));
                MaxAnkleDisplacement=Mathf.Max(MaxAnkleDisplacement,Vector3.Distance(ankle,foot.position));
            }
        }
    }
    sealed class SavedCurves
    {
        readonly Transform[] tracks;
        readonly AnimationCurve[][] curves;
        public SavedCurves(AnimationClip clip,Transform[] bones,Transform root)
        {
            tracks=bones;
            string[] properties={"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
            curves=bones.Select(t=>properties.Select(property=>AnimationUtility.GetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(t,root),typeof(Transform),property))).ToArray()).ToArray();
            if(curves.Any(c=>c.Any(x=>x==null)))throw new InvalidOperationException("Saved worker clip lacks a transform curve");
        }
        public void Sample(float time)
        {
            for(int i=0;i<tracks.Length;i++)
            {
                var c=curves[i];tracks[i].localPosition=new Vector3(c[0].Evaluate(time),c[1].Evaluate(time),c[2].Evaluate(time));
                var q=new Quaternion(c[3].Evaluate(time),c[4].Evaluate(time),c[5].Evaluate(time),c[6].Evaluate(time));
                if(q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w<.000001f)throw new InvalidOperationException("Saved worker quaternion is degenerate");
                tracks[i].localRotation=q.normalized;
            }
        }
    }
    static Transform[] Tracks(GameObject instance,Transform[] skinBones,Poses reference)
    {
        var found=skinBones.Select(t=>AnimationUtility.CalculateTransformPath(t,instance.transform)).ToArray();
        if(skinBones.Length!=67||found.Distinct().Count()!=67)throw new InvalidOperationException("Expected exactly 67 unique target skin bones");
        if(reference.rest==null||!new HashSet<string>(reference.rest.Select(b=>b.path)).SetEquals(found))
            throw new InvalidOperationException("Target hierarchy differs from measured reference pose");
        var set=new HashSet<Transform>(skinBones);
        foreach(var bone in skinBones)
            for(var p=bone.parent;p!=null&&p!=instance.transform;p=p.parent)set.Add(p);
        // Only skin-bone ancestors may add a track. Mesh objects and donors never enter.
        var result=set.OrderBy(t=>AnimationUtility.CalculateTransformPath(t,instance.transform).Count(c=>c=='/'))
            .ThenBy(t=>AnimationUtility.CalculateTransformPath(t,instance.transform),StringComparer.Ordinal).ToArray();
        if(result.Length!=68||result.Any(t=>t.GetComponent<Renderer>()!=null))
            throw new InvalidOperationException("Expected 67 bones and their single root ancestor");
        return result;
    }
    static AnimationClip SaveClip(Spec spec,Transform[] tracks,Transform root,List<Pose> poses)
    {
        var clip=new AnimationClip{name=spec.name,frameRate=Fps,wrapMode=spec.loop?WrapMode.Loop:WrapMode.Once};
        string[] properties={"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
        for(int j=0;j<tracks.Length;j++)for(int k=0;k<7;k++)
        {
            var keys=poses.Select(p=>new Keyframe(p.time,k<3?p.position[j][k]:p.rotation[j][k-3])).ToArray();
            // Constant translations retain exactly their actual values, including zero.
            if(keys.All(key=>key.value==keys[0].value))keys=new[]{keys[0],keys[keys.Length-1]};
            var curve=new AnimationCurve(keys);
            for(int i=0;i<curve.length;i++)
            {AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.Linear);}
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(tracks[j],root),typeof(Transform),properties[k]),curve);
        }
        clip.EnsureQuaternionContinuity();
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=spec.loop;settings.loopBlend=false;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        string path=Output+spec.name+".anim";
        var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(existing==null){AssetDatabase.CreateAsset(clip,path);return clip;}
        EditorUtility.CopySerialized(clip,existing);EditorUtility.SetDirty(existing);UnityEngine.Object.DestroyImmediate(clip);return existing;
    }
    static Result Bake(Spec spec,Poses reference,Poses exported,AnimationClip fingers)
    {
        string path=Inputs+spec.file, sourceHash=Sha(path);var source=Clip(path);
        if(spec.first<0||spec.last>source.length+.0001f||spec.last<=spec.first)throw new InvalidOperationException("Invalid trim for "+spec.name);
        var instance=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Target));
        FinalSoles soles=null;
        try
        {
            var animator=instance.GetComponent<Animator>();animator.enabled=false;
            var skinBones=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s=>s.bones).Distinct().ToArray();
            var tracks=Tracks(instance,skinBones,reference);var rest=Capture(tracks,0);
            if(exported.rest==null)exported.rest=CaptureWorld(skinBones,instance.transform);
            soles=new FinalSoles(instance.transform,tracks,rest);
            var hips=animator.GetBoneTransform(HumanBodyBones.Hips);
            var left=animator.GetBoneTransform(HumanBodyBones.LeftFoot);var right=animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if(hips==null||left==null||right==null)throw new InvalidOperationException("Target humanoid is incomplete");
            var basketFeet=spec.name=="GatherBasket"?new HorizontalBasketFeet(left,right):null;
            var poses=new List<Pose>();float minimum=float.PositiveInfinity,maximum=float.NegativeInfinity;
            Vector3 center=Vector3.zero;
            using(var graph=new SourceGraph(animator,source,fingers))
            {
                var anchorTimes=Times(spec.anchorLast-spec.anchorFirst);
                foreach(float time in anchorTimes)
                {Apply(tracks,rest);graph.Sample(spec.anchorFirst+time);center+=(left.position+right.position)*.5f;}
                center/=anchorTimes.Length;center.y=0;
                foreach(float time in Times(spec.last-spec.first))
                {
                    Apply(tracks,rest);graph.Sample(spec.first+time);hips.position-=center;basketFeet?.Fit();
                    float correction=soles.Fit(tracks,hips);minimum=Mathf.Min(minimum,correction);maximum=Mathf.Max(maximum,correction);
                    poses.Add(Capture(tracks,time));
                }
            }
            // No Humanoid component is needed after source sampling. Keeping it
            // caused Generic SampleAnimation diagnostics to return a static pose.
            UnityEngine.Object.DestroyImmediate(animator);
            float duration=spec.last-spec.first;
            if(spec.loop)
            {
                var first=poses[0];
                foreach(var pose in poses)
                {
                    float blend=pose==poses[poses.Count-1]?1:(spec.blend>0?Mathf.Clamp01((pose.time-(duration-spec.blend))/spec.blend):0);
                    if(blend<=0)continue;
                    for(int j=0;j<tracks.Length;j++)
                    {pose.position[j]=Vector3.Lerp(pose.position[j],first.position[j],blend);pose.rotation[j]=Quaternion.Slerp(pose.rotation[j],first.rotation[j],blend);}
                    Apply(tracks,pose);basketFeet?.Fit();soles.Fit(tracks,hips);
                    var fitted=Capture(tracks,pose.time);pose.position=fitted.position;pose.rotation=fitted.rotation;
                    if(pose==poses[poses.Count-1]){pose.position=(Vector3[])first.position.Clone();pose.rotation=(Quaternion[])first.rotation.Clone();}
                }
            }
            if(poses.Any(p=>p.position.Any(v=>!Finite(v))||p.rotation.Any(q=>!Finite(new Vector3(q.x,q.y,q.z))||float.IsNaN(q.w)||float.IsInfinity(q.w))))
                throw new InvalidOperationException("Nonfinite target pose: "+spec.name);
            var clip=SaveClip(spec,tracks,instance.transform,poses);
            var bindings=AnimationUtility.GetCurveBindings(clip);
            if(clip.humanMotion||bindings.Length!=tracks.Length*7||bindings.Any(b=>b.type!=typeof(Transform)))
                throw new InvalidOperationException("Unexpected baked transform bindings");
            var readback=new SavedCurves(clip,tracks,instance.transform);
            Bone[] firstReadback=null;float motionMaximum=0,soleMinimum=float.PositiveInfinity,soleMaximum=float.NegativeInfinity;
            foreach(float phase in new[]{0f,.25f,.5f,.75f,1f})
            {
                Apply(tracks,rest);readback.Sample(Mathf.Min(clip.length,phase*clip.length));
                var measured=CaptureWorld(skinBones,instance.transform);
                if(firstReadback==null)firstReadback=measured;
                for(int i=0;i<measured.Length;i++)
                {
                    var a=firstReadback[i].world;var b=measured[i].world;
                    motionMaximum=Mathf.Max(motionMaximum,Vector3.Distance(new Vector3(a[3],a[7],a[11]),new Vector3(b[3],b[7],b[11])));
                }
                float sole=soles.Minimum(Capture(tracks,0));soleMinimum=Mathf.Min(soleMinimum,sole);soleMaximum=Mathf.Max(soleMaximum,sole);
                exported.frames.Add(new Frame{state=spec.state,variant=spec.variant,clip=spec.name,phase=phase,sourceSeconds=spec.first+phase*duration,bones=measured});
            }
            if(motionMaximum<.0001f)throw new InvalidOperationException("Saved worker pose readback is static: "+spec.name);
            if(soleMinimum<GroundY-.01f||soleMaximum>GroundY+.01f)
                throw new InvalidOperationException("Interpolated final shoe contact exceeds 1 cm tolerance: "+spec.name+" / "+soleMinimum+" / "+soleMaximum);
            float seamPosition=0,seamRotation=0;
            for(int j=0;j<tracks.Length;j++)
            {seamPosition=Mathf.Max(seamPosition,Vector3.Distance(poses[0].position[j],poses[poses.Count-1].position[j]));seamRotation=Mathf.Max(seamRotation,Quaternion.Angle(poses[0].rotation[j],poses[poses.Count-1].rotation[j]));}
            if(Sha(path)!=sourceHash)throw new InvalidOperationException("Source FBX changed during bake");
            return new Result{name=spec.name,asset=Output+spec.name+".anim",source=path,sourceSha256=sourceHash,sourceClip=source.name,
                state=spec.state,variant=spec.variant,adaptation=spec.note,sourceLength=source.length,sourceStart=spec.first,sourceEnd=spec.last,
                duration=duration,frameRate=Fps,blendSeconds=spec.blend,loop=spec.loop,rawSourceUntouched=true,genericClip=!clip.humanMotion,
                samples=poses.Count,skinBones=skinBones.Length,transformBindings=bindings.Length,constantWorldXZRemoved=center,
                groundCorrectionMin=minimum,groundCorrectionMax=maximum,seamPositionMax=seamPosition,seamRotationDegreesMax=seamRotation,
                footConstraint=basketFeet==null?"None":"Horizontal soles with original projected yaw; ankle positions unchanged",
                finalShoeVertexCount=soles.VertexCount,footConstraintMaxDegrees=basketFeet?.MaxRotation??0,
                footConstraintMaxAnkleDisplacement=basketFeet?.MaxAnkleDisplacement??0,readbackSoleMinimum=soleMinimum,
                readbackSoleMaximum=soleMaximum,sampledWorldMotionMax=motionMaximum};
        }
        finally{soles?.Dispose();UnityEngine.Object.DestroyImmediate(instance);}
    }
    static bool Finite(Vector3 v)=>!float.IsNaN(v.x)&&!float.IsNaN(v.y)&&!float.IsNaN(v.z)&&!float.IsInfinity(v.x)&&!float.IsInfinity(v.y)&&!float.IsInfinity(v.z);
    public static void Run()
    {
        string reportPath=RequiredOutput("FRONTIER_WORKER149_BAKE_REPORT");
        string posePath=RequiredOutput("FRONTIER_WORKER149_LOOP_POSES");
        string referencePath=Environment.GetEnvironmentVariable("FRONTIER_WORKER149_REFERENCE_POSES")??Path.Combine(Path.GetDirectoryName(posePath),"target-source-poses.json");
        var reference=JsonUtility.FromJson<Poses>(File.ReadAllText(referencePath));
        var target=AssetDatabase.LoadAssetAtPath<GameObject>(Target);
        if(target==null||target.GetComponent<Animator>()?.avatar?.isHuman!=true)throw new InvalidOperationException("Target humanoid model required");
        if(AssetDatabase.LoadAssetAtPath<GameObject>(FinalCharacter)==null)throw new InvalidOperationException("Prepared final Coureur prefab required for shoe contact");
        string finalCharacterHash=Sha(FinalCharacter);
        var fingers=Clip(FingerSource);var specs=Specs();
        foreach(var spec in specs)Clip(Inputs+spec.file);
        var result=new Report{target=Target,finalCharacter=FinalCharacter,finalCharacterSha256=finalCharacterHash,referencePose=referencePath,fingerSource=FingerSource,fingerSourceSha256=Sha(FingerSource),poseOutput=posePath};
        var poses=new Poses{source=Target};
        Directory.CreateDirectory(Output);AssetDatabase.Refresh();
        foreach(var spec in specs)result.clips.Add(Bake(spec,reference,poses,fingers));
        AssetDatabase.SaveAssets();
        if(result.clips.Count!=7||poses.frames.Count!=35)throw new InvalidOperationException("Incomplete worker motion bake");
        result.finalCharacterUnchanged=Sha(FinalCharacter)==finalCharacterHash;
        if(!result.finalCharacterUnchanged)throw new InvalidOperationException("Final character prefab changed during body bake");
        result.status="BAKED_CONTACT_AND_POSE_READBACK_PASS_REQUIRES_TOOL_FIT_AND_VISUAL_REVIEW";
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath));Directory.CreateDirectory(Path.GetDirectoryName(posePath));
        File.WriteAllText(reportPath,JsonUtility.ToJson(result,true));File.WriteAllText(posePath,JsonUtility.ToJson(poses,true));
        Debug.Log("WORKER149_BODY_BAKE_COMPLETE clips="+result.clips.Count+" frames="+poses.frames.Count+" bones="+poses.rest.Length);
    }
}
#endif
