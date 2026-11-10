using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
public static class LagunaImport136
{
    public const string Path="Assets/Review136/Motions/LagunaMusketReload-original-rig.fbx";
    public static void Run()
    { Import(Path);ProbeCombat136.Run(); }
    public static void Import(string path)
    {
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);var original=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var names=new[]{"Hips:pelvis","Spine:torso","Head:head","LeftShoulder:shoulder_L","LeftUpperArm:arm_upper_L","LeftLowerArm:arm_lower_L","LeftHand:palm_L","RightShoulder:shoulder_R","RightUpperArm:arm_upper_R","RightLowerArm:arm_lower_R","RightHand:palm_R","LeftUpperLeg:leg_upper_L","LeftLowerLeg:leg_lower_L","LeftFoot:foot_L","LeftToes:toes_L","RightUpperLeg:leg_upper_R","RightLowerLeg:leg_lower_R","RightFoot:foot_R","RightToes:toes_R"};
        names=names.Concat(new[]{"Left:L","Right:R"}.SelectMany(side=>new[]{"Thumb:thumb","Index:index","Middle:middle","Ring:ring","Little:pinky"}.SelectMany(finger=>new[]{"Proximal:upper","Intermediate:lower"}.Select(segment=>side.Split(':')[0]+finger.Split(':')[0]+segment.Split(':')[0]+":"+finger.Split(':')[1]+"_"+segment.Split(':')[1]+"_"+side.Split(':')[1])))).ToArray();
        var description=importer.humanDescription;
        description.human=names.Select(pair=>{var p=pair.Split(':');return new HumanBone{boneName=p[1],humanName=HumanTrait.BoneName[(int)Enum.Parse(typeof(HumanBodyBones),p[0])],limit=new HumanLimit{useDefaultValues=true}};}).ToArray();
        var reference=UnityEngine.Object.Instantiate(original);reference.name=original.name;
        var setup=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEditor.AvatarSetupTool")).First(t=>t!=null);
        var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
        setup.GetMethod("SampleBindPose",flags,null,new[]{typeof(GameObject)},null).Invoke(null,new object[]{reference});
        var wrapper=setup.GetNestedType("BoneWrapper",BindingFlags.Public|BindingFlags.NonPublic);
        var wrappers=Array.CreateInstance(wrapper,HumanTrait.BoneCount);var all=reference.GetComponentsInChildren<Transform>(true);
        for(int i=0;i<HumanTrait.BoneCount;i++)
        {
            var mapped=description.human.FirstOrDefault(b=>b.humanName==HumanTrait.BoneName[i]);var bone=all.FirstOrDefault(t=>t.name==mapped.boneName);
            wrappers.SetValue(Activator.CreateInstance(wrapper,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{HumanTrait.BoneName[i],bone},null),i);
        }
        Debug.Log("LAGUNA_TPOSE_ERROR_BEFORE "+setup.GetMethod("GetPoseError",flags).Invoke(null,new object[]{wrappers}));
        // Apply the same reference-pose operation as the editor's Enforce T-Pose menu.
        setup.GetMethod("MakePoseValid",flags).Invoke(null,new object[]{wrappers});
        Debug.Log("LAGUNA_TPOSE_ERROR_AFTER "+setup.GetMethod("GetPoseError",flags).Invoke(null,new object[]{wrappers}));
        description.skeleton=(SkeletonBone[])setup.GetMethod("GetSkeletonBones",flags,null,new[]{typeof(Transform)},null).Invoke(null,new object[]{reference.transform});
        UnityEngine.Object.DestroyImmediate(reference);
        description.upperArmTwist=.5f;description.lowerArmTwist=.5f;description.upperLegTwist=.5f;description.lowerLegTwist=.5f;description.armStretch=.05f;description.legStretch=.05f;
        importer.animationType=ModelImporterAnimationType.Human;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;importer.humanDescription=description;importer.importAnimation=true;importer.isReadable=true;
        var clips=importer.defaultClipAnimations;foreach(var clip in clips){clip.loopTime=false;clip.loopPose=false;clip.lockRootRotation=true;clip.keepOriginalOrientation=true;clip.lockRootPositionXZ=true;clip.keepOriginalPositionXZ=true;clip.lockRootHeightY=true;clip.keepOriginalPositionY=false;clip.heightFromFeet=true;}
        importer.clipAnimations=clips;importer.SaveAndReimport();
        var avatar=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Animator>()?.avatar;
        if(avatar==null||!avatar.isValid||!avatar.isHuman)throw new Exception("Laguna humanoid mapping failed");
        foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")))Debug.Log("LAGUNA_CLIP "+clip.name+" duration="+clip.length+" human="+clip.humanMotion);
        Debug.Log("LAGUNA_HUMANOID_PASS "+path);
    }
}
