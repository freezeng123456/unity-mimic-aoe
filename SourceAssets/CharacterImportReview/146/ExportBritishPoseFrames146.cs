using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Frontier;
using UnityEditor;
using UnityEngine;

// Private motion-derived diagnostic data; never add the exported JSON to Git.
public static class ExportBritishPoseFrames146
{
    [Serializable] public sealed class Bone { public string name,path; public float[] world; }
    [Serializable] public sealed class Frame { public string state,variant,clip; public float phase; public Bone[] bones; }
    [Serializable] public sealed class Report { public string source; public Bone[] rest; public List<Frame> frames=new List<Frame>(); }
    public static void Run()
    {
        const string path="Assets/Review138/Baked/BritishComplete.asset";
        var asset=AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(path);
        if(asset==null)throw new Exception("Installed British complete motions required");
        var result=new Report{source=path};
        var instance=UnityEngine.Object.Instantiate(asset.prefab);
        var animator=instance.GetComponent<Animator>();animator.enabled=false;
        var skinBones=instance.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(s=>s.bones).Distinct().ToArray();
        Bone[] Capture()=>skinBones.Select(t=>new Bone{name=t.name,path=AnimationUtility.CalculateTransformPath(t,instance.transform),world=Matrix(t.localToWorldMatrix)}).ToArray();
        result.rest=Capture();
        foreach(var motion in asset.motions)
        {
            if(motion==null||motion.clip==null)throw new Exception("Missing source motion");
            foreach(float phase in new[]{0f,.25f,.5f,.75f,1f})
            {
                motion.clip.SampleAnimation(instance,Mathf.Min(motion.clip.length,phase*motion.clip.length));
                result.frames.Add(new Frame{state=motion.state.ToString(),variant=motion.variant.ToString(),clip=motion.clip.name,phase=phase,bones=Capture()});
            }
        }
        UnityEngine.Object.DestroyImmediate(instance);
        var output=Environment.GetEnvironmentVariable("FRONTIER_POSE146_OUTPUT");
        if(string.IsNullOrWhiteSpace(output))throw new Exception("Output required");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
        File.WriteAllText(output,JsonUtility.ToJson(result,true));
        Debug.Log("BRITISH146_POSES_EXPORTED frames="+result.frames.Count+" bones="+result.rest.Length);
    }
    static float[] Matrix(Matrix4x4 m)
    {
        var a=new float[16];for(int r=0;r<4;r++)for(int c=0;c<4;c++)a[r*4+c]=m[r,c];return a;
    }
}
