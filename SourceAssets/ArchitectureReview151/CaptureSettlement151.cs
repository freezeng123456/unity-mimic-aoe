using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    // Run the same scene fixture in cold Editors against the baseline and candidate.
    public sealed class CaptureSettlement151
    {
        GameObject session;
        Camera camera;
        AmbientMode oldAmbientMode;
        Color oldAmbientLight;

        [Serializable]
        sealed class SceneEvidence
        {
            public string map, civilization, opponent;
            public int seed, age, townId, houseId, constructionSteps;
            public Vector2 town, house;
            public Vector3 lightEuler;
            public float lightIntensity, woodPaid;
        }

        [UnityTest]
        public IEnumerator CaptureActualFrenchOpening()
        {
            string output = Environment.GetEnvironmentVariable("FRONTIER_SETTLEMENT151_OUTPUT");
            Assert.That(output, Is.Not.Null.And.Not.Empty);
            Directory.CreateDirectory(output);
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.TypeOf<UniversalRenderPipelineAsset>());
            oldAmbientMode = RenderSettings.ambientMode;
            oldAmbientLight = RenderSettings.ambientLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.57f, .63f, .65f);
            session = new GameObject("151 actual WorldView settlement");
            var cameraObject = new GameObject("Fixed settlement camera");
            cameraObject.transform.SetParent(session.transform, false);
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            camera.GetUniversalAdditionalCameraData().renderShadows = true;
            var sunObject = new GameObject("Ordinary late afternoon sun");
            sunObject.transform.SetParent(session.transform, false);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.55f;
            sun.color = new Color(1f, .96f, .87f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .7f;
            sun.shadowBias = .03f;
            sun.shadowNormalBias = .2f;
            sun.transform.rotation = Quaternion.Euler(50, -35, 0);

            var game = session.AddComponent<GameController>();
            game.enabled = false;
            game.Controls.enabled = false;
            game.PlayerCivilization = "france";
            game.OpponentCivilization = "ottoman";
            game.SelectedMap = MapTopology.Frontier;
            game.MatchSeed = 42;
            game.AgeLimit = 5;
            game.StartMatch();
            var world = game.World;
            Assert.IsNotNull(world, game.Notice);
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            world.Fog.Tick(world.Entities);
            var houseSite = new[]
            {
                new Vector2(29, 34), new Vector2(25, 35), new Vector2(20, 33), new Vector2(19, 24)
            }.First(point => world.CanBuild(0, "house", point) == "");
            var worker = world.Entities.Where(e => e.owner == 0 && e.Worker)
                .OrderBy(e => (e.position - houseSite).sqrMagnitude).First();
            world.Players[0].resources = new Cost(500, 500, 500);
            Assert.That(world.CanBuild(0, "house", houseSite), Is.Empty);
            var order = world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Build, item = "house",
                point = houseSite, actors = new[] { worker.id }
            });
            Assert.IsTrue(order.accepted, order.reason);
            var house = world.Entities.Single(e => e.owner == 0 && e.def.id == "house" && !e.Complete);
            int steps = 0;
            while (house.construction < .65f && steps < 320) { world.Tick(.1f); steps++; }
            Assert.That(house.construction, Is.InRange(.65f, .66f));
            yield return null;
            yield return Capture(world, house.position, 5f, Path.Combine(output, "house-under-construction.png"));
            while (!house.Complete && steps < 320) { world.Tick(.1f); steps++; }
            Assert.IsTrue(house.Complete);
            yield return null;
            yield return Capture(world, house.position, 5f, Path.Combine(output, "house-close.png"));
            yield return Capture(world, town.position, 6.4f, Path.Combine(output, "town-close.png"));
            yield return Capture(world, (town.position + house.position) * .5f, 14f, Path.Combine(output, "settlement-game-zoom.png"));
            Assert.That(house.paidConstruction.wood, Is.EqualTo(100f));
            var evidence = new SceneEvidence
            {
                map = world.MapId, seed = world.Seed, civilization = world.Players[0].civilization,
                opponent = world.Players[1].civilization, age = world.Players[0].age,
                town = town.position, townId = town.id, house = house.position, houseId = house.id,
                constructionSteps = steps, lightEuler = sun.transform.eulerAngles,
                lightIntensity = sun.intensity, woodPaid = house.paidConstruction.wood
            };
            File.WriteAllText(Path.Combine(output, "scene.json"), JsonUtility.ToJson(evidence, true) + "\n");
        }

        IEnumerator Capture(World world, Vector2 point, float zoom, string path)
        {
            const int width = 1280, height = 720;
            var focus = new Vector3(point.x, world.SurfaceHeight(point) + 1f, point.y);
            camera.transform.position = focus + new Vector3(-10, 19, -22);
            camera.transform.LookAt(focus);
            camera.orthographic = true;
            camera.orthographicSize = zoom;
            camera.aspect = (float)width / height;
            var target = new RenderTexture(width, height, 24);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                Assert.IsTrue(RenderPipeline.SupportsRenderRequest(camera, request));
                RenderPipeline.SubmitRenderRequest(camera, request);
                yield return null;
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply(false);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                target.Release();
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(pixels);
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            RenderSettings.ambientMode = oldAmbientMode;
            RenderSettings.ambientLight = oldAmbientLight;
            if (session != null) UnityEngine.Object.Destroy(session);
            yield return null;
        }
    }
}
