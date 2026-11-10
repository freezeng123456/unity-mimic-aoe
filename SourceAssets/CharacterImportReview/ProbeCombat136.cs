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

public static class ProbeCombat136
{
    [Serializable] class Entry { public string clip; public float duration; public bool human; public Vector3 leftHand,rightHand; }
    [Serializable] class Report {public List<Entry> clips=new List<Entry>();}
    public static void Run()
    {
        string output=Environment.GetEnvironmentVariable("FRONTIER_COMBAT_OUTPUT");Directory.CreateDirectory(output);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.42f,.46f,.52f);RenderSettings.ambientEquatorColor=new Color(.27f,.29f,.31f);RenderSettings.ambientGroundColor=new Color(.15f,.14f,.12f);
        var sun=new GameObject("Review light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.color=new Color(1,.94f,.85f);sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(45,145,0);
        var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);plane.transform.localScale=Vector3.one*4;
        plane.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Review135/Materials/Floor.mat");
        var camera=new GameObject("Camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.6f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.11f,.13f,.14f);camera.transform.position=new Vector3(2.7f,2.1f,6);camera.transform.LookAt(new Vector3(0,1,0));
        var rt=new RenderTexture(768,768,24);camera.targetTexture=rt;
        var report=new Report();
        string filter=Environment.GetEnvironmentVariable("FRONTIER_PROBE_FILTER")??"";
        foreach(var path in Directory.GetFiles("Assets/Review136/Motions","*.fbx").Where(p=>p.Contains(filter)))
        {
            var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
            if(!clip.humanMotion)throw new Exception("Expected human motion: "+path);
            foreach(float phase in new[]{.15f,.5f,.85f})
            {
                var instance=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Review135/British/British_A_LOD0_18k.fbx"));
                var animator=instance.GetComponent<Animator>();animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.Rebind();
                var graph=PlayableGraph.Create("Authored combat probe");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var playable=AnimationClipPlayable.Create(graph,clip);playable.SetApplyFootIK(false);playable.SetTime(clip.length*phase);playable.SetSpeed(0);
                AnimationPlayableOutput.Create(graph,"Imported skeleton",animator).SetSourcePlayable(playable);graph.Play();graph.Evaluate(0);
                report.clips.Add(new Entry{clip=clip.name+" @ "+phase,duration=clip.length,human=clip.humanMotion,leftHand=animator.GetBoneTransform(HumanBodyBones.LeftHand).position,rightHand=animator.GetBoneTransform(HumanBodyBones.RightHand).position});
                camera.Render();RenderTexture.active=rt;var pixels=new Texture2D(768,768,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,768,768),0,0);pixels.Apply();
                File.WriteAllBytes(Path.Combine(output,Path.GetFileNameWithoutExtension(path)+"-"+Mathf.RoundToInt(phase*100)+".png"),pixels.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(pixels);graph.Destroy();UnityEngine.Object.DestroyImmediate(instance);
            }
        }
        RenderTexture.active=null;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        File.WriteAllText(Path.Combine(output,"authored-clip-probe.json"),JsonUtility.ToJson(report,true));
        Debug.Log("COMBAT_PROBE136_PASS "+report.clips.Count);
    }
}
