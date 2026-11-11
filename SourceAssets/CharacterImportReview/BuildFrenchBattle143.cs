using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Frontier;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Disposable warm project only. The catalog/complete French asset must already
// be installed; this builder does not edit an asset, catalog, rule or importer.
public static class BuildFrenchBattle143
{
    public static void Build()
    {
        string app = Environment.GetEnvironmentVariable("FRONTIER_FRENCH_BATTLE_APP");
        if (string.IsNullOrWhiteSpace(app)) throw new InvalidOperationException("FRONTIER_FRENCH_BATTLE_APP is required");
        string sourceScene = Environment.GetEnvironmentVariable("FRONTIER_FRENCH_BATTLE_SCENE");
        if (string.IsNullOrWhiteSpace(sourceScene)) sourceScene = "Assets/Frontier/Scenes/FrontierSkirmish.unity";
        if (!File.Exists(sourceScene)) throw new FileNotFoundException("A prepared normal game scene is required", sourceScene);
        var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
        var late = NativeFrenchBattle143.ResolveAge(catalog, 4);
        NativeFrenchBattle143.RequireCompleteAsset(late);
        var installed = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>("Assets/Review143/Baked/FrenchComplete.asset");
        if (installed == null || late != installed) throw new InvalidOperationException("Age-4 France must resolve installed Review143/Baked/FrenchComplete.asset");
        var early = NativeFrenchBattle143.ResolveAge(catalog, 2);
        if (early == late || early != null && early.prefab == late.prefab)
            throw new InvalidOperationException("France age 2 incorrectly resolves the late French model");
        EditorSceneManager.OpenScene(sourceScene, OpenSceneMode.Single);
        var game = UnityEngine.Object.FindAnyObjectByType<GameController>();
        if (game == null) throw new InvalidOperationException("Normal scene has no GameController");
        foreach (var component in game.GetComponents<MonoBehaviour>())
            if (component != null && (component.GetType().Name.Contains("Review") || component is NativeFrenchBattle143))
                UnityEngine.Object.DestroyImmediate(component);
        var review = game.gameObject.AddComponent<NativeFrenchBattle143>();
        review.expectedLateAsset = late;
        review.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/NotoSans-Regular.ttf");
        string nativePath = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(review));
        string builderPath = AssetDatabase.FindAssets("BuildFrenchBattle143 t:MonoScript").Select(AssetDatabase.GUIDToAssetPath)
            .First(p => Path.GetFileName(p) == "BuildFrenchBattle143.cs");
        using (var sha = SHA256.Create()) review.toolSha256 = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(
            File.ReadAllText(nativePath) + "\n" + File.ReadAllText(builderPath)))).Replace("-", "").ToLowerInvariant();
        const string scene = "Assets/Review143/FrenchBattle143.unity";
        Directory.CreateDirectory(Path.GetDirectoryName(scene));
        EditorSceneManager.SaveScene(game.gameObject.scene, scene);
        UnityEditor.PlayerSettings.defaultScreenWidth = 1280;
        UnityEditor.PlayerSettings.defaultScreenHeight = 720;
        UnityEditor.PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        UnityEditor.PlayerSettings.resizableWindow = false;
        AssetDatabase.SaveAssets();
        app = Path.GetFullPath(app); Directory.CreateDirectory(Path.GetDirectoryName(app));
        var built = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { scene }, locationPathName = app,
            target = BuildTarget.StandaloneOSX, options = BuildOptions.Development });
        if (built.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new InvalidOperationException("French battle build failed: " + built.summary.result);
        Debug.Log("FRENCH_BATTLE143_BUILD_OK " + app);
    }
}
