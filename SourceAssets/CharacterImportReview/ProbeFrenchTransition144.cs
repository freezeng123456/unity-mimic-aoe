using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Frontier;
using UnityEditor;
using UnityEngine;

// Copy into the disposable project's Assets/Editor; run ProbeFrenchTransition144.Run.
// FRONTIER_FRENCH_TRANSITION_OUTPUT is the output JSON path. No assets are modified.
public static class ProbeFrenchTransition144
{
    // 143 Battle receipt frame 360, entity 132, and its preceding AttackPrepared/Fire events.
    const int EntityId = 132;
    const float PreparedAt = 10.200002670288086f, FiredAt = 10.600004196166992f;
    const float LastReloadAt = 12.000009536743164f, MoveAt = 12.10000991821289f;
    const float ReferenceDistance = .20607897639274597f;
    const string FrenchGuid = "194e0f7b6a41d41df92b1781b9f22bdd";

    [Serializable] sealed class Delta
    { public float maxPosition, maxRotationDegrees, maxScale; }
    [Serializable] sealed class Sample
    {
        public float elapsed, simulationTime, rightGripDistance, leftSupportDistance, pureMoveRightGripDistance;
        public float outgoingReloadWeight, incomingMoveWeight, outgoingReloadPhase, rightPalmStep;
        public string state;
        public Delta versusPureMove;
    }
    [Serializable] sealed class Report
    {
        public string status, asset, assetGuid, conclusion;
        public string evidence = "AssetResearch143/Battle/receipt.json frame 360, entity 132; events.jsonl AttackPrepared/Fire; current musketeer period/windup";
        public string scope = "Real FrenchComplete, fixed root, manually sampled simulation time; reconstructs the preceding full reload pose and its transition, not the whole battle";
        public string pauseScope = "30 repeated Apply calls at identical simulation time during the blend; no claim of rendered-frame timing";
        public int entityId = EntityId, referenceFrame = 360, pauseRepeatedCalls = 30, pausePoseApplications;
        public float preparedAt = PreparedAt, firedAt = FiredAt, lastReloadAt = LastReloadAt, moveAt = MoveAt;
        public float period, windup, attackReadyAt, reloadPhase, blendSeconds, referenceRightGripDistance = ReferenceDistance;
        public float reproducedDistanceError, maximumRightGripDistance, firstSettledElapsed;
        public bool referenceMatches, continuousAtSwitch, pauseStable, endpointMatchesPureMove, outgoingPhaseStayedFixed, blendWindowMatches;
        public Delta switchDelta, pauseDelta;
        public List<Sample> samples = new List<Sample>();
    }
    sealed class Pose
    {
        public Transform[] transforms;
        public Vector3[] positions, scales;
        public Quaternion[] rotations;
        public Pose(Transform root)
        {
            transforms = root.GetComponentsInChildren<Transform>(true);
            positions = transforms.Select(t => t.localPosition).ToArray();
            rotations = transforms.Select(t => t.localRotation).ToArray();
            scales = transforms.Select(t => t.localScale).ToArray();
        }
        public Delta Difference(Pose other)
        {
            if (positions.Length != other.positions.Length) throw new Exception("Pose hierarchy mismatch");
            var result = new Delta();
            for (int i = 0; i < positions.Length; i++)
            {
                result.maxPosition = Mathf.Max(result.maxPosition, Vector3.Distance(positions[i], other.positions[i]));
                result.maxRotationDegrees = Mathf.Max(result.maxRotationDegrees, Quaternion.Angle(rotations[i], other.rotations[i]));
                result.maxScale = Mathf.Max(result.maxScale, Vector3.Distance(scales[i], other.scales[i]));
            }
            return result;
        }
    }

    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("FRONTIER_FRENCH_TRANSITION_OUTPUT");
        if (string.IsNullOrWhiteSpace(output)) throw new Exception("FRONTIER_FRENCH_TRANSITION_OUTPUT must name the diagnostic JSON");
        var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
        var asset = catalog == null ? null : catalog.Resolve("musketeer", "france", 4);
        if (asset == null || !asset.IsUsable(out _)) throw new Exception("Installed FrenchComplete is required");
        string assetPath = AssetDatabase.GetAssetPath(asset);
        if (AssetDatabase.AssetPathToGUID(assetPath) != FrenchGuid) throw new Exception("Expected the actual installed 143 FrenchComplete asset");
        var definition = Catalog.Load().entities.Single(d => d.id == "musketeer");
        var entity = new EntityState { id = EntityId, owner = 0, def = definition, hp = definition.hp,
            status = "Reloading", fireAt = -1, attackReadyAt = PreparedAt + Mathf.Max(definition.period, definition.windup + .1f) };
        var reload = UnitAnimation.Evaluate(entity, LastReloadAt, FiredAt);
        if (reload.state != UnitPoseState.Reloading || reload.melee) throw new Exception("Expected ranged reload at the preceding battle sample");
        var move = new AnimationPose { state = UnitPoseState.Move, moving = true };
        var report = new Report { asset = assetPath, assetGuid = FrenchGuid, period = definition.period, windup = definition.windup,
            attackReadyAt = entity.attackReadyAt, reloadPhase = reload.actionPhase, blendSeconds = asset.blendSeconds, firstSettledElapsed = -1 };
        var host = new GameObject("French transition 144 diagnostic") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var actor = asset.Create(host.transform, 0);var pure = asset.Create(host.transform, 0);
            actor.ResetPlayback(LastReloadAt, EntityId);actor.Apply(reload, LastReloadAt);
            pure.ResetPlayback(MoveAt, EntityId);pure.Apply(move, MoveAt);
            var hand = Named(actor.transform, "hand_r");var middle = Named(actor.transform, "middle_01_r");
            var left = Named(actor.transform, "hand_l");var leftMiddle = Named(actor.transform, "middle_01_l");
            var grip = Named(actor.transform, "Grip");var foreEnd = Named(actor.transform, "ForeEnd");
            var pureHand = Named(pure.transform, "hand_r");var pureMiddle = Named(pure.transform, "middle_01_r");var pureGrip = Named(pure.transform, "Grip");
            var motions = Field<SkinnedUnitAsset.Motion[]>(actor, "motions");
            int outgoing = Array.FindIndex(motions, m => m.state == UnitPoseState.Reloading && m.variant == SkinnedUnitAsset.Variant.Ranged);
            int incoming = Array.FindIndex(motions, m => m.state == UnitPoseState.Move && m.variant == SkinnedUnitAsset.Variant.Common);
            if (outgoing < 0 || incoming < 0 || motions[outgoing].sampling != SkinnedUnitAsset.Sampling.ActionPhase)
                throw new Exception("Expected the 143 ActionPhase reload and common Move");
            var beforeSwitch = new Pose(actor.transform);var previousPalm = Palm(hand, middle);
            for (int step = 0; step <= 30; step++)
            {
                float time = MoveAt + step * .005f;
                actor.Apply(move, time);pure.Apply(move, time);
                var pose = new Pose(actor.transform);var delta = pose.Difference(new Pose(pure.transform));
                var weights = Field<float[]>(actor, "weights");var palm = Palm(hand, middle);
                var sample = new Sample { elapsed = time - MoveAt, simulationTime = time, state = actor.CurrentState.ToString(),
                    rightGripDistance = Vector3.Distance(palm, grip.position), leftSupportDistance = Vector3.Distance(Palm(left, leftMiddle), foreEnd.position),
                    pureMoveRightGripDistance = Vector3.Distance(Palm(pureHand, pureMiddle), pureGrip.position),
                    outgoingReloadWeight = weights[outgoing], incomingMoveWeight = weights[incoming],
                    outgoingReloadPhase = Field<float[]>(actor, "phases")[outgoing], rightPalmStep = Vector3.Distance(palm, previousPalm), versusPureMove = delta };
                report.samples.Add(sample);report.maximumRightGripDistance = Mathf.Max(report.maximumRightGripDistance, sample.rightGripDistance);
                if (step == 0) report.switchDelta = beforeSwitch.Difference(pose);
                if (report.firstSettledElapsed < 0 && sample.outgoingReloadWeight < .00001f) report.firstSettledElapsed = sample.elapsed;
                if (step == 10)
                {
                    int count = actor.PoseApplicationCount;
                    for (int repeat = 0; repeat < report.pauseRepeatedCalls; repeat++) actor.Apply(move, time);
                    report.pauseDelta = pose.Difference(new Pose(actor.transform));report.pausePoseApplications = actor.PoseApplicationCount - count;
                }
                previousPalm = palm;
            }
            report.reproducedDistanceError = Mathf.Abs(report.samples[0].rightGripDistance - ReferenceDistance);
            report.referenceMatches = report.reproducedDistanceError < .002f;
            report.continuousAtSwitch = Same(report.switchDelta);
            report.pauseStable = Same(report.pauseDelta) && report.pausePoseApplications == 0;
            report.endpointMatchesPureMove = Same(report.samples.Last().versusPureMove);
            report.outgoingPhaseStayedFixed = report.samples.All(s => Mathf.Abs(s.outgoingReloadPhase - reload.actionPhase) < .00001f);
            report.blendWindowMatches = report.samples[0].outgoingReloadWeight > .99999f && report.samples[0].incomingMoveWeight < .00001f &&
                report.firstSettledElapsed >= asset.blendSeconds - .00001f && report.firstSettledElapsed <= asset.blendSeconds + .0051f;
            bool pass = report.referenceMatches && report.continuousAtSwitch && report.pauseStable && report.endpointMatchesPureMove && report.outgoingPhaseStayedFixed && report.blendWindowMatches;
            report.status = pass ? "PASS" : "REVIEW_DIFFERENCE";
            report.conclusion = pass
                ? "The 0.206 m battle sample is reproduced at Move entry (elapsed 0, old reload weight 1), while the hand is still in the authored reload pose. The old ActionPhase remains frozen; its weight reaches zero after the configured blend. By 150 ms the skeleton equals pure Move; repeated paused calls preserve the pose. No runtime transition change is indicated."
                : "The reconstructed transition differs from the reference or continuity/pause/endpoint check; inspect the measured samples before changing runtime playback.";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            File.WriteAllText(output, JsonUtility.ToJson(report, true));
            Debug.Log("FRENCH144_TRANSITION_" + report.status + " phase=" + report.reloadPhase + " entryGrip=" + report.samples[0].rightGripDistance +
                " settledAt=" + report.firstSettledElapsed + " endpoint=" + report.samples.Last().rightGripDistance + " output=" + output);
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
    }
    static Transform Named(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
    static Vector3 Palm(Transform hand, Transform middle) => Vector3.Lerp(hand.position, middle.position, .7f);
    static T Field<T>(SkinnedUnitAnimation actor, string name) => (T)typeof(SkinnedUnitAnimation).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(actor);
    static bool Same(Delta delta) => delta != null && delta.maxPosition < .00002f && delta.maxScale < .00002f && delta.maxRotationDegrees < .06f;
}
