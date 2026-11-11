using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Frontier;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

// Local art build. Laguna-derived melee is kept separate from Kevin's ranged clips.
public static class BakeFrenchMelee143
{
    const string Root = "Assets/Review143";
    const string Human = "Assets/Review141/French/FrenchCandidate141.fbx";
    const string Source = "Assets/Review138/Motions/LagunaForwardStroke.fbx";
    const string Base = "Assets/Review142/Baked/";
    static readonly Quaternion StrokeRotation = Quaternion.Euler(0, 225, 0);
    [Serializable] sealed class Contact
    {
        public string clip;
        public float phase, leftError, rightError, sole;
        public Vector3 muzzle, butt;
    }
    [Serializable] sealed class Report
    {
        public string source = "Laguna human_male_cast_two_handed_melee_4, frames 1-10, CC BY-SA 4.0";
        public string adaptation = "Original torso/legs; rigid Chassepot two-hand contacts and a diagonal butt-forward stroke. Recovery reverses the selected source segment. No bayonet added.";
        public List<Contact> contacts = new List<Contact>();
    }
    static Report report;
    static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
    static Vector3 Palm(Animator animator, bool right) => Vector3.Lerp(
        animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position,
        animator.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal).position, .7f);

    public static void Run()
    {
        Directory.CreateDirectory(Root + "/Baked");
        AssetDatabase.Refresh();
        var sourceAvatar = AssetDatabase.LoadAssetAtPath<GameObject>(Source).GetComponent<Animator>().avatar;
        if (sourceAvatar == null || !sourceAvatar.isValid || !sourceAvatar.isHuman) LagunaImport136.Import(Source);
        report = new Report();
        var original = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(Base + "FrenchArmed.asset");
        if (original == null || !original.IsUsable(out _)) throw new Exception("Verified French 142 ranged asset is required");
        var asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>();
        asset.name = "French 1870 Chassepot infantry"; asset.blendSeconds = .10f;
        asset.muzzlePath = original.muzzlePath;
        var instance = UnityEngine.Object.Instantiate(original.prefab);
        foreach (var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!skin.name.StartsWith("Jacket", StringComparison.Ordinal)) continue;
            var materials = skin.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                // The original gold sleeve trim is the opt-in team-color region.
                var material = UnityEngine.Object.Instantiate(materials[i]);
                material.name = "French jacket " + i;
                var albedo = material.GetTexture("_BaseMap"); var normal = material.GetTexture("_BumpMap");
                material.shader = Resources.Load<Shader>("SkinnedTeamLit");
                if (material.shader == null) throw new Exception("Team shader missing");
                material.SetFloat("_TeamMaskEnabled", 1); material.SetFloat("_TeamTintEnabled", 0);
                material.SetColor("_TeamTint", Color.white);
                if (albedo != material.GetTexture("_BaseMap") || normal != material.GetTexture("_BumpMap"))
                    throw new Exception("French jacket conversion changed original texture bindings");
                Save(material, Root + "/Baked/FrenchJacket" + i + ".mat"); materials[i] = material;
            }
            skin.sharedMaterials = materials;
        }
        asset.prefab = PrefabUtility.SaveAsPrefabAsset(instance, Root + "/Baked/FrenchComplete.prefab");
        UnityEngine.Object.DestroyImmediate(instance);
        var motions = original.motions.Select(m => new SkinnedUnitAsset.Motion
        {
            state = m.state, clip = m.clip, sampling = m.sampling, speed = m.speed,
            variant = m.state == UnitPoseState.PreparingAttack || m.state == UnitPoseState.Fire || m.state == UnitPoseState.Reloading
                ? SkinnedUnitAsset.Variant.Ranged : SkinnedUnitAsset.Variant.Common
        }).ToList();
        motions.Add(new SkinnedUnitAsset.Motion { state = UnitPoseState.PreparingAttack, variant = SkinnedUnitAsset.Variant.Melee,
            clip = Bake("MeleePrepare", .35f, p => Mathf.Lerp(0, .36f, p), p => Mathf.SmoothStep(0, 1, p)), sampling = SkinnedUnitAsset.Sampling.ActionPhase });
        motions.Add(new SkinnedUnitAsset.Motion { state = UnitPoseState.Fire, variant = SkinnedUnitAsset.Variant.Melee,
            clip = Bake("MeleeStrike", .24f, p => Mathf.Lerp(.36f, .92f, Mathf.Min(1, p / .65f)), p => 1), sampling = SkinnedUnitAsset.Sampling.ActionPhase });
        motions.Add(new SkinnedUnitAsset.Motion { state = UnitPoseState.Reloading, variant = SkinnedUnitAsset.Variant.Melee,
            clip = Bake("MeleeRecover", .5f, p => Mathf.Lerp(.92f, .0f, Mathf.SmoothStep(0, 1, p)),
                p => 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, 1, p))), sampling = SkinnedUnitAsset.Sampling.Once });
        asset.motions = motions.ToArray();
        if (!asset.IsUsable(out string reason)) throw new Exception(reason);
        Save(asset, Root + "/Baked/FrenchComplete.asset"); AssetDatabase.SaveAssets();
        string output = Environment.GetEnvironmentVariable("FRONTIER_FRENCH143_OUTPUT");
        if (string.IsNullOrWhiteSpace(output)) throw new Exception("FRONTIER_FRENCH143_OUTPUT is required");
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output, "melee-contact.json"), JsonUtility.ToJson(report, true));
        if (report.contacts.Any(c => c.leftError > .005f || c.rightError > .005f)) throw new Exception("French melee grip constraints failed");
        int motionCount = asset.motions.Length;
        Render(asset, output);
        Debug.Log("FRENCH143_BAKE_PASS motions=" + motionCount + " left=" + report.contacts.Max(c => c.leftError) + " right=" + report.contacts.Max(c => c.rightError));
    }

    static AnimationClip Bake(string name, float duration, Func<float, float> sourcePhase, Func<float, float> rotationPhase)
    {
        var actor = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Human));
        var animator = actor.GetComponent<Animator>(); animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.Rebind();
        var gun = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Base + "Chassepot.prefab"), actor.transform).transform;
        gun.name = "Chassepot";
        var transforms = actor.GetComponentsInChildren<Transform>(true).Where(t => t != actor.transform).ToArray();
        var curves = transforms.Select(t => Enumerable.Range(0, 7).Select(_ => new AnimationCurve()).ToArray()).ToArray();
        var source = AssetDatabase.LoadAllAssetsAtPath(Source).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        var graph = PlayableGraph.Create("French Laguna body adaptation"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var motion = AnimationClipPlayable.Create(graph, source); motion.SetSpeed(0); motion.SetApplyFootIK(false);
        AnimationPlayableOutput.Create(graph, "French body", animator).SetSourcePlayable(motion); graph.Play();
        var ground = new Mesh(); int steps = Mathf.CeilToInt(duration * 60);
        for (int frame = 0; frame <= steps; frame++)
        {
            float phase = frame / (float)steps, time = duration * phase;
            motion.SetTime(source.length * sourcePhase(phase)); graph.Evaluate(0);
            var shoes = actor.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name.StartsWith("Shoes"));
            shoes.BakeMesh(ground);
            float lowest = ground.vertices.Min(p => shoes.transform.TransformPoint(p).y);
            animator.GetBoneTransform(HumanBodyBones.Hips).position += Vector3.up * (.003f - lowest);
            var rotation = Quaternion.Slerp(Quaternion.identity, StrokeRotation, rotationPhase(phase));
            Vector3 offset = rotation * Find(gun, "ForeEnd").localPosition;
            Vector3 midpoint = (Palm(animator, true) + Palm(animator, false)) * .5f;
            Vector3 grip = midpoint - offset * .5f;
            for (int pass = 0; pass < 12; pass++)
            {
                grip = ReachablePalm(animator, grip, true);
                grip = ReachablePalm(animator, grip + offset, false) - offset;
            }
            FitPalm(animator, grip, true);
            gun.position = Palm(animator, true); gun.rotation = rotation;
            FitPalm(animator, Find(gun, "ForeEnd").position, false);
            shoes.BakeMesh(ground);
            float measuredSole = ground.vertices.Min(p => shoes.transform.TransformPoint(p).y);
            report.contacts.Add(new Contact { clip = name, phase = phase,
                rightError = Vector3.Distance(Palm(animator, true), gun.position),
                leftError = Vector3.Distance(Palm(animator, false), Find(gun, "ForeEnd").position),
                sole = measuredSole, muzzle = Find(gun, "Muzzle").position, butt = Find(gun, "Butt").position });
            for (int j = 0; j < transforms.Length; j++)
            {
                var p = transforms[j].localPosition; var q = transforms[j].localRotation;
                var values = new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w };
                for (int k = 0; k < 7; k++) curves[j][k].AddKey(time, values[k]);
            }
        }
        graph.Destroy(); UnityEngine.Object.DestroyImmediate(ground);
        var clip = new AnimationClip { name = name, frameRate = 60, wrapMode = WrapMode.Once };
        var properties = new[] { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
        for (int j = 0; j < transforms.Length; j++) for (int k = 0; k < 7; k++)
        {
            var curve = curves[j][k]; var keys = curve.keys;
            if (keys.Max(v => v.value) - keys.Min(v => v.value) < .000001f)
                curve = new AnimationCurve(new Keyframe(0, keys[0].value), new Keyframe(duration, keys[0].value));
            for (int key = 0; key < curve.length; key++)
            { AnimationUtility.SetKeyLeftTangentMode(curve, key, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, key, AnimationUtility.TangentMode.Linear); }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(transforms[j], actor.transform), typeof(Transform), properties[k]), curve);
        }
        clip.EnsureQuaternionContinuity(); Save(clip, Root + "/Baked/" + name + ".anim");
        UnityEngine.Object.DestroyImmediate(actor); return clip;
    }
    static Vector3 ReachablePalm(Animator animator, Vector3 goal, bool right)
    {
        var upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
        var lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        var hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        var center = upper.position + Palm(animator, right) - hand.position;
        float radius = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position) - .003f;
        return center + Vector3.ClampMagnitude(goal - center, radius);
    }
    static void FitPalm(Animator animator, Vector3 target, bool right)
    {
        var upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
        var lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        var hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Quaternion rotation = hand.rotation; Vector3 goal = target - (Palm(animator, right) - hand.position);
        Vector3 start = upper.position, elbow = lower.position, wrist = hand.position;
        float a = Vector3.Distance(start, elbow), b = Vector3.Distance(elbow, wrist);
        float distance = Mathf.Clamp(Vector3.Distance(start, goal), Mathf.Abs(a - b) + .0001f, a + b - .0001f);
        Vector3 direction = (goal - start).normalized, bend = Vector3.ProjectOnPlane(elbow - start, direction).normalized;
        if (bend.sqrMagnitude < .5f) bend = Vector3.ProjectOnPlane(-Vector3.up, direction).normalized;
        float along = (a * a + distance * distance - b * b) / (2 * distance);
        Vector3 desiredElbow = start + direction * along + bend * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
        upper.rotation = Quaternion.FromToRotation(elbow - start, desiredElbow - start) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, start + direction * distance - lower.position) * lower.rotation;
        hand.rotation = rotation;
    }
    static void Save(UnityEngine.Object value, string path)
    { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(value, path); }
    static void Render(SkinnedUnitAsset asset, string output)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(Root + "/Baked/FrenchComplete.asset");
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.42f, .46f, .52f);
        RenderSettings.ambientEquatorColor = new Color(.27f, .29f, .31f); RenderSettings.ambientGroundColor = new Color(.15f, .14f, .12f);
        var sun = new GameObject("Review light").AddComponent<Light>(); sun.type = LightType.Directional;
        sun.intensity = 1.6f; sun.color = new Color(1, .94f, .85f); sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(45, 145, 0);
        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane); plane.transform.localScale = Vector3.one * 4;
        plane.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Review135/Materials/Floor.mat");
        var camera = new GameObject("Camera").AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 1.7f;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.11f, .13f, .14f);
        var rt = new RenderTexture(768, 768, 24); camera.targetTexture = rt;
        foreach (var m in asset.motions.Where(m => m.variant == SkinnedUnitAsset.Variant.Melee)) foreach (bool side in new[] { false, true })
        {
            camera.transform.position = side ? new Vector3(6, 1.8f, 0) : new Vector3(2.7f, 2.1f, 6);
            camera.transform.LookAt(new Vector3(0, 1, .15f));
            var root = new GameObject("French study"); var actor = asset.Create(root.transform); actor.ResetPlayback(0, 0);
            float phase = m.state == UnitPoseState.PreparingAttack ? .7f : m.state == UnitPoseState.Fire ? .65f : 1;
            var pose = new AnimationPose { state = m.state, actionPhase = phase, melee = true }; actor.Apply(pose, 0);
            if (m.sampling == SkinnedUnitAsset.Sampling.Once) actor.Apply(pose, phase * m.clip.length);
            // Finish material uploads and initial render-graph setup before readback.
            for (int warm = 0; warm < 4; warm++) camera.Render();
            RenderTexture.active = rt;
            var pixels = new Texture2D(768, 768, TextureFormat.RGB24, false); pixels.ReadPixels(new Rect(0, 0, 768, 768), 0, 0); pixels.Apply();
            File.WriteAllBytes(Path.Combine(output, m.state + (side ? "-side" : "-front") + ".png"), pixels.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(pixels); actor.SendMessage("OnDestroy", SendMessageOptions.DontRequireReceiver); UnityEngine.Object.DestroyImmediate(root);
        }
        RenderTexture.active = null; camera.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
    }
}
