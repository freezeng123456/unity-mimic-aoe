#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Frontier;
using UnityEditor;
using PlayerSettings = UnityEditor.PlayerSettings;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildCoureurWork149
{
    const string Root="Assets/Review149/Native",WorkerPath="Assets/Review149/CoureurWorker149.asset";
    [Serializable] sealed class Selection{public string unit,civilization,originalAsset,reviewAsset;public int age;}
    [Serializable] sealed class CatalogEvidence
    {
        public string scope="Review-only France/coureur Ages I-V override; no production catalog installation.";
        public string sourceCatalogPath,sourceCatalogSha256,workerAssetPath=WorkerPath;
        public List<Selection> selections=new List<Selection>();
    }
    public static void Build()
    {
        string project=Directory.GetParent(Application.dataPath).FullName.Replace('\\','/');
        Require(project.Contains("/Builds/")&&!Directory.Exists(Path.Combine(project,".git")),"Use the existing ignored warm project");
        string app=Environment.GetEnvironmentVariable("FRONTIER_COUREUR149_APP");
        Require(!string.IsNullOrWhiteSpace(app),"Set FRONTIER_COUREUR149_APP");app=Path.GetFullPath(app).Replace('\\','/');
        Require(app.Contains("/Builds/AssetResearch149/Native/")&&app.EndsWith("CoureurWork149.app",StringComparison.Ordinal),"Use the single disposable CoureurWork149.app path");
        string scenePath=Environment.GetEnvironmentVariable("FRONTIER_COUREUR149_SCENE")??"Assets/Frontier/Scenes/FrontierSkirmish.unity";
        Require(File.Exists(scenePath),"Prepared normal scene missing: "+scenePath);
        var source=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");var worker=AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(WorkerPath);
        NativeCoureurWork149.RequireAsset(worker);Require(source!=null,"Existing installed catalog required");
        string sourcePath=AssetDatabase.GetAssetPath(source),sourceSha=Sha(sourcePath);
        var evidence=new CatalogEvidence{sourceCatalogPath=sourcePath,sourceCatalogSha256=sourceSha};
        Directory.CreateDirectory(Root);AssetDatabase.Refresh();
        var catalog=AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(Root+"/ReviewCatalog.asset");
        if(catalog==null){catalog=ScriptableObject.CreateInstance<SkinnedUnitCatalog>();AssetDatabase.CreateAsset(catalog,Root+"/ReviewCatalog.asset");}
        catalog.name="Coureur149 review-only catalog";
        catalog.entries=source.entries.Where(e=>e!=null&&!(e.unitId=="coureur"&&e.civilization=="france"))
            .Select(e=>new SkinnedUnitCatalog.Entry{unitId=e.unitId,civilization=e.civilization,minAge=e.minAge,maxAge=e.maxAge,asset=e.asset})
            .Concat(new[]{new SkinnedUnitCatalog.Entry{unitId="coureur",civilization="france",minAge=1,maxAge=5,asset=worker}}).ToArray();
        catalog.Rebuild();
        var pairs=source.entries.Where(e=>e!=null).Select(e=>(e.unitId,civilization:e.civilization??""))
            .Concat(new[]{("coureur","france"),("coureur","coast"),("coureur","ottoman"),("coureur","river"),("musketeer","france"),("musketeer","coast"),("janissary","ottoman")}).Distinct();
        foreach(var pair in pairs)for(int age=1;age<=5;age++)
        {
            var original=source.Resolve(pair.Item1,pair.Item2,age);var replacement=catalog.Resolve(pair.Item1,pair.Item2,age);
            bool replaced=pair.Item1=="coureur"&&pair.Item2=="france";
            Require(replacement==(replaced?worker:original),"Unexpected catalog change: "+pair+" age "+age);
            evidence.selections.Add(new Selection{unit=pair.Item1,civilization=pair.Item2,age=age,originalAsset=original==null?"procedural":AssetDatabase.GetAssetPath(original),reviewAsset=replacement==null?"procedural":AssetDatabase.GetAssetPath(replacement)});
        }
        EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Single);
        // Scene replacement can unload assets referenced only by editor locals.
        source=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");worker=AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(WorkerPath);
        catalog=AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(Root+"/ReviewCatalog.asset");NativeCoureurWork149.RequireAsset(worker);
        Require(source!=null&&catalog!=null,"Review catalogs must survive scene setup");
        var game=UnityEngine.Object.FindAnyObjectByType<GameController>();Require(game!=null,"Normal scene has no GameController");
        foreach(var component in game.GetComponents<MonoBehaviour>())if(component!=null&&(component.GetType().Name.Contains("Review")||component.GetType().Name.StartsWith("NativeFrench",StringComparison.Ordinal)||component is NativeCoureurWork149))UnityEngine.Object.DestroyImmediate(component);
        var review=game.gameObject.AddComponent<NativeCoureurWork149>();review.sourceCatalog=source;review.reviewCatalog=catalog;review.expectedWorker=worker;review.catalogEvidence=JsonUtility.ToJson(evidence,true);
        review.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/NotoSans-Regular.ttf");
        string runtimePath=AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(review));
        string builderPath=AssetDatabase.FindAssets("BuildCoureurWork149 t:MonoScript").Select(AssetDatabase.GUIDToAssetPath).Single(p=>Path.GetFileName(p)=="BuildCoureurWork149.cs");
        using(var hash=SHA256.Create())review.toolSha256=Hex(hash.ComputeHash(Encoding.UTF8.GetBytes(File.ReadAllText(runtimePath)+"\n"+File.ReadAllText(builderPath))));
        EditorSceneManager.SaveScene(game.gameObject.scene,Root+"/CoureurWork149.unity");
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=false;
        AssetDatabase.SaveAssets();Require(Sha(sourcePath)==sourceSha,"Source catalog changed during setup");Directory.CreateDirectory(Path.GetDirectoryName(app));
        var built=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Root+"/CoureurWork149.unity"},locationPathName=app,target=BuildTarget.StandaloneOSX,options=BuildOptions.Development});
        Require(built.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Coureur149 review build failed");Require(Sha(sourcePath)==sourceSha,"Source catalog changed during build");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(app),"catalog-build.json"),JsonUtility.ToJson(evidence,true));Debug.Log("COUREUR149_BUILD_PASS "+app);
    }
    static string Sha(string path){using(var hash=SHA256.Create())using(var file=File.OpenRead(path))return Hex(hash.ComputeHash(file));}
    static string Hex(byte[] data)=>BitConverter.ToString(data).Replace("-","").ToLowerInvariant();
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
#endif
