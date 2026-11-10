using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Frontier;
using UnityEngine;
using UnityEngine.Rendering;

// Disposable review-project driver. Only normal StartMatch, pause and camera
// operations are used: no Spawn, fog Reveal, simulation Step, or game commands.
// Run with -reviewOutput DIR; after can also use -reviewReference BEFORE/receipt.json.
[DefaultExecutionOrder(1000)]
public sealed class NativeVegetationReview142 : MonoBehaviour
{
    const int Width = 1280, Height = 720, Seed = 42, WarmFrames = 30;
    public string toolSha256, baseScene;
    GameController game;
    string output, worldHash, simulationHash;
    Receipt receipt, reference;
    readonly List<CaseReceipt> cases = new List<CaseReceipt>();

    [Serializable] sealed class Receipt
    {
        public string scope = "Normal seed-42 Frontier duel, British versus Ottomans, paused at time zero. Two cameras over naturally visible real resource trees. No added entities, reveals, commands or simulation steps.";
        public string visibleTreeDefinition = "Observer-visible alive tree with an active model renderer intersecting the main camera frustum; this is not an occlusion/pixel query.";
        public string toolSha256, baseScene, buildGuid, unityVersion, gpu, worldSha256, simulationSha256, rulesSha256, logicSummarySha256;
        public int width = Width, height = Height, seed = Seed, warmFrames = WarmFrames, simulationSteps, resourceCount, entityCount;
        public bool paused, referenceProvided, referenceMatched;
        public float simulationSeconds, nativeDefaultCameraSize;
        public string map, playerCivilization, opponentCivilization;
        public int anchorTreeId;
        public Vector2 forestCenter, forestEdge;
        public int[] forestTreeIds;
        public EntityRecord[] entities;
        public string fogSha256;
        public int[] fogCellCounts;
        public Vector3[] terrainObstacles;
        public LightingRecord lighting;
        public CaseReceipt[] cases;
    }
    [Serializable] sealed class EntityRecord
    {
        public int id, owner;
        public string type, kind, fog;
        public Vector2 position;
        public float hp, remaining, surfaceHeight;
        public bool alive, visibleToObserver;
    }
    [Serializable] sealed class CaseReceipt
    {
        public string name, image, imageSha256, cameraSha256, stateBeforeSha256, stateAfterSha256, simulationSha256;
        public bool stateUnchanged, controllerDisabled, controlsDisabled;
        public CameraRecord camera;
        public int[] logicalTreeIdsInFrame;
        public int visibleTreeCount, visibleTreeRenderers, uniqueTreeMeshes, uniqueTreeMaterials;
        public long visibleTreeTriangles;
        public TreeRecord[] trees;
        public MaterialRecord[] materials;
    }
    [Serializable] sealed class CameraRecord
    {
        public string name;
        public bool orthographic;
        public Vector3 position, euler, focusWorld;
        public Vector2 controlsFocus;
        public float size, aspect, fieldOfView, nearClip, farClip;
        public int cullingMask, pixelWidth, pixelHeight;
        public Rect rect;
        public float[] projection, worldToCamera;
    }
    [Serializable] sealed class TreeRecord
    {
        public int id;
        public Vector2 logicalPosition;
        public bool logicalVisible, active, inFrustum;
        public Vector3 modelPosition, modelScale, boundsCenter, boundsSize;
        public long triangles;
        public RendererRecord[] renderers;
    }
    [Serializable] sealed class RendererRecord
    {
        public string path, mesh, shadowCasting;
        public int vertices, subMeshes;
        public long triangles;
        public bool enabled, active, inFrustum, receiveShadows, propertyBlock;
        public Color blockBaseColor, blockColor;
        public int[] materialIndices;
    }
    [Serializable] sealed class MaterialRecord
    {
        public string name, shader;
        public int renderQueue;
        public string[] keywords;
        public PropertyRecord[] properties;
    }
    [Serializable] sealed class PropertyRecord
    {
        public string name, type, texture, filter, wrap;
        public float value;
        public Vector4 vector;
        public int width, height, anisotropy;
    }
    [Serializable] sealed class LightingRecord
    {
        public Color ambient;
        public string ambientMode, pipeline, colorSpace;
        public LightRecord[] lights;
    }
    [Serializable] sealed class LightRecord
    {
        public string name, type, shadows;
        public Vector3 position, euler;
        public Color color;
        public float intensity, shadowStrength, bias, normalBias;
    }

    IEnumerator Start()
    {
        var args = Environment.GetCommandLineArgs();
        string Arg(string key) { int at = Array.IndexOf(args, key); return at >= 0 && at + 1 < args.Length ? args[at + 1] : null; }
        if (Array.IndexOf(args, "-reviewOutput") < 0) yield break;
        if (string.IsNullOrWhiteSpace(Arg("-reviewOutput"))) throw new ArgumentException("-reviewOutput needs a directory");
        output = Path.GetFullPath(Arg("-reviewOutput"));
        Directory.CreateDirectory(output);
        Application.logMessageReceived += OnLog;
        if (Arg("-reviewReference") != null) reference = JsonUtility.FromJson<Receipt>(File.ReadAllText(Path.GetFullPath(Arg("-reviewReference"))));
        game = GetComponent<GameController>();
        if (game == null || game.Controls == null) throw new InvalidOperationException("Review requires initialized GameController");
        game.enabled = false; game.Controls.enabled = false;
        Application.runInBackground = true; Application.targetFrameRate = 30;
        QualitySettings.vSyncCount = 0; Time.captureDeltaTime = 1f / 30;
        Screen.SetResolution(Width, Height, FullScreenMode.Windowed);
        yield return null;
        game.SelectAuthoredScenario(null);
        game.PlayerCivilization = "coast"; game.OpponentCivilization = "ottoman";
        game.SkirmishMode = "duel"; game.SelectedMap = MapTopology.Frontier;
        game.MatchSeed = Seed; game.AgeLimit = 5; game.SelectedObjective = "elimination";
        game.OpponentDifficulty = "standard"; game.DeckPreset = "economy";
        game.Autoplay = false; game.BenchmarkMode = false;
        game.StartMatch();
        var world = game.World;
        if (world == null) throw new InvalidOperationException(game.Notice);
        world.Paused = true;
        var trees = world.Entities.Where(e => e.Alive && e.def.id == "tree" && world.IsVisible(game.ObserverPlayer, e)).OrderBy(e => e.id).ToArray();
        if (trees.Length < 6) throw new InvalidOperationException("Opening visibility must contain a real tree group");
        var home = world.OpeningTownPosition(0);
        // Choose an existing dense opening cluster, entirely from logical state.
        // Neither imported bounds nor art variants affect target selection.
        var anchor = trees.OrderByDescending(t => trees.Count(o => (o.position - t.position).sqrMagnitude <= 64))
            .ThenBy(t => (t.position - home).sqrMagnitude).ThenBy(t => t.id).First();
        var forest = trees.Where(t => (t.position - anchor.position).sqrMagnitude <= 64).ToArray();
        var center = forest.Aggregate(Vector2.zero, (sum, t) => sum + t.position) / forest.Length;
        var edge = forest.OrderBy(t => t.position.y).ThenBy(t => Mathf.Abs(t.position.x - center.x)).ThenBy(t => t.id).First().position;
        var worldJson = JsonUtility.ToJson(world.CaptureState());
        worldHash = SnapshotCodec.Hash(worldJson);
        simulationHash = SnapshotCodec.Hash(JsonUtility.ToJson(game.Simulation.CaptureState()));
        File.WriteAllText(Path.Combine(output, "world-state.json"), worldJson);
        var fog = world.Fog.CaptureState();
        receipt = new Receipt
        {
            toolSha256 = toolSha256, baseScene = baseScene, buildGuid = Application.buildGUID,
            unityVersion = Application.unityVersion, gpu = SystemInfo.graphicsDeviceName,
            worldSha256 = worldHash, simulationSha256 = simulationHash, rulesSha256 = SnapshotCodec.RulesHash(world.Rules),
            map = world.MapId, playerCivilization = world.Players[0].civilization, opponentCivilization = world.Players[1].civilization,
            entityCount = world.Entities.Count, resourceCount = world.Entities.Count(e => e.def.kind == EntityKind.Resource),
            simulationSeconds = world.Time, simulationSteps = game.Simulation.StepCount, paused = world.Paused,
            nativeDefaultCameraSize = game.GameCamera.orthographicSize, anchorTreeId = anchor.id,
            forestCenter = center, forestEdge = edge, forestTreeIds = forest.Select(t => t.id).OrderBy(id => id).ToArray(),
            entities = world.Entities.OrderBy(e => e.id).Select(e => new EntityRecord { id = e.id, owner = e.owner, type = e.def.id,
                kind = e.def.kind.ToString(), position = e.position, hp = e.hp, remaining = e.remaining, alive = e.Alive,
                visibleToObserver = world.IsVisible(game.ObserverPlayer, e), fog = world.Fog.At(game.ObserverPlayer, e.position).ToString(),
                surfaceHeight = world.SurfaceHeight(e.position) }).ToArray(),
            fogSha256 = Hash(Encoding.UTF8.GetBytes(string.Join(",", fog))),
            fogCellCounts = new[] { fog.Count(v => v == 0), fog.Count(v => v == 1), fog.Count(v => v == 2) },
            terrainObstacles = world.TerrainObstacles.ToArray(), lighting = ReadLighting(), referenceProvided = reference != null
        };
        receipt.logicSummarySha256 = SnapshotCodec.Hash(JsonUtility.ToJson(receipt.entities == null ? null : new LogicRecords { entities = receipt.entities,
            obstacles = receipt.terrainObstacles, rules = receipt.rulesSha256, fog = receipt.fogSha256, world = worldHash, simulation = simulationHash }));
        yield return Capture("01-forest-edge", edge + Vector2.up * 1.5f, 6.8f);
        yield return Capture("02-forest-rts", center, 26f);
        receipt.cases = cases.ToArray();
        if (reference != null) CompareReference();
        WriteReceipt();
        Debug.Log("VEGETATION142_REVIEW_PASS world=" + worldHash + " cases=2 reference=" + receipt.referenceMatched);
        Application.Quit(0);
    }

    [Serializable] sealed class LogicRecords
    { public EntityRecord[] entities; public Vector3[] obstacles; public string rules, fog, world, simulation; }

    IEnumerator Capture(string name, Vector2 subject, float size)
    {
        game.Controls.RestoreCamera(subject, size); game.Controls.enabled = false;
        var camera = game.GameCamera;
        camera.orthographic = true; camera.orthographicSize = size; camera.aspect = Width / (float)Height;
        camera.transform.rotation = Quaternion.Euler(50, 0, 0);
        var focus = new Vector3(subject.x, game.World.SurfaceHeight(subject), subject.y) - camera.transform.up * (size * .18f);
        camera.transform.position = focus - camera.transform.forward * 70;
        for (int i = 0; i < WarmFrames; i++) yield return new WaitForEndOfFrame();
        if (Screen.width != Width || Screen.height != Height) throw new InvalidOperationException("Expected 1280x720 native framebuffer");
        string after = SnapshotCodec.Hash(JsonUtility.ToJson(game.World.CaptureState()));
        string sim = SnapshotCodec.Hash(JsonUtility.ToJson(game.Simulation.CaptureState()));
        if (after != worldHash || sim != simulationHash || game.World.Time != 0 || game.Simulation.StepCount != 0)
            throw new InvalidOperationException("Camera/warmup changed normal simulation state");
        var frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        byte[] png;
        try { frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); frame.Apply(false); png = frame.EncodeToPNG(); }
        finally { Destroy(frame); }
        File.WriteAllBytes(Path.Combine(output, name + ".png"), png);
        var c = new CaseReceipt { name = name, image = name + ".png", imageSha256 = Hash(png), camera = ReadCamera(camera, focus),
            stateBeforeSha256 = worldHash, stateAfterSha256 = after, simulationSha256 = sim, stateUnchanged = true,
            controllerDisabled = !game.enabled, controlsDisabled = !game.Controls.enabled };
        c.cameraSha256 = SnapshotCodec.Hash(JsonUtility.ToJson(c.camera));
        c.logicalTreeIdsInFrame = game.World.Entities.Where(e => e.Alive && e.def.id == "tree" && game.World.IsVisible(game.ObserverPlayer, e))
            .Where(e => { var v = camera.WorldToViewportPoint(new Vector3(e.position.x, game.World.SurfaceHeight(e.position) + 2.5f, e.position.y));
                return v.z > 0 && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1; }).Select(e => e.id).OrderBy(id => id).ToArray();
        ReadTrees(c, camera);
        if (c.visibleTreeCount < 3) throw new InvalidOperationException("Review camera lacks a visible real tree group: " + name);
        cases.Add(c); receipt.cases = cases.ToArray();
        File.WriteAllText(Path.Combine(output, name + ".json"), JsonUtility.ToJson(c, true));
        WriteReceipt();
    }

    void ReadTrees(CaseReceipt result, Camera camera)
    {
        var parent = game.View.transform.Find("Simulation Entity Views");
        if (parent == null) throw new InvalidOperationException("Normal WorldView entity root missing");
        var planes = GeometryUtility.CalculateFrustumPlanes(camera);
        var records = new List<TreeRecord>(); var materials = new List<Material>(); var meshes = new HashSet<Mesh>();
        foreach (var e in game.World.Entities.Where(e => e.Alive && e.def.id == "tree").OrderBy(e => e.id))
        {
            var root = parent.Find("Entity " + e.id);
            if (root == null || root.childCount == 0) continue;
            var model = root.GetChild(0); // WorldView creates its resource model before selection/health widgets.
            var renderers = new List<RendererRecord>(); Bounds bounds = default; bool hasBounds = false;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>(); var mesh = filter == null ? null : filter.sharedMesh;
                if (mesh == null) continue;
                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; } else bounds.Encapsulate(renderer.bounds);
                bool inFrame = renderer.enabled && renderer.gameObject.activeInHierarchy && GeometryUtility.TestPlanesAABB(planes, renderer.bounds);
                var slots = new List<int>();
                foreach (var material in renderer.sharedMaterials)
                {
                    int index = material == null ? -1 : materials.IndexOf(material);
                    if (material != null && index < 0) { index = materials.Count; materials.Add(material); }
                    slots.Add(index);
                }
                var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
                long triangles = 0;
                for (int s = 0; s < mesh.subMeshCount; s++) if (mesh.GetTopology(s) == MeshTopology.Triangles) triangles += mesh.GetIndexCount(s) / 3;
                renderers.Add(new RendererRecord { path = PathBelow(renderer.transform, model), mesh = mesh.name, vertices = mesh.vertexCount,
                    subMeshes = mesh.subMeshCount, triangles = triangles, enabled = renderer.enabled, active = renderer.gameObject.activeInHierarchy,
                    inFrustum = inFrame, shadowCasting = renderer.shadowCastingMode.ToString(), receiveShadows = renderer.receiveShadows,
                    propertyBlock = !block.isEmpty, blockBaseColor = block.GetColor("_BaseColor"), blockColor = block.GetColor("_Color"), materialIndices = slots.ToArray() });
                if (inFrame) { result.visibleTreeRenderers++; result.visibleTreeTriangles += triangles; meshes.Add(mesh); }
            }
            bool visible = game.World.IsVisible(game.ObserverPlayer, e) && renderers.Any(r => r.inFrustum);
            if (visible) result.visibleTreeCount++;
            records.Add(new TreeRecord { id = e.id, logicalPosition = e.position, logicalVisible = game.World.IsVisible(game.ObserverPlayer, e),
                active = model.gameObject.activeInHierarchy, inFrustum = visible, modelPosition = model.position, modelScale = model.lossyScale,
                boundsCenter = bounds.center, boundsSize = bounds.size, triangles = renderers.Sum(r => r.triangles), renderers = renderers.ToArray() });
        }
        result.trees = records.ToArray(); result.uniqueTreeMeshes = meshes.Count;
        result.materials = materials.Select(ReadMaterial).ToArray();
        result.uniqueTreeMaterials = records.SelectMany(t => t.renderers).Where(r => r.inFrustum).SelectMany(r => r.materialIndices).Where(i => i >= 0).Distinct().Count();
    }

    static MaterialRecord ReadMaterial(Material material)
    {
        var properties = new List<PropertyRecord>(); var shader = material.shader;
        for (int i = 0; i < shader.GetPropertyCount(); i++)
        {
            string name = shader.GetPropertyName(i); var type = shader.GetPropertyType(i);
            var p = new PropertyRecord { name = name, type = type.ToString() };
            if (type == ShaderPropertyType.Float || type == ShaderPropertyType.Range) p.value = material.GetFloat(name);
            else if (type == ShaderPropertyType.Color) p.vector = material.GetColor(name);
            else if (type == ShaderPropertyType.Vector) p.vector = material.GetVector(name);
            else if (type == ShaderPropertyType.Texture)
            {
                var texture = material.GetTexture(name);
                if (texture != null) { p.texture = texture.name; p.width = texture.width; p.height = texture.height;
                    p.filter = texture.filterMode.ToString(); p.wrap = texture.wrapMode.ToString(); p.anisotropy = texture.anisoLevel; }
            }
            properties.Add(p);
        }
        return new MaterialRecord { name = material.name, shader = shader.name, renderQueue = material.renderQueue,
            keywords = material.shaderKeywords.OrderBy(k => k, StringComparer.Ordinal).ToArray(), properties = properties.ToArray() };
    }

    CameraRecord ReadCamera(Camera c, Vector3 focus) => new CameraRecord
    {
        name = c.name, orthographic = c.orthographic, position = c.transform.position, euler = c.transform.eulerAngles,
        focusWorld = focus, controlsFocus = game.Controls.CameraFocus, size = c.orthographicSize, aspect = c.aspect,
        fieldOfView = c.fieldOfView, nearClip = c.nearClipPlane, farClip = c.farClipPlane, cullingMask = c.cullingMask,
        pixelWidth = c.pixelWidth, pixelHeight = c.pixelHeight, rect = c.rect, projection = Matrix(c.projectionMatrix), worldToCamera = Matrix(c.worldToCameraMatrix)
    };
    static LightingRecord ReadLighting() => new LightingRecord
    {
        ambient = RenderSettings.ambientLight, ambientMode = RenderSettings.ambientMode.ToString(),
        pipeline = GraphicsSettings.currentRenderPipeline == null ? "Built-in" : GraphicsSettings.currentRenderPipeline.name,
        colorSpace = QualitySettings.activeColorSpace.ToString(),
        lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.gameObject.activeInHierarchy)
            .OrderBy(l => l.name, StringComparer.Ordinal).Select(l => new LightRecord { name = l.name, type = l.type.ToString(),
                position = l.transform.position, euler = l.transform.eulerAngles, color = l.color, intensity = l.intensity,
                shadows = l.shadows.ToString(), shadowStrength = l.shadowStrength, bias = l.shadowBias, normalBias = l.shadowNormalBias }).ToArray()
    };
    void CompareReference()
    {
        if (reference.toolSha256 != receipt.toolSha256 || reference.worldSha256 != worldHash || reference.simulationSha256 != simulationHash ||
            reference.logicSummarySha256 != receipt.logicSummarySha256 || reference.rulesSha256 != receipt.rulesSha256 ||
            JsonUtility.ToJson(reference.lighting) != JsonUtility.ToJson(receipt.lighting) || reference.cases == null || reference.cases.Length != 2)
            throw new InvalidOperationException("Before/after tool, simulation, rules, lighting or logical state differ");
        for (int i = 0; i < 2; i++)
            if (reference.cases[i].name != cases[i].name || reference.cases[i].cameraSha256 != cases[i].cameraSha256 ||
                !reference.cases[i].logicalTreeIdsInFrame.SequenceEqual(cases[i].logicalTreeIdsInFrame))
                throw new InvalidOperationException("Before/after camera or logical tree group differs: " + cases[i].name);
        receipt.referenceMatched = true;
    }
    void WriteReceipt() => File.WriteAllText(Path.Combine(output, "receipt.json"), JsonUtility.ToJson(receipt, true));
    static float[] Matrix(Matrix4x4 m) { var a = new float[16]; for (int i = 0; i < 16; i++) a[i] = m[i]; return a; }
    static string PathBelow(Transform t, Transform root) { string path = t.name; while (t.parent != null && t.parent != root) { t = t.parent; path = t.name + "/" + path; } return path; }
    static string Hash(byte[] bytes) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
    void OnLog(string message, string stack, LogType type)
    { if (type == LogType.Exception) { File.WriteAllText(Path.Combine(output, "failure.txt"), message + "\n" + stack); Application.Quit(1); } }
    void OnDestroy() => Application.logMessageReceived -= OnLog;
}
