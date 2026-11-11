using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using Frontier;
using UnityEditor;
using UnityEngine;

// Copies only referenced French art into the ignored local pack. The combined
// catalog keeps British assets in their existing location and preserves GUIDs.
public static class InstallFrench143
{
    const string AssetPath = "Assets/Review143/Baked/FrenchComplete.asset";
    const string CatalogPath = "Assets/Review137/Resources/UnitVisuals/SkinnedUnits.asset";
    [Serializable] sealed class Item { public string source, path, sha256; public long bytes; }
    [Serializable] sealed class Receipt
    {
        public string scope = "Local French art and combined catalog; restricted ranged motion binaries remain outside public Git";
        public string project, catalog, frenchAsset;
        public int minAge = 4, motions;
        public List<Item> files = new List<Item>();
    }
    public static void Run()
    {
        var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(AssetPath);
        var catalog = AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(CatalogPath);
        if (catalog == null || asset == null || !asset.IsUsable(out _)) throw new Exception("Verified French asset and existing catalog required");
        var british = catalog.Resolve("musketeer", "coast", 2);
        if (british == null) throw new Exception("Preserve the installed British asset");
        var entries = (catalog.entries ?? Array.Empty<SkinnedUnitCatalog.Entry>()).Where(e =>
            e == null || e.unitId != "musketeer" || e.civilization != "france" || e.minAge != 4).ToList();
        entries.Add(new SkinnedUnitCatalog.Entry { unitId = "musketeer", civilization = "france", minAge = 4, asset = asset });
        catalog.entries = entries.ToArray(); catalog.Rebuild();
        for (int age = 1; age <= 5; age++)
        {
            if ((catalog.Resolve("musketeer", "france", age) == asset) != (age >= 4)) throw new Exception("French era selection failed");
            if (catalog.Resolve("musketeer", "coast", age) != british) throw new Exception("British catalog changed");
            if (catalog.Resolve("janissary", "ottoman", age) == asset) throw new Exception("French asset leaked to Ottomans");
        }
        foreach (var motion in asset.motions)
        {
            var parent = new GameObject("French installed motion check"); var actor = asset.Create(parent.transform, 0);
            actor.ResetPlayback(0, 31);
            actor.Apply(new AnimationPose { state = motion.state, actionPhase = .5f, death = .5f,
                melee = motion.variant == SkinnedUnitAsset.Variant.Melee }, .1f);
            if (actor.UsingFallbackIdle || actor.CurrentState != motion.state || actor.CurrentVariant != motion.variant)
                throw new Exception("French installed motion missing " + motion.state + "/" + motion.variant);
            if (actor.Muzzle == null) throw new Exception("French rifle muzzle missing");
            foreach (var renderer in actor.GetComponentsInChildren<Renderer>())
                if (renderer.sharedMaterials.Any(m => m == null || m.shader == null)) throw new Exception("Missing French material");
            actor.SendMessage("OnDestroy", SendMessageOptions.DontRequireReceiver); UnityEngine.Object.DestroyImmediate(parent);
        }
        EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        string project = Environment.GetEnvironmentVariable("FRONTIER_LOCAL_ART_PROJECT");
        string output = Environment.GetEnvironmentVariable("FRONTIER_LOCAL_ART_RECEIPT");
        if (string.IsNullOrWhiteSpace(project) || string.IsNullOrWhiteSpace(output)) throw new Exception("FRONTIER_LOCAL_ART_PROJECT and FRONTIER_LOCAL_ART_RECEIPT are required");
        project = Path.GetFullPath(project);
        if (project == Path.GetFullPath(".")) throw new Exception("Export from the warm review project to the main project");
        var result = new Receipt { project = project, frenchAsset = AssetPath, catalog = CatalogPath, motions = asset.motions.Length };
        foreach (string source in AssetDatabase.GetDependencies(AssetPath, true).Where(p => p.StartsWith("Assets/Review", StringComparison.Ordinal)).OrderBy(p => p))
        {
            if (!File.Exists(source)) continue;
            foreach (string file in new[] { source, source + ".meta" })
                Copy(file, "Assets/LocalArt/French/" + file.Substring("Assets/".Length), project, result);
        }
        string destinationCatalog = "Assets/LocalArt/British/Review137/Resources/UnitVisuals/SkinnedUnits.asset";
        if (!File.Exists(Path.Combine(project, destinationCatalog))) throw new Exception("Expected existing local British catalog");
        Copy(CatalogPath, destinationCatalog, project, result);
        Copy(CatalogPath + ".meta", destinationCatalog + ".meta", project, result);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
        File.WriteAllText(output, JsonUtility.ToJson(result, true));
        Debug.Log("FRENCH143_INSTALLED_PASS motions=" + asset.motions.Length + " files=" + result.files.Count + " bytes=" + result.files.Sum(f => f.bytes));
    }
    static void Copy(string source, string relative, string project, Receipt result)
    {
        if (!File.Exists(source)) throw new Exception("Missing local art dependency " + source);
        string destination = Path.Combine(project, relative); Directory.CreateDirectory(Path.GetDirectoryName(destination));
        File.Copy(source, destination, true);
        var bytes = File.ReadAllBytes(destination);
        using (var hash = SHA256.Create()) result.files.Add(new Item { source = source, path = relative, bytes = bytes.LongLength,
            sha256 = BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() });
        if (!File.ReadAllBytes(source).SequenceEqual(bytes)) throw new Exception("Local copy readback failed");
    }
}
