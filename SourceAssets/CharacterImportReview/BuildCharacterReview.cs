using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildCharacterReview
{
    const string Base="Assets/Review134/Rocketbox";
    public static void Build()
    {
        string model=Base+"/Avatars/Professions/Military_Male_01/Export/Military_Male_01.fbx";
        string[] animations={Base+"/Animations/m_idle_breathe_01.max.fbx",Base+"/Animations/m_walk_neutral.max.fbx",Base+"/Animations/m_turn_left_90.max.fbx"};
        string textures=Base+"/Avatars/Professions/Military_Male_01/Textures";
        foreach(string path in Directory.GetFiles(textures,"*.tga"))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.maxTextureSize=2048;
            importer.textureType=path.Contains("normal")?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!path.Contains("normal")&&!path.Contains("specular");importer.SaveAndReimport();
        }
        foreach(string path in new[]{model}.Concat(animations))
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType=ModelImporterAnimationType.Generic;
            importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation=true;importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            // Generic rigs need the Rig tab's Root Node, not only the clip motion override.
            importer.motionNodeName="";
            var serialized=new SerializedObject(importer);
            var root=serialized.FindProperty("m_HumanDescription.m_RootMotionBoneName");
            if(root==null)throw new Exception("Generic rig root setting is unavailable");
            root.stringValue="Bip01";serialized.ApplyModifiedPropertiesWithoutUndo();
            var importedClips=importer.defaultClipAnimations;
            foreach(var importedClip in importedClips)
            {
                importedClip.loopTime=!path.Contains("turn");
                importedClip.loopPose=!path.Contains("turn");
                importedClip.lockRootRotation=true;
                importedClip.keepOriginalOrientation=true;
                importedClip.lockRootHeightY=true;
                importedClip.keepOriginalPositionY=true;
                importedClip.lockRootPositionXZ=!path.Contains("walk");
                importedClip.keepOriginalPositionXZ=true;
            }
            importer.clipAnimations=importedClips;importer.SaveAndReimport();
        }
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(model);
        Directory.CreateDirectory("Assets/Review134/Materials");
        var importerModel=(ModelImporter)AssetImporter.GetAtPath(model);
        foreach(var source in AssetDatabase.LoadAllAssetsAtPath(model).OfType<Material>())
        {
            string name=source.name;
            string color=Directory.GetFiles(textures,name+"_color*.tga").Single();
            string normal=Directory.GetFiles(textures,name+"_normal.tga").Single();
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name+" original textures"};
            mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(color));
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness",.2f);mat.SetFloat("_BumpScale",.8f);
            string dest="Assets/Review134/Materials/"+name+".mat";AssetDatabase.DeleteAsset(dest);AssetDatabase.CreateAsset(mat,dest);
            importerModel.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),name),mat);
        }
        importerModel.SaveAndReimport();
        var clips=animations.Select(path=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"))).ToArray();
        foreach(var clip in clips)Debug.Log("SOURCE_CLIP "+clip.name+" duration="+clip.length+" curves="+AnimationUtility.GetCurveBindings(clip).Length);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.42f,.46f,.52f);RenderSettings.ambientEquatorColor=new Color(.27f,.29f,.31f);RenderSettings.ambientGroundColor=new Color(.15f,.14f,.12f);
        var sun=new GameObject("Soft daylight").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.color=new Color(1,.94f,.85f);sun.shadows=LightShadows.Soft;sun.shadowBias=.02f;sun.shadowNormalBias=.08f;sun.transform.rotation=Quaternion.Euler(45,145,0);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="Neutral review floor";floor.transform.localScale=Vector3.one*5;
        var ground=new Material(Shader.Find("Universal Render Pipeline/Lit"));ground.color=new Color(.15f,.17f,.17f);AssetDatabase.DeleteAsset("Assets/Review134/Materials/Floor.mat");AssetDatabase.CreateAsset(ground,"Assets/Review134/Materials/Floor.mat");floor.GetComponent<Renderer>().sharedMaterial=ground;
        var camera=new GameObject("Review camera").AddComponent<Camera>();camera.tag="MainCamera";camera.orthographic=true;camera.orthographicSize=1.25f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.11f,.13f,.14f);camera.transform.position=new Vector3(2.7f,1.7f,5);camera.transform.LookAt(new Vector3(0,.95f,0));
        var review=new GameObject("Original asset playback").AddComponent<SourceCharacterReview>();review.character=AssetDatabase.LoadAssetAtPath<GameObject>(model);review.clips=clips;review.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/NotoSans-Regular.ttf");
        string scenePath="Assets/Review134/Review.unity";EditorSceneManager.SaveScene(scene,scenePath);AssetDatabase.SaveAssets();
        string output=Environment.GetEnvironmentVariable("FRONTIER_REVIEW_APP");
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{scenePath},locationPathName=output,target=BuildTarget.StandaloneOSX,options=BuildOptions.Development});
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Review build failed: "+result.summary.result);
        Debug.Log("SOURCE_REVIEW_BUILD_OK");
    }
}
