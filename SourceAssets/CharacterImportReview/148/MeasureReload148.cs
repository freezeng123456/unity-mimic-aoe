#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frontier;
using UnityEditor;
using UnityEngine;

// Read the actual donor's hand trajectory before adapting a longer French gun.
public static class MeasureReload148
{
    const string Donor = "Assets/Review138/Baked/BritishComplete.asset";
    const string Attachment = "root/pelvis/spine_01/spine_02/spine_03/clavicle_r/upperarm_r/lowerarm_r/hand_r/Authored musket attachment";
    [Serializable] sealed class Frame { public float phase; public Vector3 rightPalm, leftPalm, muzzle; }
    [Serializable] sealed class Report { public string source = Donor; public float clipLength; public List<Frame> frames = new List<Frame>(); }
    public static void Run()
    {
        var source = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(Donor);
        if (source == null || !source.IsUsable(out _)) throw new Exception("Existing complete donor required");
        var motion = source.motions.Single(m => m.state == UnitPoseState.Reloading && m.variant == SkinnedUnitAsset.Variant.Ranged);
        var report = new Report { clipLength = motion.clip.length };
        for (int index = 0; index <= 30; index++)
        {
            float phase = index / 30f; var host = new GameObject("Read-only French reload sizing");
            try
            {
                var actor = source.Create(host.transform); actor.ResetPlayback(0, 0);
                var pose = new AnimationPose { state = UnitPoseState.Reloading, actionPhase = phase };
                actor.Apply(pose, 0); actor.Apply(pose, phase * motion.clip.length / motion.speed);
                var model = actor.GetComponentInChildren<Animator>().transform;
                var gun = model.Find(Attachment);
                Transform Named(string name) => model.GetComponentsInChildren<Transform>().Single(t => t.name == name);
                Vector3 Palm(string suffix) => Vector3.Lerp(Named("hand_" + suffix).position, Named("middle_01_" + suffix).position, .7f);
                report.frames.Add(new Frame { phase = phase, rightPalm = gun.InverseTransformPoint(Palm("r")), leftPalm = gun.InverseTransformPoint(Palm("l")), muzzle = gun.InverseTransformPoint(actor.Muzzle.position) });
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }
        string output = Environment.GetEnvironmentVariable("FRONTIER_RELOAD148_MEASURE");
        if (string.IsNullOrEmpty(output) || !Path.GetFullPath(output).Contains("/Builds/AssetResearch148/")) throw new Exception("Set isolated output path");
        Directory.CreateDirectory(Path.GetDirectoryName(output)); File.WriteAllText(output, JsonUtility.ToJson(report, true));
        Debug.Log("RELOAD148_MEASURE_COMPLETE " + output);
    }
}
#endif
