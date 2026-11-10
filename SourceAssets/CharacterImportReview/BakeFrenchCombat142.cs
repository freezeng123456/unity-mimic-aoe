using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Frontier;

// Editor-only isolated study. Generated Kevin Iglesias motion derivatives stay local.
public static class BakeFrenchCombat142
{
    const string Root = "Assets/Review142";
    const string Human = "Assets/Review141/French/FrenchCandidate141.fbx";
    const string Rifle = Root + "/FrenchRifle/Chassepot_LOD142.fbx";
    const string Motions = "Assets/Review136/Motions/";
    static Vector3 carryOffset, aimOffset, aimHandFromShoulder;
    static Quaternion carryRotation, aimRotation;

    static AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath(Motions + name + ".fbx")
        .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));

    sealed class Layered : IDisposable
    {
        readonly PlayableGraph graph;
        readonly AnimationClipPlayable main, hold, hands;
        readonly AvatarMask armMask, fingerMask;
        public Layered(Animator animator, AnimationClip source, bool carry)
        {
            animator.runtimeAnimatorController = null; animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.Rebind();
            graph = PlayableGraph.Create("French authored movement and weapon hold"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var layers = AnimationLayerMixerPlayable.Create(graph, 3);
            main = AnimationClipPlayable.Create(graph, source);
            hold = AnimationClipPlayable.Create(graph, Clip("HumanM@WeaponHold_Rifle01"));
            hands = AnimationClipPlayable.Create(graph, Clip("Human@ObjectGripHands01"));
            var clips = new[] { main, hold, hands };
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].SetSpeed(0); clips[i].SetApplyFootIK(false); graph.Connect(clips[i], 0, layers, i);
                layers.SetInputWeight(i, i == 1 && !carry ? 0 : 1);
            }
            armMask = Mask(AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers);
            fingerMask = Mask(AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers);
            layers.SetLayerMaskFromAvatarMask(1, armMask); layers.SetLayerMaskFromAvatarMask(2, fingerMask);
            AnimationPlayableOutput.Create(graph, "French skeleton", animator).SetSourcePlayable(layers); graph.Play();
        }
        static AvatarMask Mask(params AvatarMaskBodyPart[] active)
        {
            var value = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) value.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, active.Contains((AvatarMaskBodyPart)i));
            return value;
        }
        public void Sample(float time) { main.SetTime(time); hold.SetTime(.1); hands.SetTime(.1); graph.Evaluate(0); }
        public void Dispose() { graph.Destroy(); UnityEngine.Object.DestroyImmediate(armMask); UnityEngine.Object.DestroyImmediate(fingerMask); }
    }

    static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
    static Vector3 Palm(Animator animator, bool right)
    {
        var wrist = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        var middle = animator.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
        return Vector3.Lerp(wrist.position, middle.position, .7f);
    }
    static void FitPalm(Animator animator, Vector3 target, bool right)
    {
        var upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
        var lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        var hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Quaternion rotation = hand.rotation;
        Vector3 goal = target - (Palm(animator, right) - hand.position);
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
    static void FitGround(GameObject instance, Animator animator, Mesh scratch, bool falling)
    {
        float lowest = float.PositiveInfinity;
        foreach (var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!falling && !skin.name.StartsWith("Shoes")) continue;
            skin.BakeMesh(scratch);
            foreach (var point in scratch.vertices) lowest = Mathf.Min(lowest, skin.transform.TransformPoint(point).y);
        }
        if (!float.IsFinite(lowest)) throw new Exception("French contact mesh is missing");
        animator.GetBoneTransform(HumanBodyBones.Hips).position += Vector3.up * (.003f - lowest);
    }

    static void PrepareRifle()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Rifle);
        importer.isReadable = true; importer.importAnimation = false; importer.SaveAndReimport();
        var source = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Rifle));
        var grip = Find(source.transform, "Grip").position;
        var forward = (Find(source.transform, "Muzzle").position - Find(source.transform, "BoltAxis").position).normalized;
        var up = Vector3.ProjectOnPlane(Find(source.transform, "UpReference").position - grip, forward).normalized;
        var basis = Quaternion.Inverse(Quaternion.LookRotation(forward, up));
        var allPoints = source.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToArray();
        float length = allPoints.Max(p => Vector3.Dot(p, forward)) - allPoints.Min(p => Vector3.Dot(p, forward));
        float scale = 1.31f / length;
        Vector3 Point(Vector3 world) => basis * (world - grip) * scale;
        var normalized = new GameObject("Chassepot");
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Chassepot original textures" };
        var color = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/FrenchRifle/Textures/Chassepot_19_TXTR.jpeg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/FrenchRifle/Textures/Chassepot_19_NM.jpeg");
        if (color == null || normal == null) throw new Exception("Missing original rifle maps");
        material.SetTexture("_BaseMap", color); material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BumpMap", normal); material.EnableKeyword("_NORMALMAP");
        material.SetFloat("_Metallic", .15f); material.SetFloat("_Smoothness", .3f);
        Save(material, Root + "/Baked/Chassepot.mat");
        Vector3 pivot = Point(Find(source.transform, "BoltAxis").position);
        foreach (var filter in source.GetComponentsInChildren<MeshFilter>())
        {
            bool isBolt = filter.name.Contains("Bolt");
            var obj = new GameObject(isBolt ? "Bolt" : "Body"); obj.transform.SetParent(normalized.transform, false);
            Vector3 origin = isBolt ? pivot : Vector3.zero; obj.transform.localPosition = origin;
            var mesh = UnityEngine.Object.Instantiate(filter.sharedMesh); mesh.name = "Chassepot " + obj.name;
            mesh.vertices = mesh.vertices.Select(p => Point(filter.transform.TransformPoint(p)) - origin).ToArray();
            var normalMatrix = filter.transform.localToWorldMatrix.inverse.transpose;
            mesh.normals = mesh.normals.Select(n => (basis * normalMatrix.MultiplyVector(n)).normalized).ToArray();
            if (mesh.tangents.Length > 0) mesh.tangents = mesh.tangents.Select(t => {
                var v = (basis * filter.transform.TransformVector(new Vector3(t.x, t.y, t.z))).normalized;
                return new Vector4(v.x, v.y, v.z, t.w);
            }).ToArray();
            mesh.RecalculateBounds(); Save(mesh, Root + "/Baked/Chassepot" + obj.name + ".asset");
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(material, mesh.subMeshCount).ToArray();
        }
        foreach (var name in new[] { "Grip", "Muzzle", "Butt", "ForeEnd", "BoltHandle", "BoltAxis" })
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(name == "BoltHandle" ? Find(normalized.transform, "Bolt") : normalized.transform, false);
            marker.localPosition = Point(Find(source.transform, name).position) - (name == "BoltHandle" ? pivot : Vector3.zero);
        }
        PrefabUtility.SaveAsPrefabAsset(normalized, Root + "/Baked/Chassepot.prefab");
        UnityEngine.Object.DestroyImmediate(source); UnityEngine.Object.DestroyImmediate(normalized);
    }
    static void Save(UnityEngine.Object value, string path) { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(value, path); }
    static GameObject Actor(out Transform gun)
    {
        var actor = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Human));
        gun = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Baked/Chassepot.prefab"), actor.transform).transform;
        gun.name = "Chassepot"; return actor;
    }
    static float Smooth(float phase, float from, float to) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, phase));
    static void PlaceGun(Animator animator, Transform gun, bool aimed, bool support = true)
    {
        var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        gun.position = hand.TransformPoint(aimed ? aimOffset : carryOffset);
        gun.rotation = hand.rotation * (aimed ? aimRotation : carryRotation);
        if (aimed)
        {
            Vector3 shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
            Vector3 recoil = Palm(animator, true) - shoulder - aimHandFromShoulder;
            gun.position = shoulder + Vector3.forward * .035f - Vector3.up * .025f - gun.rotation * Find(gun, "Butt").localPosition + recoil;
            FitPalm(animator, gun.position, true);
        }
        if (support) FitPalm(animator, Find(gun, "ForeEnd").position, false);
    }
    static void Reload(Animator animator, Transform gun, float phase, Vector3 boltOrigin)
    {
        // Short game-readable single-shot breech loading, with the left hand supporting the stock.
        // The original authored idle supplies torso/leg motion; contact curves operate only arms and bolt.
        Vector3 support = Palm(animator, false);
        gun.rotation = Quaternion.Euler(-18, 0, 5);
        gun.position = support - gun.rotation * Find(gun, "ForeEnd").localPosition;
        // Finish in the same carried frame used by Idle/Move. Otherwise a
        // separate world-space gun curve separates from the hands on transition.
        var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        float returnToCarry = Smooth(phase, .88f, 1);
        gun.position = Vector3.Lerp(gun.position, rightHand.TransformPoint(carryOffset), returnToCarry);
        gun.rotation = Quaternion.Slerp(gun.rotation, rightHand.rotation * carryRotation, returnToCarry);
        var bolt = Find(gun, "Bolt");
        float lifted = Smooth(phase, .10f, .22f) - Smooth(phase, .84f, .94f);
        float opened = Smooth(phase, .22f, .32f) - Smooth(phase, .70f, .84f);
        bolt.localPosition = boltOrigin + Vector3.back * (.095f * opened);
        bolt.localRotation = Quaternion.AngleAxis(-90 * lifted, Vector3.forward);
        Vector3 handle = Find(gun, "BoltHandle").position;
        Vector3 pouch = animator.GetBoneTransform(HumanBodyBones.Hips).position + new Vector3(.17f, -.03f, .14f);
        Vector3 breech = gun.TransformPoint(boltOrigin + new Vector3(0, .045f, .08f));
        Vector3 goal;
        if (phase < .10f) goal = Vector3.Lerp(gun.position, handle, Smooth(phase, 0, .10f));
        else if (phase < .32f) goal = handle;
        else if (phase < .41f) goal = Vector3.Lerp(handle, pouch, Smooth(phase, .32f, .41f));
        else if (phase < .57f) goal = Vector3.Lerp(pouch, breech, Smooth(phase, .41f, .57f));
        else if (phase < .70f) goal = Vector3.Lerp(breech, handle, Smooth(phase, .60f, .70f));
        else if (phase < .94f) goal = handle;
        else goal = Vector3.Lerp(handle, gun.position, Smooth(phase, .94f, 1));
        FitPalm(animator, goal, true); FitPalm(animator, Find(gun, "ForeEnd").position, false);
    }
    static AnimationClip Bake(string name, string input, bool carry, bool loop, bool reload = false)
    {
        var actor = Actor(out var gun); var animator = actor.GetComponent<Animator>();
        var source = Clip(input); float duration = reload ? 4 : source.length;
        int steps = Mathf.CeilToInt(duration * 30); bool aimed = input.Contains("Rifle_Aim");
        var transforms = actor.GetComponentsInChildren<Transform>(true).Where(t => t != actor.transform).ToArray();
        var curves = transforms.Select(t => Enumerable.Range(0, 7).Select(_ => new AnimationCurve()).ToArray()).ToArray();
        var ground = new Mesh(); var boltOrigin = Find(gun, "Bolt").localPosition;
        using (var graph = new Layered(animator, source, carry || reload))
        for (int frame = 0; frame <= steps; frame++)
        {
            float time = Mathf.Min(frame / 30f, duration); graph.Sample(reload ? time % source.length : time);
            FitGround(actor, animator, ground, name == "Death");
            if (reload) Reload(animator, gun, time / duration, boltOrigin); else PlaceGun(animator, gun, aimed, name != "Death");
            for (int j = 0; j < transforms.Length; j++)
            {
                var p = transforms[j].localPosition; var q = transforms[j].localRotation;
                var values = new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w };
                for (int k = 0; k < 7; k++) curves[j][k].AddKey(time, values[k]);
            }
        }
        var clip = new AnimationClip { name = name, frameRate = 30, wrapMode = loop ? WrapMode.Loop : WrapMode.Once };
        var properties = new[] { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
        for (int j = 0; j < transforms.Length; j++) for (int k = 0; k < 7; k++)
        {
            var curve = curves[j][k]; var keys = curve.keys;
            if (keys.Max(x => x.value) - keys.Min(x => x.value) < .000001f) curve = new AnimationCurve(new Keyframe(0, keys[0].value), new Keyframe(duration, keys[0].value));
            for (int key = 0; key < curve.length; key++) { AnimationUtility.SetKeyLeftTangentMode(curve, key, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, key, AnimationUtility.TangentMode.Linear); }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(transforms[j], actor.transform), typeof(Transform), properties[k]), curve);
        }
        clip.EnsureQuaternionContinuity(); var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop; AnimationUtility.SetAnimationClipSettings(clip, settings);
        Save(clip, Root + "/Baked/" + name + ".anim"); UnityEngine.Object.DestroyImmediate(ground); UnityEngine.Object.DestroyImmediate(actor); return clip;
    }

    public static void Run()
    {
        Directory.CreateDirectory(Root + "/Baked"); AssetDatabase.Refresh();
        foreach (string path in Directory.GetFiles(Root + "/FrenchRifle/Textures", "*.jpeg"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); bool normal = path.Contains("_NM");
            importer.textureShape = TextureImporterShape.Texture2D; importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal; importer.alphaSource = TextureImporterAlphaSource.None; importer.maxTextureSize = 2048; importer.SaveAndReimport();
        }
        PrepareRifle(); var instance = Actor(out var gun); var animator = instance.GetComponent<Animator>();
        using (var graph = new Layered(animator, Clip("HumanM@Rifle_Aim01"), false)) graph.Sample(.5f);
        var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        carryOffset = aimOffset = hand.InverseTransformPoint(Palm(animator, true));
        carryRotation = aimRotation = Quaternion.Inverse(hand.rotation);
        aimHandFromShoulder = Palm(animator, true) - animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
        string muzzlePath = AnimationUtility.CalculateTransformPath(Find(gun, "Muzzle"), instance.transform);
        animator.avatar = null; animator.runtimeAnimatorController = null;
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, Root + "/Baked/FrenchArmed.prefab"); UnityEngine.Object.DestroyImmediate(instance);
        var asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>(); asset.name = "French 1870 rifle candidate"; asset.prefab = prefab; asset.blendSeconds = .18f; asset.muzzlePath = muzzlePath;
        asset.motions = new[] {
            new SkinnedUnitAsset.Motion { state = UnitPoseState.Idle, clip = Bake("ArmedIdle", "HumanM@Idle01", true, true) },
            new SkinnedUnitAsset.Motion { state = UnitPoseState.Move, clip = Bake("ArmedWalk", "HumanM@Walk01_Forward", true, true) },
            new SkinnedUnitAsset.Motion { state = UnitPoseState.PreparingAttack, clip = Bake("Aim", "HumanM@Rifle_Aim01", false, true) },
            new SkinnedUnitAsset.Motion { state = UnitPoseState.Fire, clip = Bake("Fire", "HumanM@Rifle_Aim01_Shoot01", false, false), sampling = SkinnedUnitAsset.Sampling.ActionPhase },
            new SkinnedUnitAsset.Motion { state = UnitPoseState.Reloading, clip = Bake("BreechReload", "HumanM@Idle01", true, false, true), sampling = SkinnedUnitAsset.Sampling.ActionPhase },
            new SkinnedUnitAsset.Motion { state = UnitPoseState.Death, clip = Bake("Death", "HumanM@Death01", false, false), sampling = SkinnedUnitAsset.Sampling.ActionPhase }
        };
        if (!asset.IsUsable(out var reason)) throw new Exception(reason);
        Save(asset, Root + "/Baked/FrenchArmed.asset"); AssetDatabase.SaveAssets();
        Debug.Log("FRENCH142_BAKE_PASS six motions; geometry and original textures preserved");
    }
}
