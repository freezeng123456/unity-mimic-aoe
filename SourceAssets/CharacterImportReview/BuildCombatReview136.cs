using System;
using Frontier;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildCombatReview136
{
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>("Assets/Review136/Baked/BritishArmed.asset");
        if (asset == null || !asset.IsUsable(out var reason)) throw new Exception("Combat review asset is missing or invalid");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.42f, .46f, .52f);
        RenderSettings.ambientEquatorColor = new Color(.27f, .29f, .31f);
        RenderSettings.ambientGroundColor = new Color(.15f, .14f, .12f);
        var sun = new GameObject("Daylight").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.6f; sun.color = new Color(1, .94f, .85f);
        sun.shadows = LightShadows.Soft; sun.shadowBias = .02f; sun.shadowNormalBias = .08f;
        sun.transform.rotation = Quaternion.Euler(45, 145, 0);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Review floor"; floor.transform.localScale = Vector3.one * 8;
        floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Review135/Materials/Floor.mat");
        var camera = new GameObject("Review camera").AddComponent<Camera>();
        camera.tag = "MainCamera"; camera.orthographic = true; camera.orthographicSize = 1.6f;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.11f, .13f, .14f);
        camera.transform.position = new Vector3(3.8f, 2.2f, 6);
        camera.transform.LookAt(new Vector3(0, 1, 0));
        var review = new GameObject("Authored combat review").AddComponent<BritishCombatReview136>();
        review.asset = asset;
        review.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/NotoSans-Regular.ttf");
        const string scenePath = "Assets/Review136/CombatReview.unity";
        EditorSceneManager.SaveScene(scene, scenePath); AssetDatabase.SaveAssets();
        string app = Environment.GetEnvironmentVariable("FRONTIER_COMBAT_APP");
        if (string.IsNullOrEmpty(app)) throw new Exception("FRONTIER_COMBAT_APP must name a new review app path");
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { scenePath }, locationPathName = app,
            target = BuildTarget.StandaloneOSX, options = BuildOptions.Development });
        if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new Exception("Combat review build failed: " + result.summary.result);
        Debug.Log("COMBAT_REVIEW136_BUILD_OK");
    }
}
