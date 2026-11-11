using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Frontier;
using UnityEngine;

// Opt-in controlled encounter in the normal game's World and MatchSimulation.
// Uses accepted commands and combat damage only. It is not mouse input or a
// normal human match, and does not create a crowd/performance workload.
[DefaultExecutionOrder(1000)]
public sealed class NativeFrenchBattle143 : MonoBehaviour
{
    const int Width = 1280, Height = 720, Frames = 900, Fps = 30, PauseStart = 480, PauseEnd = 510;
    public SkinnedUnitAsset expectedLateAsset;
    public Font font;
    public string toolSha256;
    GameController game;
    string output, caption;
    int frameIndex, eventCursor;
    bool recording;
    bool closeCamera;
    Vector3 cameraFocus;
    static readonly Vector3 CameraOffset = new Vector3(-12, 22, -20);
    static readonly Rect GameplayFrame = Rect.MinMaxRect(.10f, .28f, .90f, .80f);
    readonly List<int> french = new List<int>(), rangedEnemies = new List<int>(), meleeEnemies = new List<int>();
    readonly Dictionary<int, SkinnedUnitAnimation> actors = new Dictionary<int, SkinnedUnitAnimation>();
    readonly Dictionary<int, Vector3[]> skinBaselines = new Dictionary<int, Vector3[]>();
    readonly Dictionary<string, int> observedStates = new Dictionary<string, int>();
    readonly Receipt receipt = new Receipt();
    readonly Vector2 battleCenter = new Vector2(41, 40);
    readonly Dictionary<int, SimEvent> lastDamage = new Dictionary<int, SimEvent>();
    readonly Dictionary<int, ContactBinding> contactBindings = new Dictionary<int, ContactBinding>();
    Mesh scratch;

    [Serializable] sealed class Receipt
    {
        public string scope = "Controlled spawned France versus Ottoman encounter in a normal Frontier World. Six French musketeers, four Ottoman janissaries and two Ottoman halberdiers; explicit age-4 fixture setup and scripted commands. Normal MatchSimulation ticks, AI and real damage; not human play, mouse input, an age-up playthrough or a crowd benchmark.";
        public string pauseScope = "Frames 480-509 freeze the simulation clock and skeletal pose for one capture-second; this is not an FPS measurement.";
        public string contactScope = "Every 30 capture frames: world-space distance in metres from palm Lerp(hand, middle proximal, 0.7) to Chassepot/Grip or ForeEnd. State/variant summaries describe runtime blends; ranged reload releases the right grip and death may release left support, so distances are not generic grip PASS limits.";
        public string cameraScope = "Two orthographic presets (close minimum 11.5m, RTS minimum 26m), following living French and their current combat targets. Smooth focus with fitted bounds inside viewport x=.10-.90, y=.28-.80, clear of HUD. Camera changes do not issue commands or alter simulation.";
        public string status = "RECORDING", buildGuid, toolSha256, unityVersion, gpu, rulesSha256, initialWorldSha256, finalWorldSha256;
        public int frames, fps = Fps, width = Width, height = Height, steps, initialAge = 4, seed = 42;
        public int frenchCount, ottomanRangedCount, ottomanMeleeCount, acceptedMoves, acceptedAttacks, acceptedModeSwitches, rejectedCommands;
        public int rangedHits, meleeHits, frenchDeaths, ottomanDeaths, rangedFireEvents, meleeFireEvents, damageHpMismatches;
        public float simulationSeconds, frenchRangedDamage, frenchMeleeDamage, ottomanDamage;
        public int actorSamples, fallbackSamples, assetMismatchSamples, missingMuzzleSamples, pauseFrames;
        public int closeFramingSamples, closeFramingFailures;
        public float maxSkinDeformation, maxMuzzleDistance, pauseMaxPositionDelta, pauseMaxRotationDegrees, pauseMaxScaleDelta, pauseClockDelta;
        public int pausePoseApplications;
        public bool age2ExcludesLate, age4SelectsLate, sourceResourcesUnchanged;
        public string[] passCriteria, failures;
        public CatalogRecord[] catalog;
        public ActorSetup[] initialActors;
        public StateCount[] observedStates;
        public List<OrderRecord> orders = new List<OrderRecord>();
        public List<DamageRecord> damage = new List<DamageRecord>();
        public List<DeathRecord> deaths = new List<DeathRecord>();
        public List<ActorSample> samples = new List<ActorSample>();
        public List<CameraRecord> cameras = new List<CameraRecord>();
        public List<ContactSample> contacts = new List<ContactSample>();
        public ContactSummary[] contactSummary;
        public List<ContactBindingRecord> contactBindings = new List<ContactBindingRecord>();
    }
    [Serializable] sealed class CatalogRecord
    { public int age; public string asset, prefab; public bool usable; public string reason; public MotionRecord[] motions; }
    [Serializable] sealed class MotionRecord
    { public string state, variant, clip, sampling; public float length, speed; }
    [Serializable] sealed class ActorSetup
    { public int id, owner; public string definition; public Vector2 position; public float hp; }
    [Serializable] sealed class OrderRecord
    { public int frame, player, target; public float time; public string command, order, reason; public bool accepted; public int[] actors; public Vector2 point; }
    [Serializable] sealed class DamageRecord
    {
        public int frame, source, target, owner; public float time, eventDamage, actualHpDamage, targetHpBeforeStep, targetHpAfterStep;
        public string mode; public bool targetAliveAfterStep;
    }
    [Serializable] sealed class DeathRecord
    { public int frame, entity, owner, killerOwner, lastDamageSource; public float time; public string lastDamageMode; }
    [Serializable] sealed class ActorSample
    {
        public int frame, id, target, poseApplications; public float time, hp, skinDeformation, muzzleDistance;
        public bool alive, fallback, assetMatches, muzzleValid;
        public string state, variant, order, expectedAsset, actualModel, skin;
        public Vector2 position; public Vector3 muzzle, muzzleForward;
    }
    [Serializable] sealed class StateCount { public string stateVariant; public int frames; }
    [Serializable] sealed class ContactSample
    { public int frame, id; public float time, rightGripDistance = -1, leftSupportDistance = -1; public string state, variant, error; public bool valid; }
    [Serializable] sealed class ContactBindingRecord
    { public int id; public bool animatorHasHumanAvatar; public string mode, error, rightHand, rightMiddle, leftHand, leftMiddle, grip, foreEnd; }
    sealed class ContactBinding
    { public Transform rightHand, rightMiddle, leftHand, leftMiddle, grip, foreEnd; public ContactBindingRecord record; }
    [Serializable] sealed class ContactSummary
    {
        public string stateVariant, status; public int samples, validSamples, missingMarkers;
        public float rightGripMin, rightGripMean, rightGripMax, leftSupportMin, leftSupportMean, leftSupportMax;
        public bool rightGripExpected, leftSupportExpected;
    }
    [Serializable] sealed class CameraRecord
    {
        public int frame, logicalVisibleTreesInFrame, frenchSubjects, enemySubjects;
        public string preset; public float time, size, aspect; public Vector3 position, euler, focus;
        public bool allSubjectsInsideGameplayFrame; public int[] subjectIds;
        public Vector2 subjectViewportMin, subjectViewportMax;
    }
    sealed class FrozenPose
    { public Transform transform; public Vector3 position, scale; public Quaternion rotation; }

    public static SkinnedUnitAsset ResolveAge(SkinnedUnitCatalog catalog, int age)
    {
        if (catalog == null) throw new InvalidOperationException("Missing production SkinnedUnits catalog");
        // Reflection keeps the standalone harness compilable against the previous
        // warm assembly while explicitly requiring the new public age resolver at runtime.
        var method = typeof(SkinnedUnitCatalog).GetMethod("Resolve", new[] { typeof(string), typeof(string), typeof(int) });
        if (method == null) throw new InvalidOperationException("Catalog must expose Resolve(unitId, civilization, age)");
        return (SkinnedUnitAsset)method.Invoke(catalog, new object[] { "musketeer", "france", age });
    }
    public static void RequireCompleteAsset(SkinnedUnitAsset asset)
    {
        if (asset == null || !asset.IsUsable(out _)) throw new InvalidOperationException("Install a usable late French asset first");
        foreach (var state in new[] { UnitPoseState.Idle, UnitPoseState.Move, UnitPoseState.Death })
            RequireMotion(state, SkinnedUnitAsset.Variant.Common);
        foreach (var state in new[] { UnitPoseState.PreparingAttack, UnitPoseState.Fire, UnitPoseState.Reloading })
            foreach (var variant in new[] { SkinnedUnitAsset.Variant.Ranged, SkinnedUnitAsset.Variant.Melee }) RequireMotion(state, variant);
        if (string.IsNullOrWhiteSpace(asset.muzzlePath)) throw new InvalidOperationException("French asset must configure its muzzle attachment");
        void RequireMotion(UnitPoseState state, SkinnedUnitAsset.Variant variant)
        { if (!asset.motions.Any(m => m != null && m.clip != null && m.state == state && m.variant == variant)) throw new InvalidOperationException("Missing French motion: " + state + "/" + variant); }
    }

    IEnumerator Start()
    {
        var args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, "-reviewOutput");
        if (at < 0) yield break;
        if (at + 1 >= args.Length) throw new ArgumentException("-reviewOutput needs a directory");
        output = Path.GetFullPath(args[at + 1]); Directory.CreateDirectory(Path.Combine(output, "frames"));
        Application.logMessageReceived += OnLog;
        game = GetComponent<GameController>();
        yield return null; // GameController first applies isolated data/report/replay paths.
        game.enabled = false; game.Controls.enabled = false;
        game.SelectAuthoredScenario(null); game.SkirmishMode = "duel";
        game.PlayerCivilization = "france"; game.OpponentCivilization = "ottoman";
        game.SelectedMap = MapTopology.Frontier; game.MatchSeed = 42; game.SelectedObjective = "elimination";
        game.AgeLimit = 5; game.Autoplay = false; game.BenchmarkMode = false; game.OpponentDifficulty = "standard";
        game.DeckPreset = "economy"; game.StartMatch();
        if (game.World == null) throw new InvalidOperationException(game.Notice);
        var world = game.World;
        var catalog = game.View.SkinnedUnits;
        var early = ResolveAge(catalog, 2); var late = ResolveAge(catalog, 4);
        RequireCompleteAsset(expectedLateAsset);
        receipt.age2ExcludesLate = early != expectedLateAsset && (early == null || early.prefab != expectedLateAsset.prefab);
        receipt.age4SelectsLate = late == expectedLateAsset;
        if (!receipt.age2ExcludesLate || !receipt.age4SelectsLate) throw new InvalidOperationException("France age-2/age-4 catalog gate failed");
        receipt.catalog = new[] { CatalogSample(early, 2), CatalogSample(late, 4) };
        File.WriteAllText(Path.Combine(output, "catalog.json"), JsonUtility.ToJson(new CatalogEnvelope { selections = receipt.catalog }, true));
        // Explicit fixture setup, not fabricated age-up/production evidence.
        world.Players[0].age = 4; world.Players[1].age = 4;
        string resourcesBefore = ResourceDigest();
        Spawn("musketeer", 0, new Vector2(34, 38), 6, 1.6f, french);
        Spawn("janissary", 1, new Vector2(49, 39), 4, 1.7f, rangedEnemies);
        Spawn("halberdier", 1, new Vector2(51, 43), 2, 2.0f, meleeEnemies);
        receipt.sourceResourcesUnchanged = resourcesBefore == ResourceDigest();
        receipt.frenchCount = french.Count; receipt.ottomanRangedCount = rangedEnemies.Count; receipt.ottomanMeleeCount = meleeEnemies.Count;
        receipt.initialActors = AllIds().Select(id => { var e = world.Get(id); return new ActorSetup { id = id, owner = e.owner, definition = e.def.id, position = e.position, hp = e.hp }; }).ToArray();
        foreach (int id in AllIds()) Issue(world.Get(id).owner, CommandKind.Order, OrderKind.Hold, world.Get(id).position, 0, new[] { id });
        world.Fog.Tick(world.Entities); game.Controls.RestoreSelection(french.ToArray());
        Application.runInBackground = true; Application.targetFrameRate = Fps; QualitySettings.vSyncCount = 0;
        Time.captureDeltaTime = 1f / Fps; Screen.SetResolution(Width, Height, FullScreenMode.Windowed);
        SetCamera(false); world.Paused = true;
        for (int i = 0; i < 30; i++) yield return new WaitForEndOfFrame();
        foreach (int id in french)
            if (FindActor(id) == null) throw new InvalidOperationException("French entity has no live SkinnedUnitAnimation: " + id);
        receipt.buildGuid = Application.buildGUID; receipt.toolSha256 = toolSha256;
        receipt.unityVersion = Application.unityVersion; receipt.gpu = SystemInfo.graphicsDeviceName;
        receipt.rulesSha256 = SnapshotCodec.RulesHash(world.Rules);
        receipt.initialWorldSha256 = SnapshotCodec.Hash(JsonUtility.ToJson(world.CaptureState()));
        File.WriteAllText(Path.Combine(output, "initial-world.json"), JsonUtility.ToJson(world.CaptureState()));
        var capture = new Texture2D(Width, Height, TextureFormat.RGB24, false); scratch = new Mesh();
        List<FrozenPose> frozen = null; Dictionary<int, int> pauseCounts = null; float pauseTime = 0;
        eventCursor = world.Events.Count; recording = true;
        for (frameIndex = 0; frameIndex < Frames; frameIndex++)
        {
            bool paused = frameIndex >= PauseStart && frameIndex < PauseEnd;
            world.Paused = paused;
            if (frameIndex == 0) caption = "CONTROLLED ENCOUNTER / FRANCE AGE IV vs OTTOMANS";
            if (frameIndex == 30) { caption = "FRENCH INFANTRY / MOVE TO THE FIRING LINE"; Issue(0, CommandKind.Order, OrderKind.Move, new Vector2(37, 39), 0, Living(french)); }
            if (frameIndex == 90) { caption = "TARGETED RANGED FIRE / REAL SIMULATION DAMAGE"; SetCamera(true); }
            if (frameIndex == 240) { caption = "REPOSITION THE RIGHT FILE"; Issue(0, CommandKind.Order, OrderKind.Move, new Vector2(37, 42), 0, Living(french).Skip(3).ToArray()); }
            if (frameIndex == 360)
            {
                caption = "CLOSE TO MELEE RANGE / MUSKET BUTT STRIKES";
                int[] switchers = Living(french).Where(id => !world.Get(id).forceMelee).ToArray();
                Issue(0, CommandKind.ToggleMode, OrderKind.Stop, Vector2.zero, 0, switchers);
            }
            if (frameIndex == PauseStart) caption = "PAUSED / SIMULATION AND SKELETAL POSE FROZEN";
            if (frameIndex == PauseEnd) caption = "RESUME / CLOSE COMBAT";
            if (frameIndex == 780) { caption = "RTS DISTANCE / LIVE BATTLE AND FOREST"; SetCamera(false); }
            if (frameIndex == 860) { caption = "WITHDRAW THE SURVIVING FRENCH INFANTRY"; Issue(0, CommandKind.Order, OrderKind.Move, new Vector2(35, 38), 0, Living(french)); }
            if (!paused && frameIndex >= 90 && frameIndex < 860 && frameIndex % 30 == 0) MaintainEncounterOrders();
            if (!paused && frameIndex % 3 == 0) StepAndRecordDamage();
            if (!paused) UpdateReviewCamera(false);
            yield return new WaitForEndOfFrame();
            if (Screen.width != Width || Screen.height != Height) throw new InvalidOperationException("Expected 1280x720 native framebuffer");
            if (paused)
            {
                receipt.pauseFrames++;
                if (frozen == null)
                {
                    frozen = ActiveActors().SelectMany(a => a.GetComponentsInChildren<Transform>()).Distinct().Select(t => new FrozenPose
                        { transform = t, position = t.position, rotation = t.localRotation, scale = t.localScale }).ToList();
                    pauseCounts = actors.Where(p => p.Value != null && p.Value.gameObject.activeInHierarchy).ToDictionary(p => p.Key, p => p.Value.PoseApplicationCount);
                    pauseTime = world.Time;
                }
                foreach (var p in frozen) if (p.transform != null)
                {
                    receipt.pauseMaxPositionDelta = Mathf.Max(receipt.pauseMaxPositionDelta, Vector3.Distance(p.position, p.transform.position));
                    receipt.pauseMaxRotationDegrees = Mathf.Max(receipt.pauseMaxRotationDegrees, Quaternion.Angle(p.rotation, p.transform.localRotation));
                    receipt.pauseMaxScaleDelta = Mathf.Max(receipt.pauseMaxScaleDelta, Vector3.Distance(p.scale, p.transform.localScale));
                }
                foreach (var p in pauseCounts) if (actors[p.Key] != null)
                    receipt.pausePoseApplications = Mathf.Max(receipt.pausePoseApplications, actors[p.Key].PoseApplicationCount - p.Value);
                receipt.pauseClockDelta = Mathf.Max(receipt.pauseClockDelta, Mathf.Abs(world.Time - pauseTime));
            }
            SampleActors(frameIndex % 15 == 0);
            RecordCamera(frameIndex % 30 == 0 || frameIndex == 340 || frameIndex == 660 || frameIndex == 870);
            capture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); capture.Apply(false);
            byte[] png = capture.EncodeToPNG(); File.WriteAllBytes(Path.Combine(output, "frames", frameIndex.ToString("D4") + ".png"), png);
            if (frameIndex == 210 || frameIndex == 340 || frameIndex == 660 || frameIndex == 870)
                File.WriteAllBytes(Path.Combine(output, "preview-" + frameIndex + ".png"), png);
        }
        receipt.frames = Frames; receipt.steps = game.Simulation.StepCount; receipt.simulationSeconds = world.Time;
        receipt.finalWorldSha256 = SnapshotCodec.Hash(JsonUtility.ToJson(world.CaptureState()));
        receipt.observedStates = observedStates.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new StateCount { stateVariant = p.Key, frames = p.Value }).ToArray();
        File.WriteAllLines(Path.Combine(output, "events.jsonl"), world.Events.Select(e => JsonUtility.ToJson(e)));
        Finish(); recording = false; Destroy(capture); Destroy(scratch);
        Debug.Log("FRENCH_BATTLE143_PASS frames=" + receipt.frames + " rangedHpDamage=" + receipt.frenchRangedDamage +
            " meleeHpDamage=" + receipt.frenchMeleeDamage + " fallback=" + receipt.fallbackSamples + " receipt=" + Path.Combine(output, "receipt.json")); Application.Quit(0);
    }

    [Serializable] sealed class CatalogEnvelope { public CatalogRecord[] selections; }
    [Serializable] sealed class ResourceEnvelope { public ResourceRecord[] resources; }
    [Serializable] sealed class ResourceRecord { public int id; public string type; public Vector2 position; public float remaining; }
    string ResourceDigest() => SnapshotCodec.Hash(JsonUtility.ToJson(new ResourceEnvelope { resources = game.World.Entities
        .Where(e => e.def.kind == EntityKind.Resource).OrderBy(e => e.id).Select(e => new ResourceRecord { id = e.id, type = e.def.id, position = e.position, remaining = e.remaining }).ToArray() }));
    static CatalogRecord CatalogSample(SkinnedUnitAsset asset, int age)
    {
        string reason = null; bool usable = asset != null && asset.IsUsable(out reason);
        return new CatalogRecord { age = age, asset = asset == null ? "none / procedural" : asset.name, prefab = asset == null ? "" : asset.prefab.name,
            usable = usable, reason = reason, motions = asset == null ? Array.Empty<MotionRecord>() : asset.motions.Where(m => m != null && m.clip != null)
                .Select(m => new MotionRecord { state = m.state.ToString(), variant = m.variant.ToString(), clip = m.clip.name, sampling = m.sampling.ToString(), length = m.clip.length, speed = m.speed }).ToArray() };
    }
    IEnumerable<int> AllIds() => french.Concat(rangedEnemies).Concat(meleeEnemies);
    int[] Living(IEnumerable<int> ids) => ids.Where(id => game.World.Get(id)?.Alive == true).ToArray();
    void Spawn(string definition, int owner, Vector2 center, int count, float spacing, List<int> ids)
    {
        var slots = game.World.Navigation.FormationSlots(center, count, spacing);
        if (slots.Count != count) throw new InvalidOperationException("Insufficient walkable fixture slots");
        foreach (var point in slots)
        { var e = game.World.Spawn(definition, owner, point); e.facing = owner == 0 ? Vector2.right : Vector2.left; ids.Add(e.id); }
    }
    void Issue(int player, CommandKind command, OrderKind order, Vector2 point, int target, int[] ids)
    {
        if (ids.Length == 0) return;
        var result = game.World.Issue(new GameCommand { player = player, kind = command, order = order, point = point, target = target, actors = ids });
        receipt.orders.Add(new OrderRecord { frame = frameIndex, time = game.World.Time, player = player, command = command.ToString(), order = order.ToString(), point = point, target = target, actors = ids, accepted = result.accepted, reason = result.reason });
        if (!result.accepted) { receipt.rejectedCommands++; throw new InvalidOperationException("Fixture command rejected: " + result.reason); }
        if (command == CommandKind.ToggleMode) receipt.acceptedModeSwitches++;
        else if (order == OrderKind.Move) receipt.acceptedMoves++;
        else if (order == OrderKind.Attack) receipt.acceptedAttacks++;
    }
    void MaintainEncounterOrders()
    {
        bool melee = frameIndex >= 360;
        int target = Living(melee ? meleeEnemies.Concat(rangedEnemies) : rangedEnemies.Concat(meleeEnemies)).FirstOrDefault();
        int frenchTarget = Living(french).FirstOrDefault();
        foreach (int id in Living(french))
        {
            if (frameIndex >= 240 && frameIndex < 300 && Array.IndexOf(Living(french), id) >= 3) continue;
            EnsureAttack(id, target);
        }
        foreach (int id in Living(rangedEnemies)) EnsureAttack(id, frenchTarget);
        foreach (int id in Living(meleeEnemies))
        {
            if (melee) EnsureAttack(id, frenchTarget);
            else if (!game.World.Get(id).hold) Issue(1, CommandKind.Order, OrderKind.Hold, game.World.Get(id).position, 0, new[] { id });
        }
    }
    void EnsureAttack(int id, int target)
    {
        if (target == 0) return;
        var e = game.World.Get(id); var order = e.orders.Count == 0 ? null : e.orders.Peek();
        if (order != null && order.kind == OrderKind.Attack && order.target == target) return;
        Issue(e.owner, CommandKind.Order, OrderKind.Attack, game.World.Get(target).position, target, new[] { id });
    }
    void StepAndRecordDamage()
    {
        var world = game.World; var ids = new HashSet<int>(AllIds());
        var before = ids.ToDictionary(id => id, id => world.Get(id)?.Alive == true ? world.Get(id).hp : 0);
        var cursorHp = new Dictionary<int, float>(before);
        if (!game.Simulation.Step()) throw new InvalidOperationException("Normal MatchSimulation stopped before recording ended");
        foreach (var e in world.Events.Skip(eventCursor))
        {
            if (e.kind == "Fire" && french.Contains(e.entity))
            { if (e.message == "Melee") receipt.meleeFireEvents++; else if (e.message == "Ranged") receipt.rangedFireEvents++; }
            if (e.kind == "Damage" && ids.Contains(e.target))
            {
                float actual = Mathf.Min(Mathf.Max(0, cursorHp[e.target]), Mathf.Max(0, e.amount));
                cursorHp[e.target] -= actual; lastDamage[e.target] = e;
                var target = world.Get(e.target); float after = target?.Alive == true ? target.hp : 0;
                receipt.damage.Add(new DamageRecord { frame = frameIndex, time = e.time, source = e.entity, target = e.target, owner = e.player,
                    mode = e.message, eventDamage = e.amount, actualHpDamage = actual, targetHpBeforeStep = before[e.target], targetHpAfterStep = after, targetAliveAfterStep = target?.Alive == true });
                if (french.Contains(e.entity) && (rangedEnemies.Contains(e.target) || meleeEnemies.Contains(e.target)))
                { if (e.message == "Ranged") { receipt.rangedHits++; receipt.frenchRangedDamage += actual; } else if (e.message == "Melee") { receipt.meleeHits++; receipt.frenchMeleeDamage += actual; } }
                else if (french.Contains(e.target) && (rangedEnemies.Contains(e.entity) || meleeEnemies.Contains(e.entity))) receipt.ottomanDamage += actual;
            }
            if (e.kind == "Death" && ids.Contains(e.entity))
            {
                lastDamage.TryGetValue(e.entity, out var cause);
                receipt.deaths.Add(new DeathRecord { frame = frameIndex, time = e.time, entity = e.entity, owner = e.player, killerOwner = e.target, lastDamageSource = cause?.entity ?? 0, lastDamageMode = cause?.message ?? "" });
                if (french.Contains(e.entity)) receipt.frenchDeaths++; else receipt.ottomanDeaths++;
            }
        }
        // Reconcile event attribution against actual post-tick HP. This encounter
        // has no healing fixture; an unexpected HP change must not pass as damage.
        foreach (int id in ids)
        {
            float after = world.Get(id)?.Alive == true ? world.Get(id).hp : 0;
            if (Mathf.Abs(cursorHp[id] - after) > .01f) receipt.damageHpMismatches++;
        }
        eventCursor = world.Events.Count;
    }

    SkinnedUnitAnimation FindActor(int id)
    {
        if (actors.TryGetValue(id, out var found) && found != null && found.transform.parent != null && found.transform.parent.name == "Entity " + id) return found;
        var root = game.View.transform.Find("Simulation Entity Views/Entity " + id);
        found = root == null ? null : root.GetComponentInChildren<SkinnedUnitAnimation>(true);
        if (found != null) actors[id] = found;
        return found;
    }
    IEnumerable<SkinnedUnitAnimation> ActiveActors() => french.Select(FindActor).Where(a => a != null && a.gameObject.activeInHierarchy);
    void SampleActors(bool detail)
    {
        var expectedMeshes = new HashSet<Mesh>(expectedLateAsset.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s => s.sharedMesh));
        foreach (int id in french)
        {
            var e = game.World.Get(id); var actor = FindActor(id);
            if (actor == null || !actor.gameObject.activeInHierarchy) continue;
            var skins = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
            bool match = actor.name == expectedLateAsset.name + " skinned model" && skins.Length > 0 && skins.All(s => expectedMeshes.Contains(s.sharedMesh));
            bool muzzleValid = actor.Muzzle != null && Finite(actor.Muzzle.position);
            float muzzleDistance = muzzleValid ? Vector3.Distance(actor.Muzzle.position, actor.transform.position) : 0;
            muzzleValid &= muzzleDistance < 10;
            receipt.actorSamples++; if (actor.UsingFallbackIdle) receipt.fallbackSamples++;
            if (!match) receipt.assetMismatchSamples++; if (!muzzleValid) receipt.missingMuzzleSamples++;
            receipt.maxMuzzleDistance = Mathf.Max(receipt.maxMuzzleDistance, muzzleDistance);
            string key = actor.CurrentState + "/" + actor.CurrentVariant;
            observedStates[key] = observedStates.TryGetValue(key, out int n) ? n + 1 : 1;
            if (frameIndex % 30 == 0) SampleContacts(id, actor);
            if (!detail) continue;
            if (skins.Length == 0) throw new InvalidOperationException("French actor lost its skinned renderers: " + id);
            var skin = skins.OrderByDescending(s => s.sharedMesh.vertexCount).First(); skin.BakeMesh(scratch);
            var vertices = scratch.vertices; int samples = Math.Min(48, vertices.Length); var points = new Vector3[samples];
            for (int i = 0; i < samples; i++) points[i] = actor.transform.InverseTransformPoint(skin.transform.TransformPoint(vertices[i * vertices.Length / samples]));
            if (!skinBaselines.TryGetValue(id, out var baseline)) { baseline = points; skinBaselines[id] = points; }
            float deformation = 0; for (int i = 0; i < samples; i++) deformation = Mathf.Max(deformation, Vector3.Distance(points[i], baseline[i]));
            receipt.maxSkinDeformation = Mathf.Max(receipt.maxSkinDeformation, deformation);
            var order = e.orders.Count == 0 ? null : e.orders.Peek();
            receipt.samples.Add(new ActorSample { frame = frameIndex, time = game.World.Time, id = id, hp = e.hp, alive = e.Alive, position = e.position,
                state = actor.CurrentState.ToString(), variant = actor.CurrentVariant.ToString(), fallback = actor.UsingFallbackIdle, poseApplications = actor.PoseApplicationCount,
                expectedAsset = expectedLateAsset.name, actualModel = actor.name, assetMatches = match, order = order?.kind.ToString() ?? "", target = order?.target ?? 0,
                muzzleValid = muzzleValid, muzzle = actor.Muzzle == null ? Vector3.zero : actor.Muzzle.position, muzzleForward = actor.Muzzle == null ? Vector3.zero : actor.Muzzle.forward,
                muzzleDistance = muzzleDistance, skin = skin.name, skinDeformation = deformation });
        }
    }
    void SampleContacts(int id, SkinnedUnitAnimation actor)
    {
        if (!contactBindings.TryGetValue(id, out var binding))
        {
            var errors = new List<string>();
            // These clips are baked Transform curves: the production prefab has
            // no humanoid Avatar. Resolve the verified skeleton's unique names.
            Transform Named(Transform root, string name)
            {
                var matches = root == null ? Array.Empty<Transform>() : root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();
                if (matches.Length == 1) return matches[0];
                errors.Add(name + " matches=" + matches.Length); return null;
            }
            var gun = Named(actor.transform, "Chassepot");
            binding = new ContactBinding { rightHand = Named(actor.transform, "hand_r"), rightMiddle = Named(actor.transform, "middle_01_r"),
                leftHand = Named(actor.transform, "hand_l"), leftMiddle = Named(actor.transform, "middle_01_l"), grip = Named(gun, "Grip"), foreEnd = Named(gun, "ForeEnd") };
            var animator = actor.GetComponentInChildren<Animator>(true);
            binding.record = new ContactBindingRecord { id = id, mode = "verified authored Transform names (generic baked clips)",
                animatorHasHumanAvatar = animator != null && animator.avatar != null && animator.avatar.isHuman, error = string.Join("; ", errors),
                rightHand = RelativePath(actor.transform, binding.rightHand), rightMiddle = RelativePath(actor.transform, binding.rightMiddle),
                leftHand = RelativePath(actor.transform, binding.leftHand), leftMiddle = RelativePath(actor.transform, binding.leftMiddle),
                grip = RelativePath(actor.transform, binding.grip), foreEnd = RelativePath(actor.transform, binding.foreEnd) };
            contactBindings[id] = binding; receipt.contactBindings.Add(binding.record);
        }
        bool valid = string.IsNullOrEmpty(binding.record.error) && binding.grip != null && binding.foreEnd != null &&
            binding.rightHand != null && binding.rightMiddle != null && binding.leftHand != null && binding.leftMiddle != null;
        var sample = new ContactSample { frame = frameIndex, id = id, time = game.World.Time,
            state = actor.CurrentState.ToString(), variant = actor.CurrentVariant.ToString(), valid = valid, error = binding.record.error };
        if (valid)
        {
            sample.rightGripDistance = Vector3.Distance(Vector3.Lerp(binding.rightHand.position, binding.rightMiddle.position, .7f), binding.grip.position);
            sample.leftSupportDistance = Vector3.Distance(Vector3.Lerp(binding.leftHand.position, binding.leftMiddle.position, .7f), binding.foreEnd.position);
            sample.valid = !(float.IsNaN(sample.rightGripDistance) || float.IsInfinity(sample.rightGripDistance) || float.IsNaN(sample.leftSupportDistance) || float.IsInfinity(sample.leftSupportDistance));
            if (!sample.valid) sample.error = "Non-finite contact distance";
        }
        else if (string.IsNullOrEmpty(sample.error)) sample.error = "Resolved contact transform was destroyed";
        receipt.contacts.Add(sample);
    }
    static string RelativePath(Transform root, Transform value)
    {
        if (value == null) return "MISSING";
        var names = new List<string>();
        while (value != null && value != root) { names.Add(value.name); value = value.parent; }
        names.Reverse(); return string.Join("/", names);
    }
    static bool Finite(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
    EntityState[] CameraSubjects()
    {
        var world = game.World; var ids = new HashSet<int>(Living(french));
        foreach (int id in Living(french))
        {
            var e = world.Get(id);
            if (e.orders.Count > 0 && e.orders.Peek().kind == OrderKind.Attack && world.Get(e.orders.Peek().target)?.Alive == true)
                ids.Add(e.orders.Peek().target);
        }
        foreach (int id in Living(rangedEnemies.Concat(meleeEnemies)))
        {
            var e = world.Get(id);
            if (e.orders.Count > 0 && e.orders.Peek().kind == OrderKind.Attack && french.Contains(e.orders.Peek().target) && world.Get(e.orders.Peek().target)?.Alive == true)
                ids.Add(id);
        }
        return ids.OrderBy(id => id).Select(world.Get).ToArray();
    }
    Vector3[] SubjectBounds(EntityState[] subjects)
    {
        var right = game.GameCamera.transform.right;
        return subjects.SelectMany(e =>
        {
            var foot = new Vector3(e.position.x, game.World.SurfaceHeight(e.position), e.position.y);
            // Include boots, weapon width and the normal health bar at 2.8m.
            return new[] { foot - right * .85f, foot + right * .85f,
                foot + Vector3.up * 3.4f - right * .85f, foot + Vector3.up * 3.4f + right * .85f };
        }).ToArray();
    }
    void SetCamera(bool close)
    {
        closeCamera = close; game.Controls.enabled = false;
        var camera = game.GameCamera; camera.orthographic = true; camera.aspect = Width / (float)Height;
        camera.transform.rotation = Quaternion.LookRotation(-CameraOffset, Vector3.up);
        UpdateReviewCamera(true);
    }
    void UpdateReviewCamera(bool snap)
    {
        var camera = game.GameCamera; var points = SubjectBounds(CameraSubjects());
        float minimum = closeCamera ? 11.5f : 26f;
        var right = camera.transform.right; var up = camera.transform.up; var forward = camera.transform.forward;
        var center = new Vector3(battleCenter.x, game.World.SurfaceHeight(battleCenter) + 1.7f, battleCenter.y);
        float desiredSize = minimum;
        if (points.Length > 0)
        {
            float minX = points.Min(p => Vector3.Dot(p, right)), maxX = points.Max(p => Vector3.Dot(p, right));
            float minY = points.Min(p => Vector3.Dot(p, up)), maxY = points.Max(p => Vector3.Dot(p, up));
            center = right * ((minX + maxX) * .5f) + up * ((minY + maxY) * .5f) + forward * points.Average(p => Vector3.Dot(p, forward));
            desiredSize = Mathf.Max(minimum, (maxX - minX) / (2 * .76f * camera.aspect), (maxY - minY) / (2 * .48f));
        }
        // Put the subject bounds' midpoint slightly above screen centre, leaving
        // the lower HUD clear. Follow at a fixed capture-time rate, not wall time.
        var desiredFocus = center - up * (.08f * desiredSize);
        float blend = snap ? 1 : 1 - Mathf.Exp(-1f / (Fps * .28f));
        cameraFocus = Vector3.Lerp(cameraFocus, desiredFocus, blend);
        float size = Mathf.Lerp(camera.orthographicSize, desiredSize, blend);
        // Widen immediately if smoothing would crop a moving target; shrink gently.
        foreach (var point in points)
        {
            var relative = point - cameraFocus;
            float x = Vector3.Dot(relative, right), y = Vector3.Dot(relative, up);
            size = Mathf.Max(size, Mathf.Abs(x) / (.78f * camera.aspect), y / .58f, -y / .42f);
        }
        camera.orthographicSize = Mathf.Max(minimum, size);
        camera.transform.position = cameraFocus + CameraOffset;
    }
    void RecordCamera(bool save)
    {
        var camera = game.GameCamera; var subjects = CameraSubjects(); var points = SubjectBounds(subjects);
        var projected = points.Select(camera.WorldToViewportPoint).ToArray();
        bool inside = projected.Length > 0 && projected.All(p => p.z > 0 && GameplayFrame.Contains(new Vector2(p.x, p.y)));
        if (closeCamera) { receipt.closeFramingSamples++; if (!inside) receipt.closeFramingFailures++; }
        if (!save) return;
        int trees = game.World.Entities.Count(e => e.Alive && e.def.id == "tree" && game.World.IsVisible(0, e) && InFrame(camera, e));
        receipt.cameras.Add(new CameraRecord { frame = frameIndex, time = game.World.Time, preset = closeCamera ? "battle-close-follow" : "rts-follow",
            size = camera.orthographicSize, aspect = camera.aspect, position = camera.transform.position, euler = camera.transform.eulerAngles, focus = cameraFocus,
            logicalVisibleTreesInFrame = trees, subjectIds = subjects.Select(e => e.id).ToArray(), frenchSubjects = subjects.Count(e => french.Contains(e.id)),
            enemySubjects = subjects.Count(e => !french.Contains(e.id)), allSubjectsInsideGameplayFrame = inside,
            subjectViewportMin = projected.Length == 0 ? Vector2.zero : new Vector2(projected.Min(p => p.x), projected.Min(p => p.y)),
            subjectViewportMax = projected.Length == 0 ? Vector2.zero : new Vector2(projected.Max(p => p.x), projected.Max(p => p.y)) });
    }
    bool InFrame(Camera camera, EntityState e)
    { var p = camera.WorldToViewportPoint(new Vector3(e.position.x, game.World.SurfaceHeight(e.position) + 2.5f, e.position.y)); return p.z > 0 && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1; }
    void Finish()
    {
        receipt.contactSummary = receipt.contacts.GroupBy(c => c.state + "/" + c.variant).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var valid = g.Where(c => c.valid).ToArray();
            return new ContactSummary { stateVariant = g.Key, status = valid.Length == g.Count() ? "VALID_SAMPLES" : "ERROR_MISSING_OR_INVALID_CONTACTS", samples = g.Count(), validSamples = valid.Length, missingMarkers = g.Count() - valid.Length,
                rightGripMin = valid.Length == 0 ? -1 : valid.Min(c => c.rightGripDistance), rightGripMean = valid.Length == 0 ? -1 : valid.Average(c => c.rightGripDistance), rightGripMax = valid.Length == 0 ? -1 : valid.Max(c => c.rightGripDistance),
                leftSupportMin = valid.Length == 0 ? -1 : valid.Min(c => c.leftSupportDistance), leftSupportMean = valid.Length == 0 ? -1 : valid.Average(c => c.leftSupportDistance), leftSupportMax = valid.Length == 0 ? -1 : valid.Max(c => c.leftSupportDistance),
                rightGripExpected = g.Key != "Reloading/Ranged", leftSupportExpected = !g.Key.StartsWith("Death/", StringComparison.Ordinal) };
        }).ToArray();
        var checks = new List<KeyValuePair<string, bool>>
        {
            new KeyValuePair<string,bool>("French real ranged HP damage > 0", receipt.frenchRangedDamage > 0),
            new KeyValuePair<string,bool>("French real melee HP damage > 0", receipt.frenchMeleeDamage > 0),
            new KeyValuePair<string,bool>("Damage events reconcile with actual per-step HP loss", receipt.damageHpMismatches == 0),
            new KeyValuePair<string,bool>("Accepted move, targeted attack and mode switch; no rejected commands", receipt.acceptedMoves > 0 && receipt.acceptedAttacks > 0 && receipt.acceptedModeSwitches > 0 && receipt.rejectedCommands == 0),
            new KeyValuePair<string,bool>("Age 2 excludes late asset; age 4 and actual actors select it", receipt.age2ExcludesLate && receipt.age4SelectsLate && receipt.actorSamples > 0 && receipt.assetMismatchSamples == 0),
            new KeyValuePair<string,bool>("No French fallback playback in any sampled frame", receipt.fallbackSamples == 0),
            new KeyValuePair<string,bool>("Move plus ranged and melee animation variants observed", observedStates.ContainsKey("Move/Common") && observedStates.Keys.Any(k => k.EndsWith("/Ranged")) && observedStates.Keys.Any(k => k.EndsWith("/Melee"))),
            new KeyValuePair<string,bool>("Skinned vertices deform in actor-local space", receipt.maxSkinDeformation > .001f),
            new KeyValuePair<string,bool>("Every active French actor has a finite attached muzzle", receipt.missingMuzzleSamples == 0),
            new KeyValuePair<string,bool>("Grip diagnostics resolve all sampled bones and weapon markers", receipt.contacts.Count > 0 && receipt.contacts.All(c => c.valid) && french.All(id => receipt.contacts.Any(c => c.id == id && c.valid))),
            new KeyValuePair<string,bool>("Close camera keeps French and combat targets within the gameplay frame", receipt.closeFramingSamples > 0 && receipt.closeFramingFailures == 0),
            new KeyValuePair<string,bool>("30 paused frames freeze clock and skeletal transforms", receipt.pauseFrames == 30 && receipt.pauseClockDelta == 0 && receipt.pausePoseApplications == 0 && receipt.pauseMaxPositionDelta <= .0001f && receipt.pauseMaxRotationDegrees <= .01f && receipt.pauseMaxScaleDelta <= .0001f),
            new KeyValuePair<string,bool>("Normal map resources retained and trees visible", receipt.sourceResourcesUnchanged && receipt.cameras.Any(c => c.logicalVisibleTreesInFrame > 0)),
            new KeyValuePair<string,bool>("Exactly 900 native frames", receipt.frames == Frames)
        };
        receipt.passCriteria = checks.Select(c => c.Key).ToArray(); receipt.failures = checks.Where(c => !c.Value).Select(c => c.Key).ToArray();
        receipt.status = receipt.failures.Length == 0 ? "PASS" : "FAIL";
        File.WriteAllText(Path.Combine(output, "receipt.json"), JsonUtility.ToJson(receipt, true));
        if (receipt.failures.Length > 0) throw new InvalidOperationException("French battle acceptance failed: " + string.Join("; ", receipt.failures));
    }
    void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Exception) return;
        receipt.status = "FAIL"; receipt.frames = frameIndex;
        File.WriteAllText(Path.Combine(output, "receipt.json"), JsonUtility.ToJson(receipt, true));
        File.WriteAllText(Path.Combine(output, "failure.txt"), message + "\n" + stack); Application.Quit(1);
    }
    void OnDestroy() => Application.logMessageReceived -= OnLog;
    void OnGUI()
    {
        if (!recording) return;
        var style = new GUIStyle(GUI.skin.label) { font = font, fontSize = 16 }; style.normal.textColor = Color.white;
        GUI.Label(new Rect(22, 104, 1200, 28), caption, style);
    }
}
