#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Frontier;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Separate cold batch Editor, with graphics enabled. This entry point samples in-memory
// instances only. Set FRONTIER_WORKER149_RENDER_OUTPUT to a fresh directory under
// Builds/AssetResearch149, then execute RenderCoureurWorker149.Run.
public static class RenderCoureurWorker149
{
    const string AssetPath = "Assets/Review149/CoureurWorker149.asset";
    const string PipelinePath = "Assets/Frontier/Settings/FrontierURP.asset";
    [Serializable] sealed class FileAudit { public string path, sha256, metaSha256; }
    [Serializable] sealed class Joint { public string name; public Vector3 world; }
    [Serializable] sealed class Marker { public string name, path; public Vector3 world, toolLocal, bodyLocal; }
    [Serializable] sealed class Skin
    {
        public string path; public int vertices; public Vector3 min, max;
        public float lowestY, highestY, maxVertexMotionFromRest;
    }
    [Serializable] sealed class Gear
    {
        public string tool, path; public bool active;
        public Vector3 rightPalmInTool, leftPalmInTool, gripWorld, shaftDirectionWorld, bladeDirectionWorld;
        public Vector3 min, max;
        public float rightGripDistance, leftGripDistance, holdingGripDistance, rightPalmToShaftLine, leftPalmToShaftLine;
        public float closestVertexToTorsoAxis;
        public List<Marker> markers = new List<Marker>();
    }
    [Serializable] sealed class Frame
    {
        public int slot, resolution; public string state, variant, clip, clipPath, selectedTool, image, imageSha256;
        public float phase, clipSeconds, bodyLowestY, shoeLowestY, maxVertexMotionFromRest;
        public Vector3 bodyMin, bodyMax, visibleMin, visibleMax, cameraPosition, cameraTarget;
        public float orthographicSize;
        public int nonBackgroundPixels, shoeVertexCount;
        public List<Joint> joints = new List<Joint>();
        public List<Skin> skins = new List<Skin>();
        public List<Gear> equipment = new List<Gear>();
        public List<string> reviewSignals = new List<string>();
    }
    [Serializable] sealed class Report
    {
        public string utc, status = "FAIL", error, asset = AssetPath, pipeline = PipelinePath;
        public string sampling = "Fresh prefab instance per sample; AnimationClip.SampleAnimation at phase times clip.length, then every skin BakeMesh(useScale:true). No graph blending or simulation state changes.";
        public string view = "Front three-quarter: character +X/+Z, slightly elevated. Ground plane is y=0; camera fits visible posed geometry.";
        public string signalMeaning = "Ground, grip and torso-distance thresholds are visual-review signals, not exact mesh collision or gameplay acceptance. Death may lift the feet. Shaft-line distances describe an infinite marker axis.";
        public string renderRequest = "URP SingleCameraRequest: one warmup draw/readback, then recorded draw/readback per image";
        public bool inputsUnchanged;
        public int slots, samples, signalFrames;
        public List<FileAudit> inputs = new List<FileAudit>();
        public List<Frame> frames = new List<Frame>();
    }
    sealed class Geometry
    {
        public readonly List<Vector3> points = new List<Vector3>();
        public readonly Dictionary<string, Vector3[]> vertices = new Dictionary<string, Vector3[]>();
        public readonly Dictionary<string, int[]> shoeIndices = new Dictionary<string, int[]>();
    }

    public static void Run()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/');
        Require(Application.isBatchMode && project.Contains("/Builds/") && !Directory.Exists(Path.Combine(project, ".git")), "Run only in the isolated warm project using a separate batch Editor");
        Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Render requires a graphics device; omit -nographics");
        string output = Environment.GetEnvironmentVariable("FRONTIER_WORKER149_RENDER_OUTPUT");
        Require(!string.IsNullOrWhiteSpace(output) && Path.IsPathRooted(output), "Set FRONTIER_WORKER149_RENDER_OUTPUT to an absolute directory");
        output = Path.GetFullPath(output).Replace('\\', '/');
        Require(output.Contains("/Builds/AssetResearch149/"), "Output must stay under Builds/AssetResearch149");
        Require(!Directory.Exists(output) || !Directory.EnumerateFileSystemEntries(output).Any(), "Use a fresh output directory to preserve previous review images");
        Directory.CreateDirectory(output);
        var report = new Report { utc = DateTime.UtcNow.ToString("o") };
        var previousTarget = RenderTexture.active; Scene scene = default; Material groundMaterial = null;
        try
        {
            var paths = AssetDatabase.GetDependencies(AssetPath, true).Where(File.Exists)
                .Concat(AssetDatabase.FindAssets("t:SkinnedUnitCatalog").Select(AssetDatabase.GUIDToAssetPath)).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();
            report.inputs = paths.Select(AuditFile).ToList();
            // A preview scene has no backing asset and does not save or close the startup scene.
            scene = EditorSceneManager.NewPreviewScene();
            Require(scene.IsValid(), "Could not create an in-memory review scene");
            var camera = CreateCamera(scene);
            var pipeline = Load<UniversalRenderPipelineAsset>(PipelinePath);
            Require(GraphicsSettings.currentRenderPipeline == pipeline, "Expected the existing FrontierURP pipeline");
            AddLight(scene, "Worker149 key", 1.65f, new Color(1, .95f, .87f), new Vector3(38, 145, 0));
            AddLight(scene, "Worker149 fill", .65f, new Color(.76f, .85f, 1), new Vector3(25, -35, 0));
            groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            groundMaterial.SetColor("_BaseColor", new Color(.25f, .27f, .23f)); groundMaterial.SetFloat("_Smoothness", .04f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Review ground y=0";
            SceneManager.MoveGameObjectToScene(ground, scene); ground.transform.localScale = Vector3.one * .65f;
            Object.DestroyImmediate(ground.GetComponent<Collider>()); ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
            // Reload after scene creation: scene operations can unload unused asset references.
            var asset = Load<SkinnedUnitAsset>(AssetPath);
            Require(asset.IsUsable(out string reason), "Worker asset: " + reason);
            Require(asset.motions.Length == 14 && asset.equipment.Length == 5, "Expected 14 slots and five equipment bindings");
            Require(asset.prefab.GetComponent<Animator>().avatar == null, "Expected baked Generic worker playback");
            report.slots = asset.motions.Length;
            for (int index = 0; index < asset.motions.Length; index++)
            {
                var motion = asset.motions[index]; bool work = IsWork(motion.state);
                foreach (float phase in work ? new[] { 0f, .25f, .5f, .75f, 1f } : new[] { 0f, .5f, 1f })
                    report.frames.Add(Sample(asset, motion, index, phase, work || motion.variant == SkinnedUnitAsset.Variant.Melee ? 768 : 512, scene, camera, output));
            }
            Require(report.frames.Count == 52, "Expected 42 standard and ten additional work samples");
            report.samples = report.frames.Count; report.signalFrames = report.frames.Count(f => f.reviewSignals.Count > 0);
            foreach (var before in report.inputs)
            {
                var after = AuditFile(before.path);
                Require(before.sha256 == after.sha256 && before.metaSha256 == after.metaSha256, "Review modified an input: " + before.path);
            }
            report.inputsUnchanged = true; report.status = "PASS";
        }
        catch (Exception e) { report.error = e.ToString(); throw; }
        finally
        {
            RenderTexture.active = previousTarget;
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            if (groundMaterial != null) Object.DestroyImmediate(groundMaterial);
            report.samples = report.frames.Count;
            File.WriteAllText(Path.Combine(output, "poses.json"), JsonUtility.ToJson(report, true) + "\n");
        }
        Debug.Log("COUREUR_WORKER149_RENDER_PASS samples=" + report.samples + " reviewSignalFrames=" + report.signalFrames + " " + output);
    }

    static Frame Sample(SkinnedUnitAsset asset, SkinnedUnitAsset.Motion motion, int index, float phase, int resolution, Scene scene, Camera camera, string output)
    {
        var host = new GameObject("Worker149 finite pose " + index); SceneManager.MoveGameObjectToScene(host, scene);
        var frame = new Frame { slot = index, state = motion.state.ToString(), variant = motion.variant.ToString(), clip = motion.clip.name,
            clipPath = AssetDatabase.GetAssetPath(motion.clip), phase = phase, clipSeconds = phase * motion.clip.length, resolution = resolution };
        try
        {
            var placement = new GameObject("Asset placement").transform; placement.SetParent(host.transform, false);
            placement.localPosition = asset.localPosition; placement.localEulerAngles = asset.localEuler; placement.localScale = Vector3.one * asset.scale;
            var model = Object.Instantiate(asset.prefab, placement, false); model.name = asset.prefab.name; model.SetActive(true);
            var animator = model.GetComponent<Animator>(); animator.runtimeAnimatorController = null; animator.applyRootMotion = false; animator.enabled = false;
            var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Require(skins.SelectMany(s => s.bones).Distinct().Count() == 67, "Unexpected skeleton bone count");
            foreach (var skin in skins) { skin.updateWhenOffscreen = true; Require(skin.sharedMesh != null && skin.sharedMesh.vertexCount > 0, "Empty skin: " + skin.name); }
            var rest = BakeBody(model.transform, skins, null, null);
            SelectShoeVertices(model.transform, skins, rest);
            Require(!motion.clip.legacy && !motion.clip.humanMotion, "Only baked Generic clips may be sampled");
            motion.clip.SampleAnimation(model, frame.clipSeconds);
            WorkerTool tool = ToolFor(motion); frame.selectedTool = tool.ToString();
            foreach (var binding in asset.equipment) Find(model.transform, binding.path).gameObject.SetActive(binding.tool == tool);
            var body = BakeBody(model.transform, skins, rest, frame);
            var bodyBounds = BoundsOf(body.points); frame.bodyMin = bodyBounds.min; frame.bodyMax = bodyBounds.max;
            frame.bodyLowestY = bodyBounds.min.y; frame.maxVertexMotionFromRest = frame.skins.Max(s => s.maxVertexMotionFromRest);
            frame.shoeVertexCount = rest.shoeIndices.Values.Sum(indices => indices.Length);
            Require(frame.shoeVertexCount > 0, "No foot-weighted shoe vertices found for ground measurement");
            frame.shoeLowestY = rest.shoeIndices.SelectMany(pair => pair.Value.Select(i => body.vertices[pair.Key][i].y)).Min();
            Vector3 right = Palm(model.transform, "r"), left = Palm(model.transform, "l");
            frame.joints.Add(new Joint { name = "rightPalm", world = right }); frame.joints.Add(new Joint { name = "leftPalm", world = left });
            foreach (string name in new[] { "hand_r", "hand_l", "middle_01_r", "middle_01_l", "pelvis", "spine_01", "spine_03", "head", "foot_r", "foot_l" })
                frame.joints.Add(new Joint { name = name, world = Named(model.transform, name).position });
            var visible = new List<Vector3>(body.points);
            Vector3 torsoLow = Named(model.transform, "spine_01").position, torsoHigh = Named(model.transform, "spine_03").position;
            foreach (var binding in asset.equipment)
            {
                var node = Find(model.transform, binding.path);
                var gear = new Gear { tool = binding.tool.ToString(), path = binding.path, active = node.gameObject.activeInHierarchy,
                    rightPalmInTool = node.InverseTransformPoint(right), leftPalmInTool = node.InverseTransformPoint(left) };
                string[] names = binding.tool == WorkerTool.None ? new[] { "GripRight", "SupportLeft", "Muzzle", "Butt" } : new[] { "Grip0", "HandleUp", "BladeOut" };
                foreach (string name in names)
                {
                    var marker = MarkerNamed(node, name);
                    gear.markers.Add(new Marker { name = marker.name, path = AnimationUtility.CalculateTransformPath(marker, model.transform), world = marker.position,
                        toolLocal = node.InverseTransformPoint(marker.position), bodyLocal = model.transform.InverseTransformPoint(marker.position) });
                }
                gear.gripWorld = gear.markers[0].world;
                gear.rightGripDistance = Vector3.Distance(right, gear.gripWorld); gear.leftGripDistance = Vector3.Distance(left, gear.gripWorld);
                gear.holdingGripDistance = binding.tool == WorkerTool.Basket ? gear.leftGripDistance : gear.rightGripDistance;
                gear.shaftDirectionWorld = (gear.markers[binding.tool == WorkerTool.None ? 2 : 1].world - gear.gripWorld).normalized;
                gear.bladeDirectionWorld = binding.tool == WorkerTool.None ? Vector3.zero : (gear.markers[2].world - gear.gripWorld).normalized;
                gear.rightPalmToShaftLine = Vector3.Cross(right - gear.gripWorld, gear.shaftDirectionWorld).magnitude;
                gear.leftPalmToShaftLine = Vector3.Cross(left - gear.gripWorld, gear.shaftDirectionWorld).magnitude;
                var points = RigidPoints(node); var bounds = BoundsOf(points); gear.min = bounds.min; gear.max = bounds.max;
                gear.closestVertexToTorsoAxis = points.Min(p => DistanceToSegment(p, torsoLow, torsoHigh));
                if (gear.active)
                {
                    visible.AddRange(points);
                    if (gear.holdingGripDistance > .08f) frame.reviewSignals.Add("Active " + binding.tool + " grip is over 8 cm from its holding palm");
                    if (binding.tool != WorkerTool.None && gear.closestVertexToTorsoAxis < .075f) frame.reviewSignals.Add("Active tool has a vertex within 7.5 cm of the spine_01 to spine_03 axis; inspect for torso penetration");
                }
                frame.equipment.Add(gear);
            }
            Require(frame.equipment.Count(g => g.active) == 1 && frame.equipment.Single(g => g.active).tool == frame.selectedTool, "Incorrect equipment visibility");
            if (frame.bodyLowestY < -.03f) frame.reviewSignals.Add("Body skin extends over 3 cm below y=0");
            if (motion.state != UnitPoseState.Death && frame.shoeLowestY > .10f) frame.reviewSignals.Add("Measured shoe vertices are over 10 cm above y=0");
            var visibleBounds = BoundsOf(visible); frame.visibleMin = visibleBounds.min; frame.visibleMax = visibleBounds.max;
            Require(bodyBounds.size.magnitude > .1f && bodyBounds.size.magnitude < 10 && visibleBounds.size.magnitude < 15, "Implausible posed geometry bounds");
            FrameCamera(camera, visible, placement.TransformDirection(new Vector3(3.4f, 1.15f, 5.8f)), frame);
            frame.image = Path.Combine(output, index.ToString("00") + "-" + frame.state + "-" + frame.variant + "-p" + Mathf.RoundToInt(phase * 100).ToString("000") + ".png");
            Draw(camera, resolution, frame); frame.imageSha256 = Sha(frame.image);
            return frame;
        }
        finally { Object.DestroyImmediate(host); }
    }

    static Geometry BakeBody(Transform root, SkinnedMeshRenderer[] skins, Geometry rest, Frame frame)
    {
        var result = new Geometry(); var scratch = new Mesh();
        try
        {
            foreach (var skin in skins)
            {
                skin.BakeMesh(scratch, true); var vertices = scratch.vertices;
                Require(vertices.Length == skin.sharedMesh.vertexCount, "BakeMesh vertex count changed: " + skin.name);
                string path = AnimationUtility.CalculateTransformPath(skin.transform, root);
                for (int i = 0; i < vertices.Length; i++)
                {
                    vertices[i] = skin.transform.TransformPoint(vertices[i]); Require(Finite(vertices[i]), "Nonfinite baked vertex: " + path);
                }
                result.vertices.Add(path, vertices); result.points.AddRange(vertices);
                if (frame == null) continue;
                var bounds = BoundsOf(vertices); float moved = 0;
                for (int i = 0; i < vertices.Length; i++) moved = Mathf.Max(moved, Vector3.Distance(vertices[i], rest.vertices[path][i]));
                frame.skins.Add(new Skin { path = path, vertices = vertices.Length, min = bounds.min, max = bounds.max, lowestY = bounds.min.y, highestY = bounds.max.y, maxVertexMotionFromRest = moved });
            }
        }
        finally { Object.DestroyImmediate(scratch); }
        return result;
    }

    static void SelectShoeVertices(Transform root, SkinnedMeshRenderer[] skins, Geometry rest)
    {
        // Export joins garments and shoes into Coureur149_Clothing. Select measured
        // low rest vertices with at least half their weight on a foot bone instead
        // of assuming a separate Shoes renderer survives the authored export.
        float maxRestY = rest.points.Min(p => p.y) + .20f;
        foreach (var skin in skins)
        {
            string path = AnimationUtility.CalculateTransformPath(skin.transform, root);
            var feet = new HashSet<int>(Enumerable.Range(0, skin.bones.Length).Where(i => skin.bones[i].name == "foot_r" || skin.bones[i].name == "foot_l"));
            if (feet.Count == 0) continue;
            var selected = new List<int>();
            using (var counts = skin.sharedMesh.GetBonesPerVertex())
            using (var weights = skin.sharedMesh.GetAllBoneWeights())
            {
                Require(counts.Length == rest.vertices[path].Length, "Skin weight count changed: " + path);
                int cursor = 0;
                for (int i = 0; i < counts.Length; i++)
                {
                    float footWeight = 0;
                    for (int w = 0; w < counts[i]; w++) { var influence = weights[cursor++]; if (feet.Contains(influence.boneIndex)) footWeight += influence.weight; }
                    if (footWeight >= .5f && rest.vertices[path][i].y <= maxRestY) selected.Add(i);
                }
                Require(cursor == weights.Length, "Skin weight layout changed: " + path);
            }
            if (selected.Count > 0) rest.shoeIndices.Add(path, selected.ToArray());
        }
    }

    static List<Vector3> RigidPoints(Transform node)
    {
        var points = new List<Vector3>();
        foreach (var mesh in node.GetComponentsInChildren<MeshFilter>(true))
        {
            Require(mesh.sharedMesh != null, "Empty equipment mesh");
            foreach (var local in mesh.sharedMesh.vertices)
            {
                var point = mesh.transform.TransformPoint(local); Require(Finite(point), "Nonfinite equipment vertex"); points.Add(point);
            }
        }
        Require(points.Count > 0, "Equipment has no rigid geometry: " + node.name); return points;
    }

    static Camera CreateCamera(Scene scene)
    {
        var obj = new GameObject("Worker149 front three-quarter camera"); SceneManager.MoveGameObjectToScene(obj, scene);
        var camera = obj.AddComponent<Camera>(); camera.scene = scene; camera.enabled = false;
        camera.orthographic = true; camera.aspect = 1; camera.nearClipPlane = .03f; camera.farClipPlane = 50;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f, .14f, .16f);
        var data = obj.AddComponent<UniversalAdditionalCameraData>(); data.renderType = CameraRenderType.Base;
        data.SetRenderer(-1); data.renderPostProcessing = false;
        Require(data.scriptableRenderer != null, "FrontierURP default renderer is missing"); return camera;
    }
    static void AddLight(Scene scene, string name, float intensity, Color color, Vector3 euler)
    {
        var obj = new GameObject(name); SceneManager.MoveGameObjectToScene(obj, scene); obj.transform.eulerAngles = euler;
        var light = obj.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = intensity; light.color = color; light.shadows = LightShadows.Soft;
    }
    static void FrameCamera(Camera camera, List<Vector3> points, Vector3 offset, Frame frame)
    {
        var bounds = BoundsOf(points); Vector3 target = bounds.center;
        camera.transform.position = target + offset; camera.transform.LookAt(target); float half = .5f;
        foreach (var point in points)
        {
            var local = camera.transform.InverseTransformPoint(point); half = Mathf.Max(half, Mathf.Abs(local.y), Mathf.Abs(local.x));
        }
        camera.orthographicSize = half * 1.14f; frame.cameraPosition = camera.transform.position; frame.cameraTarget = target; frame.orthographicSize = camera.orthographicSize;
    }
    static void Draw(Camera camera, int size, Frame frame)
    {
        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32); Texture2D pixels = null;
        var previous = RenderTexture.active;
        try
        {
            Require(rt.Create(), "Could not create review render target"); camera.targetTexture = rt;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            Require(RenderPipeline.SupportsRenderRequest(camera, request), "URP SingleCameraRequest is unavailable");
            RenderPipeline.SubmitRenderRequest(camera, request); pixels = ReadPixels(rt); Object.DestroyImmediate(pixels); pixels = null;
            RenderPipeline.SubmitRenderRequest(camera, request); pixels = ReadPixels(rt);
            var colors = pixels.GetPixels32(); Color32 background = colors[colors.Length - 1];
            frame.nonBackgroundPixels = colors.Count(c => Math.Abs(c.r - background.r) + Math.Abs(c.g - background.g) + Math.Abs(c.b - background.b) > 24);
            Require(frame.nonBackgroundPixels > 500, "Review image has no visible scene content"); File.WriteAllBytes(frame.image, pixels.EncodeToPNG());
        }
        finally { camera.targetTexture = null; RenderTexture.active = previous; if (pixels != null) Object.DestroyImmediate(pixels); rt.Release(); Object.DestroyImmediate(rt); }
    }
    static Texture2D ReadPixels(RenderTexture rt)
    {
        RenderTexture.active = rt; var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); texture.Apply(); return texture;
    }
    static WorkerTool ToolFor(SkinnedUnitAsset.Motion motion) => motion.variant switch {
        SkinnedUnitAsset.Variant.Melee => WorkerTool.Axe, SkinnedUnitAsset.Variant.Axe => WorkerTool.Axe,
        SkinnedUnitAsset.Variant.Pick => WorkerTool.Pick, SkinnedUnitAsset.Variant.Hammer => WorkerTool.Hammer,
        SkinnedUnitAsset.Variant.Basket => WorkerTool.Basket, _ => WorkerTool.None
    };
    static bool IsWork(UnitPoseState state) => state == UnitPoseState.Gather || state == UnitPoseState.Build || state == UnitPoseState.Repair;
    static Vector3 Palm(Transform root, string side) => Vector3.Lerp(Named(root, "hand_" + side).position, Named(root, "middle_01_" + side).position, .7f);
    static Transform Named(Transform root, string name) { var found = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray(); Require(found.Length == 1, "Expected one bone: " + name); return found[0]; }
    static Transform MarkerNamed(Transform root, string name)
    {
        var found = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name || t.name.StartsWith(name + ".", StringComparison.Ordinal) && t.name.Length > name.Length + 1 && t.name.Substring(name.Length + 1).All(char.IsDigit)).ToArray();
        Require(found.Length == 1, "Expected one marker " + name + " in " + root.name); return found[0];
    }
    static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b) { Vector3 d = b - a; return Vector3.Distance(p, a + d * (d.sqrMagnitude > .0000001f ? Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude) : 0)); }
    static Bounds BoundsOf(IEnumerable<Vector3> points) { using (var it = points.GetEnumerator()) { Require(it.MoveNext(), "No measured geometry"); var bounds = new Bounds(it.Current, Vector3.zero); while (it.MoveNext()) bounds.Encapsulate(it.Current); Require(Finite(bounds.center) && Finite(bounds.size), "Nonfinite geometry bounds"); return bounds; } }
    static Transform Find(Transform root, string path) { var found = root.Find(path); Require(found != null, "Missing equipment: " + path); return found; }
    static bool Finite(Vector3 p) => !float.IsNaN(p.x) && !float.IsInfinity(p.x) && !float.IsNaN(p.y) && !float.IsInfinity(p.y) && !float.IsNaN(p.z) && !float.IsInfinity(p.z);
    static T Load<T>(string path) where T : Object { var value = AssetDatabase.LoadAssetAtPath<T>(path); Require(value != null, "Missing asset: " + path); return value; }
    static FileAudit AuditFile(string path) => new FileAudit { path = path, sha256 = Sha(path), metaSha256 = File.Exists(path + ".meta") ? Sha(path + ".meta") : null };
    static string Sha(string path) { using (var algorithm = SHA256.Create()) using (var stream = File.OpenRead(path)) return BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-", "").ToLowerInvariant(); }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
