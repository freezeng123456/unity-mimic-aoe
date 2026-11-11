#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Public CMU ASF/AMC converted by the 149 source importer. Only this review
// project's imports change; the original capture files remain untouched.
public static class ImportWorkerMotion149
{
    const string Root="Assets/Review149/Motions";
    [Serializable] sealed class Item { public string path; public bool human,valid; public int mappedBones; public string[] clips; }
    [Serializable] sealed class Report { public string status; public List<Item> files=new List<Item>(); }
    public static void Run()
    {
        var result=new Report();
        foreach(string path in Directory.GetFiles(Root,"80_*-source149.fbx").OrderBy(x=>x))
            result.files.Add(ImportCmu(path));
        string gather=Root+"/LagunaGather149.fbx";
        if(File.Exists(gather))
        {
            LagunaImport136.Import(gather);
            var avatar=AssetDatabase.LoadAssetAtPath<GameObject>(gather).GetComponent<Animator>().avatar;
            result.files.Add(new Item{path=gather,human=avatar.isHuman,valid=avatar.isValid,
                mappedBones=((ModelImporter)AssetImporter.GetAtPath(gather)).humanDescription.human.Length,clips=Clips(gather)});
        }
        if(result.files.Count==0)throw new InvalidOperationException("No source motions staged");
        result.status="PASS";
        string output=Environment.GetEnvironmentVariable("FRONTIER_WORKER149_MOTION_REPORT");
        if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Set FRONTIER_WORKER149_MOTION_REPORT");
        Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(result,true));
        Debug.Log("WORKER149_SOURCE_HUMANOID_PASS files="+result.files.Count);
    }
    static Item ImportCmu(string path)
    {
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        if(importer==null)throw new FileNotFoundException("Missing source FBX",path);
        var original=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        string[] pairs={"Hips:root","Spine:lowerback","Chest:upperback","UpperChest:thorax","Neck:lowerneck","Head:head",
            "LeftShoulder:lclavicle","LeftUpperArm:lhumerus","LeftLowerArm:lradius","LeftHand:lhand",
            "RightShoulder:rclavicle","RightUpperArm:rhumerus","RightLowerArm:rradius","RightHand:rhand",
            "LeftUpperLeg:lfemur","LeftLowerLeg:ltibia","LeftFoot:lfoot","LeftToes:ltoes",
            "RightUpperLeg:rfemur","RightLowerLeg:rtibia","RightFoot:rfoot","RightToes:rtoes"};
        var description=importer.humanDescription;
        description.human=pairs.Select(pair=>{var p=pair.Split(':');return new HumanBone{boneName=p[1],humanName=HumanTrait.BoneName[(int)Enum.Parse(typeof(HumanBodyBones),p[0])],limit=new HumanLimit{useDefaultValues=true}};}).ToArray();
        var reference=UnityEngine.Object.Instantiate(original);reference.name=original.name;
        try
        {
            var setup=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEditor.AvatarSetupTool")).First(t=>t!=null);
            var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
            setup.GetMethod("SampleBindPose",flags,null,new[]{typeof(GameObject)},null).Invoke(null,new object[]{reference});
            var wrapper=setup.GetNestedType("BoneWrapper",BindingFlags.Public|BindingFlags.NonPublic);
            var wrappers=Array.CreateInstance(wrapper,HumanTrait.BoneCount);var all=reference.GetComponentsInChildren<Transform>(true);
            for(int i=0;i<HumanTrait.BoneCount;i++)
            {
                var mapped=description.human.FirstOrDefault(b=>b.humanName==HumanTrait.BoneName[i]);
                var bone=all.FirstOrDefault(t=>t.name==mapped.boneName);
                if(!string.IsNullOrEmpty(mapped.boneName)&&bone==null)throw new InvalidOperationException("Missing mapped source bone "+mapped.boneName);
                wrappers.SetValue(Activator.CreateInstance(wrapper,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{HumanTrait.BoneName[i],bone},null),i);
            }
            // The source's ASF rest legs spread about 20 degrees. Use Unity's
            // authoring operation to build a valid humanoid reference pose.
            setup.GetMethod("MakePoseValid",flags).Invoke(null,new object[]{wrappers});
            description.skeleton=(SkeletonBone[])setup.GetMethod("GetSkeletonBones",flags,null,new[]{typeof(Transform)},null).Invoke(null,new object[]{reference.transform});
        }
        finally {UnityEngine.Object.DestroyImmediate(reference);}
        description.upperArmTwist=.5f;description.lowerArmTwist=.5f;description.upperLegTwist=.5f;description.lowerLegTwist=.5f;
        description.armStretch=.02f;description.legStretch=.02f;description.feetSpacing=0;
        importer.animationType=ModelImporterAnimationType.Human;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        importer.humanDescription=description;importer.importAnimation=true;importer.isReadable=true;
        importer.animationCompression=ModelImporterAnimationCompression.Off;
        var clips=importer.defaultClipAnimations;
        foreach(var clip in clips)
        {
            clip.loopTime=false;clip.loopPose=false;
            clip.lockRootRotation=true;clip.keepOriginalOrientation=true;
            clip.lockRootPositionXZ=true;clip.keepOriginalPositionXZ=true;
            clip.lockRootHeightY=true;clip.keepOriginalPositionY=false;clip.heightFromFeet=true;
        }
        importer.clipAnimations=clips;importer.SaveAndReimport();
        var avatar=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Animator>()?.avatar;
        if(avatar==null||!avatar.isValid||!avatar.isHuman)throw new InvalidOperationException("CMU humanoid mapping failed: "+path);
        return new Item{path=path,human=avatar.isHuman,valid=avatar.isValid,mappedBones=pairs.Length,clips=Clips(path)};
    }
    static string[] Clips(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
        .Where(c=>!c.name.StartsWith("__preview__")).Select(c=>c.name+" / "+c.length.ToString("F3")+" s / human="+c.humanMotion).ToArray();
}
#endif
