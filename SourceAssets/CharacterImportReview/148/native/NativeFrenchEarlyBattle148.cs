using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frontier;
using UnityEngine;

// Controlled encounter in the normal WorldView. Both armies receive actual World.Issue
// commands and one MatchSimulation advances game.World. No direct damage, teleporting,
// pose playback, or fabricated command acceptance is used after fixture creation.
[DefaultExecutionOrder(1000)]
public sealed class NativeFrenchEarlyBattle148 : MonoBehaviour
{
    const int Width = 1280, Height = 720, Fps = 30, Frames = 840;
    // Uniform translation to the seed-42 northwest clearing; original NPCs/resources stay put.
    static readonly Vector2 FixtureOffset = new Vector2(-6, 59);
    public SkinnedUnitCatalog sourceCatalog, reviewCatalog;
    public SkinnedUnitAsset expectedJanissary, expectedFrench;
    public Font font;
    public string toolSha256, catalogEvidence;
    readonly List<int> ottomans = new List<int>(), french = new List<int>();
    readonly Dictionary<int, int> currentCommand = new Dictionary<int, int>();
    readonly Dictionary<(int, int), int> fireCommands = new Dictionary<(int, int), int>();
    readonly Dictionary<int, SimEvent> lastDamage = new Dictionary<int, SimEvent>();
    readonly Dictionary<int, SkinnedUnitAnimation> actors = new Dictionary<int, SkinnedUnitAnimation>();
    readonly Dictionary<int, MovementRecord> movement = new Dictionary<int, MovementRecord>();
    readonly Dictionary<string, int> poseCounts = new Dictionary<string, int>();
    readonly Receipt receipt = new Receipt();
    GameController game; MatchSimulation simulation;
    string output, caption, catalogBefore;
    int frame, eventCursor, houseId;
    bool recording, closeCamera, completed;
    Vector3 cameraFocus;
    static readonly Vector3 CameraOffset = new Vector3(-12, 22, -20);
    static readonly Rect GameplayFrame = Rect.MinMaxRect(.10f, .28f, .90f, .82f);

    [Serializable] sealed class Receipt
    {
        public string schema = "french-early148-native-v1", status = "RECORDING", buildGuid, toolSha256, unityVersion, gpu, rulesSha256, initialWorldSha256, finalWorldSha256;
        public string scope = "28-second scripted encounter using World.Issue, MatchSimulation and normal WorldView. Fixture spawn/age II are setup, not production/age-up evidence. No human mouse-input or autonomous AI claim. No crowd/performance acceptance.";
        public string assetScope = "FrenchEarly148 overrides French musketeer only in review ages 2-3; France IV-V and the installed Janissary147 remain unchanged.";
        public string commandIdScope = "reviewCommandId is this harness's monotonic receipt index; GameCommand has no persistent engine command ID.";
        public int seed = 42, age = 2, fps = Fps, width = Width, height = Height, frames, steps, frenchCount, janissaryCount, buildingTarget;
        public Vector2 fixtureOffset = FixtureOffset;
        public float simulationSeconds, janissaryRangedHpDamage, janissaryMeleeHpDamage, janissaryBuildingHpDamage, frenchHpDamage;
        public int acceptedCommands, rejectedCommands, hpReconciliationErrors, actorSamples, fallbackSamples, assetMismatchSamples, missingMuzzleSamples, deadPoseSamples;
        public bool sourceCatalogUnchanged, originalMapResourcesRetained, janissaryAgeGate, franceAgeGate;
        public string[] passCriteria, failures;
        public ActorSetup[] initialActors;
        public MovementRecord[] movements;
        public PoseCount[] poseCounts;
        public List<OrderRecord> commands = new List<OrderRecord>();
        public List<FireRecord> fires = new List<FireRecord>();
        public List<DamageRecord> damage = new List<DamageRecord>();
        public List<DeathRecord> deaths = new List<DeathRecord>();
        public List<ActorSample> samples = new List<ActorSample>();
        public List<CameraRecord> cameras = new List<CameraRecord>();
    }
    [Serializable] sealed class ActorSetup { public int id, owner; public string definition; public Vector2 position; public float hp; }
    [Serializable] sealed class MovementRecord { public int id; public Vector2 initial, previous, final; public float distanceTravelled, maxDistanceFromStart; }
    [Serializable] sealed class PoseCount { public string civilizationStateVariant; public int actorFrames; }
    [Serializable] sealed class OrderRecord
    {
        public int reviewCommandId, frame, player, target; public float time;
        public string kind, order, targetDefinition, reason; public bool accepted, targetVisible;
        public int[] actors; public Vector2 point; public float[] actorTargetDistances;
    }
    [Serializable] sealed class FireRecord
    {
        public int frame, reviewCommandId, source, target; public float time, distance, attackRange;
        public string mode; public bool melee, targetWasBuilding;
    }
    [Serializable] sealed class DamageRecord
    {
        public int frame, reviewCommandId, source, target, owner; public float time, eventDamage, actualHpDamage, beforeStepHp, afterStepHp;
        public string mode; public bool targetAliveAfterStep;
    }
    [Serializable] sealed class DeathRecord
    { public int frame, entity, owner, lastDamageSource, reviewCommandId; public float time; public string lastDamageMode; }
    [Serializable] sealed class ActorSample
    {
        public int frame, id, owner, target, reviewCommandId, poseApplications; public float time, hp;
        public string definition, state, variant, order, model; public bool alive, fallback, assetMatches, muzzleValid;
        public Vector2 position; public Vector3 muzzle;
    }
    [Serializable] sealed class CameraRecord
    {
        public int frame; public string preset; public float time, orthographicSize;
        public Vector3 position, euler; public int[] subjectIds; public bool subjectsInsideGameplayFrame;
    }
    [Serializable] sealed class Acceptance
    {
        public string schema = "french-early148-acceptance-v1", status, buildGuid;
        public int frames, fps, steps, acceptedCommands, rejectedCommands, buildingTarget, unitTargetsHit, buildingTargetsHit, janissaryDeaths, fallbackSamples, hpReconciliationErrors;
        public float seconds, janissaryRangedHpDamage, janissaryMeleeHpDamage, janissaryBuildingHpDamage, frenchHpDamage, maxJanissaryDisplacement;
        public int[] explicitAttackCommandIds;
        public PoseCount[] poseCounts;
        public string[] failures;
    }
    [Serializable] sealed class ResourceEnvelope { public ResourceRecord[] resources; }
    [Serializable] sealed class ResourceRecord { public int id; public string type; public Vector2 position; public float remaining; }

    public static void RequireAsset(SkinnedUnitAsset asset, bool janissary)
    {
        if (asset == null || !asset.IsUsable(out _)) throw new InvalidOperationException("Complete imported infantry asset is required");
        if (asset.motions == null || asset.motions.Length != 9) throw new InvalidOperationException("Expected nine motion slots: " + asset.name);
        foreach (var state in new[] { UnitPoseState.Idle, UnitPoseState.Move, UnitPoseState.Death }) RequireMotion(state, SkinnedUnitAsset.Variant.Common);
        foreach (var state in new[] { UnitPoseState.PreparingAttack, UnitPoseState.Fire, UnitPoseState.Reloading })
            foreach (var variant in new[] { SkinnedUnitAsset.Variant.Ranged, SkinnedUnitAsset.Variant.Melee }) RequireMotion(state, variant);
        if (string.IsNullOrEmpty(asset.muzzlePath) || asset.prefab.transform.Find(asset.muzzlePath) == null) throw new InvalidOperationException("Actual muzzle marker required: " + asset.name);
        if (janissary && asset.motions.Single(m => m.state == UnitPoseState.Reloading && m.variant == SkinnedUnitAsset.Variant.Ranged).clip.name != "HistoricalReload")
            throw new InvalidOperationException("Janissary must use the verified muzzle-loading HistoricalReload clip");
        void RequireMotion(UnitPoseState state, SkinnedUnitAsset.Variant variant)
        { if (!asset.motions.Any(m => m != null && m.clip != null && m.state == state && m.variant == variant)) throw new InvalidOperationException("Missing " + state + "/" + variant); }
    }

    IEnumerator Start()
    {
        var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-reviewOutput");
        if (index < 0) yield break;
        Require(index + 1 < args.Length, "-reviewOutput requires a directory");
        output = Path.GetFullPath(args[index + 1]);
        Require(output.Replace('\\', '/').Contains("/Builds/AssetResearch148/Native"), "Use the isolated AssetResearch148/Native output directory");
        Directory.CreateDirectory(output); Directory.CreateDirectory(Path.Combine(output, "frames"));
        Require(!Directory.EnumerateFiles(Path.Combine(output, "frames")).Any(), "Choose an empty frames directory; preserve previous recordings for review");
        Application.logMessageReceived += OnLog;
        game = GetComponent<GameController>();
        yield return null; // Normal controller startup applies isolated replay/report settings.
        game.enabled = false; game.Controls.enabled = false;
        RequireAsset(expectedJanissary, true); RequireAsset(expectedFrench, true);
        Require(sourceCatalog != null && reviewCatalog != null && sourceCatalog != reviewCatalog, "A separate review catalog is required");
        catalogBefore = JsonUtility.ToJson(sourceCatalog);
        game.View.SkinnedUnits = reviewCatalog;
        game.SelectAuthoredScenario(null); game.SkirmishMode = "duel";
        game.PlayerCivilization = "france"; game.OpponentCivilization = "ottoman"; game.SelectedMap = MapTopology.Frontier;
        game.MatchSeed = 42; game.SelectedObjective = "elimination"; game.AgeLimit = 5; game.Autoplay = false;
        game.BenchmarkMode = false; game.OpponentDifficulty = "standard"; game.DeckPreset = "economy"; game.StartMatch();
        Require(game.World != null, "Normal match creation failed: " + game.Notice);
        var world = game.World;
        // Only this scheduler advances the normal game's World. Both sides are controlled
        // by the receipt's explicit commands, avoiding an AI silently replacing targets.
        simulation = new MatchSimulation(world, Array.Empty<int>(), "standard");
        world.Players[0].age = 2; world.Players[1].age = 2;
        receipt.janissaryAgeGate = Enumerable.Range(2, 4).All(age => reviewCatalog.Resolve("janissary", "ottoman", age) == expectedJanissary)
            && reviewCatalog.Resolve("janissary", "ottoman", 1) == sourceCatalog.Resolve("janissary", "ottoman", 1);
        receipt.franceAgeGate = new[] { 2, 3 }.All(age => reviewCatalog.Resolve("musketeer", "france", age) == expectedFrench)
            && new[] { 1, 4, 5 }.All(age => reviewCatalog.Resolve("musketeer", "france", age) == sourceCatalog.Resolve("musketeer", "france", age));
        Require(receipt.janissaryAgeGate && receipt.franceAgeGate, "Review catalog selection failed");
        File.WriteAllText(Path.Combine(output, "catalog.json"), catalogEvidence);
        string resourcesBefore = ResourceDigest();
        Spawn("janissary", 1, new Vector2(32, 39) + FixtureOffset, 8, 1.5f, ottomans);
        Spawn("musketeer", 0, new Vector2(47, 39) + FixtureOffset, 6, 1.5f, french);
        // Completed enemy house is an explicit fixture target, not a claimed production action.
        var buildingSlots = world.Navigation.FormationSlots(new Vector2(44, 45) + FixtureOffset, 1, 2);
        Require(buildingSlots.Count == 1, "No walkable building fixture position");
        houseId = world.Spawn("house", 0, buildingSlots[0]).id;
        receipt.originalMapResourcesRetained = ResourceDigest() == resourcesBefore;
        receipt.buildingTarget = houseId; receipt.frenchCount = french.Count; receipt.janissaryCount = ottomans.Count;
        receipt.initialActors = AllIds().Select(id => { var e = world.Get(id); return new ActorSetup { id = id, owner = e.owner, definition = e.def.id, hp = e.hp, position = e.position }; }).ToArray();
        foreach (int id in Troops())
        {
            var e = world.Get(id); movement[id] = new MovementRecord { id = id, initial = e.position, previous = e.position, final = e.position };
            Issue(e.owner, CommandKind.Order, OrderKind.Hold, e.position, 0, new[] { id });
        }
        world.Fog.Tick(world.Entities); game.Controls.RestoreSelection(french.ToArray());
        Application.runInBackground = true; Application.targetFrameRate = Fps; QualitySettings.vSyncCount = 0;
        Time.captureDeltaTime = 1f / Fps; Screen.SetResolution(Width, Height, FullScreenMode.Windowed);
        world.Paused = true; SetCamera(false);
        for (int n = 0; n < 30; n++) yield return new WaitForEndOfFrame();
        foreach (int id in Troops()) Require(FindActor(id) != null, "WorldView did not create imported infantry " + id);
        receipt.buildGuid = Application.buildGUID; receipt.toolSha256 = toolSha256; receipt.unityVersion = Application.unityVersion; receipt.gpu = SystemInfo.graphicsDeviceName;
        receipt.rulesSha256 = SnapshotCodec.RulesHash(world.Rules);
        string initial = JsonUtility.ToJson(world.CaptureState()); receipt.initialWorldSha256 = SnapshotCodec.Hash(initial);
        File.WriteAllText(Path.Combine(output, "initial-world.json"), initial);
        var capture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        eventCursor = world.Events.Count; recording = true; world.Paused = false;
        for (frame = 0; frame < Frames; frame++)
        {
            DirectEncounter();
            if (frame % 3 == 0) StepAndRecord();
            UpdateCamera(false);
            yield return new WaitForEndOfFrame();
            Require(Screen.width == Width && Screen.height == Height, "Expected native 1280x720 framebuffer");
            SampleActors(frame % 15 == 0);
            if (frame % 30 == 0) RecordCamera();
            capture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); capture.Apply(false);
            byte[] png = capture.EncodeToPNG(); File.WriteAllBytes(Path.Combine(output, "frames", frame.ToString("D4") + ".png"), png);
            if (frame == 150 || frame == 270 || frame == 480 || frame == 750) File.WriteAllBytes(Path.Combine(output, "preview-" + frame + ".png"), png);
            receipt.frames = frame + 1;
        }
        recording = false; Destroy(capture);
        receipt.steps = simulation.StepCount; receipt.simulationSeconds = world.Time;
        receipt.finalWorldSha256 = SnapshotCodec.Hash(JsonUtility.ToJson(world.CaptureState()));
        receipt.sourceCatalogUnchanged = JsonUtility.ToJson(sourceCatalog) == catalogBefore;
        receipt.movements = movement.Values.OrderBy(x => x.id).ToArray();
        receipt.poseCounts = poseCounts.OrderBy(x => x.Key, StringComparer.Ordinal).Select(p => new PoseCount { civilizationStateVariant = p.Key, actorFrames = p.Value }).ToArray();
        File.WriteAllLines(Path.Combine(output, "events.jsonl"), world.Events.Select(e => JsonUtility.ToJson(e)));
        Finish(); completed = true;
        Debug.Log("FRENCH_EARLY148_NATIVE_" + receipt.status + " frames=" + receipt.frames + " receipt=" + Path.Combine(output, "receipt.json"));
        Application.Quit(receipt.status == "PASS" ? 0 : 1);
    }

    void DirectEncounter()
    {
        var world = game.World;
        if (frame == 0) caption = "FRANCE vs OTTOMANS / CONTROLLED LIVE ENCOUNTER";
        if (frame == 15)
        {
            caption = "FRENCH FUSILIERS / MOVEMENT AND FRONT-LOADING MUSKETS";
            Issue(1, CommandKind.Order, OrderKind.Move, new Vector2(35, 39) + FixtureOffset, 0, Living(ottomans));
            Issue(0, CommandKind.Order, OrderKind.Move, new Vector2(44, 39) + FixtureOffset, 0, Living(french));
        }
        if (frame == 60) { caption = "SPECIFIED TARGETS / HOUSE AND FRENCH INFANTRY"; SetCamera(true); }
        if (frame == 300)
        {
            caption = "CLOSE COMBAT / MUZZLE-LOADING MUSKET BUTT STRIKES";
            Issue(1, CommandKind.ToggleMode, OrderKind.Stop, Vector2.zero, 0, Living(ottomans).Where(id => !world.Get(id).forceMelee).ToArray());
            Issue(0, CommandKind.ToggleMode, OrderKind.Stop, Vector2.zero, 0, Living(french).Where(id => !world.Get(id).forceMelee).ToArray());
        }
        if (frame == 540) caption = "REAL DAMAGE AND CASUALTIES / SURVIVORS KEEP FIGHTING";
        if (frame == 720) { caption = "RTS VIEW / BATTLEFIELD CONTEXT"; SetCamera(false); }
        if (frame < 60 || frame % 15 != 0) return;
        var livingFrench = Living(french); var livingOttomans = Living(ottomans);
        foreach (int id in livingOttomans)
        {
            bool houseAttack = frame < 210 && Array.IndexOf(ottomans.ToArray(), id) < 2;
            int target;
            if (houseAttack) target = houseId;
            else if (frame < 300) target = livingFrench.Length == 0 ? houseId : livingFrench[Array.IndexOf(ottomans.ToArray(), id) % livingFrench.Length];
            else target = livingFrench.OrderBy(other => world.Get(other).hp).ThenBy(other => Vector2.Distance(world.Get(id).position, world.Get(other).position)).FirstOrDefault();
            EnsureAttack(id, target);
        }
        // Concentrated, legal counterfire creates real damage/death evidence without setting HP.
        if (frame >= 90)
        {
            int target = livingOttomans.FirstOrDefault();
            foreach (int id in livingFrench) EnsureAttack(id, target);
        }
    }

    IEnumerable<int> Troops() => ottomans.Concat(french);
    IEnumerable<int> AllIds() => Troops().Concat(new[] { houseId });
    int[] Living(IEnumerable<int> ids) => ids.Where(id => game.World.Get(id)?.Alive == true).ToArray();
    void Spawn(string definition, int owner, Vector2 center, int count, float spacing, List<int> ids)
    {
        var slots = game.World.Navigation.FormationSlots(center, count, spacing);
        Require(slots.Count == count, "Insufficient formation fixture slots");
        foreach (var position in slots) { var e = game.World.Spawn(definition, owner, position); e.facing = owner == 0 ? Vector2.left : Vector2.right; ids.Add(e.id); }
    }
    void EnsureAttack(int id, int target)
    {
        if (target == 0 || game.World.Get(target)?.Alive != true) return;
        var e = game.World.Get(id); var order = e.orders.Count == 0 ? null : e.orders.Peek();
        if (order != null && order.kind == OrderKind.Attack && order.target == target) return;
        Issue(e.owner, CommandKind.Order, OrderKind.Attack, game.World.Get(target).position, target, new[] { id });
    }
    void Issue(int player, CommandKind kind, OrderKind order, Vector2 point, int target, int[] ids)
    {
        if (ids.Length == 0) return;
        var world = game.World; var targetEntity = world.Get(target);
        var result = world.Issue(new GameCommand { player = player, kind = kind, order = order, point = point, target = target, actors = ids });
        int commandId = receipt.commands.Count + 1;
        receipt.commands.Add(new OrderRecord { reviewCommandId = commandId, frame = frame, time = world.Time, player = player, kind = kind.ToString(), order = order.ToString(), point = point,
            target = target, targetDefinition = targetEntity?.def.id ?? "", targetVisible = targetEntity != null && world.IsVisible(player, targetEntity),
            actors = ids, accepted = result.accepted, reason = result.reason,
            actorTargetDistances = ids.Select(id => targetEntity == null ? -1 : Vector2.Distance(world.Get(id).position, targetEntity.position)).ToArray() });
        if (result.accepted) { receipt.acceptedCommands++; foreach (int id in ids) currentCommand[id] = commandId; }
        else { receipt.rejectedCommands++; throw new InvalidOperationException("Review command " + commandId + " rejected: " + result.reason); }
    }

    void StepAndRecord()
    {
        var world = game.World; var ids = new HashSet<int>(AllIds());
        var before = ids.ToDictionary(id => id, id => world.Get(id)?.Alive == true ? world.Get(id).hp : 0);
        var remaining = new Dictionary<int, float>(before);
        Require(simulation.Step(), "MatchSimulation stopped before the recording ended");
        var events = world.Events.Skip(eventCursor).ToArray();
        // Instant melee damage is emitted before its Fire event by World.Fire.
        // Attribute all fires first, then reconcile damage/death in original event order.
        foreach (var e in events)
        {
            if (e.kind == "Fire" && ids.Contains(e.entity))
            {
                var source = world.Get(e.entity); var target = world.Get(e.target);
                int order = receipt.commands.LastOrDefault(c => c.accepted && c.kind == "Order" && c.order == "Attack" && c.target == e.target && c.actors.Contains(e.entity))?.reviewCommandId ?? 0;
                fireCommands[(e.entity, e.target)] = order;
                receipt.fires.Add(new FireRecord { frame = frame, time = e.time, reviewCommandId = order, source = e.entity, target = e.target, mode = e.message,
                    melee = e.hasFireMode && e.fireMelee, distance = target == null ? -1 : Vector2.Distance(source.position, target.position),
                    attackRange = e.hasFireMode && e.fireMelee ? 1.5f : source.def.range, targetWasBuilding = target != null && target.def.kind == EntityKind.Building });
            }
        }
        foreach (var e in events)
        {
            if (e.kind == "Damage" && ids.Contains(e.target))
            {
                float actual = Mathf.Min(Mathf.Max(0, remaining[e.target]), Mathf.Max(0, e.amount)); remaining[e.target] -= actual; lastDamage[e.target] = e;
                var target = world.Get(e.target); int command = fireCommands.TryGetValue((e.entity, e.target), out int n) ? n : 0;
                receipt.damage.Add(new DamageRecord { frame = frame, time = e.time, source = e.entity, target = e.target, owner = e.player, mode = e.message, reviewCommandId = command,
                    eventDamage = e.amount, actualHpDamage = actual, beforeStepHp = before[e.target], afterStepHp = target?.Alive == true ? target.hp : 0, targetAliveAfterStep = target?.Alive == true });
                if (ottomans.Contains(e.entity))
                {
                    if (e.target == houseId) receipt.janissaryBuildingHpDamage += actual;
                    else if (e.message == "Ranged") receipt.janissaryRangedHpDamage += actual;
                    else if (e.message == "Melee") receipt.janissaryMeleeHpDamage += actual;
                }
                if (french.Contains(e.entity) && ottomans.Contains(e.target)) receipt.frenchHpDamage += actual;
            }
            if (e.kind == "Death" && ids.Contains(e.entity))
            {
                lastDamage.TryGetValue(e.entity, out var cause); int command = cause != null && fireCommands.TryGetValue((cause.entity, e.entity), out int n) ? n : 0;
                receipt.deaths.Add(new DeathRecord { frame = frame, time = e.time, entity = e.entity, owner = e.player, lastDamageSource = cause?.entity ?? 0, lastDamageMode = cause?.message ?? "", reviewCommandId = command });
            }
        }
        foreach (int id in ids)
        {
            var entity = world.Get(id); float hp = entity?.Alive == true ? entity.hp : 0;
            if (Mathf.Abs(remaining[id] - hp) > .01f) receipt.hpReconciliationErrors++;
            if (!movement.TryGetValue(id, out var moved) || entity == null) continue;
            moved.distanceTravelled += Vector2.Distance(moved.previous, entity.position); moved.previous = moved.final = entity.position;
            moved.maxDistanceFromStart = Mathf.Max(moved.maxDistanceFromStart, Vector2.Distance(moved.initial, entity.position));
        }
        eventCursor = world.Events.Count;
    }

    SkinnedUnitAnimation FindActor(int id)
    {
        if (actors.TryGetValue(id, out var actor) && actor != null && actor.transform.parent != null && actor.transform.parent.name == "Entity " + id) return actor;
        var root = game.View.transform.Find("Simulation Entity Views/Entity " + id);
        actor = root == null ? null : root.GetComponentInChildren<SkinnedUnitAnimation>(true); if (actor != null) actors[id] = actor; return actor;
    }
    void SampleActors(bool detail)
    {
        foreach (int id in Troops())
        {
            var e = game.World.Get(id); var actor = FindActor(id); if (actor == null || !actor.gameObject.activeInHierarchy) continue;
            var expected = ottomans.Contains(id) ? expectedJanissary : expectedFrench;
            var expectedMeshes = new HashSet<Mesh>(expected.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s => s.sharedMesh));
            var skins = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
            bool matches = actor.name == expected.name + " skinned model" && skins.Length > 0 && skins.All(s => expectedMeshes.Contains(s.sharedMesh));
            bool muzzle = actor.Muzzle != null && Finite(actor.Muzzle.position) && Vector3.Distance(actor.Muzzle.position, actor.transform.position) < 10;
            receipt.actorSamples++; if (!matches) receipt.assetMismatchSamples++; if (!muzzle) receipt.missingMuzzleSamples++; if (actor.UsingFallbackIdle) receipt.fallbackSamples++;
            if (actor.CurrentState == UnitPoseState.Death) receipt.deadPoseSamples++;
            string key = (ottomans.Contains(id) ? "ottoman/" : "france/") + actor.CurrentState + "/" + actor.CurrentVariant;
            poseCounts[key] = poseCounts.TryGetValue(key, out int count) ? count + 1 : 1;
            if (!detail) continue;
            var order = e.orders.Count == 0 ? null : e.orders.Peek();
            receipt.samples.Add(new ActorSample { frame = frame, time = game.World.Time, id = id, owner = e.owner, definition = e.def.id, hp = e.hp, alive = e.Alive, position = e.position,
                state = actor.CurrentState.ToString(), variant = actor.CurrentVariant.ToString(), order = order?.kind.ToString() ?? "", target = order?.target ?? 0,
                reviewCommandId = currentCommand.TryGetValue(id, out int n) ? n : 0, model = actor.name, poseApplications = actor.PoseApplicationCount,
                fallback = actor.UsingFallbackIdle, assetMatches = matches, muzzleValid = muzzle, muzzle = muzzle ? actor.Muzzle.position : Vector3.zero });
        }
    }

    EntityState[] CameraSubjects()
    {
        var living = Troops().Select(id => game.World.Get(id)).Where(e => e != null && e.Alive).ToList();
        if (frame >= 60 && frame < 210) living.Add(game.World.Get(houseId));
        return living.Where(e => e != null).ToArray();
    }
    Vector3[] BoundsPoints(EntityState[] subjects) => subjects.SelectMany(e =>
    {
        var foot = new Vector3(e.position.x, game.World.SurfaceHeight(e.position), e.position.y);
        float width = e.def.kind == EntityKind.Building ? Mathf.Max(2, e.def.width) : 1.1f;
        float height = e.def.kind == EntityKind.Building ? 5 : 3.6f; // Include tall headwear and an upright musket.
        return new[] { foot - game.GameCamera.transform.right * width, foot + game.GameCamera.transform.right * width,
            foot + Vector3.up * height - game.GameCamera.transform.right * width, foot + Vector3.up * height + game.GameCamera.transform.right * width };
    }).ToArray();
    void SetCamera(bool close)
    {
        closeCamera = close; game.GameCamera.orthographic = true; game.GameCamera.aspect = Width / (float)Height;
        game.GameCamera.transform.rotation = Quaternion.LookRotation(-CameraOffset, Vector3.up); UpdateCamera(true);
    }
    void UpdateCamera(bool snap)
    {
        var camera = game.GameCamera; var points = BoundsPoints(CameraSubjects());
        if (points.Length == 0) return;
        var right = camera.transform.right; var up = camera.transform.up; var forward = camera.transform.forward;
        float minX = points.Min(p => Vector3.Dot(p, right)), maxX = points.Max(p => Vector3.Dot(p, right));
        float minY = points.Min(p => Vector3.Dot(p, up)), maxY = points.Max(p => Vector3.Dot(p, up));
        var center = right * ((minX + maxX) * .5f) + up * ((minY + maxY) * .5f) + forward * points.Average(p => Vector3.Dot(p, forward));
        float minimum = closeCamera ? 7.5f : 23;
        float desired = Mathf.Max(minimum, (maxX - minX) / (2 * .76f * camera.aspect), (maxY - minY) / (2 * .48f));
        var focus = center - up * (.10f * desired); float blend = snap ? 1 : 1 - Mathf.Exp(-1f / (Fps * .28f));
        cameraFocus = Vector3.Lerp(cameraFocus, focus, blend); float size = Mathf.Lerp(camera.orthographicSize, desired, blend);
        foreach (var p in points) { var d = p - cameraFocus; size = Mathf.Max(size, Mathf.Abs(Vector3.Dot(d, right)) / (.78f * camera.aspect), Vector3.Dot(d, up) / .62f, -Vector3.Dot(d, up) / .42f); }
        camera.orthographicSize = Mathf.Max(minimum, size); camera.transform.position = cameraFocus + CameraOffset;
    }
    void RecordCamera()
    {
        var subjects = CameraSubjects(); var camera = game.GameCamera;
        receipt.cameras.Add(new CameraRecord { frame = frame, time = game.World.Time, preset = closeCamera ? "close-battle" : "rts",
            orthographicSize = camera.orthographicSize, position = camera.transform.position, euler = camera.transform.eulerAngles, subjectIds = subjects.Select(e => e.id).ToArray(),
            subjectsInsideGameplayFrame = BoundsPoints(subjects).All(p => { var v = camera.WorldToViewportPoint(p); return v.z > 0 && GameplayFrame.Contains(new Vector2(v.x, v.y)); }) });
    }

    void Finish()
    {
        bool Pose(string key) => poseCounts.TryGetValue(key, out int n) && n > 0;
        var checks = new List<KeyValuePair<string, bool>> {
            Check("Exactly 840 native frames and 28 seconds of fixed-step simulation", receipt.frames == Frames && simulation.StepCount == 280 && Mathf.Abs(game.World.Time - 28) < .01f),
            Check("Only French ages II-III override; later French and Janissary mappings retained", receipt.sourceCatalogUnchanged && receipt.janissaryAgeGate && receipt.franceAgeGate),
            Check("8 Janissaries and 6 French use their expected imported models without fallback", receipt.janissaryCount == 8 && receipt.frenchCount == 6 && receipt.actorSamples > 0 && receipt.assetMismatchSamples == 0 && receipt.fallbackSamples == 0 && receipt.missingMuzzleSamples == 0),
            Check("Accepted explicit unit and building targets, movement and mode change", receipt.rejectedCommands == 0 && receipt.commands.Any(c => c.accepted && c.order == "Attack" && c.target == houseId)
                && receipt.commands.Any(c => c.accepted && c.player == 1 && c.order == "Attack" && french.Contains(c.target)) && receipt.commands.Any(c => c.accepted && c.kind == "ToggleMode") && receipt.commands.Any(c => c.accepted && c.order == "Move")),
            Check("Janissary actually moved over 2 metres", movement.Where(p => ottomans.Contains(p.Key)).Any(p => p.Value.maxDistanceFromStart > 2)),
            Check("Janissary ranged and melee attacks both reduced enemy HP", receipt.janissaryRangedHpDamage > 0 && receipt.janissaryMeleeHpDamage > 0),
            Check("Specified French building took actual Janissary siege damage", receipt.janissaryBuildingHpDamage > 0),
            Check("French counterfire caused real Janissary injury and death", receipt.frenchHpDamage > 0 && receipt.deaths.Any(d => ottomans.Contains(d.entity) && french.Contains(d.lastDamageSource))),
            Check("Damage events reconcile with actual per-step HP loss", receipt.hpReconciliationErrors == 0),
            Check("Janissary move, fire, muzzle-load, melee and death poses observed", Pose("ottoman/Move/Common") && Pose("ottoman/Fire/Ranged") && Pose("ottoman/Reloading/Ranged") && Pose("ottoman/Fire/Melee") && Pose("ottoman/Death/Common")),
            Check("French early infantry actually move, fire, front-load, melee and die", movement.Where(p => french.Contains(p.Key)).Any(p => p.Value.maxDistanceFromStart > 2)
                && Pose("france/Move/Common") && Pose("france/Fire/Ranged") && Pose("france/Reloading/Ranged") && Pose("france/Fire/Melee") && Pose("france/Death/Common")),
            Check("French ranged and melee both cause real HP loss", receipt.damage.Any(d => french.Contains(d.source) && d.mode == "Ranged" && d.actualHpDamage > 0)
                && receipt.damage.Any(d => french.Contains(d.source) && d.mode == "Melee" && d.actualHpDamage > 0)),
            Check("RTS and close views keep subjects in the gameplay area", receipt.cameras.Any(c => c.preset == "rts") && receipt.cameras.Any(c => c.preset == "close-battle") && receipt.cameras.All(c => c.subjectsInsideGameplayFrame)),
            Check("Original map resource entities retained during setup", receipt.originalMapResourcesRetained)
        };
        receipt.passCriteria = checks.Select(c => c.Key).ToArray(); receipt.failures = checks.Where(c => !c.Value).Select(c => c.Key).ToArray();
        receipt.status = receipt.failures.Length == 0 ? "PASS" : "FAIL";
        WriteReceipt();
        // Read the actual written evidence, rather than treating successful File.Write as acceptance.
        var readback = JsonUtility.FromJson<Receipt>(File.ReadAllText(Path.Combine(output, "receipt.json")));
        Require(readback != null && readback.frames == Frames && readback.commands.Count == receipt.commands.Count && readback.status == receipt.status, "Receipt readback mismatch");
        var accepted = new Acceptance { status = readback.status, buildGuid = readback.buildGuid, frames = readback.frames, fps = Fps, steps = readback.steps, seconds = readback.simulationSeconds,
            acceptedCommands = readback.acceptedCommands, rejectedCommands = readback.rejectedCommands, buildingTarget = houseId,
            explicitAttackCommandIds = readback.commands.Where(c => c.accepted && c.kind == "Order" && c.order == "Attack").Select(c => c.reviewCommandId).ToArray(),
            unitTargetsHit = readback.damage.Where(d => french.Contains(d.target) && ottomans.Contains(d.source) && d.actualHpDamage > 0).Select(d => d.target).Distinct().Count(),
            buildingTargetsHit = readback.damage.Any(d => d.target == houseId && ottomans.Contains(d.source) && d.actualHpDamage > 0) ? 1 : 0,
            janissaryDeaths = readback.deaths.Count(d => ottomans.Contains(d.entity)), fallbackSamples = readback.fallbackSamples, hpReconciliationErrors = readback.hpReconciliationErrors,
            janissaryRangedHpDamage = readback.janissaryRangedHpDamage, janissaryMeleeHpDamage = readback.janissaryMeleeHpDamage, janissaryBuildingHpDamage = readback.janissaryBuildingHpDamage,
            frenchHpDamage = readback.frenchHpDamage, maxJanissaryDisplacement = readback.movements.Where(m => ottomans.Contains(m.id)).Max(m => m.maxDistanceFromStart),
            poseCounts = readback.poseCounts, failures = readback.failures };
        string acceptancePath = Path.Combine(output, "acceptance.json"); File.WriteAllText(acceptancePath, JsonUtility.ToJson(accepted, true));
        Require(JsonUtility.FromJson<Acceptance>(File.ReadAllText(acceptancePath)).frames == Frames, "Acceptance summary readback failed");
    }
    static KeyValuePair<string, bool> Check(string name, bool pass) => new KeyValuePair<string, bool>(name, pass);
    string ResourceDigest() => SnapshotCodec.Hash(JsonUtility.ToJson(new ResourceEnvelope { resources = game.World.Entities.Where(e => e.def.kind == EntityKind.Resource)
        .OrderBy(e => e.id).Select(e => new ResourceRecord { id = e.id, type = e.def.id, position = e.position, remaining = e.remaining }).ToArray() }));
    void WriteReceipt() { if (!string.IsNullOrEmpty(output)) File.WriteAllText(Path.Combine(output, "receipt.json"), JsonUtility.ToJson(receipt, true)); }
    void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Exception || completed || string.IsNullOrEmpty(output)) return;
        receipt.status = "FAIL"; receipt.failures = new[] { message }; WriteReceipt(); File.WriteAllText(Path.Combine(output, "failure.txt"), message + "\n" + stack); Application.Quit(1);
    }
    void OnDestroy() { Application.logMessageReceived -= OnLog; if (game != null && game.View != null && sourceCatalog != null) game.View.SkinnedUnits = sourceCatalog; }
    void OnGUI()
    {
        if (!recording) return;
        var style = new GUIStyle(GUI.skin.label) { font = font, fontSize = 15 }; style.normal.textColor = Color.white;
        GUI.Label(new Rect(22, 104, 1220, 26), caption, style);
    }
    static bool Finite(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
