#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Frontier;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Copy this source into the ignored warm project's Assets/Editor, not production Assets.
// Set FRONTIER_JANISSARY146_MANIFEST to an explicit JSON Manifest, then invoke Prepare.
// Prepare imports/assembles and checks static data; ValidatePoseReuse and RenderKeyPoses
// are separate, finite Editor reviews. None builds a player or modifies the unit catalog.
public static class PrepareJanissary146
{
    const string Root = "Assets/Review146";
    const string Character = Root + "/Character/Janissary146.fbx";
    const string Weapon = Root + "/Weapon/Miquelet146.fbx";
    const string PrefabPath = Root + "/Janissary146.prefab";
    const string AssetPath = Root + "/Janissary146.asset";
    const string DonorPath = "Assets/Review138/Baked/BritishComplete.asset";
    const string RestPath = "Assets/Review135/British/British_A_LOD0_18k.fbx";
    const string Attachment = "root/pelvis/spine_01/spine_02/spine_03/clavicle_r/upperarm_r/lowerarm_r/hand_r/Authored musket attachment";
    const float PositionTolerance = .0001f, RotationTolerance = .03f, ScaleTolerance = .0001f;
    static readonly HashSet<string> DonorMeshPaths = new HashSet<string>(new[] {
        "Bags_1", "Buttons", "Hands", "Head_1", "Jacket", "Musket", "Pack", "Shako", "Shoes", "Sling", "Trousers"
    }, StringComparer.Ordinal);
    static readonly string[] ClipNames = { "ArmedIdle", "ArmedWalk", "Aim", "Fire", "HistoricalReload", "Death", "MeleePrepare", "MeleeStrike", "MeleeRecover" };
    static readonly UnitPoseState[] States = { UnitPoseState.Idle, UnitPoseState.Move, UnitPoseState.PreparingAttack,
        UnitPoseState.Fire, UnitPoseState.Reloading, UnitPoseState.Death, UnitPoseState.PreparingAttack, UnitPoseState.Fire, UnitPoseState.Reloading };
    static readonly SkinnedUnitAsset.Variant[] Variants = { SkinnedUnitAsset.Variant.Common, SkinnedUnitAsset.Variant.Common,
        SkinnedUnitAsset.Variant.Ranged, SkinnedUnitAsset.Variant.Ranged, SkinnedUnitAsset.Variant.Ranged,
        SkinnedUnitAsset.Variant.Common, SkinnedUnitAsset.Variant.Melee, SkinnedUnitAsset.Variant.Melee, SkinnedUnitAsset.Variant.Melee };

    [Serializable] public sealed class Manifest
    {
        // This must resolve under the repository's ignored Builds directory.
        public string outputDirectory;
        public bool stripConstantDonorMeshCurves; // Explicit opt-in; default is strict direct reuse.
        public WeaponPlacement weapon = new WeaponPlacement();
        public MaterialSlot[] materials = Array.Empty<MaterialSlot>();
    }
    [Serializable] public sealed class WeaponPlacement
    {
        // Exact paths relative to the imported FBX root, not name-based search.
        public string gripMarker = "GripRight", supportMarker = "SupportLeft", muzzleMarker = "Muzzle", buttMarker = "Butt";
        // Canonical authored attachment space: +Z barrel, +Y up, right palm at zero.
        public Vector3 grip = Vector3.zero, support = new Vector3(0, .012f, .28f), muzzle = new Vector3(0, .055f, 1.18f), butt = new Vector3(0, -.075f, -.32f);
        // Derive rotation/scale from imported marker coordinates, then verify all four points.
        // Set false only when providing an explicitly measured import correction.
        public bool deriveFromMarkers = true;
        public Vector3 importedToAttachmentEuler;
        public float importedToAttachmentScale = 1, markerTolerance = .002f;
    }
    [Serializable] public sealed class MaterialSlot
    {
        public string model; // Exactly "character" or "weapon".
        public string rendererPath;
        public int slot;
        public string sourceMaterialName; // Exact FBX slot name; detects exporter changes.
        public string existingMaterial; // Optional, explicit Unity asset path.
        public string key, shader = "Universal Render Pipeline/Lit";
        public TextureProperty[] textures = Array.Empty<TextureProperty>();
        public FloatProperty[] floats = Array.Empty<FloatProperty>();
        public ColorProperty[] colors = Array.Empty<ColorProperty>();
        public string[] keywords = Array.Empty<string>();
    }
    [Serializable] public sealed class TextureProperty { public string property, assetPath; public bool normalMap, linear; }
    [Serializable] public sealed class FloatProperty { public string property; public float value; }
    [Serializable] public sealed class ColorProperty { public string property; public Color value = Color.white; }
    [Serializable] sealed class ClipAudit
    {
        public string slot, sourcePath, sourceSha256, resultPath, resultSha256, retainedCurvesSha256;
        public string sourceRuntimeCurvesSha256, resultRuntimeCurvesSha256;
        public bool runtimeCurvesIdentical;
        public ClipTiming sourceTiming, resultTiming;
        public string[] removedBindings;
        public int sourceBindings, resultBindings;
    }
    [Serializable] sealed class ClipTiming
    {
        public float length, frameRate, startTime, stopTime, cycleOffset;
        public bool loopTime, loopBlend;
        public string serializedSettingsSha256;
    }
    [Serializable] sealed class MarkerAudit
    {
        public string path;
        public Vector3 importedLocal, attachmentLocal, expected;
        public float error;
    }
    [Serializable] sealed class PoseAudit
    {
        public string clip, worstRotationPath;
        public float phase, sourceSeconds, resultSeconds, maxPositionError, maxRotationError, maxScaleError, leftSupportDistance, rightGripDistance;
        public List<TransformDifference> failures = new List<TransformDifference>();
    }
    [Serializable] sealed class TransformDifference
    {
        public string path;
        public float positionError, rotationError, scaleError;
        public Quaternion sourceRotation, resultRotation;
    }
    [Serializable] sealed class ImageAudit
    {
        public string path, view = "three-quarter from model +Z/+X; not a rear view";
        public Vector3 cameraPosition, target;
        public float orthographicSize;
        public int foregroundPixels, litForegroundPixels;
    }
    [Serializable] sealed class Report
    {
        public string utc, stage, status = "FAIL", error, manifestSha256, characterSha256, weaponSha256, importedAvatar;
        public string runtimeAvatar = "null: matches the verified British Generic-transform player";
        public string scope = "Editor asset checks and finite samples; not full battle acceptance";
        public bool stripConstantDonorMeshCurves;
        public int rootHierarchyTransforms, skins, vertices;
        public float maxRestPositionError, maxRestRotationError, maxRestScaleError;
        public string muzzlePath;
        public string renderPipelinePath, renderRequest;
        public string poseComparisonStatus = "NOT_RUN", visualRenderStatus = "NOT_RUN";
        public int poseSamples, failedPoseSamples, failedPoseTransforms;
        public float maxPosePositionError, maxPoseRotationError, maxPoseScaleError;
        public Vector3 weaponCorrectionEuler;
        public float weaponCorrectionScale;
        public List<ClipAudit> clips = new List<ClipAudit>();
        public List<MarkerAudit> markers = new List<MarkerAudit>();
        public List<PoseAudit> poses = new List<PoseAudit>();
        public List<string> images = new List<string>();
        public List<ImageAudit> imageChecks = new List<ImageAudit>();
    }

    public static void Prepare() => Run("prepare", (m, report) =>
    {
        ConfigureImport();
        var donor = Donor();
        var instance = Object.Instantiate(Load<GameObject>(Character));
        GameObject weapon = null;
        try
        {
            CheckCharacter(instance, report);
            ApplyMaterials(instance, "character", m);
            var parentPath = Attachment.Substring(0, Attachment.LastIndexOf('/'));
            Require(instance.transform.Find(Attachment) == null, "Character already has an authored weapon attachment");
            var attachment = new GameObject("Authored musket attachment").transform;
            attachment.SetParent(Find(instance.transform, parentPath), false);
            var sourceAttachment = Find(donor.prefab.transform, Attachment);
            CopyLocal(sourceAttachment, attachment);
            weapon = Object.Instantiate(Load<GameObject>(Weapon));
            weapon.name = "Miquelet146";
            ApplyMaterials(weapon, "weapon", m);
            // Retain imported root transforms inside a separate axis-correction node.
            var correction = new GameObject("Miquelet axis correction").transform;
            correction.SetParent(attachment, false);
            weapon.transform.SetParent(correction, false);
            PlaceWeapon(weapon.transform, correction, m.weapon, report);
            report.muzzlePath = AnimationUtility.CalculateTransformPath(Find(weapon.transform, m.weapon.muzzleMarker), instance.transform);
            var animator = instance.GetComponent<Animator>();
            animator.avatar = null; animator.runtimeAnimatorController = null; animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var motions = BuildMotions(donor, instance, m, report);
            // All binding/geometry/material checks run before overwriting the review prefab.
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            Require(prefab != null, "Could not save Janissary review prefab");
            var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(AssetPath);
            if (asset == null) { asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>(); AssetDatabase.CreateAsset(asset, AssetPath); }
            asset.name = "Janissary146"; asset.prefab = prefab; asset.motions = motions; asset.muzzlePath = report.muzzlePath;
            asset.localPosition = donor.localPosition; asset.localEuler = donor.localEuler; asset.scale = donor.scale; asset.blendSeconds = donor.blendSeconds;
            Require(asset.IsUsable(out var reason), reason);
            EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets();
            ValidateInstalled(m, report, false);
        }
        finally { Object.DestroyImmediate(instance); if (weapon != null) Object.DestroyImmediate(weapon); }
    });

    public static void PrepareAndRender() { Prepare(); RenderKeyPoses(); }
    public static void Validate() => Run("static-validation", (m, r) => ValidateInstalled(m, r, true));
    public static void ValidatePoseReuse() => Run("pose-reuse", (m, r) =>
    {
        ValidateInstalled(m, r, true);
        Require(ComparePlayers(m, r), "Pose comparison failed; all 45 samples are recorded in the report");
    });
    public static void RenderKeyPoses() => Run("key-poses", (m, r) =>
    {
        ValidateInstalled(m, r, true);
        bool posesPassed = ComparePlayers(m, r);
        Render(m, r);
        Require(posesPassed, "Pose comparison failed; all 45 samples and visual review images are retained");
    });
    public static void RenderForVisualReview() => Run("visual-only", (m, r) =>
    {
        r.scope = "Static asset checks and visual images only; 45-sample pose comparison not run by this entry point";
        ValidateInstalled(m, r, true); Render(m, r);
    });

    static void Run(string stage, Action<Manifest, Report> operation)
    {
        // Generated FBX/material/animation assets must stay under ignored Builds, not public Assets.
        string project = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
        Require(project.Contains("/Builds/") && !Directory.Exists(Path.Combine(project, ".git")), "Run only in the isolated warm project below Builds");
        string manifestPath = Environment.GetEnvironmentVariable("FRONTIER_JANISSARY146_MANIFEST");
        Require(!string.IsNullOrEmpty(manifestPath) && File.Exists(manifestPath), "FRONTIER_JANISSARY146_MANIFEST must name the explicit JSON manifest");
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
        Require(manifest != null && manifest.weapon != null && manifest.materials != null && !string.IsNullOrEmpty(manifest.outputDirectory), "Manifest requires weapon, materials and outputDirectory");
        string output = Path.GetFullPath(manifest.outputDirectory).Replace('\\', '/');
        Require(output.Contains("/Builds/"), "Review output must stay under ignored Builds");
        manifest.outputDirectory = output; Directory.CreateDirectory(output);
        var report = new Report { utc = DateTime.UtcNow.ToString("o"), stage = stage, manifestSha256 = Sha(manifestPath), stripConstantDonorMeshCurves = manifest.stripConstantDonorMeshCurves };
        var donorHashes = Donor().motions.Select(x => AssetDatabase.GetAssetPath(x.clip)).Distinct().ToDictionary(x => x, Sha);
        try
        {
            operation(manifest, report);
            foreach (var pair in donorHashes) Require(Sha(pair.Key) == pair.Value, "Source motion changed: " + pair.Key);
            report.status = "PASS";
        }
        catch (Exception e) { report.error = e.ToString(); throw; }
        finally { File.WriteAllText(Path.Combine(output, stage + ".json"), JsonUtility.ToJson(report, true)); }
        Debug.Log("JANISSARY146_" + stage.ToUpperInvariant() + "_PASS " + output);
    }

    static void ConfigureImport()
    {
        var baseline = AssetImporter.GetAtPath(RestPath) as ModelImporter;
        var importer = AssetImporter.GetAtPath(Character) as ModelImporter;
        var weapon = AssetImporter.GetAtPath(Weapon) as ModelImporter;
        Require(baseline != null && importer != null && weapon != null, "Missing baseline/character/weapon FBX importer");
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.humanDescription = baseline.humanDescription;
        importer.globalScale = baseline.globalScale; importer.useFileScale = baseline.useFileScale;
        importer.bakeAxisConversion = baseline.bakeAxisConversion;
        importer.optimizeGameObjects = false; importer.isReadable = true; importer.importAnimation = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.SaveAndReimport();
        weapon.animationType = ModelImporterAnimationType.None; weapon.importAnimation = false;
        weapon.isReadable = true; weapon.optimizeGameObjects = false;
        weapon.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; weapon.SaveAndReimport();
        Directory.CreateDirectory(Root + "/Materials"); Directory.CreateDirectory(Root + "/Baked"); AssetDatabase.Refresh();
    }

    static SkinnedUnitAsset Donor()
    {
        var donor = Load<SkinnedUnitAsset>(DonorPath);
        Require(donor.motions != null && donor.motions.Length == 9, "BritishComplete must contain exactly nine slots");
        Require(donor.prefab.GetComponent<Animator>().avatar == null, "British runtime Avatar contract changed");
        for (int i = 0; i < 9; i++)
        {
            var motion = donor.motions[i];
            Require(motion != null && motion.clip != null && motion.state == States[i] && motion.variant == Variants[i] && motion.clip.name == ClipNames[i], "Unexpected British slot " + i);
            Require(!motion.clip.humanMotion && !motion.clip.legacy, "Expected baked Generic clip: " + motion.clip.name);
            Require(AnimationUtility.GetObjectReferenceCurveBindings(motion.clip).Length == 0 && AnimationUtility.GetAnimationEvents(motion.clip).Length == 0, "Unexpected object binding/event: " + motion.clip.name);
        }
        return donor;
    }

    static void CheckCharacter(GameObject character, Report report)
    {
        var baseline = Load<GameObject>(RestPath);
        var animator = character.GetComponent<Animator>();
        Require(animator != null && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman, "Imported character needs its own valid human Avatar");
        report.importedAvatar = AssetDatabase.GetAssetPath(animator.avatar) + ":" + animator.avatar.name;
        report.characterSha256 = Sha(Character); report.weaponSha256 = Sha(Weapon);
        SameTransform(character.transform, baseline.transform, ref report.maxRestPositionError, ref report.maxRestRotationError, ref report.maxRestScaleError, "imported model root");
        var expected = Find(baseline.transform, "root").GetComponentsInChildren<Transform>(true);
        var actual = Find(character.transform, "root").GetComponentsInChildren<Transform>(true);
        Require(expected.Length == 68 && actual.Length == 68, "Expected root container plus exactly 67 bone transforms before weapon assembly");
        report.rootHierarchyTransforms = actual.Length;
        foreach (var t in expected)
        {
            string path = AnimationUtility.CalculateTransformPath(t, baseline.transform);
            SameTransform(Find(character.transform, path), t, ref report.maxRestPositionError, ref report.maxRestRotationError, ref report.maxRestScaleError, "rest " + path);
        }
        var skins = character.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        Require(skins.Length > 0 && character.GetComponentsInChildren<MeshRenderer>(true).Length == 0, "Every character mesh must be skinned");
        report.skins = skins.Length; report.vertices = 0;
        foreach (var skin in skins)
        {
            var mesh = skin.sharedMesh;
            Require(mesh != null && mesh.isReadable && mesh.vertexCount > 0, "Unreadable/empty skin: " + skin.name);
            Require(skin.rootBone != null && skin.bones.Length == mesh.bindposes.Length && skin.bones.All(b => b != null && b.IsChildOf(character.transform)), "Broken skin skeleton: " + skin.name);
            Require(mesh.vertices.All(Finite) && mesh.bindposes.All(Finite), "Nonfinite mesh/bindpose: " + skin.name);
            using (var counts = mesh.GetBonesPerVertex()) using (var weights = mesh.GetAllBoneWeights())
            {
                Require(counts.Length == mesh.vertexCount, "Missing per-vertex weights: " + skin.name);
                int offset = 0;
                for (int vertex = 0; vertex < counts.Length; vertex++)
                {
                    Require(counts[vertex] > 0, "Unweighted vertex " + skin.name + ":" + vertex);
                    float sum = 0;
                    for (int n = 0; n < counts[vertex]; n++)
                    {
                        Require(offset < weights.Length, "Truncated skin weights");
                        var w = weights[offset++];
                        Require(Finite(w.weight) && w.weight >= 0 && w.boneIndex >= 0 && w.boneIndex < skin.bones.Length, "Invalid weight: " + skin.name);
                        sum += w.weight;
                    }
                    Require(Mathf.Abs(sum - 1) < .005f, "Unnormalized vertex weights: " + skin.name + ":" + vertex);
                }
                Require(offset == weights.Length, "Unconsumed weights: " + skin.name);
            }
            report.vertices += mesh.vertexCount;
        }
    }

    static void ApplyMaterials(GameObject model, string kind, Manifest m)
    {
        var entries = m.materials.Where(x => x.model == kind).ToArray();
        var seen = new HashSet<MaterialSlot>();
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            string path = AnimationUtility.CalculateTransformPath(renderer.transform, model.transform);
            var materials = renderer.sharedMaterials;
            Require(materials.Length > 0, "Empty renderer material slots: " + kind + "/" + path);
            for (int i = 0; i < materials.Length; i++)
            {
                var matching = entries.Where(x => x.rendererPath == path && x.slot == i).ToArray();
                Require(matching.Length == 1, "Supply exactly one material mapping: " + kind + "/" + path + " slot " + i);
                var entry = matching[0]; seen.Add(entry);
                Require(materials[i] != null && materials[i].name == entry.sourceMaterialName, "Source material name mismatch: " + kind + "/" + path + " slot " + i);
                materials[i] = Material(entry);
            }
            renderer.sharedMaterials = materials;
        }
        Require(seen.Count == entries.Length, "Unused material mappings for " + kind);
        Require(m.materials.All(x => x.model == "character" || x.model == "weapon"), "Material model must be character or weapon");
    }

    static Material Material(MaterialSlot entry)
    {
        if (!string.IsNullOrEmpty(entry.existingMaterial)) return Load<Material>(entry.existingMaterial);
        Require(!string.IsNullOrEmpty(entry.key) && entry.key.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'), "Material key must be an explicit safe filename");
        Require(entry.textures != null && entry.textures.Any(t => t.property == "_BaseMap"), "Explicit original/color BaseMap required: " + entry.key);
        var shader = Shader.Find(entry.shader); Require(shader != null, "Unknown shader " + entry.shader);
        string path = Root + "/Materials/" + entry.key + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
        material.shader = shader; material.shaderKeywords = Array.Empty<string>();
        foreach (var texture in entry.textures)
        {
            Require(material.HasProperty(texture.property), "Unknown shader texture property " + texture.property);
            // Only set import options for the new review textures; existing shared assets are read-only.
            Require(texture.assetPath.StartsWith(Root + "/", StringComparison.Ordinal), "Copy explicitly mapped textures into Review146 before importing");
            var importer = AssetImporter.GetAtPath(texture.assetPath) as TextureImporter;
            Require(importer != null, "Missing texture importer " + texture.assetPath);
            importer.textureType = texture.normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !texture.normalMap && !texture.linear; importer.maxTextureSize = 2048; importer.SaveAndReimport();
            material.SetTexture(texture.property, Load<Texture2D>(texture.assetPath));
        }
        foreach (var f in entry.floats) { Require(material.HasProperty(f.property) && Finite(f.value), "Invalid material float " + f.property); material.SetFloat(f.property, f.value); }
        foreach (var c in entry.colors) { Require(material.HasProperty(c.property) && Finite((Vector4)c.value), "Invalid material color " + c.property); material.SetColor(c.property, c.value); }
        foreach (string keyword in entry.keywords) material.EnableKeyword(keyword);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void PlaceWeapon(Transform model, Transform correction, WeaponPlacement w, Report report)
    {
        Require(Finite(w.grip) && Finite(w.support) && Finite(w.muzzle) && Finite(w.butt) && Finite(w.markerTolerance) && w.markerTolerance > 0 && w.markerTolerance <= .01f, "Invalid weapon coordinates/tolerance");
        Vector3 Point(string path) => correction.InverseTransformPoint(Find(model, path).position);
        var grip = Point(w.gripMarker); var support = Point(w.supportMarker); var butt = Point(w.buttMarker);
        Quaternion rotation; float scale;
        if (w.deriveFromMarkers)
        {
            var importedForward = support - grip; var importedUp = Vector3.ProjectOnPlane(butt - grip, importedForward);
            var targetForward = w.support - w.grip; var targetUp = Vector3.ProjectOnPlane(w.butt - w.grip, targetForward);
            Require(importedForward.magnitude > .0001f && importedUp.magnitude > .0001f && targetForward.magnitude > .0001f && targetUp.magnitude > .0001f, "Weapon markers cannot define a rigid frame");
            rotation = Quaternion.LookRotation(targetForward, targetUp) * Quaternion.Inverse(Quaternion.LookRotation(importedForward, importedUp));
            scale = targetForward.magnitude / importedForward.magnitude;
        }
        else { Require(Finite(w.importedToAttachmentEuler), "Nonfinite weapon axis correction"); rotation = Quaternion.Euler(w.importedToAttachmentEuler); scale = w.importedToAttachmentScale; }
        Require(Finite(scale) && scale > 0, "Invalid weapon scale");
        correction.localRotation = rotation; correction.localScale = Vector3.one * scale;
        correction.localPosition = w.grip - rotation * (grip * scale);
        report.weaponCorrectionEuler = rotation.eulerAngles; report.weaponCorrectionScale = scale;
        CheckMarkers(model, correction.parent, w, report);
    }

    static void CheckMarkers(Transform model, Transform attachment, WeaponPlacement w, Report report)
    {
        var paths = new[] { w.gripMarker, w.supportMarker, w.muzzleMarker, w.buttMarker };
        var targets = new[] { w.grip, w.support, w.muzzle, w.butt };
        report.markers.Clear();
        for (int i = 0; i < paths.Length; i++)
        {
            var marker = Find(model, paths[i]); var actual = attachment.InverseTransformPoint(marker.position);
            float error = Vector3.Distance(actual, targets[i]);
            report.markers.Add(new MarkerAudit { path = paths[i], importedLocal = model.InverseTransformPoint(marker.position), attachmentLocal = actual, expected = targets[i], error = error });
            Require(error <= w.markerTolerance, "Imported marker fails axis/scale readback: " + paths[i] + " error=" + error);
        }
        Require(Mathf.Abs((w.support - w.grip).z - .28f) < .001f && w.muzzle.z > w.support.z && w.butt.z < w.grip.z, "Weapon marker contract changed");
    }

    static SkinnedUnitAsset.Motion[] BuildMotions(SkinnedUnitAsset donor, GameObject instance, Manifest m, Report report)
    {
        return donor.motions.Select((motion, index) =>
        {
            var source = motion.clip;
            var removed = Removable(source, m.stripConstantDonorMeshCurves);
            AnimationClip clip = source;
            if (m.stripConstantDonorMeshCurves)
            {
                var copy = Object.Instantiate(source); copy.name = source.name;
                try
                {
                    foreach (var binding in removed) AnimationUtility.SetEditorCurve(copy, binding, null);
                    // BakeCombat136 and BakeMusketMelee138 both perform this final step.
                    // Deleting even unrelated editor curves rebuilds Unity's runtime quaternion
                    // tangents; repeat the donor's finalization before comparing runtime data.
                    copy.EnsureQuaternionContinuity();
                    Require(CurveSha(source, b => !DonorMeshPaths.Contains(b.path)) == CurveSha(copy, b => true), "Retained curve values changed: " + source.name);
                    CheckBindings(copy, instance);
                    string path = Root + "/Baked/" + source.name + ".anim";
                    var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    if (existing == null) { AssetDatabase.CreateAsset(copy, path); clip = copy; copy = null; }
                    else { EditorUtility.CopySerialized(copy, existing); EditorUtility.SetDirty(existing); clip = existing; }
                }
                finally { if (copy != null) Object.DestroyImmediate(copy); }
            }
            else CheckBindings(clip, instance);
            AssetDatabase.SaveAssets();
            report.clips.Add(ClipReport(source, clip, removed));
            return new SkinnedUnitAsset.Motion { state = motion.state, variant = motion.variant, clip = clip, sampling = motion.sampling, speed = motion.speed };
        }).ToArray();
    }

    static EditorCurveBinding[] Removable(AnimationClip source, bool enabled)
    {
        if (!enabled) return Array.Empty<EditorCurveBinding>();
        var bindings = AnimationUtility.GetCurveBindings(source).Where(b => DonorMeshPaths.Contains(b.path)).ToArray();
        Require(bindings.Length == 77 && bindings.Select(b => b.path).Distinct().Count() == 11, "Expected seven constant transforms on eleven donor meshes: " + source.name);
        foreach (var b in bindings)
        {
            Require(b.type == typeof(Transform) && (b.propertyName.StartsWith("m_LocalPosition.", StringComparison.Ordinal) || b.propertyName.StartsWith("m_LocalRotation.", StringComparison.Ordinal)), "Cannot remove non-transform donor binding " + BindingName(b));
            var curve = AnimationUtility.GetEditorCurve(source, b);
            Require(curve != null && curve.length > 0 && curve.keys.All(k => Finite(k.value) && Mathf.Abs(k.value - curve.keys[0].value) <= .000001f && Mathf.Abs(k.inTangent) < .000001f && Mathf.Abs(k.outTangent) < .000001f), "Donor mesh curve is not constant: " + BindingName(b));
        }
        return bindings;
    }

    static void CheckBindings(AnimationClip clip, GameObject instance)
    {
        var missing = new List<string>();
        var bindings = AnimationUtility.GetCurveBindings(clip);
        foreach (var b in bindings)
        {
            var target = b.path.Length == 0 ? instance.transform : instance.transform.Find(b.path);
            if (b.type != typeof(Transform) || target == null) missing.Add(BindingName(b));
            var c = AnimationUtility.GetEditorCurve(clip, b);
            Require(c != null && c.length > 0 && c.keys.All(k => Finite(k.time) && Finite(k.value) && Finite(k.inTangent) && Finite(k.outTangent)), "Invalid curve in " + clip.name + ":" + BindingName(b));
        }
        Require(missing.Count == 0, "Missing/unsupported bindings in " + clip.name + ": " + string.Join(", ", missing));
        Require(bindings.Where(b => b.path == "root" || b.path.StartsWith("root/", StringComparison.Ordinal)).Select(b => b.path).Distinct().Count() == 69, "Expected 68 root/bone paths plus authored attachment in " + clip.name);
        Require(AnimationUtility.GetObjectReferenceCurveBindings(clip).Length == 0, "Unexpected object reference curves");
    }

    static ClipAudit ClipReport(AnimationClip source, AnimationClip result, EditorCurveBinding[] removed)
    {
        string sourcePath = AssetDatabase.GetAssetPath(source), resultPath = AssetDatabase.GetAssetPath(result);
        string sourceRuntime = RuntimeCurveSha(sourcePath), resultRuntime = RuntimeCurveSha(resultPath);
        return new ClipAudit {
            slot = source.name, sourcePath = sourcePath, sourceSha256 = Sha(sourcePath), resultPath = resultPath, resultSha256 = Sha(resultPath),
            sourceBindings = AnimationUtility.GetCurveBindings(source).Length, resultBindings = AnimationUtility.GetCurveBindings(result).Length,
            removedBindings = removed.Select(BindingName).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
            retainedCurvesSha256 = CurveSha(result, b => !DonorMeshPaths.Contains(b.path)),
            sourceRuntimeCurvesSha256 = sourceRuntime, resultRuntimeCurvesSha256 = resultRuntime, runtimeCurvesIdentical = sourceRuntime == resultRuntime,
            sourceTiming = Timing(source), resultTiming = Timing(result)
        };
    }

    static ClipTiming Timing(AnimationClip clip)
    {
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        return new ClipTiming { length = clip.length, frameRate = clip.frameRate, startTime = settings.startTime, stopTime = settings.stopTime,
            cycleOffset = settings.cycleOffset, loopTime = settings.loopTime, loopBlend = settings.loopBlend,
            serializedSettingsSha256 = TextSha(YamlSection(File.ReadAllText(AssetDatabase.GetAssetPath(clip)), "m_AnimationClipSettings", "m_EditorCurves")) };
    }

    static string RuntimeCurveSha(string path)
    {
        string yaml = File.ReadAllText(path);
        var text = new StringBuilder();
        foreach (var pair in new[] { new[] { "m_RotationCurves", "m_CompressedRotationCurves" }, new[] { "m_PositionCurves", "m_ScaleCurves" } })
        {
            text.Append(pair[0]).Append('\n');
            var blocks = Regex.Split(YamlSection(yaml, pair[0], pair[1]), "(?m)^  - curve:").Skip(1)
                .Select(block => new { block, path = Regex.Match(block, "(?m)^    path: (.*)$").Groups[1].Value });
            foreach (var block in blocks.Where(b => b.path == "root" || b.path.StartsWith("root/", StringComparison.Ordinal)).OrderBy(b => b.path, StringComparer.Ordinal))
                text.Append(block.block.Trim()).Append('\n');
        }
        return TextSha(text.ToString());
    }
    static string YamlSection(string yaml, string start, string end)
    {
        int a = yaml.IndexOf("  " + start + ":", StringComparison.Ordinal), b = yaml.IndexOf("  " + end + ":", StringComparison.Ordinal);
        Require(a >= 0 && b > a, "Expected text-serialized clip section " + start);
        return yaml.Substring(a, b - a).Replace("\r\n", "\n");
    }

    static void ValidateInstalled(Manifest m, Report report, bool collectClips)
    {
        CheckCharacter(Load<GameObject>(Character), report);
        var donor = Donor(); var target = Load<SkinnedUnitAsset>(AssetPath);
        Require(target.IsUsable(out var reason), reason);
        Require(target.prefab == Load<GameObject>(PrefabPath) && target.motions.Length == 9, "Wrong output prefab or motion count");
        Require(target.prefab.GetComponent<Animator>().avatar == null, "Generic runtime prefab must match British null-avatar contract");
        Require(target.scale == donor.scale && target.localPosition == donor.localPosition && target.localEuler == donor.localEuler && target.blendSeconds == donor.blendSeconds, "Runtime placement/blending changed");
        var attachment = Find(target.prefab.transform, Attachment);
        var model = Find(attachment, "Miquelet axis correction/Miquelet146");
        ValidateMaterialMappings(target.prefab.transform, Load<GameObject>(Character).transform, "character", m);
        ValidateMaterialMappings(model, Load<GameObject>(Weapon).transform, "weapon", m);
        CheckMarkers(model, attachment, m.weapon, report);
        string muzzle = AnimationUtility.CalculateTransformPath(Find(model, m.weapon.muzzleMarker), target.prefab.transform);
        Require(target.muzzlePath == muzzle, "muzzlePath does not point to the actual weapon marker"); report.muzzlePath = muzzle;
        for (int i = 0; i < 9; i++)
        {
            var a = donor.motions[i]; var b = target.motions[i];
            Require(b != null && b.clip != null && b.state == a.state && b.variant == a.variant && b.speed == a.speed && b.sampling == a.sampling && b.clip.name == a.clip.name, "Motion slot changed " + i);
            CheckBindings(b.clip, target.prefab);
            var removed = Removable(a.clip, m.stripConstantDonorMeshCurves);
            Require(CurveSha(a.clip, x => !m.stripConstantDonorMeshCurves || !DonorMeshPaths.Contains(x.path)) == CurveSha(b.clip, x => true), "Retained curves differ: " + a.clip.name);
            if (collectClips) report.clips.Add(ClipReport(a.clip, b.clip, removed));
        }
        foreach (var renderer in target.prefab.GetComponentsInChildren<Renderer>(true))
            foreach (var material in renderer.sharedMaterials)
                Require(material != null && material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") != null, "Missing explicit color material: " + renderer.name);
    }

    static void ValidateMaterialMappings(Transform installed, Transform imported, string kind, Manifest m)
    {
        var entries = m.materials.Where(x => x.model == kind).ToArray();
        int used = 0;
        foreach (var sourceRenderer in imported.GetComponentsInChildren<Renderer>(true))
        {
            string path = AnimationUtility.CalculateTransformPath(sourceRenderer.transform, imported);
            var renderer = Find(installed, path).GetComponent<Renderer>();
            Require(renderer != null && renderer.sharedMaterials.Length == sourceRenderer.sharedMaterials.Length, "Material slot count changed: " + kind + "/" + path);
            for (int slot = 0; slot < renderer.sharedMaterials.Length; slot++)
            {
                var matches = entries.Where(x => x.rendererPath == path && x.slot == slot).ToArray();
                Require(matches.Length == 1, "Manifest does not cover " + kind + "/" + path + " slot " + slot);
                var e = matches[0]; used++;
                Require(sourceRenderer.sharedMaterials[slot] != null && sourceRenderer.sharedMaterials[slot].name == e.sourceMaterialName, "Imported material name changed: " + kind + "/" + path);
                string expectedPath = !string.IsNullOrEmpty(e.existingMaterial) ? e.existingMaterial : Root + "/Materials/" + e.key + ".mat";
                var material = renderer.sharedMaterials[slot];
                Require(material != null && AssetDatabase.GetAssetPath(material) == expectedPath, "Installed material does not match manifest: " + kind + "/" + path);
                if (!string.IsNullOrEmpty(e.existingMaterial)) continue;
                Require(material.shader.name == e.shader, "Shader differs from manifest: " + e.key);
                foreach (var t in e.textures) Require(material.HasProperty(t.property) && material.GetTexture(t.property) == Load<Texture2D>(t.assetPath), "Texture differs from manifest: " + e.key + "/" + t.property);
                foreach (var f in e.floats) Require(material.HasProperty(f.property) && Mathf.Abs(material.GetFloat(f.property) - f.value) <= .000001f, "Float differs from manifest: " + e.key + "/" + f.property);
                foreach (var c in e.colors) Require(material.HasProperty(c.property) && ((Vector4)material.GetColor(c.property) - (Vector4)c.value).sqrMagnitude <= .00000001f, "Color differs from manifest: " + e.key + "/" + c.property);
                foreach (string keyword in e.keywords) Require(material.IsKeywordEnabled(keyword), "Missing keyword: " + e.key + "/" + keyword);
            }
        }
        Require(used == entries.Length, "Unused manifest materials for " + kind);
    }

    static bool ComparePlayers(Manifest m, Report report)
    {
        var source = Donor(); var target = Load<SkinnedUnitAsset>(AssetPath);
        var paths = AnimationUtility.GetCurveBindings(source.motions[0].clip).Select(b => b.path)
            .Where(p => p == "root" || p.StartsWith("root/", StringComparison.Ordinal)).Distinct().ToArray();
        for (int i = 0; i < 9; i++) foreach (float phase in new[] { 0f, .25f, .5f, .75f, .98f })
        {
            var aRoot = new GameObject("British source sample"); var bRoot = new GameObject("Janissary sample");
            try
            {
                var a = Sample(source, i, phase, aRoot); var b = Sample(target, i, phase, bRoot);
                var aModel = a.GetComponentInChildren<Animator>().transform; var bModel = b.GetComponentInChildren<Animator>().transform;
                var sample = new PoseAudit { clip = source.motions[i].clip.name, phase = phase,
                    sourceSeconds = phase * source.motions[i].clip.length / source.motions[i].speed,
                    resultSeconds = phase * target.motions[i].clip.length / target.motions[i].speed };
                foreach (var path in paths)
                {
                    var original = Find(aModel, path); var result = Find(bModel, path);
                    MeasureTransform(original, result, out float p, out float r, out float s);
                    if (r > sample.maxRotationError) sample.worstRotationPath = path;
                    sample.maxPositionError = Mathf.Max(sample.maxPositionError, p); sample.maxRotationError = Mathf.Max(sample.maxRotationError, r); sample.maxScaleError = Mathf.Max(sample.maxScaleError, s);
                    if (p > PositionTolerance || r > RotationTolerance || s > ScaleTolerance)
                        sample.failures.Add(new TransformDifference { path = path, positionError = p, rotationError = r, scaleError = s, sourceRotation = original.localRotation, resultRotation = result.localRotation });
                }
                var weapon = Find(bModel, Attachment + "/Miquelet axis correction/Miquelet146");
                sample.rightGripDistance = Vector3.Distance(Palm(bModel, true), Find(weapon, m.weapon.gripMarker).position);
                sample.leftSupportDistance = Vector3.Distance(Palm(bModel, false), Find(weapon, m.weapon.supportMarker).position);
                // Reload moves the supporting hand; distances are evidence, not an all-phase grip assertion.
                report.poses.Add(sample);
                report.poseSamples++; if (sample.failures.Count > 0) report.failedPoseSamples++;
                report.failedPoseTransforms += sample.failures.Count;
                report.maxPosePositionError = Mathf.Max(report.maxPosePositionError, sample.maxPositionError);
                report.maxPoseRotationError = Mathf.Max(report.maxPoseRotationError, sample.maxRotationError);
                report.maxPoseScaleError = Mathf.Max(report.maxPoseScaleError, sample.maxScaleError);
            }
            finally { Object.DestroyImmediate(aRoot); Object.DestroyImmediate(bRoot); }
        }
        Require(report.poseSamples == 45, "Expected all 45 pose samples");
        report.poseComparisonStatus = report.failedPoseSamples == 0 ? "PASS" : "FAIL";
        return report.failedPoseSamples == 0;
    }

    static SkinnedUnitAnimation Sample(SkinnedUnitAsset asset, int index, float phase, GameObject root)
    {
        var motion = asset.motions[index]; var actor = asset.Create(root.transform); actor.ResetPlayback(0, 0);
        var pose = new AnimationPose { state = motion.state, melee = motion.variant == SkinnedUnitAsset.Variant.Melee, actionPhase = phase, death = phase };
        actor.Apply(pose, 0); actor.Apply(pose, phase * motion.clip.length / motion.speed);
        Require(!actor.UsingFallbackIdle && actor.Muzzle != null, "Runtime sample fell back or lacks muzzle: " + motion.clip.name);
        return actor;
    }

    static void Render(Manifest m, Report report)
    {
        const string pipelinePath = "Assets/Frontier/Settings/FrontierURP.asset";
        var pipeline = Load<UniversalRenderPipelineAsset>(pipelinePath);
        Require(GraphicsSettings.currentRenderPipeline == pipeline, "Key-pose review requires the existing FrontierURP pipeline; current pipeline differs");
        Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Key-pose renders require a graphics device; do not run with -nographics");
        report.renderPipelinePath = pipelinePath; report.renderRequest = "UniversalRenderPipeline.SingleCameraRequest";
        report.visualRenderStatus = "FAIL";
        var previous = SceneManager.GetActiveScene();
        // Unity requires an untitled startup scene to be saved before adding an
        // Editor scene. Preserve it only in this ignored review directory.
        if (string.IsNullOrEmpty(previous.path))
        {
            Require(Application.isBatchMode, "Save the interactive Editor scene before running this review");
            string startup = AssetDatabase.GenerateUniqueAssetPath(Root + "/BatchStartup146.unity");
            Require(EditorSceneManager.SaveScene(previous, startup), "Could not preserve the batch startup scene");
        }
        Require(Application.isBatchMode, "Run finite render review in a separate batch Editor");
        var previousSetup = EditorSceneManager.GetSceneManagerSetup();
        // Match the project's existing batch character-review builders.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var oldTarget = RenderTexture.active;
        var rt = new RenderTexture(768, 768, 24);
        try
        {
            RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.42f, .46f, .52f);
            RenderSettings.ambientEquatorColor = new Color(.27f, .29f, .31f);
            RenderSettings.ambientGroundColor = new Color(.15f, .14f, .12f);
            var cameraObject = new GameObject("Janissary key-pose camera"); SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.AddComponent<Camera>(); camera.scene = scene;
            camera.enabled = false; camera.nearClipPlane = .03f; camera.farClipPlane = 50;
            camera.orthographic = true; camera.orthographicSize = 1.65f; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.12f, .14f, .16f); camera.targetTexture = rt;
            camera.transform.position = new Vector3(3.4f, 2.15f, 5.8f); camera.transform.LookAt(new Vector3(0, 1, 0));
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderType = CameraRenderType.Base; cameraData.SetRenderer(-1); cameraData.renderPostProcessing = false;
            Require(cameraData.scriptableRenderer != null, "FrontierURP default renderer is missing");
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            Require(RenderPipeline.SupportsRenderRequest(camera, request), "Active URP does not support SingleCameraRequest");
            var lightObject = new GameObject("Review daylight"); SceneManager.MoveGameObjectToScene(lightObject, scene);
            var light = lightObject.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.8f; light.color = new Color(1, .95f, .87f);
            light.transform.rotation = Quaternion.Euler(45, 145, 0);
            RenderPipeline.SubmitRenderRequest(camera, request);
            Color32[] background;
            var blank = ReadPixels(rt);
            try { background = blank.GetPixels32(); } finally { Object.DestroyImmediate(blank); }
            // NewScene can unload unused serialized assets; acquire after scene setup.
            var asset = Load<SkinnedUnitAsset>(AssetPath);
            Directory.CreateDirectory(Path.Combine(m.outputDirectory, "KeyPoses"));
            for (int i = 0; i < 9; i++)
                foreach (float phase in i == 4 ? new[] { .15f, .5f, .85f } : i == 3 ? new[] { .1f, .5f } : new[] { .5f })
                {
                    var root = new GameObject("Finite pose sample"); SceneManager.MoveGameObjectToScene(root, scene);
                    Texture2D pixels = null;
                    try
                    {
                        Sample(asset, i, phase, root);
                        var target = FrameGeometry(camera, root);
                        // Complete the first material/texture upload before capture.
                        // A first batch SRP draw can otherwise show stale atlas bindings.
                        RenderPipeline.SubmitRenderRequest(camera, request);
                        var warmup = ReadPixels(rt); Object.DestroyImmediate(warmup);
                        RenderPipeline.SubmitRenderRequest(camera, request); pixels = ReadPixels(rt);
                        string path = Path.Combine(m.outputDirectory, "KeyPoses", ClipNames[i] + "-" + Mathf.RoundToInt(phase * 100) + ".png");
                        var image = new ImageAudit { path = path, cameraPosition = camera.transform.position, target = target, orthographicSize = camera.orthographicSize };
                        var colors = pixels.GetPixels32();
                        for (int p = 0; p < colors.Length; p++)
                            if (Math.Abs(colors[p].r - background[p].r) + Math.Abs(colors[p].g - background[p].g) + Math.Abs(colors[p].b - background[p].b) > 20)
                            {
                                image.foregroundPixels++;
                                if (Math.Max(colors[p].r, Math.Max(colors[p].g, colors[p].b)) > 35) image.litForegroundPixels++;
                            }
                        File.WriteAllBytes(path, pixels.EncodeToPNG()); report.images.Add(path);
                        report.imageChecks.Add(image);
                        Require(image.foregroundPixels > 500 && image.litForegroundPixels > 100, "Blank or unlit key-pose image: " + path);
                    }
                    finally { if (pixels != null) Object.DestroyImmediate(pixels); Object.DestroyImmediate(root); }
                }
            report.visualRenderStatus = "PASS";
        }
        finally
        {
            RenderTexture.active = oldTarget; rt.Release(); Object.DestroyImmediate(rt);
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
        }
    }

    static Texture2D ReadPixels(RenderTexture rt)
    {
        RenderTexture.active = rt;
        var pixels = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        pixels.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); pixels.Apply(); return pixels;
    }

    static Vector3 FrameGeometry(Camera camera, GameObject root)
    {
        var worldPoints = new List<Vector3>(); var scratch = new Mesh();
        try
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Bounds bounds;
                // Compensate import scale before TransformPoint applies it once.
                if (renderer is SkinnedMeshRenderer skin) { skin.BakeMesh(scratch, true); scratch.RecalculateBounds(); bounds = scratch.bounds; }
                else { var filter = renderer.GetComponent<MeshFilter>(); if (filter == null || filter.sharedMesh == null) continue; bounds = filter.sharedMesh.bounds; }
                for (int corner = 0; corner < 8; corner++)
                    worldPoints.Add(renderer.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1))));
            }
        }
        finally { Object.DestroyImmediate(scratch); }
        Require(worldPoints.Count > 0 && worldPoints.All(Finite), "No finite geometry to frame");
        var total = new Bounds(worldPoints[0], Vector3.zero); foreach (var p in worldPoints) total.Encapsulate(p);
        var center = total.center;
        camera.transform.position = center + new Vector3(3.4f, 1.15f, 5.8f); camera.transform.LookAt(center);
        // Project actual posed skin and weapon bounds so the tall hat and long musket remain in frame.
        float half = .5f;
        foreach (var p in worldPoints)
        {
            var local = camera.transform.InverseTransformPoint(p);
            half = Mathf.Max(half, Mathf.Abs(local.y), Mathf.Abs(local.x) / camera.aspect);
        }
        camera.orthographicSize = half * 1.1f;
        return center;
    }

    static string CurveSha(AnimationClip clip, Func<EditorCurveBinding, bool> include)
    {
        var text = new StringBuilder();
        foreach (var b in AnimationUtility.GetCurveBindings(clip).Where(include).OrderBy(BindingName, StringComparer.Ordinal))
        {
            var curve = AnimationUtility.GetEditorCurve(clip, b); text.Append(BindingName(b)).Append('|').Append((int)curve.preWrapMode).Append('|').Append((int)curve.postWrapMode).Append('\n');
            foreach (var k in curve.keys)
            {
                foreach (float v in new[] { k.time, k.value, k.inTangent, k.outTangent, k.inWeight, k.outWeight }) text.Append(v.ToString("R", CultureInfo.InvariantCulture)).Append('|');
                text.Append((int)k.weightedMode).Append('\n');
            }
        }
        using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())));
    }
    static string Sha(string path) { using (var sha = SHA256.Create()) using (var f = File.OpenRead(path)) return Hex(sha.ComputeHash(f)); }
    static string TextSha(string text) { using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(text))); }
    static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
    static string BindingName(EditorCurveBinding b) => b.path + "|" + b.type.FullName + "|" + b.propertyName;
    static T Load<T>(string path) where T : Object { var value = AssetDatabase.LoadAssetAtPath<T>(path); Require(value != null, "Missing asset " + path); return value; }
    static Transform Find(Transform root, string path) { var value = string.IsNullOrEmpty(path) ? root : root.Find(path); Require(value != null, "Missing transform " + root.name + "/" + path); return value; }
    static void CopyLocal(Transform from, Transform to) { to.localPosition = from.localPosition; to.localRotation = from.localRotation; to.localScale = from.localScale; }
    static void SameTransform(Transform a, Transform b, ref float position, ref float rotation, ref float scale, string context)
    {
        MeasureTransform(a, b, out float p, out float r, out float s);
        position = Mathf.Max(position, p); rotation = Mathf.Max(rotation, r); scale = Mathf.Max(scale, s);
        Require(p <= PositionTolerance && r <= RotationTolerance && s <= ScaleTolerance, "Transform mismatch " + context + " position=" + p + " rotation=" + r + " scale=" + s);
    }
    static void MeasureTransform(Transform a, Transform b, out float p, out float r, out float s)
    {
        Require(Finite(a.localPosition) && Finite(a.localRotation) && Finite(a.localScale) && Finite(b.localPosition) && Finite(b.localRotation) && Finite(b.localScale), "Nonfinite transform " + a.name + "/" + b.name);
        // Relative quaternion avoids acos(dot) falsely reporting ~0.04 degrees for
        // identical float quaternions whose stored norm is just below one.
        var delta = Quaternion.Inverse(a.localRotation) * b.localRotation;
        r = 2 * Mathf.Atan2(new Vector3(delta.x, delta.y, delta.z).magnitude, Mathf.Abs(delta.w)) * Mathf.Rad2Deg;
        p = Vector3.Distance(a.localPosition, b.localPosition); s = Vector3.Distance(a.localScale, b.localScale);
    }
    static Vector3 Palm(Transform root, bool right)
    {
        string side = right ? "r" : "l";
        string path = "root/pelvis/spine_01/spine_02/spine_03/clavicle_" + side + "/upperarm_" + side + "/lowerarm_" + side + "/hand_" + side;
        return Vector3.Lerp(Find(root, path).position, Find(root, path + "/middle_01_" + side).position, .7f);
    }
    static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);
    static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    static bool Finite(Vector4 v) => Finite(v.x) && Finite(v.y) && Finite(v.z) && Finite(v.w);
    static bool Finite(Quaternion q) => Finite(q.x) && Finite(q.y) && Finite(q.z) && Finite(q.w);
    static bool Finite(Matrix4x4 m) { for (int i = 0; i < 16; i++) if (!Finite(m[i])) return false; return true; }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
