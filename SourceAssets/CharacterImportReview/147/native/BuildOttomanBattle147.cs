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
public static class BuildOttomanBattle147
{
    const string Root = "Assets/Review147/Native";
    const string JanissaryPath = "Assets/Review147/Janissary147.asset";
    const string FrenchPath = "Assets/Review143/Baked/FrenchComplete.asset";
    [Serializable] sealed class Selection
    { public string unit, civilization, originalAsset, reviewAsset; public int age; }
    [Serializable] sealed class CatalogEvidence
    {
        public string scope = "Review-only costume override for Ottoman janissary in ages 2-5; age IV used in the encounter. This is a cross-era visual fixture, not a historical era claim or production installation.";
        public string sourceCatalogPath, sourceCatalogSha256, janissaryAssetPath = JanissaryPath, frenchAssetPath = FrenchPath;
        public List<Selection> selections = new List<Selection>();
    }

    public static void Build()
    {
        string project = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
        Require(project.Contains("/Builds/") && !Directory.Exists(Path.Combine(project, ".git")), "Build only in the ignored warm project");
        string app = Environment.GetEnvironmentVariable("FRONTIER_OTTOMAN147_APP");
        Require(!string.IsNullOrWhiteSpace(app), "Set FRONTIER_OTTOMAN147_APP to Builds/AssetResearch147/Native/OttomanBattle147.app");
        app = Path.GetFullPath(app).Replace('\\', '/');
        Require(app.Contains("/Builds/AssetResearch147/Native/") && app.EndsWith("OttomanBattle147.app", StringComparison.Ordinal), "Use the single disposable 147 Native app path");
        string scenePath = Environment.GetEnvironmentVariable("FRONTIER_OTTOMAN147_SCENE") ?? "Assets/Frontier/Scenes/FrontierSkirmish.unity";
        Require(File.Exists(scenePath), "Prepared normal game scene missing: " + scenePath);
        var source = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
        var janissary = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(JanissaryPath);
        var french = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(FrenchPath);
        NativeOttomanBattle147.RequireAsset(janissary, true); NativeOttomanBattle147.RequireAsset(french, false);
        Require(source != null && source.Resolve("musketeer", "france", 4) == french, "Expected installed French 143 age-IV asset");
        string sourcePath = AssetDatabase.GetAssetPath(source), sourceSha = Sha(sourcePath);
        var evidence = new CatalogEvidence { sourceCatalogPath = sourcePath, sourceCatalogSha256 = sourceSha };
        Directory.CreateDirectory(Root); AssetDatabase.Refresh();
        var catalog = AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(Root + "/ReviewCatalog.asset");
        if (catalog == null) { catalog = ScriptableObject.CreateInstance<SkinnedUnitCatalog>(); AssetDatabase.CreateAsset(catalog, Root + "/ReviewCatalog.asset"); }
        catalog.name = "Ottoman147 review-only catalog";
        catalog.entries = source.entries.Where(e => e != null)
            .Select(e => new SkinnedUnitCatalog.Entry { unitId = e.unitId, civilization = e.civilization, minAge = e.minAge, maxAge = e.maxAge, asset = e.asset })
            .Concat(Enumerable.Range(2, 4).Select(age => new SkinnedUnitCatalog.Entry { unitId = "janissary", civilization = "ottoman", minAge = age, maxAge = age, asset = janissary })).ToArray();
        catalog.Rebuild();
        var pairs = source.entries.Where(e => e != null).Select(e => (e.unitId, civilization: e.civilization ?? ""))
            .Concat(new[] { ("janissary", "ottoman"), ("musketeer", "france"), ("musketeer", "coast") }).Distinct();
        foreach (var pair in pairs) for (int age = 1; age <= 5; age++)
        {
            var old = source.Resolve(pair.Item1, pair.Item2, age); var replacement = catalog.Resolve(pair.Item1, pair.Item2, age);
            bool overridden = pair.Item1 == "janissary" && pair.Item2 == "ottoman" && age >= 2;
            Require(replacement == (overridden ? janissary : old), "Unexpected review catalog change: " + pair + " age " + age);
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
        NativeOttomanBattle147.RequireAsset(janissary, true); NativeOttomanBattle147.RequireAsset(french, false);
        Require(source != null && catalog != null, "Review catalogs must survive scene setup");
        var game = UnityEngine.Object.FindAnyObjectByType<GameController>(); Require(game != null, "Normal game scene has no GameController");
        foreach (var component in game.GetComponents<MonoBehaviour>())
            if (component != null && (component.GetType().Name.Contains("Review") || component.GetType().Name.StartsWith("NativeFrenchBattle", StringComparison.Ordinal) || component is NativeOttomanBattle147))
                UnityEngine.Object.DestroyImmediate(component);
        var review = game.gameObject.AddComponent<NativeOttomanBattle147>();
        review.sourceCatalog = source; review.reviewCatalog = catalog; review.expectedJanissary = janissary; review.expectedFrench = french;
        review.catalogEvidence = JsonUtility.ToJson(evidence, true);
        review.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/NotoSans-Regular.ttf");
        string runtimePath = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(review));
        string builderPath = AssetDatabase.FindAssets("BuildOttomanBattle147 t:MonoScript").Select(AssetDatabase.GUIDToAssetPath).Single(p => Path.GetFileName(p) == "BuildOttomanBattle147.cs");
        using (var hash = SHA256.Create()) review.toolSha256 = Hex(hash.ComputeHash(Encoding.UTF8.GetBytes(File.ReadAllText(runtimePath) + "\n" + File.ReadAllText(builderPath))));
        EditorSceneManager.SaveScene(game.gameObject.scene, Root + "/OttomanBattle147.unity");
        UnityEditor.PlayerSettings.defaultScreenWidth = 1280; UnityEditor.PlayerSettings.defaultScreenHeight = 720;
        UnityEditor.PlayerSettings.fullScreenMode = FullScreenMode.Windowed; UnityEditor.PlayerSettings.resizableWindow = false;
        AssetDatabase.SaveAssets(); Require(Sha(sourcePath) == sourceSha, "Production catalog changed during review build setup");
        Directory.CreateDirectory(Path.GetDirectoryName(app));
        var built = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Root + "/OttomanBattle147.unity" }, locationPathName = app,
            target = BuildTarget.StandaloneOSX, options = BuildOptions.Development });
        Require(built.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded, "Ottoman147 review build failed");
        Require(Sha(sourcePath) == sourceSha, "Production catalog changed during build");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(app), "catalog-build.json"), JsonUtility.ToJson(evidence, true));
        Debug.Log("OTTOMAN147_BUILD_PASS " + app);
    }
    static string Sha(string path) { using (var hash = SHA256.Create()) using (var file = File.OpenRead(path)) return Hex(hash.ComputeHash(file)); }
    static string Hex(byte[] data) => BitConverter.ToString(data).Replace("-", "").ToLowerInvariant();
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
