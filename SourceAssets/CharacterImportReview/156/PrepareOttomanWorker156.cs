#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Frontier;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

public static class PrepareOttomanWorker156
{
    const string Root = "Assets/LocalArt/Ottoman/Review156";
    const string Fbx = Root + "/Ottoman156.fbx";
    const string Prefab = Root + "/OttomanWorker156.prefab";
    const string Asset = Root + "/OttomanWorker156.asset";
    const string MaterialPath = Root + "/OttomanCloth156.mat";
    const string CatalogResource = "UnitVisuals/SkinnedUnits";

    [Serializable] sealed class Dependency
    {
        public string path, guid, sha256, metaSha256;
    }

    [Serializable] sealed class Receipt
    {
        public string status, catalogPath, catalogBeforeSha256, catalogAfterSha256;
        public int triangles, bones, motions, tools;
        public float maximumBindDifference;
        public Dependency[] dependencies;
    }

    public static void Prepare()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        Require(project.Contains("/Builds/") && !Directory.Exists(Path.Combine(project, ".git")), "Use the warm review project");
        string receiptPath = Environment.GetEnvironmentVariable("FRONTIER_OTTOMAN156_PREPARE_RECEIPT");
        Require(!string.IsNullOrEmpty(receiptPath) && Path.IsPathRooted(receiptPath), "Set absolute output for the receipt");
        var catalog = Resources.Load<SkinnedUnitCatalog>(CatalogResource);
        Require(catalog != null, "The ordinary client catalog must be present");
        var donor = catalog.Resolve("coureur", "france", 2);
        Require(donor != null && donor.motions.Length == 14 && donor.equipment.Length == 5, "The accepted French worker is required");
        string catalogPath = AssetDatabase.GetAssetPath(catalog);
        byte[] original = File.ReadAllBytes(catalogPath);
        var originalEntries = catalog.entries.ToArray();
        Require(!originalEntries.Any(e => e.unitId == "villager" && e.civilization == "ottoman"),
            "An Ottoman worker already exists");

        var importer = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        var donorClothes = donor.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .Single(x => x.name == "Coureur149_Clothing");
        var donorImporter = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(donorClothes.sharedMesh));
        importer.animationType = donorImporter.animationType;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.humanDescription = donorImporter.humanDescription;
        importer.importAnimation = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.optimizeGameObjects = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var skins = fbx.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var imported = skins.SingleOrDefault(x => x.name == "Ottoman156_Clothing");
        Require(imported != null, "Expected Ottoman156_Clothing skin; found: " +
            string.Join(", ", skins.Select(x => x.name + "/" + x.sharedMesh.name)));
        var instance = Object.Instantiate(donor.prefab);
        try
        {
            instance.name = "OttomanWorker156";
            var clothes = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(x => x.name == "Coureur149_Clothing");
            var sourceRoot = instance.transform;
            var transforms = sourceRoot.GetComponentsInChildren<Transform>(true).ToLookup(t => t.name);
            var bones = imported.bones.Select(bone => transforms[bone.name].Single()).ToArray();
            float bindDifference = 0;
            for (int i = 0; i < bones.Length; i++)
            {
                Matrix4x4 actual = bones[i].worldToLocalMatrix * clothes.transform.localToWorldMatrix;
                Matrix4x4 expected = imported.sharedMesh.bindposes[i];
                for (int value = 0; value < 16; value++)
                    bindDifference = Mathf.Max(bindDifference, Mathf.Abs(actual[value] - expected[value]));
            }
            Require(bindDifference < .005f, "New clothes bind does not match the existing rig: " + bindDifference);

            var oldMaterial = clothes.sharedMaterial;
            var shader = Resources.Load<Shader>("SkinnedTeamLit");
            Require(shader != null && shader.isSupported, "The team tint shader is unavailable");
            var clothMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (clothMaterial == null)
            {
                clothMaterial = new Material(oldMaterial) { name = "OttomanCloth156" };
                AssetDatabase.CreateAsset(clothMaterial, MaterialPath);
            }
            clothMaterial.shader = shader;
            clothMaterial.SetTexture("_BaseMap", Texture("Albedo", true));
            clothMaterial.SetTexture("_BumpMap", Texture("Normal", false, true));
            clothMaterial.SetTexture("_MetallicGlossMap", Texture("MetalSmooth", false));
            clothMaterial.SetTexture("_TeamMaskMap", Texture("TeamMask", false));
            clothMaterial.SetFloat("_TeamMaskEnabled", 2);
            clothMaterial.EnableKeyword("_NORMALMAP");
            clothMaterial.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(clothMaterial);
            clothes.sharedMesh = imported.sharedMesh;
            clothes.bones = bones;
            clothes.rootBone = transforms[imported.rootBone.name].Single();
            clothes.sharedMaterials = new[] { clothMaterial };
            var oldBounds = clothes.localBounds;
            oldBounds.Expand(.20f);
            clothes.localBounds = oldBounds;
            clothes.name = "Ottoman156_Clothing";

            var firearm = donor.equipment.Single(e => e.tool == WorkerTool.None);
            var weapon = sourceRoot.Find(firearm.path);
            Require(weapon != null, "The donor firearm path is missing");
            Object.DestroyImmediate(weapon.gameObject);
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, Prefab);
            Require(prefab != null, "Prefab save failed");
            var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(Asset);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>();
                AssetDatabase.CreateAsset(asset, Asset);
            }
            asset.name = "OttomanWorker156";
            asset.prefab = prefab;
            asset.localPosition = donor.localPosition;
            asset.localEuler = donor.localEuler;
            asset.scale = donor.scale;
            asset.blendSeconds = donor.blendSeconds;
            asset.muzzlePath = "";
            asset.motions = donor.motions.Where(m => m.variant != SkinnedUnitAsset.Variant.Ranged)
                .Select(m => CivilianMotion(m, transforms, sourceRoot)).ToArray();
            asset.equipment = donor.equipment.Where(e => e.tool != WorkerTool.None).ToArray();
            Require(asset.IsUsable(out string reason), reason);
            Require(asset.motions.Length == 11 && asset.equipment.Length == 4, "Unexpected worker animation or tool contract");
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            var receipt = new Receipt
            {
                status = "PASS", catalogPath = catalogPath, catalogBeforeSha256 = Sha(original),
                maximumBindDifference = bindDifference, bones = bones.Length,
                motions = asset.motions.Length, tools = asset.equipment.Length,
                triangles = (int)clothes.sharedMesh.GetIndexCount(0) / 3,
                dependencies = AssetDatabase.GetDependencies(Asset, true).Where(File.Exists)
                    .Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)).Select(p => new Dependency
                    {
                        path = p, guid = AssetDatabase.AssetPathToGUID(p),
                        sha256 = Sha(File.ReadAllBytes(p)), metaSha256 = Sha(File.ReadAllBytes(p + ".meta"))
                    }).ToArray()
            };

            try
            {
                catalog.entries = originalEntries.Append(new SkinnedUnitCatalog.Entry
                {
                    unitId = "villager", civilization = "ottoman", minAge = 1, maxAge = 5, asset = asset
                }).ToArray();
                catalog.Rebuild();
                for (int age = 1; age <= 5; age++)
                {
                    Require(catalog.Resolve("villager", "ottoman", age) == asset, "Ottoman worker resolution failed");
                    Require(catalog.Resolve("coureur", "france", age) == donor, "French worker resolution changed");
                    Require(catalog.Resolve("villager", "coast", age) != asset, "Another civilization selected the Ottoman worker");
                }
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
                receipt.catalogAfterSha256 = Sha(File.ReadAllBytes(catalogPath));
                File.WriteAllText(receiptPath, JsonUtility.ToJson(receipt, true) + "\n");
            }
            catch
            {
                File.WriteAllBytes(catalogPath, original);
                AssetDatabase.ImportAsset(catalogPath, ImportAssetOptions.ForceUpdate);
                throw;
            }
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    static SkinnedUnitAsset.Motion CivilianMotion(SkinnedUnitAsset.Motion motion,
        ILookup<string, Transform> destination, Transform destinationRoot)
    {
        if (motion.state != UnitPoseState.Idle && motion.state != UnitPoseState.Move) return motion;
        // Keep the grounded lower-body tracks. Restore the original unarmed
        // shoulders, arms and hands from the same free source clips.
        bool walking = motion.state == UnitPoseState.Move;
        string sourceName = walking ? "HumanM@Walk01_Forward" : "HumanM@Idle01";
        string sourcePath = "Assets/Review136/Motions/" + sourceName + ".fbx";
        var source = AssetDatabase.LoadAllAssetsAtPath(sourcePath).OfType<AnimationClip>()
            .Single(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal));
        var retarget = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Review141/French/FrenchCandidate141.fbx"));
        var graph = PlayableGraph.Create("Ottoman unarmed motion");
        try
        {
            var animator = retarget.GetComponent<Animator>();
            Require(source.humanMotion && animator.avatar.isHuman, "Unarmed clips require the humanoid import rig");
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.enabled = true;
            animator.Rebind();
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var mixer = AnimationLayerMixerPlayable.Create(graph, 1);
            var playable = AnimationClipPlayable.Create(graph, source);
            playable.SetSpeed(0);
            playable.SetApplyFootIK(false);
            playable.SetApplyPlayableIK(false);
            graph.Connect(playable, 0, mixer, 0);
            mixer.SetInputWeight(0, 1);
            AnimationPlayableOutput.Create(graph, "Unarmed pose", animator).SetSourcePlayable(mixer);
            graph.Play();
            var arms = new[] { HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder }
                .SelectMany(bone => animator.GetBoneTransform(bone).GetComponentsInChildren<Transform>(true))
                .ToArray();
            var rotations = new Quaternion[arms.Length];
            var first = new Quaternion[arms.Length];
            var swing = new float[arms.Length];
            var curves = arms.Select(_ => new[] { new AnimationCurve(), new AnimationCurve(),
                new AnimationCurve(), new AnimationCurve() }).ToArray();
            int samples = Mathf.Max(2, Mathf.CeilToInt(motion.clip.length * 30));
            for (int sample = 0; sample <= samples; sample++)
            {
                float phase = sample / (float)samples;
                playable.SetTime(sample == samples ? 0 : phase * source.length);
                graph.Evaluate(0);
                for (int i = 0; i < arms.Length; i++)
                {
                    Quaternion rotation = sample == samples ? first[i] : arms[i].localRotation;
                    if (sample == 0) first[i] = rotation;
                    swing[i] = Mathf.Max(swing[i], Quaternion.Angle(rotation, first[i]));
                    if (sample > 0 && Quaternion.Dot(rotation, rotations[i]) < 0)
                        rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
                    rotations[i] = rotation;
                    for (int axis = 0; axis < 4; axis++)
                        curves[i][axis].AddKey(phase * motion.clip.length, rotation[axis]);
                }
            }

            var upperArmSwing = arms.Select((arm, i) => (arm.name, angle: swing[i]))
                .Where(pair => pair.name is "upperarm_l" or "upperarm_r").ToArray();
            Require(upperArmSwing.Length == 2 && upperArmSwing.All(arm => arm.angle > (walking ? 10 : 1)),
                "Unarmed source produced no arm movement: " + string.Join(", ", upperArmSwing));
            Debug.Log(sourceName + " unarmed shoulders: " + string.Join(", ", upperArmSwing));

            var clip = Object.Instantiate(motion.clip);
            clip.name = walking ? "CivilianWalk156" : "CivilianIdle156";
            for (int i = 0; i < arms.Length; i++)
            {
                var target = destination[arms[i].name].Single();
                string path = AnimationUtility.CalculateTransformPath(target, destinationRoot);
                for (int axis = 0; axis < 4; axis++)
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform),
                        "m_LocalRotation." + "xyzw"[axis]), curves[i][axis]);
            }
            clip.EnsureQuaternionContinuity();
            string pathToClip = Root + "/" + clip.name + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(pathToClip);
            if (existing == null)
                AssetDatabase.CreateAsset(clip, pathToClip);
            else
            {
                EditorUtility.CopySerialized(clip, existing);
                Object.DestroyImmediate(clip);
                clip = existing;
            }

            return new SkinnedUnitAsset.Motion
            {
                clip = clip, state = motion.state, variant = motion.variant,
                sampling = motion.sampling, speed = motion.speed
            };
        }
        finally
        {
            graph.Destroy();
            Object.DestroyImmediate(retarget);
        }
    }

    static Texture2D Texture(string label, bool srgb, bool normal = false)
    {
        string path = Root + "/Textures/Ottoman156_" + label + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = srgb;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaSource = label == "MetalSmooth" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static string Sha(byte[] bytes)
    {
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }

    static void Require(bool passed, string reason)
    {
        if (!passed) throw new InvalidOperationException(reason);
    }
}
#endif
