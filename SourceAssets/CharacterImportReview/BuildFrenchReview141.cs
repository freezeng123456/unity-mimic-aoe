using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Frontier;

// Isolated late-era French candidate review. Does not change the game catalog.
public static class BuildFrenchReview141
{
    const string Root = "Assets/Review141";
    const string Model = Root + "/French/FrenchCandidate141.fbx";

    public static void Build()
    {
        foreach (string path in Directory.GetFiles(Root + "/French/Textures", "*.jpeg"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool normal = path.Contains("_NM");
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal; importer.alphaSource = TextureImporterAlphaSource.None;
            importer.maxTextureSize = 2048; importer.SaveAndReimport();
        }
        var modelImporter = (ModelImporter)AssetImporter.GetAtPath(Model);
        modelImporter.animationType = ModelImporterAnimationType.Human;
        modelImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        modelImporter.humanDescription = ((ModelImporter)AssetImporter.GetAtPath("Assets/Review135/British/British_A_LOD0_18k.fbx")).humanDescription;
        modelImporter.isReadable = true; modelImporter.importAnimation = false;
        modelImporter.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        modelImporter.SaveAndReimport();
        Directory.CreateDirectory(Root + "/Materials"); AssetDatabase.Refresh();
        foreach (var source in AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Material>())
        {
            // FBX material names have a final slot digit, e.g. Head_10 / Jacket1.
            string original = source.name;
            string part = original.Substring(0, original.Length - 1);
            string textureBase = Root + "/French/Textures/" + part;
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>(textureBase + "_TXTR.jpeg");
            if (color == null) throw new Exception("Missing French source texture: " + original);
            string materialPath = Root + "/Materials/" + original + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, materialPath); }
            material.SetColor("_BaseColor", Color.white); material.SetTexture("_BaseMap", color);
            material.SetFloat("_Metallic", 0); material.SetFloat("_Smoothness", .22f);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(textureBase + "_NM.jpeg");
            if (normal != null) { material.SetTexture("_BumpMap", normal); material.SetFloat("_BumpScale", 1); material.EnableKeyword("_NORMALMAP"); }
            modelImporter.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), original), material);
        }
        modelImporter.SaveAndReimport();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        var animator = prefab.GetComponent<Animator>();
        if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            throw new Exception("French candidate requires a valid humanoid avatar");
        var skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (skins.Length != 13 || skins.Sum(s => s.sharedMesh.triangles.Length / 3) != 20990)
            throw new Exception("French geometry changed during import");
        foreach (var skin in skins)
            foreach (var material in skin.sharedMaterials)
                if (material == null || material.GetTexture("_BaseMap") == null)
                    throw new Exception("A French material is missing its original color map");
        AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/Review135/Animations/" + name)
            .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        var asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>();
        asset.name = "French infantry 1870 candidate"; asset.prefab = prefab; asset.blendSeconds = .25f;
        asset.motions = new[] {
            new SkinnedUnitAsset.Motion { state = UnitPoseState.Idle, clip = Clip("m_idle_breathe_01.max.fbx") },
            new SkinnedUnitAsset.Motion { state = UnitPoseState.Move, clip = Clip("m_walk_neutral.max.fbx") }
        };
        if (!asset.IsUsable(out var reason)) throw new Exception(reason);
        AssetDatabase.DeleteAsset(Root + "/FrenchCandidate.asset"); AssetDatabase.CreateAsset(asset, Root + "/FrenchCandidate.asset");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.42f, .46f, .52f);
        RenderSettings.ambientEquatorColor = new Color(.27f, .29f, .31f);
        RenderSettings.ambientGroundColor = new Color(.15f, .14f, .12f);
        var sun = new GameObject("Daylight").AddComponent<Light>(); sun.type = LightType.Directional;
        sun.intensity = 1.6f; sun.color = new Color(1, .94f, .85f); sun.shadows = LightShadows.Soft;
        sun.shadowBias = .02f; sun.shadowNormalBias = .08f; sun.transform.rotation = Quaternion.Euler(45, 145, 0);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.localScale = Vector3.one * 8;
        floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Review135/Materials/Floor.mat");
        var camera = new GameObject("Review camera").AddComponent<Camera>(); camera.tag = "MainCamera";
        camera.orthographic = true; camera.orthographicSize = 1.6f; camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.11f, .13f, .14f);
        camera.transform.position = new Vector3(0, 1.75f, 7); camera.transform.LookAt(new Vector3(0, 1, 0));
        var review = new GameObject("French original material and skin review").AddComponent<FrenchCharacterReview141>();
        review.asset = asset; review.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/NotoSans-Regular.ttf");
        string scenePath = Root + "/FrenchReview.unity"; EditorSceneManager.SaveScene(scene, scenePath); AssetDatabase.SaveAssets();
        string app = Environment.GetEnvironmentVariable("FRONTIER_FRENCH_APP");
        if (string.IsNullOrEmpty(app)) throw new Exception("FRONTIER_FRENCH_APP is required");
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { scenePath }, locationPathName = app,
            target = BuildTarget.StandaloneOSX, options = BuildOptions.Development });
        if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("French review build failed");
        Debug.Log("FRENCH141_REVIEW_BUILD_OK triangles=20990 skins=13 human=true");
    }
}
