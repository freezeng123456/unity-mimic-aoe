using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public sealed class SourceCharacterReview:MonoBehaviour
{
    public GameObject character;
    public AnimationClip[] clips;
    public Font font;
    PlayableGraph graph;AnimationMixerPlayable mixer;AnimationClipPlayable[] motions;
    string caption;int frame;
    [Serializable] class Sample{public int frame;public string motion;public Vector3 hips,leftFoot,rightFoot;}
    [Serializable] class Receipt{public string source="Microsoft Rocketbox Military_Male_01 (modern uniform, integration study only)";public int vertices,triangles,bones,materials,frames;public float maxDeformation;public List<Sample> samples=new List<Sample>();}
    IEnumerator Start()
    {
        string[] args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-reviewOutput");
        if(i<0||i+1>=args.Length)throw new InvalidOperationException("Isolated output folder required");
        string folder=args[i+1];Directory.CreateDirectory(folder);Directory.CreateDirectory(Path.Combine(folder,"frames"));
        Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=30;Time.captureDeltaTime=1f/30;
        var actor=Instantiate(character);actor.name="Original skinned Rocketbox character";
        actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var animator=actor.GetComponent<Animator>();if(animator==null)animator=actor.AddComponent<Animator>();
        animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();skin.updateWhenOffscreen=true;
        graph=PlayableGraph.Create("Source animation review");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer=AnimationMixerPlayable.Create(graph,clips.Length);motions=new AnimationClipPlayable[clips.Length];
        for(int c=0;c<clips.Length;c++){motions[c]=AnimationClipPlayable.Create(graph,clips[c]);graph.Connect(motions[c],0,mixer,c);}
        AnimationPlayableOutput.Create(graph,"Authored animation",animator).SetSourcePlayable(mixer);graph.Play();
        var receipt=new Receipt{vertices=skin.sharedMesh.vertexCount,triangles=skin.sharedMesh.triangles.Length/3,bones=skin.bones.Length,materials=skin.sharedMaterials.Length};
        Transform Bone(string name)=>actor.GetComponentsInChildren<Transform>().First(t=>t.name==name);
        var hips=Bone("Bip01 Pelvis");var left=Bone("Bip01 L Foot");var right=Bone("Bip01 R Foot");
        var baked=new Mesh();Vector3[] baseline=null;
        var screenshot=new Texture2D(1280,720,TextureFormat.RGB24,false);
        for(frame=0;frame<420;frame++)
        {
            float time=frame/30f;int clip=time<3?0:time<10?1:2;float local=time-(clip==0?0:clip==1?3:10);
            caption=clip==0?"Original idle / breathing":clip==1?"Original walk cycle":"Original left turn";
            for(int c=0;c<clips.Length;c++)
            {
                float blend=clip==0?1:Mathf.Clamp01(local/.30f);
                mixer.SetInputWeight(c,c==clip?blend:c==clip-1?1-blend:0);
                float sampleTime=Mathf.Max(0,time-(c==0?0:c==1?3:10));
                motions[c].SetTime(c==2?Mathf.Min(sampleTime,clips[c].length-.001f):sampleTime%clips[c].length);
            }
            graph.Evaluate(0);
            if(frame==0){skin.BakeMesh(baked);baseline=baked.vertices;}
            if(frame%15==0)
            {
                skin.BakeMesh(baked);var points=baked.vertices;
                for(int v=0;v<points.Length;v++)receipt.maxDeformation=Mathf.Max(receipt.maxDeformation,Vector3.Distance(points[v],baseline[v]));
                receipt.samples.Add(new Sample{frame=frame,motion=caption,hips=hips.position,leftFoot=left.position,rightFoot=right.position});
            }
            yield return new WaitForEndOfFrame();
            screenshot.ReadPixels(new Rect(0,0,1280,720),0,0);screenshot.Apply(false);
            File.WriteAllBytes(Path.Combine(folder,"frames",frame.ToString("D4")+".png"),screenshot.EncodeToPNG());
            if(frame==30||frame==140||frame==340)File.WriteAllBytes(Path.Combine(folder,"preview-"+frame+".png"),screenshot.EncodeToPNG());
        }
        receipt.frames=frame;File.WriteAllText(Path.Combine(folder,"receipt.json"),JsonUtility.ToJson(receipt,true));
        if(receipt.maxDeformation<.08f)throw new InvalidOperationException("Source animations did not deform imported mesh");
        Debug.Log("SOURCE_CHARACTER_REVIEW PASS "+JsonUtility.ToJson(receipt));
        graph.Destroy();Destroy(baked);Destroy(screenshot);Application.Quit(0);
    }
    void OnGUI()
    {
        var style=new GUIStyle(GUI.skin.label){font=font,fontSize=18};style.normal.textColor=new Color(.88f,.87f,.82f);
        GUI.Label(new Rect(30,22,900,30),"SOURCE ASSET STUDY / MICROSOFT ROCKETBOX",style);
        style.fontSize=15;GUI.Label(new Rect(30,54,950,30),"Original mesh, skin textures and supplied animation. Modern uniform; not a game faction.",style);
        GUI.Label(new Rect(30,660,900,32),caption,style);
    }
    void OnDestroy(){if(graph.IsValid())graph.Destroy();}
}
