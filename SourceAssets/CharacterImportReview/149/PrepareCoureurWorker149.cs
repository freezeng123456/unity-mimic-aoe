#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Frontier;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Stage in the ignored warm project's Assets/Review149/Editor. Prepare only assembles
// assets; it neither runs a scene nor changes a catalog. Set FRONTIER_WORKER149_PREPARE_REPORT
// to an absolute JSON path below Builds/AssetResearch149. Optional
// FRONTIER_WORKER149_TOOLS_SOURCE overrides that review's Tools source directory.
public static class PrepareCoureurWorker149
{
    const string Root = "Assets/Review149";
    const string BasePath = Root + "/Coureur149.asset";
    const string AssetPath = Root + "/CoureurWorker149.asset";
    const string PrefabPath = Root + "/CoureurWorker149.prefab";
    const string ToolModelPath = Root + "/Tools/WorkerTools149.fbx";
    const string ToolMaterialPath = Root + "/Materials/WorkerTools149_Atlas.mat";
    const string MotionRoot = Root + "/WorkerBaked/";
    const string RightHand = "root/pelvis/spine_01/spine_02/spine_03/clavicle_r/upperarm_r/lowerarm_r/hand_r";
    const string LeftHand = "root/pelvis/spine_01/spine_02/spine_03/clavicle_l/upperarm_l/lowerarm_l/hand_l";
    const string Musket = RightHand + "/Authored musket attachment";
    const float MarkerDistance = .1f, MarkerTolerance = .0001f;
    static readonly string[] ToolNames = { "Axe", "Pick", "Hammer", "Basket" };
    static readonly WorkerTool[] ToolKinds = { WorkerTool.Axe, WorkerTool.Pick, WorkerTool.Hammer, WorkerTool.Basket };

    [Serializable] sealed class FileAudit
    {
        public string path, guid, sha256, metaSha256;
    }
    [Serializable] sealed class ToolAudit
    {
        public string tool, equipmentPath, anchorPath;
        public Vector3 importedGrip, importedUp, importedBlade, normalizedGrip, normalizedUp, normalizedBlade;
        public Vector3 correctionEuler, anchorLocalPosition, anchorLocalEuler, anchorLocalScale, anchorWorldAxisLengths;
        public float correctionScale, importedMarkerDot, normalizedMarkerMaxError;
        public int renderers, vertices, triangles;
    }
    [Serializable] sealed class MotionAudit
    {
        public string state, variant, clip, path, sha256, sampling;
        public float duration, speed;
        public int transformBindings;
    }
    [Serializable] sealed class Report
    {
        public string utc, status = "FAIL", error, baseAsset = BasePath, outputAsset = AssetPath, outputPrefab = PrefabPath;
        public string runtimeAvatar = "null; baked Generic transform clips", toolSourceDirectory, toolMaterial = ToolMaterialPath;
        public string scope = "Asset assembly and saved readback. Grip starts at the measured palm; clip fitting and real-world playback are separate reviews.";
        public string muzzlePath;
        public bool baseAndDependenciesUnchanged, catalogsUnchanged, readbackUsable, bodyMeshAndMaterialsUnchanged;
        public int bones, motions, equipmentBindings, bodySkins;
        public List<FileAudit> stagedSources = new List<FileAudit>();
        public List<FileAudit> protectedInputs = new List<FileAudit>();
        public List<FileAudit> protectedReadback = new List<FileAudit>();
        public List<FileAudit> outputDependencies = new List<FileAudit>();
        public List<ToolAudit> tools = new List<ToolAudit>();
        public List<MotionAudit> clips = new List<MotionAudit>();
    }

    public static void Prepare()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/');
        int builds = project.IndexOf("/Builds/", StringComparison.Ordinal);
        Require(builds > 0 && !Directory.Exists(Path.Combine(project, ".git")), "Use the isolated warm project below Builds");
        string reportPath = Environment.GetEnvironmentVariable("FRONTIER_WORKER149_PREPARE_REPORT");
        Require(!string.IsNullOrEmpty(reportPath) && Path.IsPathRooted(reportPath), "Set FRONTIER_WORKER149_PREPARE_REPORT to an absolute JSON path");
        reportPath = Path.GetFullPath(reportPath).Replace('\\', '/');
        Require(reportPath.Contains("/Builds/AssetResearch149/") && reportPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase), "Report must stay below Builds/AssetResearch149");
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
        var report = new Report { utc = DateTime.UtcNow.ToString("o") };
        GameObject instance = null, tools = null;
        try
        {
            var source = Load<SkinnedUnitAsset>(BasePath);
            Require(source.IsUsable(out string reason), "Base asset: " + reason);
            Require(AssetDatabase.GetAssetPath(source.prefab) != PrefabPath, "Base and worker must use independent prefabs");
            ValidateNineSlots(source);
            var sourceDependencies = AssetDatabase.GetDependencies(BasePath, true).Where(File.Exists).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            var catalogs = AssetDatabase.FindAssets("t:SkinnedUnitCatalog").Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            var protectedPaths = sourceDependencies.Concat(catalogs).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();
            report.protectedInputs = protectedPaths.Select(AuditFile).ToList();

            StageTools(project.Substring(0, builds), report);
            var material = PrepareToolMaterial();
            // The base prefab, meshes, clothing, face and clips are referenced without edits.
            instance = Object.Instantiate(source.prefab); instance.name = "CoureurWorker149";
            var animator = instance.GetComponent<Animator>();
            animator.avatar = null; animator.runtimeAnimatorController = null; animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Require(Find(instance.transform, Musket).GetComponentInChildren<Renderer>(true) != null, "Original musket attachment must contain the carried weapon");
            var right = MakeAttachment(instance.transform, RightHand, "Authored work attachment", "middle_01_r");
            var left = MakeAttachment(instance.transform, LeftHand, "Authored basket attachment", "middle_01_l");
            tools = Object.Instantiate(Load<GameObject>(ToolModelPath)); tools.name = "Imported tools measurement149";
            tools.transform.position = Vector3.zero; tools.transform.rotation = Quaternion.identity;
            var bindings = new List<SkinnedUnitAsset.EquipmentBinding> {
                new SkinnedUnitAsset.EquipmentBinding { tool = WorkerTool.None, path = Musket }
            };
            for (int i = 0; i < ToolNames.Length; i++)
            {
                var anchor = ToolKinds[i] == WorkerTool.Basket ? left : right;
                var normalized = NormalizeTool(tools.transform, "Tool" + ToolNames[i] + "149", anchor, material, instance.transform, report);
                normalized.gameObject.SetActive(false);
                bindings.Add(new SkinnedUnitAsset.EquipmentBinding { tool = ToolKinds[i], path = PathOf(normalized, instance.transform) });
            }
            Find(instance.transform, Musket).gameObject.SetActive(true);
            var motions = BuildMotions(source);
            ValidateClips(instance.transform, motions, report);
            CheckBody(source.prefab, instance, report);

            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            Require(prefab != null, "Could not save independent worker prefab");
            var result = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(AssetPath);
            if (result == null) { result = ScriptableObject.CreateInstance<SkinnedUnitAsset>(); AssetDatabase.CreateAsset(result, AssetPath); }
            result.name = "CoureurWorker149"; result.prefab = prefab;
            result.localPosition = source.localPosition; result.localEuler = source.localEuler;
            result.scale = source.scale; result.blendSeconds = source.blendSeconds;
            result.muzzlePath = source.muzzlePath; result.motions = motions; result.equipment = bindings.ToArray();
            Require(result.IsUsable(out reason), "Assembled asset: " + reason);
            EditorUtility.SetDirty(result); AssetDatabase.SaveAssets();
            // Reimport serialized output, then check it without relying on the assembly instance.
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var readback = Load<SkinnedUnitAsset>(AssetPath);
            Require(readback.IsUsable(out reason), "Saved readback: " + reason);
            Require(AssetDatabase.GetAssetPath(readback.prefab) == PrefabPath && readback.motions.Length == 14 && readback.equipment.Length == 5, "Saved worker slot/binding/prefab contract changed");
            Require(readback.prefab.GetComponent<Animator>().avatar == null, "Worker playback must use baked Generic clips with null Avatar");
            for (int i = 0; i < motions.Length; i++)
            {
                var actual = readback.motions[i]; var expected = motions[i];
                Require(actual.state == expected.state && actual.variant == expected.variant && actual.clip == expected.clip
                    && actual.sampling == expected.sampling && actual.speed == expected.speed, "Saved motion differs at slot " + i);
            }
            Require(readback.equipment.Select(b => b.tool).Distinct().Count() == 5 && readback.equipment.All(b => b.path == bindings.Single(x => x.tool == b.tool).path), "Saved equipment bindings differ");
            Require(readback.muzzlePath == source.muzzlePath && Find(readback.prefab.transform, readback.muzzlePath) != null, "Original muzzle path must survive assembly");
            Require(readback.localPosition == source.localPosition && readback.localEuler == source.localEuler && readback.scale == source.scale && readback.blendSeconds == source.blendSeconds, "Placement must match the base character");
            CheckBody(source.prefab, readback.prefab, report);
            ValidateClips(readback.prefab.transform, readback.motions, null);
            CheckEquipment(readback, report);
            report.readbackUsable = true; report.motions = readback.motions.Length;
            report.equipmentBindings = readback.equipment.Length; report.muzzlePath = readback.muzzlePath;
            report.protectedReadback = protectedPaths.Select(AuditFile).ToList();
            for (int i = 0; i < report.protectedInputs.Count; i++)
            {
                var before = report.protectedInputs[i]; var after = report.protectedReadback[i];
                Require(before.sha256 == after.sha256 && before.metaSha256 == after.metaSha256, "Protected source changed: " + before.path);
            }
            report.baseAndDependenciesUnchanged = true; report.catalogsUnchanged = true;
            report.outputDependencies = AssetDatabase.GetDependencies(AssetPath, true).Where(File.Exists).OrderBy(p => p, StringComparer.Ordinal).Select(AuditFile).ToList();
            report.status = "PASS";
        }
        catch (Exception e) { report.error = e.ToString(); throw; }
        finally
        {
            if (instance != null) Object.DestroyImmediate(instance);
            if (tools != null) Object.DestroyImmediate(tools);
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true) + "\n");
        }
        Debug.Log("COUREUR_WORKER149_PREPARE_PASS " + reportPath);
    }

    static void StageTools(string repository, Report report)
    {
        string source = Environment.GetEnvironmentVariable("FRONTIER_WORKER149_TOOLS_SOURCE");
        if (string.IsNullOrEmpty(source)) source = repository + "/Builds/AssetResearch149/Tools";
        source = Path.GetFullPath(source); Require(Directory.Exists(source), "Missing authored tool directory: " + source);
        report.toolSourceDirectory = source;
        Directory.CreateDirectory(Root + "/Tools"); Directory.CreateDirectory(Root + "/Textures"); Directory.CreateDirectory(Root + "/Materials");
        foreach (string name in new[] { "WorkerTools149.fbx", "WorkerTools149_Albedo.png", "WorkerTools149_Normal.png", "WorkerTools149_MetalSmooth.png" })
        {
            string from = Path.Combine(source, name);
            string to = Root + (name.EndsWith(".fbx", StringComparison.Ordinal) ? "/Tools/" : "/Textures/") + name;
            Require(File.Exists(from), "Missing authored tool file: " + from);
            if (!File.Exists(to) || Sha(from) != Sha(to)) File.Copy(from, to, true);
            Require(Sha(from) == Sha(to), "Tool staging SHA mismatch: " + name);
            report.stagedSources.Add(AuditFile(from));
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        }
        var importer = AssetImporter.GetAtPath(ToolModelPath) as ModelImporter;
        Require(importer != null, "Missing tool model importer");
        importer.animationType = ModelImporterAnimationType.None; importer.sourceAvatar = null; importer.importAnimation = false;
        importer.optimizeGameObjects = false; importer.isReadable = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        // Keep imported coordinate scale/axes measurable. Marker distances solve their
        // correction; no assumed centimetre factor or Blender-to-Unity Euler is applied.
        importer.SaveAndReimport();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    static Material PrepareToolMaterial()
    {
        var textures = new Texture2D[3]; string[] suffixes = { "Albedo", "Normal", "MetalSmooth" };
        for (int i = 0; i < suffixes.Length; i++)
        {
            string path = Root + "/Textures/WorkerTools149_" + suffixes[i] + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Require(importer != null, "Missing tool texture importer: " + path);
            importer.textureType = i == 1 ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = i == 0; importer.maxTextureSize = 1024; importer.mipmapEnabled = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput; importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Repeat; importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ; importer.SaveAndReimport();
            textures[i] = Load<Texture2D>(path);
            Require(textures[i].width == 1024 && textures[i].height == 1024, "Tool atlas must import at 1024 x 1024: " + path);
        }
        var shader = Shader.Find("Universal Render Pipeline/Lit"); Require(shader != null, "URP Lit shader is required");
        var material = AssetDatabase.LoadAssetAtPath<Material>(ToolMaterialPath);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, ToolMaterialPath); }
        material.name = "WorkerTools149_Atlas"; material.shader = shader;
        material.SetTexture("_BaseMap", textures[0]); material.SetTexture("_BumpMap", textures[1]); material.SetTexture("_MetallicGlossMap", textures[2]);
        material.SetColor("_BaseColor", Color.white); material.SetFloat("_BumpScale", .55f);
        material.SetFloat("_Metallic", 1); material.SetFloat("_Smoothness", 1); material.SetFloat("_SmoothnessTextureChannel", 0);
        material.SetFloat("_WorkflowMode", 1); material.SetFloat("_Surface", 0); material.SetFloat("_Cull", 2); material.SetFloat("_AlphaClip", 0);
        material.EnableKeyword("_NORMALMAP"); material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.DisableKeyword("_SPECULAR_SETUP"); material.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.DisableKeyword("_ALPHATEST_ON");
        EditorUtility.SetDirty(material); return material;
    }

    static Transform MakeAttachment(Transform root, string handPath, string name, string middleName)
    {
        var hand = Find(root, handPath); Require(hand.Find(name) == null, "Base already contains worker attachment: " + name);
        var middle = Unique(hand, middleName);
        Vector3 palm = Vector3.Lerp(hand.position, middle.position, .7f);
        Vector3 scale = hand.lossyScale;
        Require(Finite(scale) && scale.x > 0 && scale.y > 0 && scale.z > 0, "Attachment needs a positive finite parent scale");
        var anchor = new GameObject(name).transform; anchor.SetParent(hand, false);
        anchor.localPosition = hand.InverseTransformPoint(palm); anchor.localRotation = Quaternion.identity;
        anchor.localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
        CheckMetreBasis(anchor);
        return anchor;
    }

    static Transform NormalizeTool(Transform imported, string name, Transform anchor, Material material, Transform character, Report report)
    {
        var original = Unique(imported, name);
        var grip = Marker(original, "Grip0"); var up = Marker(original, "HandleUp"); var blade = Marker(original, "BladeOut");
        Vector3 origin = grip.position, rawUp = up.position - origin, rawBlade = blade.position - origin;
        Require(Finite(origin) && Finite(rawUp) && Finite(rawBlade) && rawUp.magnitude > .000001f && rawBlade.magnitude > .000001f, "Missing finite tool measurement: " + name);
        float dot = Vector3.Dot(rawUp.normalized, rawBlade.normalized);
        Require(Mathf.Abs(dot) < .001f && Mathf.Abs(rawUp.magnitude / rawBlade.magnitude - 1) < .001f, "Tool marker basis is skewed or has unequal 10 cm axes: " + name);
        Quaternion inverseBasis = Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(rawBlade, rawUp).normalized, rawUp.normalized));
        float scale = MarkerDistance / rawUp.magnitude;
        var audit = new ToolAudit { tool = name, importedGrip = origin, importedUp = up.position, importedBlade = blade.position,
            importedMarkerDot = dot, correctionEuler = inverseBasis.eulerAngles, correctionScale = scale };
        // Extract the real imported geometry with its accumulated transform, then put
        // that full transform into a measured canonical metre space below a clean root.
        Vector3 originalPosition = original.position, originalScale = original.lossyScale; Quaternion originalRotation = original.rotation;
        var normalized = new GameObject(name).transform;
        original.SetParent(normalized, true); original.name = "Imported geometry149";
        original.localPosition = inverseBasis * (originalPosition - origin) * scale;
        original.localRotation = inverseBasis * originalRotation; original.localScale = originalScale * scale;
        var renderers = original.GetComponentsInChildren<MeshRenderer>(true);
        Require(renderers.Length > 0 && original.GetComponentInChildren<SkinnedMeshRenderer>(true) == null && original.GetComponentInChildren<Animator>(true) == null, "Tool must be a rigid mesh subtree: " + name);
        foreach (var renderer in renderers)
        {
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            Require(mesh != null && mesh.vertexCount > 0 && mesh.subMeshCount > 0, "Empty tool mesh: " + renderer.name);
            renderer.sharedMaterials = Enumerable.Repeat(material, mesh.subMeshCount).ToArray();
            audit.vertices += mesh.vertexCount; audit.triangles += (int)(Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i)) / 3);
        }
        audit.renderers = renderers.Length;
        audit.normalizedGrip = normalized.InverseTransformPoint(grip.position);
        audit.normalizedUp = normalized.InverseTransformPoint(up.position);
        audit.normalizedBlade = normalized.InverseTransformPoint(blade.position);
        audit.normalizedMarkerMaxError = Mathf.Max(audit.normalizedGrip.magnitude, Vector3.Distance(audit.normalizedUp, Vector3.up * MarkerDistance), Vector3.Distance(audit.normalizedBlade, Vector3.right * MarkerDistance));
        Require(audit.normalizedMarkerMaxError <= MarkerTolerance, "Measured tool normalization failed: " + name);
        normalized.SetParent(anchor, false); normalized.localPosition = Vector3.zero; normalized.localRotation = Quaternion.identity; normalized.localScale = Vector3.one;
        audit.equipmentPath = PathOf(normalized, character); audit.anchorPath = PathOf(anchor, character);
        audit.anchorLocalPosition = anchor.localPosition; audit.anchorLocalEuler = anchor.localEulerAngles; audit.anchorLocalScale = anchor.localScale;
        audit.anchorWorldAxisLengths = CheckMetreBasis(anchor);
        report.tools.Add(audit); return normalized;
    }

    static void ValidateNineSlots(SkinnedUnitAsset source)
    {
        Require(source.motions != null && source.motions.Length == 9, "Base must contain exactly the existing nine motion slots");
        var expected = new HashSet<(UnitPoseState, SkinnedUnitAsset.Variant)> {
            (UnitPoseState.Idle, SkinnedUnitAsset.Variant.Common), (UnitPoseState.Move, SkinnedUnitAsset.Variant.Common), (UnitPoseState.Death, SkinnedUnitAsset.Variant.Common)
        };
        foreach (var state in new[] { UnitPoseState.PreparingAttack, UnitPoseState.Fire, UnitPoseState.Reloading })
            foreach (var variant in new[] { SkinnedUnitAsset.Variant.Ranged, SkinnedUnitAsset.Variant.Melee }) expected.Add((state, variant));
        foreach (var motion in source.motions) Require(motion != null && motion.clip != null && expected.Remove((motion.state, motion.variant)), "Unexpected or repeated base motion slot");
        Require(expected.Count == 0, "Base is missing military motion slots");
    }

    static SkinnedUnitAsset.Motion[] BuildMotions(SkinnedUnitAsset source)
    {
        var result = source.motions.Select(m => new SkinnedUnitAsset.Motion { state = m.state, variant = m.variant, clip = m.clip, sampling = m.sampling, speed = m.speed }).ToList();
        foreach (var motion in result.Where(m => m.variant == SkinnedUnitAsset.Variant.Melee))
        {
            string name = motion.state == UnitPoseState.PreparingAttack ? "AxeMeleePrepare" : motion.state == UnitPoseState.Fire ? "AxeMeleeStrike" : "AxeMeleeRecover";
            motion.clip = Load<AnimationClip>(MotionRoot + name + ".anim"); motion.sampling = SkinnedUnitAsset.Sampling.ActionPhase; motion.speed = 1;
        }
        void Add(UnitPoseState state, SkinnedUnitAsset.Variant variant, string name) => result.Add(new SkinnedUnitAsset.Motion {
            state = state, variant = variant, clip = Load<AnimationClip>(MotionRoot + name + ".anim"), sampling = SkinnedUnitAsset.Sampling.ActionPhase, speed = 1
        });
        Add(UnitPoseState.Gather, SkinnedUnitAsset.Variant.Axe, "GatherAxe");
        Add(UnitPoseState.Gather, SkinnedUnitAsset.Variant.Pick, "GatherPick");
        Add(UnitPoseState.Gather, SkinnedUnitAsset.Variant.Basket, "GatherBasket");
        Add(UnitPoseState.Build, SkinnedUnitAsset.Variant.Hammer, "BuildHammer");
        Add(UnitPoseState.Repair, SkinnedUnitAsset.Variant.Hammer, "BuildHammer");
        Require(result.Count == 14, "Worker must contain fourteen slots"); return result.ToArray();
    }

    static void ValidateClips(Transform root, SkinnedUnitAsset.Motion[] motions, Report report)
    {
        foreach (var motion in motions)
        {
            var clip = motion.clip;
            Require(clip != null && !clip.humanMotion && !clip.legacy && clip.length > 0, "Worker requires positive-duration baked Generic clips");
            Require(AnimationUtility.GetObjectReferenceCurveBindings(clip).Length == 0 && AnimationUtility.GetAnimationEvents(clip).Length == 0, "Unexpected object curve or event in " + clip.name);
            var curves = AnimationUtility.GetCurveBindings(clip);
            Require(curves.Length > 0, "Empty baked motion: " + clip.name);
            foreach (var binding in curves) Require(binding.type == typeof(Transform) && (binding.path == "" || root.Find(binding.path) != null), "Clip binding does not resolve on worker: " + clip.name + ":" + binding.path + ":" + binding.propertyName);
            if (report != null) report.clips.Add(new MotionAudit { state = motion.state.ToString(), variant = motion.variant.ToString(), clip = clip.name,
                path = AssetDatabase.GetAssetPath(clip), sha256 = Sha(AssetDatabase.GetAssetPath(clip)), sampling = motion.sampling.ToString(), duration = clip.length, speed = motion.speed, transformBindings = curves.Length });
        }
    }

    static void CheckBody(GameObject source, GameObject result, Report report)
    {
        var sourceSkins = source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var resultSkins = result.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        Require(sourceSkins.Length > 0 && sourceSkins.Length == resultSkins.Length, "Worker body skin count changed");
        var bones = sourceSkins.SelectMany(s => s.bones).Distinct().ToArray();
        Require(bones.Length == 67 && bones.All(b => b != null), "Expected exactly 67 preserved skin bones");
        Require(resultSkins.SelectMany(s => s.bones).Distinct().Count() == 67, "Saved worker skeleton must contain 67 skin bones");
        foreach (var skin in sourceSkins)
        {
            var copy = Find(result.transform, PathOf(skin.transform, source.transform)).GetComponent<SkinnedMeshRenderer>();
            Require(copy != null && copy.sharedMesh == skin.sharedMesh && copy.sharedMaterials.SequenceEqual(skin.sharedMaterials), "Original body mesh/material changed: " + skin.name);
            Require(copy.bones.Length == skin.bones.Length && copy.bones.Select(b => PathOf(b, result.transform)).SequenceEqual(skin.bones.Select(b => PathOf(b, source.transform))), "Skin bone mapping changed: " + skin.name);
            Require(PathOf(copy.rootBone, result.transform) == PathOf(skin.rootBone, source.transform), "Skin root bone changed: " + skin.name);
        }
        foreach (var bone in bones)
        {
            var copy = Find(result.transform, PathOf(bone, source.transform));
            Require(Vector3.Distance(copy.localPosition, bone.localPosition) < .00001f && Quaternion.Angle(copy.localRotation, bone.localRotation) < .01f && Vector3.Distance(copy.localScale, bone.localScale) < .00001f, "Original rest bone changed: " + bone.name);
        }
        report.bones = bones.Length; report.bodySkins = sourceSkins.Length; report.bodyMeshAndMaterialsUnchanged = true;
    }

    static void CheckEquipment(SkinnedUnitAsset asset, Report report)
    {
        var root = asset.prefab.transform; var material = Load<Material>(ToolMaterialPath);
        Require(material.GetColor("_BaseColor") == Color.white && material.IsKeywordEnabled("_NORMALMAP") && material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), "Tool material readback changed");
        foreach (var binding in asset.equipment)
        {
            var node = Find(root, binding.path);
            Require(node.gameObject.activeSelf == (binding.tool == WorkerTool.None), "Initial carried/tool visibility changed: " + binding.tool);
            if (binding.tool == WorkerTool.None) continue;
            var audit = report.tools.Single(t => t.equipmentPath == binding.path);
            var anchor = Find(root, audit.anchorPath); CheckMetreBasis(anchor);
            Require(node.localPosition == Vector3.zero && node.localRotation == Quaternion.identity && node.localScale == Vector3.one, "Tool leaf must retain canonical attachment transform");
            Require(Vector3.Distance(node.InverseTransformPoint(Marker(node, "Grip0").position), Vector3.zero) <= MarkerTolerance
                && Vector3.Distance(node.InverseTransformPoint(Marker(node, "HandleUp").position), Vector3.up * MarkerDistance) <= MarkerTolerance
                && Vector3.Distance(node.InverseTransformPoint(Marker(node, "BladeOut").position), Vector3.right * MarkerDistance) <= MarkerTolerance, "Saved normalized tool markers changed: " + node.name);
            Require(node.GetComponentsInChildren<MeshRenderer>(true).All(r => r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m == material)), "All tool slots must use the one atlas material");
        }
    }

    static Vector3 CheckMetreBasis(Transform transform)
    {
        Vector3 x = transform.TransformVector(Vector3.right), y = transform.TransformVector(Vector3.up), z = transform.TransformVector(Vector3.forward);
        var lengths = new Vector3(x.magnitude, y.magnitude, z.magnitude);
        Require(Finite(lengths) && Vector3.Distance(lengths, Vector3.one) < .0001f && Mathf.Abs(Vector3.Dot(x, y)) < .0001f && Mathf.Abs(Vector3.Dot(x, z)) < .0001f && Mathf.Abs(Vector3.Dot(y, z)) < .0001f, "Attachment must have orthogonal 1 metre world axes: " + transform.name);
        return lengths;
    }

    static Transform Unique(Transform root, string name)
    {
        var found = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();
        Require(found.Length == 1, "Expected one " + name + " under " + root.name + "; found " + found.Length); return found[0];
    }
    static Transform Marker(Transform root, string name)
    {
        // Blender makes duplicate object names globally unique (for example Grip0.001).
        // Resolve only within this tool and still reject ambiguity or unrelated prefixes.
        var found = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name ||
            t.name.StartsWith(name + ".", StringComparison.Ordinal) && t.name.Length > name.Length + 1 && t.name.Substring(name.Length + 1).All(char.IsDigit)).ToArray();
        Require(found.Length == 1, "Expected one marker " + name + " under " + root.name + "; found " + found.Length); return found[0];
    }
    static Transform Find(Transform root, string path) { var found = string.IsNullOrEmpty(path) ? null : root.Find(path); Require(found != null, "Missing prefab-relative path: " + path); return found; }
    static string PathOf(Transform child, Transform root) { Require(child != null && child.IsChildOf(root), "Expected a transform inside the character"); return AnimationUtility.CalculateTransformPath(child, root); }
    static T Load<T>(string path) where T : Object { var value = AssetDatabase.LoadAssetAtPath<T>(path); Require(value != null, "Missing " + typeof(T).Name + ": " + path); return value; }
    static bool Finite(Vector3 value) => !float.IsNaN(value.x) && !float.IsInfinity(value.x) && !float.IsNaN(value.y) && !float.IsInfinity(value.y) && !float.IsNaN(value.z) && !float.IsInfinity(value.z);
    static FileAudit AuditFile(string path) => new FileAudit { path = path, guid = path.StartsWith("Assets/", StringComparison.Ordinal) ? AssetDatabase.AssetPathToGUID(path) : null, sha256 = Sha(path), metaSha256 = File.Exists(path + ".meta") ? Sha(path + ".meta") : null };
    static string Sha(string path) { using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant(); }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
