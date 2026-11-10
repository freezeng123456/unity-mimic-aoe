using System;
using System.IO;
using Frontier;
using Frontier.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Copy this file to an Editor directory in the warm disposable review project.
// BuildTools.Prepare writes project settings and a scene; never run this helper
// in the production checkout merely to inspect a screenshot.
public static class BuildEnvironmentReview140
{
    public static void Build()
    {
        string app = Environment.GetEnvironmentVariable("FRONTIER_ENV_APP");
        if (string.IsNullOrWhiteSpace(app)) throw new InvalidOperationException("FRONTIER_ENV_APP is required");
        app = Path.GetFullPath(app);
        Directory.CreateDirectory(Path.GetDirectoryName(app));
        BuildTools.Prepare();
        var game = UnityEngine.Object.FindAnyObjectByType<GameController>();
        if (game == null) throw new InvalidOperationException("Prepared review scene has no GameController");
        game.gameObject.AddComponent<NativeEnvironmentReview140>();
        const string scene = "Assets/EnvironmentReview140/EnvironmentReview140.unity";
        Directory.CreateDirectory(Path.GetDirectoryName(scene));
        EditorSceneManager.SaveScene(game.gameObject.scene, scene);
        UnityEditor.PlayerSettings.defaultScreenWidth = 1280;
        UnityEditor.PlayerSettings.defaultScreenHeight = 720;
        UnityEditor.PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        UnityEditor.PlayerSettings.resizableWindow = false;
        AssetDatabase.SaveAssets();
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        { scenes = new[] { scene }, locationPathName = app, target = BuildTarget.StandaloneOSX, options = BuildOptions.Development });
        if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new InvalidOperationException("Environment review build failed: " + result.summary.result);
        Debug.Log("ENVIRONMENT140_BUILD_OK " + app);
    }
}
