#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Frontier;
using UnityEditor;
using UnityEngine;

// Install only after the actual scene review. Restricted motion binaries stay
// in ignored LocalArt; existing shared assets are reused by GUID and byte hash.
public static class InstallFrenchEarly148
{
    const string AssetPath = "Assets/Review148/FrenchEarly148.asset";
    const string CatalogPath = "Assets/Review137/Resources/UnitVisuals/SkinnedUnits.asset";
    const string TargetCatalog = "Assets/LocalArt/British/Review137/Resources/UnitVisuals/SkinnedUnits.asset";
    [Serializable] sealed class Gate { public string status; public bool acceptedForLocalClient; }
    [Serializable] sealed class Item { public string source, target, sha256, action; public long bytes; }
    [Serializable] sealed class Receipt
    {
        public string status, project, sourceAsset = AssetPath, catalog = TargetCatalog;
        public int minAge = 2, maxAge = 3, motions;
        public string eraScope = "Flandre circa-1750-inspired French early infantry for ages II-III; late French IV-V remains unchanged";
        public List<Item> files = new List<Item>();
    }

    public static void Run()
    {
        string target = Path.GetFullPath(Required("FRONTIER_LOCAL_ART_PROJECT"));
        string output = Path.GetFullPath(Required("FRONTIER_LOCAL_ART_RECEIPT"));
        string gatePath = Path.GetFullPath(Required("FRONTIER_FRENCH_EARLY148_ACCEPTANCE"));
        if (!Application.dataPath.Contains("/Builds/") || target == Path.GetFullPath("."))
            throw new InvalidOperationException("Install from the isolated warm project into the main project");
        var gate = JsonUtility.FromJson<Gate>(File.ReadAllText(gatePath));
        if (gate == null || gate.status != "PASS" || !gate.acceptedForLocalClient)
            throw new InvalidOperationException("Actual scene and visual acceptance is required before installation");
        var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(AssetPath);
        var catalog = AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(CatalogPath);
        if (asset == null || catalog == null || !asset.IsUsable(out _) || asset.motions.Length != 9)
            throw new InvalidOperationException("Complete French early infantry and existing catalog are required");
        string destinationCatalog = Path.Combine(target, TargetCatalog);
        if (!File.Exists(destinationCatalog)) throw new FileNotFoundException("Existing local catalog missing", destinationCatalog);
        byte[] previousCatalogBytes = File.ReadAllBytes(destinationCatalog);
        byte[] previousCatalogMeta = File.ReadAllBytes(destinationCatalog + ".meta");
        var previous = catalog.entries;
        var british = Enumerable.Range(1, 5).Select(a => catalog.Resolve("musketeer", "coast", a)).ToArray();
        var french = Enumerable.Range(1, 5).Select(a => catalog.Resolve("musketeer", "france", a)).ToArray();
        var ottoman = Enumerable.Range(1, 5).Select(a => catalog.Resolve("janissary", "ottoman", a)).ToArray();
        var result = new Receipt { project = target, motions = asset.motions.Length };
        var guids = new Dictionary<string, string>();
        foreach (string meta in Directory.GetFiles(Path.Combine(target, "Assets"), "*.meta", SearchOption.AllDirectories))
        {
            string guid = GuidOf(meta); if (guid == null) continue;
            if (guids.ContainsKey(guid)) throw new InvalidOperationException("Duplicate existing GUID " + guid);
            guids.Add(guid, meta.Substring(0, meta.Length - 5));
        }
        // Resolve all destinations and verify shared dependencies before writing.
        var copies = new List<(string source, string destination)>();
        foreach (string source in AssetDatabase.GetDependencies(AssetPath, true)
            .Where(p => p.StartsWith("Assets/Review", StringComparison.Ordinal)).OrderBy(p => p))
        {
            if (!File.Exists(source)) continue;
            string guid = GuidOf(source + ".meta");
            if (guid == null) throw new InvalidOperationException("Missing source GUID " + source);
            if (guids.TryGetValue(guid, out string existing))
            {
                if (!File.Exists(existing) || Sha(source) != Sha(existing) || Sha(source + ".meta") != Sha(existing + ".meta"))
                    throw new InvalidOperationException("Existing shared GUID differs: " + source + " -> " + existing);
                result.files.Add(new Item { source = source, target = existing, action = "reused-existing-guid", bytes = new FileInfo(existing).Length, sha256 = Sha(existing) });
                continue;
            }
            string destination = Path.Combine(target, "Assets/LocalArt/FrenchEarly/" + source.Substring("Assets/".Length));
            if (File.Exists(destination) || File.Exists(destination + ".meta"))
                throw new InvalidOperationException("Unmatched existing destination " + destination);
            copies.Add((source, destination)); copies.Add((source + ".meta", destination + ".meta"));
        }
        foreach (var copy in copies) Copy(copy.source, copy.destination, result);
        try
        {
            var entries = (previous ?? Array.Empty<SkinnedUnitCatalog.Entry>()).Where(e =>
                e == null || e.unitId != "musketeer" || e.civilization != "france" || e.minAge != 2 || e.maxAge != 3).ToList();
            entries.Add(new SkinnedUnitCatalog.Entry { unitId = "musketeer", civilization = "france", minAge = 2, maxAge = 3, asset = asset });
            catalog.entries = entries.ToArray(); catalog.Rebuild();
            for (int age = 1; age <= 5; age++)
            {
                if (catalog.Resolve("musketeer", "coast", age) != british[age - 1] || catalog.Resolve("janissary", "ottoman", age) != ottoman[age - 1])
                    throw new InvalidOperationException("Existing British or Ottoman appearance changed");
                if (catalog.Resolve("musketeer", "france", age) != (age >= 2 && age <= 3 ? asset : french[age - 1]))
                    throw new InvalidOperationException("French early/late age selection failed");
                if (catalog.Resolve("musketeer", "ottoman", age) == asset)
                    throw new InvalidOperationException("French appearance leaked to another civilization");
            }
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            Copy(CatalogPath, destinationCatalog, result);
            Copy(CatalogPath + ".meta", destinationCatalog + ".meta", result);
            result.status = "PASS";
        }
        catch
        {
            File.WriteAllBytes(destinationCatalog, previousCatalogBytes);
            File.WriteAllBytes(destinationCatalog + ".meta", previousCatalogMeta);
            catalog.entries = previous; catalog.Rebuild(); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets(); throw;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output, JsonUtility.ToJson(result, true));
        Debug.Log("FRENCH_EARLY148_INSTALLED_PASS files=" + result.files.Count + " receipt=" + output);
    }

    static string Required(string key) => Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException("Missing " + key);
    static string GuidOf(string path)
    {
        var match = Regex.Match(File.ReadAllText(path), "^guid: ([a-f0-9]{32})$", RegexOptions.Multiline);
        return match.Success ? match.Groups[1].Value : null;
    }
    static string Sha(string path)
    { using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant(); }
    static void Copy(string source, string destination, Receipt result)
    {
        string hash = Sha(source); Directory.CreateDirectory(Path.GetDirectoryName(destination));
        File.Copy(source, destination, true);
        if (Sha(destination) != hash) throw new IOException("Copy readback mismatch " + destination);
        result.files.Add(new Item { source = source, target = destination, action = "copied", bytes = new FileInfo(destination).Length, sha256 = hash });
    }
}
#endif
