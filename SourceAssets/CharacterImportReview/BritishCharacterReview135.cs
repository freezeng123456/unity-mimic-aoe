using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Frontier;

public sealed class BritishCharacterReview135:MonoBehaviour
{
    public SkinnedUnitAsset[] assets;public Font font;
    string caption;int frame;int[] triangleCounts;
    [Serializable] class Sample {public int frame,variant;public float simulationTime,soleMinY;public string state;public Vector3 hips,leftFoot,rightFoot;}
    [Serializable] class Receipt {public int frames;public string source="Andy Woodhead British infantry / CC BY 4.0; Rocketbox locomotion / MIT";public int[] triangles;public float[] maxDeformation;public List<Sample> samples=new List<Sample>();}
    IEnumerator Start()
    {
        var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-reviewOutput");
        if(index<0)throw new Exception("Output folder is required");string output=args[index+1];Directory.CreateDirectory(Path.Combine(output,"frames"));
        Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=30;Time.captureDeltaTime=1f/30;
        var actors=new SkinnedUnitAnimation[assets.Length];var roots=new Transform[assets.Length];var animators=new Animator[assets.Length];
        var jackets=new SkinnedMeshRenderer[assets.Length];var shoes=new SkinnedMeshRenderer[assets.Length];var baselines=new Vector3[assets.Length][];
        var receipt=new Receipt{triangles=new int[assets.Length],maxDeformation=new float[assets.Length]};
        triangleCounts=receipt.triangles;
        for(int i=0;i<assets.Length;i++)
        {
            roots[i]=new GameObject("Variant "+i).transform;roots[i].position=new Vector3(i==0?-1.1f:i==1?1.1f:20+i*3,0,0);
            actors[i]=assets[i].Create(roots[i]);actors[i].ResetPlayback(0,1);
            animators[i]=actors[i].GetComponentInChildren<Animator>();
            var skins=actors[i].GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach(var skin in skins)skin.updateWhenOffscreen=true;
            receipt.triangles[i]=skins.Sum(s=>s.sharedMesh.triangles.Length/3);
            jackets[i]=skins.First(s=>s.name=="Jacket");
            shoes[i]=skins.First(s=>s.name=="Shoes");
        }
        var camera=Camera.main;var baked=new Mesh();var capture=new Texture2D(1280,720,TextureFormat.RGB24,false);
        for(frame=0;frame<600;frame++)
        {
            float elapsed=frame/30f;float simulationTime=elapsed<11?elapsed:elapsed<13?11:elapsed-2;
            bool moving=elapsed>=3&&elapsed<10||elapsed>=15;
            var pose=new AnimationPose{state=moving?UnitPoseState.Move:UnitPoseState.Idle,moving=moving};
            caption=elapsed<3?"Idle / original motion":elapsed<10?"Walk / retargeted original motion":elapsed<11?"Stop and blend to idle":elapsed<13?"Paused / same simulation time":elapsed<15?"Resume idle":"RTS distance / source and three LODs";
            if(frame==450)
            {
                for(int i=0;i<roots.Length;i++)roots[i].position=new Vector3((i-1.5f)*3,0,0);
                camera.orthographicSize=10;camera.transform.position=new Vector3(8,15,13);camera.transform.LookAt(Vector3.zero);
            }
            for(int i=0;i<actors.Length;i++)
            {
                actors[i].Apply(pose,simulationTime);
                if(frame==0){jackets[i].BakeMesh(baked);baselines[i]=baked.vertices;}
                if(frame%15==0)
                {
                    jackets[i].BakeMesh(baked);var points=baked.vertices;
                    for(int v=0;v<points.Length;v++)receipt.maxDeformation[i]=Mathf.Max(receipt.maxDeformation[i],Vector3.Distance(points[v],baselines[i][v]));
                    shoes[i].BakeMesh(baked);float sole=baked.vertices.Min(p=>shoes[i].transform.TransformPoint(p).y);
                    receipt.samples.Add(new Sample{frame=frame,variant=i,simulationTime=simulationTime,state=pose.state.ToString(),hips=animators[i].GetBoneTransform(HumanBodyBones.Hips).position,
                        leftFoot=animators[i].GetBoneTransform(HumanBodyBones.LeftFoot).position,rightFoot=animators[i].GetBoneTransform(HumanBodyBones.RightFoot).position,soleMinY=sole});
                }
            }
            yield return new WaitForEndOfFrame();capture.ReadPixels(new Rect(0,0,1280,720),0,0);capture.Apply(false);
            var png=capture.EncodeToPNG();File.WriteAllBytes(Path.Combine(output,"frames",frame.ToString("D4")+".png"),png);
            if(frame==30||frame==140||frame==330||frame==500)File.WriteAllBytes(Path.Combine(output,"preview-"+frame+".png"),png);
        }
        receipt.frames=frame;File.WriteAllText(Path.Combine(output,"receipt.json"),JsonUtility.ToJson(receipt,true));
        if(receipt.maxDeformation.Any(d=>d<.08f))throw new Exception("A model failed to deform under authored humanoid animation");
        Debug.Log("BRITISH_REVIEW_PASS "+JsonUtility.ToJson(receipt));Destroy(baked);Destroy(capture);Application.Quit(0);
    }
    void OnGUI()
    {
        var style=new GUIStyle(GUI.skin.label){font=font,fontSize=18};style.normal.textColor=new Color(.88f,.87f,.82f);
        GUI.Label(new Rect(28,20,1200,28),"BRITISH INFANTRY / SOURCE AND LOD IMPORT STUDY",style);style.fontSize=15;
        GUI.Label(new Rect(28,52,1200,28),"Locomotion retarget only. Musket grip, firing and reload are not authored in these clips.",style);
        if(triangleCounts!=null)GUI.Label(new Rect(28,645,1200,30),frame<450?"LEFT: original "+triangleCounts[0].ToString("N0")+" triangles     RIGHT: "+triangleCounts[1].ToString("N0")+" triangles":"LEFT TO RIGHT: original / LOD0 / LOD1 / LOD2 at RTS distance",style);
        GUI.Label(new Rect(28,680,1200,28),caption,style);
    }
}
