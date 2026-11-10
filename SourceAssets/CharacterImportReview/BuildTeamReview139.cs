using System;
using System.IO;
using Frontier;
using Frontier.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Copy to an ignored Editor directory. Never copies licensed art into public source.
public static class BuildTeamReview139
{
    public static void Build()
    {
        ConfigureBritishTeam139.Run();
        var catalog=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
        if(catalog==null||catalog.Resolve("musketeer","coast")==null)throw new Exception("British local catalog required");
        BuildTools.Prepare();
        var game=UnityEngine.Object.FindFirstObjectByType<GameController>();
        game.gameObject.AddComponent<BritishTeamReview139>();
        Directory.CreateDirectory("Assets/Review139");
        EditorSceneManager.SaveScene(game.gameObject.scene,"Assets/Review139/BritishTeams.unity");
        string app=Environment.GetEnvironmentVariable("FRONTIER_TEAM_APP");
        if(string.IsNullOrEmpty(app))throw new Exception("FRONTIER_TEAM_APP is required");
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Review139/BritishTeams.unity"},locationPathName=app,target=BuildTarget.StandaloneOSX,options=BuildOptions.Development});
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Team review build failed");
        Debug.Log("TEAM139_BUILD_OK");
    }
}
