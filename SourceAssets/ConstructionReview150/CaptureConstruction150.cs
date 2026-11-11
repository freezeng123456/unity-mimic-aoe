using System;
using System.IO;
using Frontier;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Captures the live paid foundation at five actual progress milestones.
public sealed partial class NativeCoureurWork150
{
    private static readonly float[] HouseMilestones = { .10f, .30f, .65f, .85f, 1f };
    private static readonly string[] PhaseNames = { "foundation", "timber", "masonry", "roof", "complete" };
    private int constructionCaptures;

    [Serializable]
    private sealed class ConstructionSample
    {
        public int frame, entity, stage;
        public float progress, time;
        public bool walls, roof, details;
        public string image;
    }

    private void CaptureConstructionMilestone()
    {
        if (constructionCaptures == HouseMilestones.Length) return;
        var house = game.World.Get(builtHouse);
        if (house == null || house.construction < HouseMilestones[constructionCaptures]) return;
        var visual = game.View.transform.Find("Simulation Entity Views/Entity " + house.id);
        var model = visual == null ? null : visual.GetComponentInChildren<ArchitectureModel>();
        Require(model != null && model.Civilization == "france", "Live French house model missing");
        int stage = model.ConstructionStage(house.construction);
        Require(stage == constructionCaptures, "Expected live house construction stage " + constructionCaptures);

        var cameraObject = new GameObject("Fixed construction evidence camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.CopyFrom(game.GameCamera);
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = 4.7f;
        camera.aspect = 16f / 9f;
        camera.GetUniversalAdditionalCameraData().renderShadows = true;
        Vector3 center = visual.position + new Vector3(0, 1.1f, -.55f);
        camera.transform.position = center + new Vector3(-7, 10, -13);
        camera.transform.LookAt(center);
        var texture = new RenderTexture(960, 540, 24);
        var pixels = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        string filename = "construction-" + stage + "-" + PhaseNames[stage] + ".png";
        try
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = texture };
            Require(RenderPipeline.SupportsRenderRequest(camera, request), "URP construction capture unavailable");
            // Warm the extra camera once before reading pixels.
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = texture;
            pixels.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            pixels.Apply(false);
            File.WriteAllBytes(Path.Combine(output, filename), pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            texture.Release();
            Destroy(texture);
            Destroy(pixels);
            Destroy(cameraObject);
        }
        var sample = new ConstructionSample
        {
            frame = frame, entity = house.id, stage = stage, time = game.World.Time,
            progress = house.construction, image = filename,
            walls = model.Walls.gameObject.activeSelf, roof = model.Roofs.gameObject.activeSelf,
            details = model.Details.gameObject.activeSelf
        };
        File.AppendAllText(Path.Combine(output, "construction.jsonl"), JsonUtility.ToJson(sample) + "\n");
        constructionCaptures++;
    }
}
