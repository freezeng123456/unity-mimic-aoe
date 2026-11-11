#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Frontier;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One isolated native review app. This builder never installs a production catalog.
public static class BuildFrenchEarlyBattle148
{
    const string Root = "Assets/Review148/Native";
    const string JanissaryPath = "Assets/Review147/Janissary147.asset";
    const string FrenchPath = "Assets/Review148/FrenchEarly148.asset";
    [Serializable] sealed class Selection
    { public string unit, civilization, originalAsset, reviewAsset; public int age; }
    [Serializable] sealed class CatalogEvidence
    {
        public string scope = "Review-only French musketeer override in ages II-III; age II encounter. Installed late French and Janissary stay unchanged.";
        public string sourceCatalogPath, sourceCatalogSha256, janissaryAssetPath = JanissaryPath, frenchAssetPath = FrenchPath;
        public List<Selection> selections = new List<Selection>();
    }

    public static void Build()
    {
        string project = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
        Require(project.Contains("/Builds/") && !Directory.Exists(Path.Combine(project, ".git")), "Build only in the ignored warm project");
        string app = Environment.GetEnvironmentVariable("FRONTIER_FRENCH_EARLY148_APP");
        Require(!string.IsNullOrWhiteSpace(app), "Set FRONTIER_FRENCH_EARLY148_APP to Builds/AssetResearch148/Native/FrenchEarlyBattle148.app");
        app = Path.GetFullPath(app).Replace('\\', '/');
        Require(app.Contains("/Builds/AssetResearch148/Native/") && app.EndsWith("FrenchEarlyBattle148.app", StringComparison.Ordinal), "Use the single disposable 147 Native app path");
        string scenePath = Environment.GetEnvironmentVariable("FRONTIER_FRENCH_EARLY148_SCENE") ?? "Assets/Frontier/Scenes/FrontierSkirmish.unity";
        Require(File.Exists(scenePath), "Prepared normal game scene missing: " + scenePath);
        var source = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
        var janissary = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(JanissaryPath);
        var french = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(FrenchPath);
        NativeFrenchEarlyBattle148.RequireAsset(janissary, true); NativeFrenchEarlyBattle148.RequireAsset(french, true);
        Require(source != null && source.Resolve("janissary", "ottoman", 2) == janissary, "Expected installed Janissary147 asset");
        string sourcePath = AssetDatabase.GetAssetPath(source), sourceSha = Sha(sourcePath);
        var evidence = new CatalogEvidence { sourceCatalogPath = sourcePath, sourceCatalogSha256 = sourceSha };
        Directory.CreateDirectory(Root); AssetDatabase.Refresh();
        var catalog = AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(Root + "/ReviewCatalog.asset");
        if (catalog == null) { catalog = ScriptableObject.CreateInstance<SkinnedUnitCatalog>(); AssetDatabase.CreateAsset(catalog, Root + "/ReviewCatalog.asset"); }
        catalog.name = "French early148 review-only catalog";
        catalog.entries = source.entries.Where(e => e != null)
            .Select(e => new SkinnedUnitCatalog.Entry { unitId = e.unitId, civilization = e.civilization, minAge = e.minAge, maxAge = e.maxAge, asset = e.asset })
            .Concat(new[] { new SkinnedUnitCatalog.Entry { unitId = "musketeer", civilization = "france", minAge = 2, maxAge = 3, asset = french } }).ToArray();
        catalog.Rebuild();
        var pairs = source.entries.Where(e => e != null).Select(e => (e.unitId, civilization: e.civilization ?? ""))
            .Concat(new[] { ("janissary", "ottoman"), ("musketeer", "france"), ("musketeer", "coast") }).Distinct();
        foreach (var pair in pairs) for (int age = 1; age <= 5; age++)
        {
            var old = source.Resolve(pair.Item1, pair.Item2, age); var replacement = catalog.Resolve(pair.Item1, pair.Item2, age);
            bool overridden = pair.Item1 == "musketeer" && pair.Item2 == "france" && age >= 2 && age <= 3;
            Require(replacement == (overridden ? french : old), "Unexpected review catalog change: " + pair + " age " + age);
            evidence.selections.Add(new Selection { unit = pair.Item1, civilization = pair.Item2, age = age,
                originalAsset = old == null ? "procedural" : AssetDatabase.GetAssetPath(old), reviewAsset = replacement == null ? "procedural" : AssetDatabase.GetAssetPath(replacement) });
        }
        EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        // Opening a scene may unload assets held only by Editor locals.
        source = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
        janissary = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(JanissaryPath);
        french = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(FrenchPath);
        catalog = AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(Root + "/ReviewCatalog.asset");
        NativeFrenchEarlyBattle148.RequireAsset(janissary, true); NativeFrenchEarlyBattle148.RequireAsset(french, true);
        Require(source != null && catalog != null, "Review catalogs must survive scene setup");
        var game = UnityEngine.Object.FindAnyObjectByType<GameController>(); Require(game != null, "Normal game scene has no GameController");
        foreach (var component in game.GetComponents<MonoBehaviour>())
            if (component != null && (component.GetType().Name.Contains("Review") || component.GetType().Name.StartsWith("NativeFrenchBattle", StringComparison.Ordinal) || component is NativeFrenchEarlyBattle148))
                UnityEngine.Object.DestroyImmediate(component);
        var review = game.gameObject.AddComponent<NativeFrenchEarlyBattle148>();
        review.sourceCatalog = source; review.reviewCatalog = catalog; review.expectedJanissary = janissary; review.expectedFrench = french;
        review.catalogEvidence = JsonUtility.ToJson(evidence, true);
        review.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/NotoSans-Regular.ttf");
        string runtimePath = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(review));
        string builderPath = AssetDatabase.FindAssets("BuildFrenchEarlyBattle148 t:MonoScript").Select(AssetDatabase.GUIDToAssetPath).Single(p => Path.GetFileName(p) == "BuildFrenchEarlyBattle148.cs");
        using (var hash = SHA256.Create()) review.toolSha256 = Hex(hash.ComputeHash(Encoding.UTF8.GetBytes(File.ReadAllText(runtimePath) + "\n" + File.ReadAllText(builderPath))));
        EditorSceneManager.SaveScene(game.gameObject.scene, Root + "/FrenchEarlyBattle148.unity");
        UnityEditor.PlayerSettings.defaultScreenWidth = 1280; UnityEditor.PlayerSettings.defaultScreenHeight = 720;
        UnityEditor.PlayerSettings.fullScreenMode = FullScreenMode.Windowed; UnityEditor.PlayerSettings.resizableWindow = false;
        AssetDatabase.SaveAssets(); Require(Sha(sourcePath) == sourceSha, "Production catalog changed during review build setup");
        Directory.CreateDirectory(Path.GetDirectoryName(app));
        var built = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Root + "/FrenchEarlyBattle148.unity" }, locationPathName = app,
            target = BuildTarget.StandaloneOSX, options = BuildOptions.Development });
        Require(built.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded, "Ottoman147 review build failed");
        Require(Sha(sourcePath) == sourceSha, "Production catalog changed during build");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(app), "catalog-build.json"), JsonUtility.ToJson(evidence, true));
        Debug.Log("FRENCH_EARLY148_BUILD_PASS " + app);
    }
    static string Sha(string path) { using (var hash = SHA256.Create()) using (var file = File.OpenRead(path)) return Hex(hash.ComputeHash(file)); }
    static string Hex(byte[] data) => BitConverter.ToString(data).Replace("-", "").ToLowerInvariant();
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
