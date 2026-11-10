using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Frontier;
using Frontier.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Copy into an Editor directory only in the disposable warm review project.
// Root owns Unity execution. This helper does not synchronize/import art or code.
public static class BuildVegetationReview142
{
    public static void Build()
    {
        string app = Environment.GetEnvironmentVariable("FRONTIER_VEGETATION_APP");
        if (string.IsNullOrWhiteSpace(app)) throw new InvalidOperationException("FRONTIER_VEGETATION_APP is required");
        app = Path.GetFullPath(app);
        Directory.CreateDirectory(Path.GetDirectoryName(app));
        string scene = Environment.GetEnvironmentVariable("FRONTIER_VEGETATION_BASE_SCENE");
        if (string.IsNullOrWhiteSpace(scene))
            scene = File.Exists("Assets/EnvironmentReview140/EnvironmentReview140.unity")
                ? "Assets/EnvironmentReview140/EnvironmentReview140.unity" : "Assets/Frontier/Scenes/FrontierSkirmish.unity";
        if (!File.Exists(scene)) BuildTools.Prepare();
        if (!File.Exists(scene)) throw new FileNotFoundException("Review base scene missing", scene);
        EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
        var game = UnityEngine.Object.FindAnyObjectByType<GameController>();
        if (game == null) throw new InvalidOperationException("Review scene has no GameController");
        // Remove only review drivers, so the old four-view or character capture
        // coroutine cannot run alongside this two-view review.
        foreach (var driver in game.GetComponents<MonoBehaviour>())
            if (driver != null && driver.GetType().Name.StartsWith("Native", StringComparison.Ordinal) &&
                driver.GetType().Name.Contains("Review")) UnityEngine.Object.DestroyImmediate(driver);
        var review = game.gameObject.AddComponent<NativeVegetationReview142>();
        string runtimeSource = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(review));
        string editorSource = AssetDatabase.FindAssets("BuildVegetationReview142 t:MonoScript")
            .Select(AssetDatabase.GUIDToAssetPath).First(p => Path.GetFileName(p) == "BuildVegetationReview142.cs");
        using (var sha = SHA256.Create())
            review.toolSha256 = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(
                File.ReadAllText(runtimeSource) + "\n" + File.ReadAllText(editorSource)))).Replace("-", "").ToLowerInvariant();
        review.baseScene = scene;
        const string destination = "Assets/VegetationReview142/VegetationReview142.unity";
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        EditorSceneManager.SaveScene(game.gameObject.scene, destination);
        UnityEditor.PlayerSettings.defaultScreenWidth = 1280;
        UnityEditor.PlayerSettings.defaultScreenHeight = 720;
        UnityEditor.PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        UnityEditor.PlayerSettings.resizableWindow = false;
        AssetDatabase.SaveAssets();
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { destination }, locationPathName = app,
            target = BuildTarget.StandaloneOSX, options = BuildOptions.Development
        });
        if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new InvalidOperationException("Vegetation review build failed: " + result.summary.result);
        Debug.Log("VEGETATION142_BUILD_OK " + app + " tool=" + review.toolSha256);
    }
}
