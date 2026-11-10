using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frontier;
using UnityEngine;

// Isolated asset review; deliberately not a production Resources asset.
public sealed class FrenchCombatReview142 : MonoBehaviour
{
    public SkinnedUnitAsset asset;
    public Font font;
    string caption;
    int frame;
    [Serializable] sealed class Sample
    {
        public int frame;
        public string state;
        public float simulationTime, phase, soleMinY, rightGripDistance, leftSupportDistance, rightBoltDistance, boltTravel;
        public Vector3 muzzle;
    }
    [Serializable] sealed class Receipt
    {
        public int frames, poseApplications;
        public float pauseMaxDelta, maxJacketDeformation;
        public string scope = "One French 1870 actor with Chassepot; authored movement plus adapted breech loading; isolated visual study";
        public List<Sample> samples = new List<Sample>();
    }
    static AnimationPose Pose(float t)
    {
        UnitPoseState state;
        float phase = 0;
        if (t < 2) state = UnitPoseState.Idle;
        else if (t < 5) state = UnitPoseState.Move;
        else if (t < 7) state = UnitPoseState.PreparingAttack;
        else if (t < 7.8f) { state = UnitPoseState.Fire; phase = (t - 7) / .8f; }
        else if (t < 10.8f) { state = UnitPoseState.Reloading; phase = (t - 7.8f) / 3; }
        else if (t < 12.8f) state = UnitPoseState.PreparingAttack;
        else if (t < 13.6f) { state = UnitPoseState.Fire; phase = (t - 12.8f) / .8f; }
        else if (t < 16.6f) { state = UnitPoseState.Reloading; phase = (t - 13.6f) / 3; }
        else if (t < 19) state = UnitPoseState.Move;
        else { state = UnitPoseState.Death; phase = Mathf.Clamp01((t - 19) / 2.5f); }
        return new AnimationPose { state = state, actionPhase = phase, death = phase, moving = state == UnitPoseState.Move };
    }
    IEnumerator Start()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-reviewOutput");
        if (index < 0) throw new Exception("Output folder is required");
        string output = args[index + 1];
        Directory.CreateDirectory(Path.Combine(output, "frames"));
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 30;
        Time.captureDeltaTime = 1f / 30;
        var root = new GameObject("Review actor").transform;
        var playback = asset.Create(root);
        playback.ResetPlayback(0, 0);
        var skins = playback.GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach (var skin in skins) skin.updateWhenOffscreen = true;
        var jacket = skins.First(s => s.name.StartsWith("Jacket"));
        var shoes = skins.First(s => s.name.StartsWith("Shoes"));
        var bones = playback.GetComponentsInChildren<Transform>();
        Transform Named(string name) => bones.First(b => b.name == name);
        Vector3 Palm(bool right) => Vector3.Lerp(Named(right ? "hand_r" : "hand_l").position, Named(right ? "middle_01_r" : "middle_01_l").position, .7f);
        var gun = Named("Chassepot"); var support = Named("ForeEnd"); var bolt = Named("Bolt"); var boltHandle = Named("BoltHandle"); var boltOrigin = bolt.localPosition;
        var mesh = new Mesh();
        var capture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var receipt = new Receipt();
        Vector3[] initialVertices = null, pausePositions = null;
        Quaternion[] pauseRotations = null;
        // Warm imported textures and shaders before the first recorded image.
        playback.Apply(Pose(0), 0);
        for (int warm = 0; warm < 12; warm++) yield return new WaitForEndOfFrame();
        for (frame = 0; frame < 720; frame++)
        {
            float elapsed = frame / 30f;
            bool paused = elapsed >= 15 && elapsed < 17;
            float t = elapsed < 15 ? elapsed : paused ? 15 : elapsed - 2;
            var pose = Pose(t);
            playback.Apply(pose, t);
            if (playback.UsingFallbackIdle) throw new Exception("Missing motion: " + pose.state);
            caption = paused ? "PAUSED" : pose.state == UnitPoseState.PreparingAttack ? "AIM" : pose.state.ToString().ToUpperInvariant();
            if (frame == 450)
            {
                pausePositions = bones.Select(b => b.position).ToArray();
                pauseRotations = bones.Select(b => b.rotation).ToArray();
            }
            if (paused)
                for (int b = 0; b < bones.Length; b++)
                    receipt.pauseMaxDelta = Mathf.Max(receipt.pauseMaxDelta,
                        Vector3.Distance(pausePositions[b], bones[b].position),
                        Quaternion.Angle(pauseRotations[b], bones[b].rotation));
            if (frame == 558)
            {
                Camera.main.orthographicSize = 3.6f;
                Camera.main.transform.position = new Vector3(4, 6, 7);
                Camera.main.transform.LookAt(new Vector3(0, .6f, 0));
            }
            if (frame % 10 == 0)
            {
                jacket.BakeMesh(mesh);
                var vertices = mesh.vertices;
                if (initialVertices == null) initialVertices = vertices;
                for (int v = 0; v < vertices.Length; v++)
                    receipt.maxJacketDeformation = Mathf.Max(receipt.maxJacketDeformation, Vector3.Distance(vertices[v], initialVertices[v]));
                shoes.BakeMesh(mesh);
                receipt.samples.Add(new Sample { frame = frame, state = pose.state.ToString(), simulationTime = t, phase = pose.actionPhase,
                    muzzle = playback.Muzzle.position, soleMinY = mesh.vertices.Min(p => shoes.transform.TransformPoint(p).y), rightGripDistance = Vector3.Distance(Palm(true), gun.position), leftSupportDistance = Vector3.Distance(Palm(false), support.position), rightBoltDistance = Vector3.Distance(Palm(true), boltHandle.position), boltTravel = Vector3.Distance(boltOrigin, bolt.localPosition) });
            }
            yield return new WaitForEndOfFrame();
            capture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            capture.Apply(false);
            var png = capture.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(output, "frames", frame.ToString("D4") + ".png"), png);
            if (frame == 110 || frame == 195 || frame == 275 || frame == 590)
                File.WriteAllBytes(Path.Combine(output, "preview-" + frame + ".png"), png);
        }
        receipt.frames = frame;
        receipt.poseApplications = playback.PoseApplicationCount;
        File.WriteAllText(Path.Combine(output, "receipt.json"), JsonUtility.ToJson(receipt, true));
        if (receipt.pauseMaxDelta > .00001f) throw new Exception("Pose changed during pause");
        if (receipt.maxJacketDeformation < .08f) throw new Exception("Skin did not deform");
        Debug.Log("FRENCH142_COMBAT_PASS " + frame);
        Destroy(mesh); Destroy(capture);
        Application.Quit(0);
    }
    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { font = font, fontSize = 18 };
        style.normal.textColor = new Color(.88f, .87f, .82f);
        GUI.Label(new Rect(28, 20, 1220, 28), "FRENCH 1870 INFANTRY / CHASSEPOT COMBAT STUDY", style);
        style.fontSize = 15;
        GUI.Label(new Rect(28, 50, 1220, 28), "Free source character and rifle / authored movement / adapted single-shot breech loading", style);
        GUI.Label(new Rect(28, 676, 1220, 28), caption, style);
    }
}
