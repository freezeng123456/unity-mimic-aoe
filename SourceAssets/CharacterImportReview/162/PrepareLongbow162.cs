#if UNITY_EDITOR
using System;
using System.Linq;
using Frontier;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PrepareLongbow162
{
    const string Root = "Assets/LocalArt/British/Review162";

    public static void Run() => PrepareOttomanWorker156.PrepareBritishLongbow(Equip);

    static void Equip(GameObject instance, SkinnedUnitAsset asset)
    {
        var root = instance.transform;
        foreach (var tool in asset.equipment)
            Object.DestroyImmediate(root.Find(tool.path).gameObject);
        asset.equipment = Array.Empty<SkinnedUnitAsset.EquipmentBinding>();
        asset.motions = asset.motions.Where(m => m.state is UnitPoseState.Idle or UnitPoseState.Move or UnitPoseState.Death)
            .Concat(new[] { Motion(root, "Draw", UnitPoseState.PreparingAttack),
                Motion(root, "Release", UnitPoseState.Fire), Motion(root, "Nock", UnitPoseState.Reloading) }).ToArray();
        asset.blendSeconds = .09f;
        if (asset.motions.Length != 6) throw new InvalidOperationException("The archer needs six motions");

        var bones = root.GetComponentsInChildren<Transform>(true).ToLookup(t => t.name);
        var visual = instance.AddComponent<LongbowVisual>();
        visual.grip = HandAnchor(bones["hand_l"].Single(), bones["middle_01_l"].Single(), "Bow grip");
        visual.drawHand = HandAnchor(bones["hand_r"].Single(), bones["index_01_r"].Single(), "Draw fingers");
        visual.stave = Child(root, "Longbow stave", Vector3.zero);

        Material wood = MaterialAsset("BowWood", new Color(.39f, .23f, .103f), .25f);
        Material linen = MaterialAsset("BowLinen", new Color(.76f, .70f, .54f), .12f);
        var bowMesh = Stave();
        visual.limbs = visual.stave.gameObject.AddComponent<SkinnedMeshRenderer>();
        visual.limbs.sharedMesh = bowMesh;
        visual.limbs.sharedMaterial = wood;
        visual.limbs.localBounds = new Bounds(Vector3.zero, new Vector3(.35f, 1.8f, .55f));
        visual.limbs.updateWhenOffscreen = true;

        var bowstring = Child(visual.stave, "Bowstring", Vector3.zero).gameObject.AddComponent<LineRenderer>();
        bowstring.positionCount = 3;
        bowstring.useWorldSpace = false;
        bowstring.widthMultiplier = .010f;
        bowstring.sharedMaterial = linen;
        bowstring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        visual.stringLine = bowstring;
        visual.launch = Child(visual.stave, "Arrow launch", new Vector3(.026f, .053f, .15f));
        asset.muzzlePath = AnimationUtility.CalculateTransformPath(visual.launch, root);
        var shaft = Child(root, "Nocked arrow", Vector3.zero);
        Mesh arrow = Tube("Arrow", 4, 6, t => new Vector3(0, 0, t), t => t < .9f ? .008f : .015f,
            Quaternion.Euler(90, 0, 0));
        shaft.gameObject.AddComponent<MeshFilter>().sharedMesh = arrow;
        shaft.gameObject.AddComponent<MeshRenderer>().sharedMaterial = linen;
        visual.shaft = shaft;
        shaft.gameObject.SetActive(false);

        var hip = bones["pelvis"].Single();
        var quiver = Child(hip, "Belt quiver",
            hip.InverseTransformPoint(root.TransformPoint(new Vector3(.24f, .84f, -.15f))));
        quiver.rotation = root.rotation * Quaternion.Euler(-21, 0, -11);
        Mesh caseMesh = Tube("Quiver case", 8, 14, t => new Vector3(0, t * .49f, 0),
            t => Mathf.Lerp(.055f, .079f, t), Quaternion.identity);
        quiver.gameObject.AddComponent<MeshFilter>().sharedMesh = caseMesh;
        quiver.gameObject.AddComponent<MeshRenderer>().sharedMaterial = wood;
        for (int i = 0; i < 4; i++)
        {
            float angle = i * Mathf.PI / 2;
            var stored = Child(quiver, "Stored arrow " + (i + 1),
                new Vector3(Mathf.Cos(angle) * .040f, 0, Mathf.Sin(angle) * .040f));
            stored.localRotation = Quaternion.Euler(-90, 0, 0);
            stored.localScale = new Vector3(.6f, .6f, .59f + .021f * i);
            stored.gameObject.AddComponent<MeshFilter>().sharedMesh = arrow;
            stored.gameObject.AddComponent<MeshRenderer>().sharedMaterial = linen;
        }
    }

    static SkinnedUnitAsset.Motion Motion(Transform prefabRoot, string name, UnitPoseState state)
    {
        string path = Root + "/Motion/" + name + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.importAnimation = true;
        importer.SaveAndReimport();
        var imported = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Single(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
        var clip = new AnimationClip { name = "Longbow" + name + "162", frameRate = imported.frameRate };
        // Unity strips the lone armature root on a motion-only FBX. Reapply the
        // prefab's armature prefix so its object rotation never rotates the actor.
        var tracks = AnimationUtility.GetCurveBindings(imported).Where(b => b.type == typeof(Transform)).ToArray();
        if (tracks.Length < 400 || !tracks.Any(b => b.path.EndsWith("/hand_l", StringComparison.Ordinal)))
            throw new InvalidOperationException("Missing skeleton tracks for " + name);
        foreach (var source in tracks)
        {
            string targetPath = string.IsNullOrEmpty(source.path) ? "root" : "root/" + source.path;
            if (prefabRoot.Find(targetPath) == null)
                throw new InvalidOperationException("Unbound bow animation track: " + targetPath);
            var destination = EditorCurveBinding.FloatCurve(targetPath, typeof(Transform), source.propertyName);
            AnimationUtility.SetEditorCurve(clip, destination, AnimationUtility.GetEditorCurve(imported, source));
        }
        clip.EnsureQuaternionContinuity();
        string clipPath = Root + "/" + clip.name + ".anim";
        var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (saved == null) AssetDatabase.CreateAsset(clip, clipPath);
        else
        {
            EditorUtility.CopySerialized(clip, saved);
            Object.DestroyImmediate(clip);
            EditorUtility.SetDirty(saved);
            clip = saved;
        }
        return new SkinnedUnitAsset.Motion
        {
            state = state, variant = SkinnedUnitAsset.Variant.Ranged,
            clip = clip, sampling = SkinnedUnitAsset.Sampling.ActionPhase
        };
    }

    static Transform HandAnchor(Transform wrist, Transform knuckle, string name) =>
        Child(wrist, name, wrist.InverseTransformPoint(Vector3.Lerp(wrist.position, knuckle.position, .64f)));

    static Transform Child(Transform parent, string name, Vector3 position)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }

    static Material MaterialAsset(string name, Color color, float smoothness)
    {
        string path = Root + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        BaseShaderGUI.SetMaterialKeywords(material, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static Mesh Stave()
    {
        const int rings = 41, sides = 10;
        float Radius(float t) => Mathf.Lerp(.027f, .007f, Mathf.Pow(Mathf.Abs(t * 2 - 1), 1.15f));
        Vector3 Axis(float t, bool drawn)
        {
            float bend = Mathf.Pow(Mathf.Abs(t * 2 - 1), 1.65f);
            return new Vector3(0, (t * 2 - 1) * (LongbowVisual.TipHeight - (drawn ? .035f : 0)),
                bend * (drawn ? LongbowVisual.DrawnTip : LongbowVisual.RelaxedTip));
        }
        var mesh = Tube("Tapered longbow", rings, sides, t => Axis(t, false), Radius,
            Quaternion.identity, save: false);
        var delta = new Vector3[mesh.vertexCount];
        for (int i = 0; i < rings; i++)
        {
            float t = i / (float)(rings - 1);
            for (int j = 0; j < sides; j++) delta[i * sides + j] = Axis(t, true) - Axis(t, false);
        }
        mesh.AddBlendShapeFrame("Draw", 100, delta, null, null);
        return SaveMesh(mesh);
    }

    static Mesh Tube(string name, int rings, int sides, Func<float, Vector3> center,
        Func<float, float> radius, Quaternion section, bool save = true)
    {
        var mesh = new Mesh { name = name };
        var vertices = new Vector3[rings * sides];
        var triangles = new int[(rings - 1) * sides * 6];
        for (int i = 0; i < rings; i++)
        {
            float t = i / (float)(rings - 1);
            for (int j = 0; j < sides; j++)
            {
                float a = j * Mathf.PI * 2 / sides;
                vertices[i * sides + j] = center(t) + radius(t) *
                    (section * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
                if (i == rings - 1) continue;
                int v = i * sides + j, next = i * sides + (j + 1) % sides, k = v * 6;
                triangles[k] = v; triangles[k + 1] = v + sides; triangles[k + 2] = next;
                triangles[k + 3] = next; triangles[k + 4] = v + sides; triangles[k + 5] = next + sides;
            }
        }
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return save ? SaveMesh(mesh) : mesh;
    }

    static Mesh SaveMesh(Mesh mesh)
    {
        string path = Root + "/" + mesh.name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }
}
#endif
