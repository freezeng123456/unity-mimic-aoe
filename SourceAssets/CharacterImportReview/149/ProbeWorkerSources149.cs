#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Frontier;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Private sampled target poses let the clothing artist check the actual retarget,
// before any work clip is selected or installed in the game.
public static class ProbeWorkerSources149
{
    [Serializable] public sealed class Bone { public string name,path; public float[] world; }
    [Serializable] public sealed class Frame { public string state,variant,clip; public float phase,sourceSeconds; public Bone[] bones; }
    [Serializable] public sealed class Report { public string source; public Bone[] rest; public List<Frame> frames=new List<Frame>(); }
    public static void ImportAndProbe() {ImportWorkerMotion149.Run();Run();}
    public static void Run()
    {
        const string target="Assets/Review135/British/British_A_LOD0_18k.fbx";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(target);
        if(prefab==null)throw new InvalidOperationException("Target 67-bone reference missing");
        var result=new Report{source=target};
        foreach(string path in Directory.GetFiles("Assets/Review149/Motions","*.fbx").OrderBy(x=>x))
        {
            var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
            if(!clip.humanMotion)throw new InvalidOperationException("Expected humanoid clip: "+path);
            var instance=UnityEngine.Object.Instantiate(prefab);var animator=instance.GetComponent<Animator>();
            animator.enabled=false;
            var bones=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s=>s.bones).Distinct().ToArray();
            if(bones.Length!=67)throw new InvalidOperationException("Target skeleton changed");
            Bone[] Capture()=>bones.Select(t=>new Bone{name=t.name,path=AnimationUtility.CalculateTransformPath(t,instance.transform),world=Matrix(t.localToWorldMatrix)}).ToArray();
            result.rest??=Capture();
            animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.enabled=true;animator.Rebind();
            var graph=PlayableGraph.Create("149 source probe");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            try
            {
                var playable=AnimationClipPlayable.Create(graph,clip);playable.SetSpeed(0);playable.SetApplyFootIK(false);playable.SetApplyPlayableIK(false);
                AnimationPlayableOutput.Create(graph,"Target",animator).SetSourcePlayable(playable);graph.Play();
                foreach(float phase in new[]{.10f,.25f,.40f,.55f,.70f})
                {
                    float time=phase*clip.length;playable.SetTime(time);graph.Evaluate(0);
                    var measured=Capture();
                    if(measured.SelectMany(b=>b.world).Any(v=>float.IsNaN(v)||float.IsInfinity(v)))throw new InvalidOperationException("Nonfinite retarget pose");
                    result.frames.Add(new Frame{state="SourceProbe",variant=Path.GetFileNameWithoutExtension(path),clip=clip.name,phase=phase,sourceSeconds=time,bones=measured});
                }
            }
            finally {graph.Destroy();UnityEngine.Object.DestroyImmediate(instance);}
        }
        string output=Environment.GetEnvironmentVariable("FRONTIER_WORKER149_POSES");
        if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Set FRONTIER_WORKER149_POSES");
        Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(result,true));
        Debug.Log("WORKER149_SOURCE_PROBE_EXPORTED frames="+result.frames.Count+" bones="+result.rest.Length);
    }
    static float[] Matrix(Matrix4x4 m){var a=new float[16];for(int r=0;r<4;r++)for(int c=0;c<4;c++)a[r*4+c]=m[r,c];return a;}
}
#endif
