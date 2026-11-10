using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Frontier;

public static class BuildBritishReview135
{
    const string Root="Assets/Review135";
    [Serializable] class RigReport
    {
        public string path;public bool valid,human;public float humanScale;
        public string[] mappedBones,clips;public int meshCount,triangles;
    }
    [Serializable] class ImportReport {public List<RigReport> rigs=new List<RigReport>();}
    public static void Inspect()
    {
        var report=new ImportReport();
        foreach(var path in Directory.GetFiles(Root+"/British","*.fbx").Concat(Directory.GetFiles(Root+"/Animations","*.fbx")))
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType=ModelImporterAnimationType.Human;
            importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation=true;importer.isReadable=true;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            var imported=importer.defaultClipAnimations;
            foreach(var clip in imported)
            {
                clip.loopTime=!path.Contains("turn");clip.loopPose=!path.Contains("turn");
                clip.lockRootRotation=true;clip.keepOriginalOrientation=true;
                // Retarget ground locomotion around the lowest foot, rather than the
                // donor character's root height. The game still owns world translation.
                clip.lockRootHeightY=false;clip.keepOriginalPositionY=false;clip.heightFromFeet=true;
                clip.lockRootPositionXZ=!path.Contains("walk");clip.keepOriginalPositionXZ=true;
            }
            importer.clipAnimations=imported;importer.SaveAndReimport();
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var avatar=prefab.GetComponent<Animator>()?.avatar;
            var meshes=prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var animations=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
            var record=new RigReport{path=path,valid=avatar!=null&&avatar.isValid,human=avatar!=null&&avatar.isHuman,
                mappedBones=importer.humanDescription.human.Select(b=>b.humanName+"="+b.boneName).ToArray(),
                clips=animations.Select(c=>c.name+" human="+c.humanMotion+" duration="+c.length).ToArray(),
                meshCount=meshes.Length,triangles=meshes.Sum(s=>s.sharedMesh.triangles.Length/3)};
            if(record.valid&&record.human)record.humanScale=prefab.GetComponent<Animator>().humanScale;
            report.rigs.Add(record);Debug.Log("BRITISH_RIG_REVIEW "+JsonUtility.ToJson(record));
        }
        string output=Environment.GetEnvironmentVariable("FRONTIER_BRITISH_OUTPUT");Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output,"humanoid-import.json"),JsonUtility.ToJson(report,true));
        AssetDatabase.SaveAssets();
    }

    public static void Build()
    {
        Inspect();
        string textures=Root+"/British/Textures";
        foreach(var path in Directory.GetFiles(textures,"*.jpg"))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.maxTextureSize=2048;
            bool normal=path.Contains("_NM");bool data=normal||path.Contains(" MET")||path.Contains(" ROUGH");
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!data;importer.SaveAndReimport();
        }
        var materials=new Dictionary<string,Material>();
        var modelPaths=new[]{Root+"/British/A Inf fig.fbx",Root+"/British/British_A_LOD0_18k.fbx",Root+"/British/British_A_LOD1_8k.fbx",Root+"/British/British_A_LOD2_3k.fbx"};
        foreach(var path in modelPaths)
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            foreach(var source in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
            {
                string name=source.name;
                if(!materials.TryGetValue(name,out var material))
                {
                    var color=AssetDatabase.LoadAssetAtPath<Texture2D>(textures+"/"+name+"_TXTR.jpg");
                    if(color==null)throw new Exception("Missing original color texture: "+name);
                    material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name+" original textures"};
                    material.SetColor("_BaseColor",Color.white);material.SetTexture("_BaseMap",color);
                    var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(textures+"/"+name+"_NM.jpg");
                    if(normal!=null){material.SetTexture("_BumpMap",normal);material.EnableKeyword("_NORMALMAP");}
                    var metal=AssetDatabase.LoadAssetAtPath<Texture2D>(textures+"/"+(name=="Bags_1"?"Bags":name)+" MET.jpg");
                    if(metal!=null){material.SetTexture("_MetallicGlossMap",metal);material.EnableKeyword("_METALLICSPECGLOSSMAP");}
                    else material.SetFloat("_Metallic",name=="Buttons"?.7f:0);
                    material.SetFloat("_Smoothness",.22f);material.SetFloat("_BumpScale",1);
                    string output=Root+"/Materials/"+name+".mat";AssetDatabase.DeleteAsset(output);AssetDatabase.CreateAsset(material,output);materials.Add(name,material);
                }
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),name),material);
            }
            importer.SaveAndReimport();
        }
        AnimationClip Clip(string name)=>AssetDatabase.LoadAllAssetsAtPath(Root+"/Animations/"+name).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        var idle=Clip("m_idle_breathe_01.max.fbx");var walk=Clip("m_walk_neutral.max.fbx");
        if(!idle.humanMotion||!walk.humanMotion)throw new Exception("Source motions were not imported as humanoid clips");
        var assets=new List<SkinnedUnitAsset>();
        foreach(var path in modelPaths)
        {
            var asset=ScriptableObject.CreateInstance<SkinnedUnitAsset>();asset.name=Path.GetFileNameWithoutExtension(path);
            asset.prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);asset.blendSeconds=.25f;
            asset.motions=new[]{new SkinnedUnitAsset.Motion{state=UnitPoseState.Idle,clip=idle},new SkinnedUnitAsset.Motion{state=UnitPoseState.Move,clip=walk}};
            if(!asset.IsUsable(out var reason))throw new Exception(path+": "+reason);
            string output=Root+"/"+asset.name+".asset";AssetDatabase.DeleteAsset(output);AssetDatabase.CreateAsset(asset,output);assets.Add(asset);
        }
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.42f,.46f,.52f);RenderSettings.ambientEquatorColor=new Color(.27f,.29f,.31f);RenderSettings.ambientGroundColor=new Color(.15f,.14f,.12f);
        var sun=new GameObject("Soft daylight").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.color=new Color(1,.94f,.85f);sun.shadows=LightShadows.Soft;sun.shadowBias=.02f;sun.shadowNormalBias=.08f;sun.transform.rotation=Quaternion.Euler(45,145,0);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="Neutral review floor";floor.transform.localScale=Vector3.one*8;
        var ground=new Material(Shader.Find("Universal Render Pipeline/Lit"));ground.color=new Color(.15f,.17f,.17f);AssetDatabase.DeleteAsset(Root+"/Materials/Floor.mat");AssetDatabase.CreateAsset(ground,Root+"/Materials/Floor.mat");floor.GetComponent<Renderer>().sharedMaterial=ground;
        var camera=new GameObject("Review camera").AddComponent<Camera>();camera.tag="MainCamera";camera.orthographic=true;camera.orthographicSize=1.6f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.11f,.13f,.14f);
        camera.transform.position=new Vector3(1.5f,2.0f,7);camera.transform.LookAt(new Vector3(0,1,0));
        var review=new GameObject("British skin and LOD review").AddComponent<BritishCharacterReview135>();review.assets=assets.ToArray();review.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/NotoSans-Regular.ttf");
        string scenePath=Root+"/Review.unity";EditorSceneManager.SaveScene(scene,scenePath);AssetDatabase.SaveAssets();
        string app=Environment.GetEnvironmentVariable("FRONTIER_BRITISH_APP");
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{scenePath},locationPathName=app,target=BuildTarget.StandaloneOSX,options=BuildOptions.Development});
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Historical review build failed: "+result.summary.result);
        Debug.Log("BRITISH_REVIEW_BUILD_OK");
    }
}
