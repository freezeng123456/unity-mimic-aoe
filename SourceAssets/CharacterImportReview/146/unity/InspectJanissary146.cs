#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Independent intake: copy into the ignored warm project's Assets/Editor.
// Run -executeMethod InspectJanissary146.Run after copying both FBXs/textures.
// FRONTIER_JANISSARY146_INTAKE_OUTPUT is an absolute directory below Builds.
// No manifest, prepared prefab, donor motions, player build, or scene is needed.
public static class InspectJanissary146
{
    const string Character = "Assets/Review146/Character/Janissary146.fbx";
    const string Weapon = "Assets/Review146/Weapon/Miquelet146.fbx";
    static readonly string[] MarkerNames = { "GripRight", "SupportLeft", "Muzzle", "Butt" };

    [Serializable] sealed class Intake
    {
        public string schema = "janissary146-intake-v1", status = "INSPECTED", utc, unityVersion, projectDirectory;
        public string renderPipelinePath, renderPipelineType;
        public Model[] models;
    }
    [Serializable] sealed class Model
    {
        public string model, assetPath, sha256, rootName, animationType, avatarSetup, avatarPath;
        public bool optimizeGameObjects, importAnimation, readable, avatarValid, avatarHuman;
        public float globalScale;
        public Node[] transforms;
        public RendererInfo[] renderers;
        public Marker[] markers;
        public string[] missingMarkerNames;
    }
    [Serializable] sealed class Node
    {
        // Empty path names the imported FBX root; all other paths are relative to it.
        public string path, name, parentPath;
        public Vector3 localPosition, localEuler, localScale, modelLocalPosition;
        public Quaternion localRotation, modelLocalRotation;
        public bool meshNode, referencedSkinBone;
    }
    [Serializable] sealed class RendererInfo
    {
        public string rendererPath, rendererType, meshName, meshAssetPath, rootBonePath;
        public int vertices, triangles, subMeshes;
        public bool meshReadable;
        public string[] bonePaths;
        public Slot[] slots;
    }
    [Serializable] sealed class Slot
    {
        // These four fields can be copied verbatim into PrepareJanissary146.Manifest.materials.
        public string model, rendererPath, sourceMaterialName;
        public int slot;
        public string sourceMaterialPath, shader;
        public TextureInfo[] assignedTextures;
    }
    [Serializable] sealed class TextureInfo
    {
        public string property, textureName, assetPath;
        public int width, height;
    }
    [Serializable] sealed class Marker
    {
        // marker.path is the exact path expected by the builder's weapon marker fields.
        public string name, path, parentPath;
        public Vector3 localPosition, localScale, modelLocalPosition, modelParentPosition;
        public Quaternion localRotation;
    }

    public static void Run()
    {
        string project = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
        Require(project.Contains("/Builds/") && !Directory.Exists(Path.Combine(project, ".git")), "Run intake only inside the ignored warm project below Builds");
        string output = Environment.GetEnvironmentVariable("FRONTIER_JANISSARY146_INTAKE_OUTPUT");
        Require(!string.IsNullOrEmpty(output) && Path.IsPathRooted(output), "Set FRONTIER_JANISSARY146_INTAKE_OUTPUT to an absolute directory below Builds");
        output = Path.GetFullPath(output).Replace('\\', '/');
        Require(output.Contains("/Builds/"), "Intake output must stay under Builds");
        Directory.CreateDirectory(output);
        var pipeline = GraphicsSettings.currentRenderPipeline;
        var report = new Intake {
            utc = DateTime.UtcNow.ToString("o"), unityVersion = Application.unityVersion, projectDirectory = project,
            renderPipelinePath = pipeline == null ? "" : AssetDatabase.GetAssetPath(pipeline),
            renderPipelineType = pipeline == null ? "Built-in" : pipeline.GetType().FullName,
            models = new[] { ReadModel("character", Character), ReadModel("weapon", Weapon) }
        };
        string path = Path.Combine(output, "intake.json");
        File.WriteAllText(path, JsonUtility.ToJson(report, true));
        // Parse the written JSON so a truncated/invalid report cannot be announced as complete.
        Require(JsonUtility.FromJson<Intake>(File.ReadAllText(path)).models.Length == 2, "Intake JSON readback failed");
        Debug.Log("JANISSARY146_INTAKE_COMPLETE " + path);
    }

    static Model ReadModel(string kind, string path)
    {
        Require(File.Exists(path), "Missing FBX " + path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imported = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        Require(imported != null && importer != null, "FBX import failed " + path);
        var root = imported.transform;
        var transforms = root.GetComponentsInChildren<Transform>(true);
        var renderers = imported.GetComponentsInChildren<Renderer>(true);
        var bones = new HashSet<Transform>(imported.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s => s.bones).Where(b => b != null));
        string Relative(Transform t) => t == null ? "<null>" : AnimationUtility.CalculateTransformPath(t, root);
        var animator = imported.GetComponent<Animator>();
        var avatar = animator == null ? null : animator.avatar;
        var result = new Model {
            model = kind, assetPath = path, sha256 = Sha(path), rootName = imported.name,
            animationType = importer.animationType.ToString(), avatarSetup = importer.avatarSetup.ToString(),
            optimizeGameObjects = importer.optimizeGameObjects, importAnimation = importer.importAnimation, readable = importer.isReadable,
            globalScale = importer.globalScale, avatarPath = avatar == null ? "" : AssetDatabase.GetAssetPath(avatar),
            avatarValid = avatar != null && avatar.isValid, avatarHuman = avatar != null && avatar.isHuman,
            transforms = transforms.Select(t => new Node {
                path = Relative(t), name = t.name, parentPath = t == root ? null : Relative(t.parent),
                localPosition = t.localPosition, localRotation = t.localRotation, localEuler = t.localEulerAngles, localScale = t.localScale,
                modelLocalPosition = root.InverseTransformPoint(t.position), modelLocalRotation = Quaternion.Inverse(root.rotation) * t.rotation,
                meshNode = t.GetComponent<Renderer>() != null, referencedSkinBone = bones.Contains(t)
            }).OrderBy(t => t.path, StringComparer.Ordinal).ToArray(),
            renderers = renderers.Select(renderer => ReadRenderer(kind, root, renderer)).OrderBy(r => r.rendererPath, StringComparer.Ordinal).ToArray(),
            markers = transforms.Where(t => MarkerNames.Contains(t.name)).Select(t => new Marker {
                name = t.name, path = Relative(t), parentPath = t == root ? null : Relative(t.parent),
                localPosition = t.localPosition, localRotation = t.localRotation, localScale = t.localScale,
                modelLocalPosition = root.InverseTransformPoint(t.position),
                // Includes the FBX root's imported transform, matching the builder's axis correction input.
                modelParentPosition = root.localPosition + root.localRotation * Vector3.Scale(root.localScale, root.InverseTransformPoint(t.position))
            }).OrderBy(t => t.path, StringComparer.Ordinal).ToArray()
        };
        result.missingMarkerNames = kind == "weapon" ? MarkerNames.Where(n => result.markers.All(m => m.name != n)).ToArray() : Array.Empty<string>();
        return result;
    }

    static RendererInfo ReadRenderer(string kind, Transform root, Renderer renderer)
    {
        var skin = renderer as SkinnedMeshRenderer;
        var filter = renderer.GetComponent<MeshFilter>();
        var mesh = skin != null ? skin.sharedMesh : filter == null ? null : filter.sharedMesh;
        string path = AnimationUtility.CalculateTransformPath(renderer.transform, root);
        var info = new RendererInfo {
            rendererPath = path, rendererType = renderer.GetType().Name,
            meshName = mesh == null ? "" : mesh.name, meshAssetPath = mesh == null ? "" : AssetDatabase.GetAssetPath(mesh),
            vertices = mesh == null ? 0 : mesh.vertexCount, subMeshes = mesh == null ? 0 : mesh.subMeshCount,
            meshReadable = mesh != null && mesh.isReadable,
            rootBonePath = skin == null || skin.rootBone == null ? "<none>" : AnimationUtility.CalculateTransformPath(skin.rootBone, root),
            bonePaths = skin == null ? Array.Empty<string>() : skin.bones.Select(b => b == null ? "<null>" : AnimationUtility.CalculateTransformPath(b, root)).ToArray(),
            slots = renderer.sharedMaterials.Select((material, slot) => new Slot {
                model = kind, rendererPath = path, slot = slot, sourceMaterialName = material == null ? "<null>" : material.name,
                sourceMaterialPath = material == null ? "" : AssetDatabase.GetAssetPath(material), shader = material == null || material.shader == null ? "" : material.shader.name,
                assignedTextures = material == null ? Array.Empty<TextureInfo>() : material.GetTexturePropertyNames().Where(p => material.GetTexture(p) != null).Select(p => {
                    var texture = material.GetTexture(p);
                    return new TextureInfo { property = p, textureName = texture.name, assetPath = AssetDatabase.GetAssetPath(texture), width = texture.width, height = texture.height };
                }).ToArray()
            }).ToArray()
        };
        if (mesh != null) for (int i = 0; i < mesh.subMeshCount; i++) if (mesh.GetTopology(i) == MeshTopology.Triangles) info.triangles += checked((int)(mesh.GetIndexCount(i) / 3));
        return info;
    }
    static string Sha(string path) { using (var hash = SHA256.Create()) using (var file = File.OpenRead(path)) return BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "").ToLowerInvariant(); }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
