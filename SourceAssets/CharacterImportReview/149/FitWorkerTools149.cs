#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frontier;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Fits the equipment to the captured body motion in the review project.
// Playback uses baked Transform curves and does not run IK.
public static class FitWorkerTools149
{
    const string Root = "Assets/Review149/";
    const string Raw = Root + "WorkerBaked/";
    const string Fitted = Root + "WorkerFitted/";
    const float Rate = 60f;
    const float AxeCycle = 106f / 60f;

    [Serializable] sealed class Result
    {
        public string clip;
        public int samples;
        public float holdingError, supportError, supportTravel, shaftDegreesPerSample;
    }

    [Serializable] sealed class Report
    {
        public string status;
        public List<Result> clips = new List<Result>();
    }

    // Forward is +Z. The blade rises behind the worker before traveling
    // forward and down. The three melee clips share this continuous cycle.
    static readonly Vector3[] AxeDirections = {
        new Vector3(.20f, -.45f, .87f), new Vector3(.55f, .52f, .60f),
        new Vector3(.55f, .45f, -.70f), new Vector3(.12f, .88f, -.46f),
        new Vector3(.20f, -.45f, .87f)
    };
    static readonly Vector3[] PickDirections = {
        new Vector3(.24f, -.62f, .75f), new Vector3(.30f, .78f, -.52f),
        new Vector3(.50f, .55f, .65f), new Vector3(.12f, -.67f, .73f),
        new Vector3(.24f, -.62f, .75f)
    };
    static readonly Vector3[] HammerDirections = {
        new Vector3(.47f, .82f, .32f), new Vector3(.76f, .65f, -.15f),
        new Vector3(.55f, .80f, .20f), new Vector3(.29f, .82f, .48f),
        new Vector3(.47f, .82f, .32f)
    };

    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("FRONTIER_WORKER149_FIT_REPORT");
        if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output))
            throw new InvalidOperationException("Set FRONTIER_WORKER149_FIT_REPORT to an absolute path");
        if (Directory.Exists(".git") || !Application.dataPath.Contains("/Builds/"))
            throw new InvalidOperationException("Use the isolated review project");

        var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(Root + "CoureurWorker149.asset");
        if (asset == null || !asset.IsUsable(out _))
            throw new InvalidOperationException("Prepare the worker asset first");
        if (!AssetDatabase.IsValidFolder(Fitted.TrimEnd('/')))
            AssetDatabase.CreateFolder(Root.TrimEnd('/'), "WorkerFitted");

        var report = new Report();
        var replacements = new Dictionary<string, AnimationClip>();
        foreach (var motion in asset.motions)
        {
            WorkerTool tool = ToolFor(motion.variant);
            if (tool == WorkerTool.None || replacements.ContainsKey(motion.clip.name)) continue;
            var raw = AssetDatabase.LoadAssetAtPath<AnimationClip>(Raw + motion.clip.name + ".anim");
            if (raw == null) throw new InvalidOperationException("Missing unfitted source " + motion.clip.name);
            var binding = asset.equipment.Single(e => e.tool == tool);
            var result = new Result { clip = raw.name };
            replacements.Add(raw.name, Fit(asset.prefab, raw, binding, result));
            report.clips.Add(result);
        }
        if (report.clips.Count != 7)
            throw new InvalidOperationException("Expected seven distinct work and melee clips");
        foreach (var motion in asset.motions)
            if (replacements.TryGetValue(motion.clip.name, out var replacement))
                motion.clip = replacement;
        if (!asset.IsUsable(out string error)) throw new InvalidOperationException(error);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        report.status = "FITTED";
        File.WriteAllText(output, JsonUtility.ToJson(report, true) + "\n");
        Debug.Log("COUREUR_WORKER149_FIT_PASS " + output);
    }

    static AnimationClip Fit(GameObject prefab, AnimationClip raw, SkinnedUnitAsset.EquipmentBinding binding, Result result)
    {
        var model = Object.Instantiate(prefab);
        var clip = Object.Instantiate(raw);
        clip.name = raw.name;
        clip.frameRate = Rate;
        try
        {
            model.GetComponent<Animator>().enabled = false;
            Transform root = model.transform;
            var bones = root.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.EndsWith("_l", StringComparison.Ordinal) || t.name.EndsWith("_r", StringComparison.Ordinal))
                .ToDictionary(t => t.name);
            var gear = root.Find(binding.path);
            gear.gameObject.SetActive(true);
            var right = new Hand(bones, "r");
            var left = new Hand(bones, "l");
            bool twoHands = binding.tool == WorkerTool.Axe || binding.tool == WorkerTool.Pick;
            bool basket = binding.tool == WorkerTool.Basket;
            var rotations = new Dictionary<Transform, List<Quaternion>> { { gear, new List<Quaternion>() } };
            if (!basket) rotations.Add(right.Wrist, new List<Quaternion>());
            if (twoHands)
            {
                rotations.Add(left.Upper, new List<Quaternion>());
                rotations.Add(left.Lower, new List<Quaternion>());
                rotations.Add(left.Wrist, new List<Quaternion>());
            }

            int intervals = Mathf.CeilToInt(raw.length * Rate - .0001f);
            var times = new List<float>(intervals + 1);
            var positions = new List<Vector3>(intervals + 1);
            var previousShaft = Vector3.zero;
            for (int i = 0; i <= intervals; i++)
            {
                float time = i == intervals ? raw.length : i / Rate;
                raw.SampleAnimation(model, time);
                float phase = time / raw.length;
                Vector3 shaft = Shaft(binding.tool, raw.name, time, phase);
                if (!basket) right.AlignFist(shaft);
                var grip = basket ? left.Palm : right.Palm;
                if (twoHands)
                {
                    Vector3 oldPalm = left.Palm;
                    bool pick = binding.tool == WorkerTool.Pick;
                    Vector3 supportAxis = pick ? shaft : -shaft;
                    left.AlignFist(shaft);
                    // The digging capture leads with the left hand. The axe
                    // supports the butt end. Let the support hand slide as
                    // the captured arms approach full extension.
                    float preferred = pick ? .19f : .17f;
                    float spacing = left.GripSpacing(grip, supportAxis, preferred);
                    supportAxis = left.KeepGripInReach(grip, supportAxis, spacing);
                    shaft = pick ? supportAxis : -supportAxis;
                    Vector3 target = grip + supportAxis * spacing;
                    left.Reach(target);
                    result.supportError = Mathf.Max(result.supportError, Vector3.Distance(left.Palm, target));
                    result.supportTravel = Mathf.Max(result.supportTravel, Vector3.Distance(left.Palm, oldPalm));
                }
                var blade = basket ? Vector3.right : Vector3.Cross(Vector3.right, shaft).normalized;
                if (binding.tool == WorkerTool.Hammer)
                    blade = Vector3.ProjectOnPlane(Vector3.forward, shaft).normalized;
                var orientation = Quaternion.LookRotation(Vector3.Cross(blade, shaft), shaft);
                gear.SetPositionAndRotation(grip, orientation);
                result.holdingError = Mathf.Max(result.holdingError, Vector3.Distance(gear.position, grip));
                if (i > 0) result.shaftDegreesPerSample = Mathf.Max(result.shaftDegreesPerSample, Vector3.Angle(previousShaft, shaft));
                previousShaft = shaft;
                times.Add(time);
                positions.Add(gear.localPosition);
                foreach (var channel in rotations) channel.Value.Add(channel.Key.localRotation);
            }
            result.samples = times.Count;
            foreach (var channel in rotations)
            {
                string path = AnimationUtility.CalculateTransformPath(channel.Key, root);
                for (int axis = 0; axis < 4; axis++)
                {
                    int component = axis;
                    SetCurve(clip, path, "m_LocalRotation." + "xyzw"[axis], times, channel.Value.Select(q => q[component]).ToArray());
                }
            }
            for (int axis = 0; axis < 3; axis++)
            {
                int component = axis;
                SetCurve(clip, binding.path, "m_LocalPosition." + "xyz"[axis], times, positions.Select(p => p[component]).ToArray());
            }
            clip.EnsureQuaternionContinuity();
            string destination = Fitted + raw.name + ".anim";
            var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(destination);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(clip, destination);
                return clip;
            }
            EditorUtility.CopySerialized(clip, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(clip);
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(model);
        }
    }

    static void SetCurve(AnimationClip clip, string path, string property, List<float> times, float[] values)
    {
        var curve = new AnimationCurve(times.Select((time, i) => new Keyframe(time, values[i])).ToArray());
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
    }

    static Vector3 Shaft(WorkerTool tool, string clip, float time, float phase)
    {
        if (tool == WorkerTool.Basket) return Vector3.up;
        Vector3[] profile = tool == WorkerTool.Axe ? AxeDirections :
            tool == WorkerTool.Pick ? PickDirections : HammerDirections;
        if (clip == "AxeMeleePrepare") phase = time / AxeCycle;
        if (clip == "AxeMeleeStrike") phase = (78f / 60f + time) / AxeCycle;
        if (clip == "AxeMeleeRecover") phase = (98f / 60f + time) / AxeCycle;
        float index = Mathf.Clamp01(phase) * (profile.Length - 1);
        int start = Mathf.Min((int)index, profile.Length - 2);
        return Vector3.Slerp(profile[start].normalized, profile[start + 1].normalized,
            Mathf.SmoothStep(0, 1, index - start));
    }

    static WorkerTool ToolFor(SkinnedUnitAsset.Variant variant) => variant switch
    {
        SkinnedUnitAsset.Variant.Axe or SkinnedUnitAsset.Variant.Melee => WorkerTool.Axe,
        SkinnedUnitAsset.Variant.Pick => WorkerTool.Pick,
        SkinnedUnitAsset.Variant.Hammer => WorkerTool.Hammer,
        SkinnedUnitAsset.Variant.Basket => WorkerTool.Basket,
        _ => WorkerTool.None
    };

    sealed class Hand
    {
        public readonly Transform Upper, Lower, Wrist;
        readonly Transform middle, index, pinky;

        public Hand(Dictionary<string, Transform> bones, string side)
        {
            Upper = bones["upperarm_" + side];
            Lower = bones["lowerarm_" + side];
            Wrist = bones["hand_" + side];
            middle = bones["middle_01_" + side];
            index = bones["index_01_" + side];
            pinky = bones["pinky_01_" + side];
        }

        public Vector3 Palm => Vector3.Lerp(Wrist.position, middle.position, .7f);

        float ArmReach => Vector3.Distance(Upper.position, Lower.position) +
            Vector3.Distance(Lower.position, Wrist.position) - .002f;

        public float GripSpacing(Vector3 grip, Vector3 shaft, float preferred)
        {
            float reach = ArmReach;
            Vector3 fromShoulder = grip - (Palm - Wrist.position) - Upper.position;
            float axial = Vector3.Dot(fromShoulder, shaft);
            float lateralSquared = (fromShoulder - axial * shaft).sqrMagnitude;
            float remaining = Mathf.Sqrt(Mathf.Max(0, reach * reach - lateralSquared));
            float nearest = Mathf.Clamp(-axial - remaining, .09f, .27f);
            float farthest = Mathf.Clamp(-axial + remaining, .09f, .27f);
            return Mathf.Clamp(preferred, nearest, farthest);
        }

        public Vector3 KeepGripInReach(Vector3 grip, Vector3 shaft, float spacing)
        {
            Vector3 toShoulder = Upper.position - (grip - (Palm - Wrist.position));
            float reach = ArmReach;
            if ((shaft * spacing - toShoulder).sqrMagnitude <= reach * reach) return shaft;
            // Rotate by the smallest angle that puts the chosen spot on
            // the handle inside the support arm's reachable sphere.
            float distance = toShoulder.magnitude;
            float cosine = (distance * distance + spacing * spacing - reach * reach) / (2f * distance * spacing);
            float allowedAngle = Mathf.Acos(Mathf.Clamp(cosine, -1f, 1f));
            float correction = Vector3.Angle(shaft, toShoulder) * Mathf.Deg2Rad - allowedAngle;
            return Vector3.RotateTowards(shaft, toShoulder.normalized, Mathf.Max(0, correction), 0);
        }

        public void AlignFist(Vector3 shaft)
        {
            var across = (index.position - pinky.position).normalized;
            float alignment = Vector3.Dot(across, shaft);
            var correction = Quaternion.FromToRotation(across, alignment >= 0 ? shaft : -shaft);
            // Taper through ambiguous orientations so the wrist never flips
            // when the closest end of the undirected grip axis changes.
            float strength = Mathf.SmoothStep(0, 1, Mathf.Abs(alignment) / .45f);
            Wrist.rotation = Quaternion.RotateTowards(Quaternion.identity, correction, 58f * strength) * Wrist.rotation;
        }

        public void Reach(Vector3 palmTarget)
        {
            Vector3 shoulder = Upper.position, elbow = Lower.position, wrist = Wrist.position;
            Quaternion wristRotation = Wrist.rotation;
            Vector3 target = palmTarget - (Palm - wrist);
            float upperLength = Vector3.Distance(shoulder, elbow);
            float lowerLength = Vector3.Distance(elbow, wrist);
            Vector3 delta = target - shoulder;
            Vector3 direction = delta.normalized;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(upperLength - lowerLength) + .001f,
                upperLength + lowerLength - .001f);
            float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
            float bend = Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
            var pole = Vector3.ProjectOnPlane(elbow - shoulder, direction).normalized;
            if (pole.sqrMagnitude < .5f) pole = Vector3.ProjectOnPlane(Vector3.left, direction).normalized;
            Vector3 elbowTarget = shoulder + direction * along + pole * bend;
            Vector3 wristTarget = shoulder + direction * distance;
            Upper.rotation = Quaternion.FromToRotation(elbow - shoulder, elbowTarget - shoulder) * Upper.rotation;
            Lower.rotation = Quaternion.FromToRotation(Wrist.position - Lower.position, wristTarget - Lower.position) * Lower.rotation;
            Wrist.rotation = wristRotation;
        }
    }
}
#endif
