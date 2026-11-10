using System;
using System.IO;
using Frontier;
using Frontier.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildMeleeReview138
{
    public static void Build()
    {
        var asset=AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>("Assets/Review138/Baked/BritishComplete.asset");
        if(asset==null||!asset.IsUsable(out _))throw new Exception("Bake the British contact-corrected asset first");
        asset.blendSeconds=.08f;EditorUtility.SetDirty(asset);
        // This generated catalog is in the disposable project only. Restricted
        // animation binaries and their dependencies must not enter public Git.
        const string catalogPath="Assets/Review137/Resources/UnitVisuals/SkinnedUnits.asset";
        Directory.CreateDirectory(Path.GetDirectoryName(catalogPath));AssetDatabase.Refresh();
        var catalog=ScriptableObject.CreateInstance<SkinnedUnitCatalog>();
        catalog.entries=new[]{new SkinnedUnitCatalog.Entry{civilization="coast",unitId="musketeer",asset=asset}};
        AssetDatabase.DeleteAsset(catalogPath);AssetDatabase.CreateAsset(catalog,catalogPath);AssetDatabase.SaveAssets();
        BuildTools.Prepare();
        var game=UnityEngine.Object.FindFirstObjectByType<GameController>();
        var review=game.gameObject.AddComponent<BritishMeleeReview138>();
        review.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/NotoSans-Regular.ttf");
        EditorSceneManager.SaveScene(game.gameObject.scene,"Assets/Review138/BritishMelee.unity");
        string app=Environment.GetEnvironmentVariable("FRONTIER_MELEE_APP");
        if(string.IsNullOrEmpty(app))throw new Exception("FRONTIER_MELEE_APP is required");
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Review138/BritishMelee.unity"},locationPathName=app,target=BuildTarget.StandaloneOSX,options=BuildOptions.Development});
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Skirmish review build failed");
        Debug.Log("MELEE_REVIEW138_BUILD_OK");
    }
}
