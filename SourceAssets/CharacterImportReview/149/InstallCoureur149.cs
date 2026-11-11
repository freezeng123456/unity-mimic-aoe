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

// Run from the ignored warm Editor only after explicit local-client acceptance.
// Existing GUIDs are reused byte-for-byte; only the actual Review149 dependency
// closure is installed. Package dependencies remain package-manager owned.
public static class InstallCoureur149
{
    const string AssetPath = "Assets/Review149/CoureurWorker149.asset";
    const string ReviewRoot = "Assets/Review149/";
    const string InstallRoot = "Assets/LocalArt/Coureur/Review149/";
    const string ResourceCatalog = "UnitVisuals/SkinnedUnits";
    [Serializable] sealed class Gate { public string status, sourceAssetSha256; public bool acceptedForLocalClient; }
    [Serializable] sealed class Item
    {
        public string source, sourceFile, target, guid, sha256, metaSha256, action;
        public long bytes;
    }
    [Serializable] sealed class Entry
    {
        public bool isNull; public string unit, civilization, assetGuid; public int minAge, maxAge; public long assetFileId;
    }
    [Serializable] sealed class Selection
    {
        public string unit, civilization, beforeAsset, afterAsset; public int age;
    }
    [Serializable] sealed class Receipt
    {
        public string status = "FAIL", error, utc, project, warmProject, sourceAsset = AssetPath, installedAsset;
        public string acceptancePath, acceptanceSha256, sourceCatalog, targetCatalog, catalogGuid, catalogBeforeSha256, catalogAfterSha256, catalogMetaSha256;
        public string scope = "Install accepted France/coureur Ages I-V only. Preserve every previous catalog entry. Copy only new Review149 dependencies; reuse matching shared GUIDs. Packages and engine builtins are external dependencies.";
        public int minAge = 1, maxAge = 5, motions, equipment, newAssets, reusedAssets;
        public bool catalogWasAlreadyInstalled, catalogReadbackMatches, previousEntriesUnchanged, packageConfigurationMatches, rollbackAttempted, rollbackSucceeded;
        public List<string> rollbackErrors = new List<string>();
        public List<Item> files = new List<Item>();
        public List<Entry> entriesBefore = new List<Entry>(), entriesAfter = new List<Entry>();
        public List<Selection> selections = new List<Selection>();
    }

    public static void Run()
    {
        string warm = Full(Path.Combine(Application.dataPath, ".."));
        string target = Full(Required("FRONTIER_LOCAL_ART_PROJECT"));
        string output = Full(Required("FRONTIER_LOCAL_ART_RECEIPT"));
        string acceptance = Full(Required("FRONTIER_COUREUR149_ACCEPTANCE"));
        Require(warm.Contains("/Builds/") && !Directory.Exists(Path.Combine(warm, ".git")) && target != warm && !target.Contains("/Builds/"), "Install from the isolated warm project into the main project");
        Require(Directory.Exists(Path.Combine(target, "Assets")) && Directory.Exists(Path.Combine(target, "ProjectSettings")), "Main Unity project is missing");
        Require(!File.Exists(Path.Combine(target, "Temp/UnityLockfile")), "Close the main Editor before changing its assets");
        Require(!output.StartsWith(target + "/Assets/", StringComparison.Ordinal) && !output.StartsWith(warm + "/Assets/", StringComparison.Ordinal), "Keep the install receipt outside Assets");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var receipt = new Receipt { utc = DateTime.UtcNow.ToString("o"), project = target, warmProject = warm, acceptancePath = acceptance };
        string catalogPath = null, targetCatalog = null;
        byte[] warmCatalogBytes = null, warmCatalogMeta = null, mainCatalogBytes = null, mainCatalogMeta = null;
        var newFiles = new List<string>(); var newDirectories = new List<string>(); bool mutationStarted = false;
        try
        {
            var gate = JsonUtility.FromJson<Gate>(File.ReadAllText(acceptance)); receipt.acceptanceSha256 = Sha(acceptance);
            Require(gate != null && gate.status == "PASS" && gate.acceptedForLocalClient, "Actual scene and visual acceptance must explicitly permit local-client installation");
            if (!string.IsNullOrEmpty(gate.sourceAssetSha256)) Require(gate.sourceAssetSha256 == Sha(AssetPath), "Acceptance refers to another worker asset revision");
            var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(AssetPath); ValidateWorker(asset);
            receipt.motions = asset.motions.Length; receipt.equipment = asset.equipment.Length;
            var catalog = Resources.Load<SkinnedUnitCatalog>(ResourceCatalog);
            Require(catalog != null, "Actual Resources/UnitVisuals/SkinnedUnits catalog is missing");
            catalogPath = AssetDatabase.GetAssetPath(catalog);
            Require(catalogPath.EndsWith("/Resources/UnitVisuals/SkinnedUnits.asset", StringComparison.Ordinal), "Unexpected Resources catalog path: " + catalogPath);
            string catalogGuid = GuidOf(catalogPath + ".meta");
            var targetGuids = IndexGuids(Path.Combine(target, "Assets"));
            Require(targetGuids.TryGetValue(catalogGuid, out targetCatalog), "Main project is missing the actual catalog GUID");
            var resourceCatalogs = Directory.GetFiles(Path.Combine(target, "Assets"), "SkinnedUnits.asset", SearchOption.AllDirectories)
                .Select(Full).Where(p => p.EndsWith("/Resources/UnitVisuals/SkinnedUnits.asset", StringComparison.Ordinal)).ToArray();
            Require(resourceCatalogs.Length == 1 && resourceCatalogs[0] == Full(targetCatalog), "Main project must resolve the same unique Resources catalog");
            warmCatalogBytes = File.ReadAllBytes(catalogPath); warmCatalogMeta = File.ReadAllBytes(catalogPath + ".meta");
            mainCatalogBytes = File.ReadAllBytes(targetCatalog); mainCatalogMeta = File.ReadAllBytes(targetCatalog + ".meta");
            Require(warmCatalogBytes.SequenceEqual(mainCatalogBytes) && warmCatalogMeta.SequenceEqual(mainCatalogMeta), "Main and warm catalog asset/meta differ; reconcile them before installation");
            receipt.sourceCatalog = catalogPath; receipt.targetCatalog = targetCatalog; receipt.catalogGuid = catalogGuid;
            receipt.catalogBeforeSha256 = Sha(catalogPath); receipt.catalogMetaSha256 = Sha(catalogPath + ".meta");
            foreach (string relative in new[] { "Packages/manifest.json", "Packages/packages-lock.json", "ProjectSettings/ProjectVersion.txt" })
            {
                Require(Sha(Path.Combine(warm, relative)) == Sha(Path.Combine(target, relative)), "Package/Editor configuration differs: " + relative);
                receipt.files.Add(new Item { source = relative, sourceFile = Path.Combine(warm, relative), target = Path.Combine(target, relative), sha256 = Sha(Path.Combine(warm, relative)), action = "verified-shared-configuration", bytes = new FileInfo(Path.Combine(warm, relative)).Length });
            }
            receipt.packageConfigurationMatches = true;
            var previous = catalog.entries ?? Array.Empty<SkinnedUnitCatalog.Entry>();
            receipt.entriesBefore = previous.Select(Describe).ToList();
            var existing = previous.Where(e => e != null && e.unitId == "coureur" && e.civilization == "france").ToArray();
            Require(existing.Length == 0 || existing.Length == 1 && existing[0].minAge == 1 && existing[0].maxAge == 5 && existing[0].asset == asset, "An existing France/coureur override differs; do not silently replace it");
            receipt.catalogWasAlreadyInstalled = existing.Length == 1;
            var units = previous.Where(e => e != null).Select(e => e.unitId).Concat(new[] { "coureur" }).Where(s => !string.IsNullOrEmpty(s)).Distinct().ToArray();
            var civilizations = previous.Where(e => e != null).Select(e => e.civilization ?? "").Concat(new[] { "", "france", "coast", "river", "ottoman", "unmatched-civilization149" }).Distinct().ToArray();
            var selections = new Dictionary<(string unit, string civilization, int age), SkinnedUnitAsset>();
            foreach (string unit in units) foreach (string civ in civilizations) for (int age = 1; age <= 6; age++) selections.Add((unit, civ, age), catalog.Resolve(unit, civ, age));

            // Plan and validate the entire real dependency closure before the first write.
            var destinations = new HashSet<string>(StringComparer.Ordinal);
            foreach (string path in AssetDatabase.GetDependencies(AssetPath, true).OrderBy(p => p, StringComparer.Ordinal))
            {
                if (!path.StartsWith("Assets/", StringComparison.Ordinal)) { receipt.files.Add(ExternalDependency(path, target)); continue; }
                Require(File.Exists(path) && File.Exists(path + ".meta"), "Dependency needs its asset and meta: " + path);
                Require(!Forbidden(path) && AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(path) == null, "Review-only/unfitted dependency must not be installed: " + path);
                var item = new Item { source = path, sourceFile = Full(path), guid = GuidOf(path + ".meta"), sha256 = Sha(path), metaSha256 = Sha(path + ".meta"), bytes = new FileInfo(path).Length };
                if (targetGuids.TryGetValue(item.guid, out string shared))
                {
                    Require(File.Exists(shared) && item.sha256 == Sha(shared) && item.metaSha256 == Sha(shared + ".meta"), "Existing shared GUID differs: " + path + " -> " + shared);
                    item.target = shared; item.action = "reused-existing-guid"; receipt.reusedAssets++;
                }
                else
                {
                    Require(path.StartsWith(ReviewRoot, StringComparison.Ordinal), "Missing shared dependency outside Review149: " + path);
                    item.target = Full(Path.Combine(target, InstallRoot + path.Substring(ReviewRoot.Length)));
                    Require(!File.Exists(item.target) && !Directory.Exists(item.target) && !File.Exists(item.target + ".meta"), "Unmatched existing destination: " + item.target);
                    Require(destinations.Add(item.target), "Two dependencies have the same destination");
                    item.action = "copied-new-review149"; receipt.newAssets++;
                }
                receipt.files.Add(item); if (path == AssetPath) receipt.installedAsset = item.target;
            }
            Require(!string.IsNullOrEmpty(receipt.installedAsset), "Worker asset is missing from its dependency closure");
            mutationStarted = true;
            foreach (var item in receipt.files.Where(i => i.action == "copied-new-review149"))
            {
                EnsureDirectory(Path.GetDirectoryName(item.target), newDirectories);
                CopyNew(item.sourceFile, item.target, newFiles); CopyNew(item.sourceFile + ".meta", item.target + ".meta", newFiles);
                VerifyAsset(item);
            }
            catalog.entries = receipt.catalogWasAlreadyInstalled ? previous : previous.Concat(new[] {
                new SkinnedUnitCatalog.Entry { unitId = "coureur", civilization = "france", minAge = 1, maxAge = 5, asset = asset }
            }).ToArray();
            catalog.Rebuild(); CheckCatalog(catalog, asset, receipt.entriesBefore, receipt.catalogWasAlreadyInstalled, selections, receipt);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssetIfDirty(catalog);
            Require(Sha(catalogPath + ".meta") == receipt.catalogMetaSha256, "Warm catalog GUID/meta changed during save");
            AssetDatabase.ImportAsset(catalogPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var reloaded = AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(catalogPath); reloaded.Rebuild();
            CheckCatalog(reloaded, asset, receipt.entriesBefore, receipt.catalogWasAlreadyInstalled, selections, null);
            // Recheck shared and copied bytes, plus all source bytes, immediately before commit.
            foreach (var item in receipt.files.Where(i => i.action == "copied-new-review149" || i.action == "reused-existing-guid")) VerifyAsset(item);
            Require(Sha(acceptance) == receipt.acceptanceSha256, "Acceptance changed during installation");
            File.WriteAllBytes(targetCatalog, File.ReadAllBytes(catalogPath));
            Require(Sha(targetCatalog) == Sha(catalogPath) && Sha(targetCatalog + ".meta") == receipt.catalogMetaSha256, "Main/warm catalog readback differs");
            receipt.catalogAfterSha256 = Sha(catalogPath); receipt.catalogReadbackMatches = true; receipt.status = "PASS";
            File.WriteAllText(output, JsonUtility.ToJson(receipt, true) + "\n");
        }
        catch (Exception error)
        {
            receipt.error = error.ToString(); receipt.status = "FAIL";
            if (mutationStarted)
            {
                receipt.rollbackAttempted = true;
                Attempt(() => { File.WriteAllBytes(catalogPath, warmCatalogBytes); File.WriteAllBytes(catalogPath + ".meta", warmCatalogMeta); }, receipt);
                Attempt(() => { File.WriteAllBytes(targetCatalog, mainCatalogBytes); File.WriteAllBytes(targetCatalog + ".meta", mainCatalogMeta); }, receipt);
                foreach (string file in newFiles.AsEnumerable().Reverse()) Attempt(() => { if (File.Exists(file)) File.Delete(file); }, receipt);
                foreach (string dir in newDirectories.AsEnumerable().Reverse()) Attempt(() => { if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); }, receipt);
                Attempt(() => AssetDatabase.ImportAsset(catalogPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport), receipt);
                Attempt(() => Require(File.ReadAllBytes(catalogPath).SequenceEqual(warmCatalogBytes) && File.ReadAllBytes(catalogPath + ".meta").SequenceEqual(warmCatalogMeta)
                    && File.ReadAllBytes(targetCatalog).SequenceEqual(mainCatalogBytes) && File.ReadAllBytes(targetCatalog + ".meta").SequenceEqual(mainCatalogMeta)
                    && newFiles.All(p => !File.Exists(p)), "Rollback byte verification failed"), receipt);
                receipt.rollbackSucceeded = receipt.rollbackErrors.Count == 0;
            }
            try { File.WriteAllText(output, JsonUtility.ToJson(receipt, true) + "\n"); }
            catch (Exception writeError) { Debug.LogError("Could not write install failure receipt: " + writeError); }
            throw;
        }
        Debug.Log("COUREUR149_INSTALLED_PASS newAssets=" + receipt.newAssets + " reusedAssets=" + receipt.reusedAssets + " receipt=" + output);
    }

    static void ValidateWorker(SkinnedUnitAsset asset)
    {
        Require(asset != null && asset.IsUsable(out _) && asset.motions.Length == 14 && asset.equipment.Length == 5, "Complete 14-slot, five-tool worker is required");
        Require(asset.prefab.GetComponent<Animator>().avatar == null && asset.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s => s.bones).Distinct().Count() == 67, "Expected the preserved 67-bone Generic worker");
        Require(asset.equipment.Select(e => e.tool).Distinct().Count() == 5, "All five equipment bindings are required");
        var expected = new HashSet<(UnitPoseState, SkinnedUnitAsset.Variant)> {
            (UnitPoseState.Idle, SkinnedUnitAsset.Variant.Common), (UnitPoseState.Move, SkinnedUnitAsset.Variant.Common), (UnitPoseState.Death, SkinnedUnitAsset.Variant.Common),
            (UnitPoseState.Gather, SkinnedUnitAsset.Variant.Axe), (UnitPoseState.Gather, SkinnedUnitAsset.Variant.Pick), (UnitPoseState.Gather, SkinnedUnitAsset.Variant.Basket),
            (UnitPoseState.Build, SkinnedUnitAsset.Variant.Hammer), (UnitPoseState.Repair, SkinnedUnitAsset.Variant.Hammer)
        };
        foreach (var state in new[] { UnitPoseState.PreparingAttack, UnitPoseState.Fire, UnitPoseState.Reloading })
            foreach (var variant in new[] { SkinnedUnitAsset.Variant.Ranged, SkinnedUnitAsset.Variant.Melee }) expected.Add((state, variant));
        var fitted = new HashSet<string>();
        foreach (var motion in asset.motions)
        {
            Require(motion != null && motion.clip != null && expected.Remove((motion.state, motion.variant)), "Missing/duplicate worker motion contract");
            bool work = motion.state == UnitPoseState.Gather || motion.state == UnitPoseState.Build || motion.state == UnitPoseState.Repair;
            if (!work && motion.variant != SkinnedUnitAsset.Variant.Melee) continue;
            string path = AssetDatabase.GetAssetPath(motion.clip);
            Require(path.StartsWith(ReviewRoot + "WorkerFitted/", StringComparison.Ordinal) && motion.sampling == SkinnedUnitAsset.Sampling.ActionPhase, "Worker labor/melee must use accepted WorkerFitted clips: " + path); fitted.Add(path);
        }
        Require(expected.Count == 0 && fitted.Count == 7, "Expected all fourteen slots and seven fitted clips");
    }

    static void CheckCatalog(SkinnedUnitCatalog catalog, SkinnedUnitAsset asset, List<Entry> before, bool installed,
        Dictionary<(string unit, string civilization, int age), SkinnedUnitAsset> selections, Receipt receipt)
    {
        Require(catalog != null && catalog.entries.Length == before.Count + (installed ? 0 : 1), "Unexpected catalog entry count");
        var after = catalog.entries.Select(Describe).ToList();
        for (int i = 0; i < before.Count; i++) Require(JsonUtility.ToJson(before[i]) == JsonUtility.ToJson(after[i]), "Existing catalog entry changed at index " + i);
        var entry = catalog.entries.Single(e => e != null && e.unitId == "coureur" && e.civilization == "france");
        Require(entry.minAge == 1 && entry.maxAge == 5 && entry.asset == asset, "Only the exact France/coureur I-V entry may be added");
        foreach (var pair in selections)
        {
            var key = pair.Key; var actual = catalog.Resolve(key.unit, key.civilization, key.age);
            bool replaced = key.unit == "coureur" && key.civilization == "france" && key.age <= 5;
            Require(actual == (replaced ? asset : pair.Value), "Catalog selection changed unexpectedly: " + key);
            if (receipt != null) receipt.selections.Add(new Selection { unit = key.unit, civilization = key.civilization, age = key.age, beforeAsset = AssetId(pair.Value), afterAsset = AssetId(actual) });
        }
        if (receipt != null) { receipt.entriesAfter = after; receipt.previousEntriesUnchanged = true; }
    }

    static Item ExternalDependency(string path, string target)
    {
        if (!path.StartsWith("Packages/", StringComparison.Ordinal))
        {
            Require(path == "Resources/unity_builtin_extra" || path == "Library/unity default resources", "Unknown external dependency: " + path);
            return new Item { source = path, action = "engine-builtin-same-project-version" };
        }
        var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(path);
        Require(package != null && !string.IsNullOrEmpty(package.resolvedPath), "Unresolved package dependency: " + path);
        string prefix = "Packages/" + package.name + "/"; Require(path.StartsWith(prefix, StringComparison.Ordinal), "Unexpected package path");
        string file = Path.Combine(package.resolvedPath, path.Substring(prefix.Length)); Require(File.Exists(file), "Package dependency is not a file: " + path);
        var item = new Item { source = path, sourceFile = Full(file), guid = AssetDatabase.AssetPathToGUID(path), sha256 = Sha(file), metaSha256 = File.Exists(file + ".meta") ? Sha(file + ".meta") : null,
            bytes = new FileInfo(file).Length, action = "external-package-pinned-by-identical-manifest-and-lock" };
        // A main project without Library will restore the pinned package itself. If an
        // embedded or same-cache package already exists, verify its bytes as well.
        string embedded = Path.Combine(target, path), cached = Path.Combine(target, "Library/PackageCache", Path.GetFileName(package.resolvedPath.TrimEnd('/', '\\')), path.Substring(prefix.Length));
        string existing = File.Exists(embedded) ? embedded : File.Exists(cached) ? cached : null;
        if (existing != null)
        {
            Require(Sha(existing) == item.sha256 && (File.Exists(existing + ".meta") ? Sha(existing + ".meta") : null) == item.metaSha256, "Existing package dependency differs: " + path);
            item.target = Full(existing); item.action = "verified-existing-package-bytes";
        }
        return item;
    }
    static bool Forbidden(string path) => path.StartsWith(ReviewRoot + "WorkerBaked/", StringComparison.Ordinal)
        || path.StartsWith(ReviewRoot + "Native/", StringComparison.Ordinal) || path.StartsWith(ReviewRoot + "Editor/", StringComparison.Ordinal)
        || path.EndsWith(".cs", StringComparison.Ordinal) && path.StartsWith(ReviewRoot, StringComparison.Ordinal);
    static Dictionary<string, string> IndexGuids(string root)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string meta in Directory.GetFiles(root, "*.meta", SearchOption.AllDirectories))
        {
            string guid = ReadGuid(meta);
            // Only dependency and catalog metadata must resolve. Older test
            // metadata may contain an invalid identifier outside that closure.
            if (guid == null) continue;
            Require(!result.ContainsKey(guid), "Duplicate main-project GUID: " + guid);
            result.Add(guid, Full(meta.Substring(0, meta.Length - 5)));
        }
        return result;
    }
    static Entry Describe(SkinnedUnitCatalog.Entry e)
    {
        if (e == null) return new Entry { isNull = true };
        string guid = null; long fileId = 0; if (e.asset != null) Require(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(e.asset, out guid, out fileId), "Catalog asset has no persistent identity");
        return new Entry { unit = e.unitId, civilization = e.civilization, minAge = e.minAge, maxAge = e.maxAge, assetGuid = guid, assetFileId = fileId };
    }
    static string AssetId(SkinnedUnitAsset asset) => asset == null ? "procedural" : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
    static void VerifyAsset(Item item) => Require(Sha(item.sourceFile) == item.sha256 && Sha(item.sourceFile + ".meta") == item.metaSha256
        && Sha(item.target) == item.sha256 && Sha(item.target + ".meta") == item.metaSha256 && GuidOf(item.target + ".meta") == item.guid, "Dependency readback or source changed: " + item.source);
    static void CopyNew(string source, string destination, List<string> created)
    {
        // CreateNew proves ownership before rollback is allowed to remove the path.
        using (var input = File.OpenRead(source))
        using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        { created.Add(destination); input.CopyTo(output); }
    }
    static void EnsureDirectory(string directory, List<string> created)
    {
        var pending = new Stack<string>(); for (string p = directory; !Directory.Exists(p); p = Path.GetDirectoryName(p)) pending.Push(p);
        while (pending.Count > 0) { string p = pending.Pop(); Directory.CreateDirectory(p); created.Add(p); }
    }
    static void Attempt(Action action, Receipt receipt) { try { action(); } catch (Exception e) { receipt.rollbackErrors.Add(e.ToString()); } }
    static string Required(string key) { string value = Environment.GetEnvironmentVariable(key); Require(!string.IsNullOrWhiteSpace(value) && Path.IsPathRooted(value), "Set " + key + " to an absolute path"); return value; }
    static string Full(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');
    static string ReadGuid(string path)
    {
        var match = Regex.Match(File.ReadAllText(path), "^guid: ([a-fA-F0-9]{32})\\r?$", RegexOptions.Multiline);
        return match.Success ? match.Groups[1].Value.ToLowerInvariant() : null;
    }
    static string GuidOf(string path) => ReadGuid(path) ?? throw new InvalidOperationException("Missing asset GUID: " + path);
    static string Sha(string path) { using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant(); }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
