using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Frontier;
using UnityEngine;

// Copy into Assets only in a disposable review project. These are controlled
// presentation fixtures: explicit local reveals and spawned soldiers, no AI or
// production steps, and the ordinary WorldView, HUD and native framebuffer.
[DefaultExecutionOrder(1000)]
public sealed class NativeEnvironmentReview140 : MonoBehaviour
{
    const int Width = 1280, Height = 720, Seed = 42, WarmFrames = 30;
    GameController game;
    string output;
    readonly List<CaseReceipt> cases = new List<CaseReceipt>();

    [Serializable] sealed class Receipt
    {
        public string scope = "Controlled environment review fixtures; British versus Ottomans, seed 42, paused at time zero, three selected British musketeers per case. Explicit local reveals for the outcrop and river; ordinary native WorldView and HUD. Not gameplay or crowd acceptance.";
        public string buildGuid, unityVersion, gpu;
        public int width = Width, height = Height, warmFrames = WarmFrames;
        public CaseReceipt[] cases;
    }
    [Serializable] sealed class CaseReceipt
    {
        public string name, image, imageSha256, map, playerCivilization, opponentCivilization;
        public int seed, simulationSteps, revealRadius;
        public bool paused, controllerDisabled, controlsDisabled, stateUnchangedDuringWarmup;
        public float simulationSeconds, orthographicSize, lastFogMs, lastNonzeroFogMs, maxFogMs;
        public Vector2 subject, revealCenter;
        public Vector3 cameraPosition, cameraEuler, cameraFocusWorld;
        public string simulationBeforeSha256, simulationAfterSha256, rulesSha256;
        public int[] selected;
        public FogSummary fog;
        public SurfaceProbe[] surfaces;
        public ObstacleRecord[] terrainObstacles;
        public EntityRecord[] entities;
    }
    [Serializable] sealed class FogSummary
    {
        public string sha256;
        public int totalCells, unexplored, explored, visible;
    }
    [Serializable] sealed class SurfaceProbe
    {
        public Vector2 point;
        public float groundHeight, waterborneHeight;
        public bool water, bridge;
    }
    [Serializable] sealed class ObstacleRecord
    {
        public Vector2 point;
        public float radius, groundHeight;
    }
    [Serializable] sealed class EntityRecord
    {
        public int id, owner;
        public string type, kind, fogState;
        public Vector2 position;
        public float hp, groundHeight;
        public bool alive, visibleToObserver;
    }

    IEnumerator Start()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-reviewOutput");
        if (index < 0) yield break;
        if (index + 1 >= args.Length) throw new ArgumentException("-reviewOutput needs a directory");
        output = Path.GetFullPath(args[index + 1]);
        Directory.CreateDirectory(output);
        Application.logMessageReceived += OnLog;
        game = GetComponent<GameController>();
        if (game == null) throw new InvalidOperationException("Review must share the GameController object");
        game.enabled = false;
        game.Controls.enabled = false;
        Application.runInBackground = true;
        Application.targetFrameRate = 30;
        QualitySettings.vSyncCount = 0;
        Time.captureDeltaTime = 1f / 30;
        Screen.SetResolution(Width, Height, FullScreenMode.Windowed);
        yield return null;

        yield return CaptureCase("01-frontier-home", MapTopology.Frontier, 18, 0, false);
        yield return CaptureCase("02-frontier-outcrop", MapTopology.Frontier, 9, 12, true);
        yield return CaptureCase("03-winding-overview", MapTopology.Winding, 26, 28, false);
        yield return CaptureCase("04-winding-close", MapTopology.Winding, 14, 28, false);

        WriteReceipt();
        Debug.Log("ENVIRONMENT140_REVIEW_PASS");
        Application.Quit(0);
    }

    IEnumerator CaptureCase(string name, string map, float size, int revealRadius, bool outcrop)
    {
        game.enabled = false;
        game.Controls.enabled = false;
        game.PlayerCivilization = "coast";
        game.OpponentCivilization = "ottoman";
        game.SelectedMap = map;
        game.MatchSeed = Seed;
        game.SelectedObjective = "elimination";
        game.StartMatch();
        var world = game.World;
        if (world == null) throw new InvalidOperationException(game.Notice);
        world.Paused = true;
        var home = world.Entities.First(e => e.Alive && e.owner == 0 && e.def.kind == EntityKind.Building).position;
        Vector2 subject = map == MapTopology.Frontier ? home : new Vector2(64, 64);
        if (outcrop)
        {
            if (world.TerrainObstacles.Count == 0) throw new InvalidOperationException("Frontier needs a terrain outcrop");
            var nearest = world.TerrainObstacles.OrderBy(o => (new Vector2(o.x, o.y) - home).sqrMagnitude).First();
            subject = new Vector2(nearest.x, nearest.y);
        }
        Vector2 soldierCenter = subject + (map == MapTopology.Winding ? new Vector2(-9, -4) : outcrop ? new Vector2(-5, -2) : new Vector2(6, 5));
        var slots = world.Navigation.FormationSlots(soldierCenter, 3, 2.2f);
        if (slots.Count != 3) throw new InvalidOperationException("Need three walkable review formation slots");
        var selected = new List<int>();
        foreach (var slot in slots)
        {
            var soldier = world.Spawn("musketeer", 0, slot);
            soldier.facing = new Vector2(.45f, 1).normalized;
            selected.Add(soldier.id);
        }
        world.Fog.Tick(world.Entities);
        if (revealRadius > 0) world.Fog.Reveal(0, subject, revealRadius);
        game.Controls.RestoreSelection(selected);
        game.Controls.RestoreCamera(subject, size);
        game.Controls.enabled = false;
        var camera = game.GameCamera;
        camera.orthographic = true;
        camera.orthographicSize = size;
        camera.aspect = Width / (float)Height;
        camera.transform.rotation = Quaternion.Euler(50, 0, 0);
        // Put the subject above the screen centre so the live bottom HUD does
        // not cover the landform being compared.
        var focus = new Vector3(subject.x, world.SurfaceHeight(subject), subject.y) - camera.transform.up * (size * .18f);
        camera.transform.position = focus - camera.transform.forward * 70;

        string before = SnapshotCodec.Hash(JsonUtility.ToJson(world.CaptureState()));
        float lastNonzeroFogMs = 0, maxFogMs = 0;
        for (int frame = 0; frame < WarmFrames; frame++)
        {
            yield return new WaitForEndOfFrame();
            float fogMs = game.View.LastFogMs;
            if (fogMs > 0) lastNonzeroFogMs = fogMs;
            maxFogMs = Mathf.Max(maxFogMs, fogMs);
        }
        if (Screen.width != Width || Screen.height != Height)
            throw new InvalidOperationException("Expected a 1280x720 native framebuffer, got " + Screen.width + "x" + Screen.height);
        string after = SnapshotCodec.Hash(JsonUtility.ToJson(world.CaptureState()));
        if (before != after || world.Time != 0 || game.Simulation.StepCount != 0)
            throw new InvalidOperationException("A review warmup changed simulation state");

        var capture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        byte[] png;
        try
        {
            capture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            capture.Apply(false);
            png = capture.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), png);
        }
        finally { Destroy(capture); }

        var state = world.Fog.CaptureState();
        var fogBytes = new byte[state.Length * sizeof(int)];
        Buffer.BlockCopy(state, 0, fogBytes, 0, fogBytes.Length);
        var probes = new List<SurfaceProbe>();
        for (int z = -2; z <= 2; z++)
        for (int x = -2; x <= 2; x++)
        {
            var p = subject + new Vector2(x, z) * (size * .5f);
            p = new Vector2(Mathf.Clamp(p.x, 0, 127.99f), Mathf.Clamp(p.y, 0, 127.99f));
            probes.Add(new SurfaceProbe { point = p, groundHeight = world.SurfaceHeight(p), waterborneHeight = world.SurfaceHeight(p, true), water = world.IsWater(p), bridge = world.IsBridge(p) });
        }
        var receipt = new CaseReceipt
        {
            name = name, image = name + ".png", imageSha256 = Hash(png), map = world.MapId, seed = world.Seed,
            playerCivilization = world.Players[0].civilization, opponentCivilization = world.Players[1].civilization,
            simulationSeconds = world.Time, simulationSteps = game.Simulation.StepCount, paused = world.Paused,
            controllerDisabled = !game.enabled, controlsDisabled = !game.Controls.enabled, stateUnchangedDuringWarmup = before == after,
            subject = subject, revealCenter = subject, revealRadius = revealRadius, selected = selected.ToArray(),
            cameraPosition = camera.transform.position, cameraEuler = camera.transform.eulerAngles, cameraFocusWorld = focus, orthographicSize = size,
            lastFogMs = game.View.LastFogMs, lastNonzeroFogMs = lastNonzeroFogMs, maxFogMs = maxFogMs,
            simulationBeforeSha256 = before, simulationAfterSha256 = after, rulesSha256 = SnapshotCodec.RulesHash(world.Rules),
            fog = new FogSummary { sha256 = Hash(fogBytes), totalCells = state.Length, unexplored = state.Count(v => v == 0), explored = state.Count(v => v == 1), visible = state.Count(v => v == 2) },
            surfaces = probes.ToArray(),
            terrainObstacles = world.TerrainObstacles.Select(o => new ObstacleRecord { point = new Vector2(o.x, o.y), radius = o.z, groundHeight = world.SurfaceHeight(new Vector2(o.x, o.y)) }).ToArray(),
            entities = world.Entities.OrderBy(e => e.id).Select(e => new EntityRecord { id = e.id, owner = e.owner, type = e.def.id, kind = e.def.kind.ToString(), position = e.position, hp = e.hp, alive = e.Alive, groundHeight = world.SurfaceHeight(e.position), visibleToObserver = world.IsVisible(0, e), fogState = world.Fog.At(0, e.position).ToString() }).ToArray()
        };
        cases.Add(receipt);
        File.WriteAllText(Path.Combine(output, name + ".json"), JsonUtility.ToJson(receipt, true));
        WriteReceipt();
    }

    void WriteReceipt() => File.WriteAllText(Path.Combine(output, "receipt.json"), JsonUtility.ToJson(new Receipt
    { buildGuid = Application.buildGUID, unityVersion = Application.unityVersion, gpu = SystemInfo.graphicsDeviceName, cases = cases.ToArray() }, true));
    static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }
    void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Exception) return;
        File.WriteAllText(Path.Combine(output, "failure.txt"), message + "\n" + stack);
        Application.Quit(1);
    }
    void OnDestroy() => Application.logMessageReceived -= OnLog;
}
