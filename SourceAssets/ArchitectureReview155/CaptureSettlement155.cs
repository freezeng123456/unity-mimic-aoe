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
    public sealed class CaptureSettlement155
    {
        GameObject session;
        Camera camera;
        AmbientMode oldAmbientMode;
        Color oldAmbientLight;

        [Serializable]
        sealed class SceneEvidence
        {
            public string map, civilization, opponent;
            public int seed, age, townId, mosqueId, barracksId, houseId, simulationSteps, janissaryId, newSettlerId;
            public Vector2 town, mosque, barracks, house;
            public Vector3 lightEuler;
            public float lightIntensity, mosqueWood, houseWood, barracksWood, mosqueStage, milletWood, recruitSecondsBefore, recruitSecondsAfter;
        }

        [UnityTest]
        public IEnumerator CaptureOttomanOpening()
        {
            string output = Environment.GetEnvironmentVariable("FRONTIER_SETTLEMENT155_OUTPUT");
            Assert.That(output, Is.Not.Null.And.Not.Empty);
            Directory.CreateDirectory(output);
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.TypeOf<UniversalRenderPipelineAsset>());
            oldAmbientMode = RenderSettings.ambientMode;
            oldAmbientLight = RenderSettings.ambientLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.57f, .63f, .65f);
            session = new GameObject("155 actual WorldView settlement");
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
            game.PlayerCivilization = "ottoman";
            game.OpponentCivilization = "france";
            game.SelectedMap = MapTopology.Frontier;
            game.MatchSeed = 42;
            game.AgeLimit = 5;
            game.StartMatch();
            var world = game.World;
            Assert.IsNotNull(world, game.Notice);
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var player = world.Players[0];
            player.resources = new Cost(2700, 1600, 1000);
            int steps = 0;
            var mosque = Build("mosque", town.position + new Vector2(5, 4));
            var house = Build("house", town.position + new Vector2(-6, 4));
            TickUntil(() => mosque.construction >= .62f);
            float mosqueStage = mosque.construction;
            Assert.Less(mosqueStage, .78f);
            yield return null;
            yield return Capture(world, mosque.position, 4.8f, Path.Combine(output, "mosque-construction.png"));
            TickUntil(() => mosque.Complete && house.Complete);

            float beforeMillet = player.resources.wood;
            float recruitSecondsBefore = world.AutoRecruitSeconds(0);
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Research, actors = new[] { mosque.id }, item = "mosque_millet"
            }));
            float milletWood = beforeMillet - player.resources.wood;
            Assert.AreEqual(75f, milletWood);
            TickUntil(() => player.technologies.Contains("mosque_millet"));
            float recruitSecondsAfter = world.AutoRecruitSeconds(0);
            Assert.Less(recruitSecondsAfter, recruitSecondsBefore);
            int eventsBefore = world.Events.Count;
            TickUntil(() => world.Events.Skip(eventsBefore).Any(e => e.kind == "AutomaticWorkerProduced" && e.player == 0));
            int newSettlerId = world.Events.Skip(eventsBefore).First(e => e.kind == "AutomaticWorkerProduced" && e.player == 0).target;

            var choice = world.Rules.ageChoices.First(a => a.civilization == "ottoman" && a.age == 2 && a.count == 0);
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.AdvanceAge, actors = new[] { town.id }, choice = choice.id
            }));
            TickUntil(() => player.age == 2);
            var barracks = Build("barracks", town.position + new Vector2(-1, -6));
            TickUntil(() => barracks.Complete);
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Train, actors = new[] { barracks.id }, item = "janissary", count = 1
            }));
            TickUntil(() => world.Entities.Any(e => e.owner == 0 && e.def.id == "janissary"));
            var janissary = world.Entities.Single(e => e.owner == 0 && e.def.id == "janissary");
            yield return new WaitForSecondsRealtime(.42f);
            if (Environment.GetEnvironmentVariable("FRONTIER_REQUIRE_OTTOMAN_STREETS") == "1")
            {
                var streets = game.View.transform.Find("Authored Frontier Terrain/Ottoman settlement streets");
                Assert.IsNotNull(streets, "Completed buildings should have an Ottoman street layer");
                Assert.IsTrue(streets.gameObject.activeInHierarchy);
                Assert.Greater(streets.GetComponent<MeshFilter>().sharedMesh.vertexCount, 0);
                Assert.IsEmpty(streets.GetComponentsInChildren<Collider>());
                Assert.IsNull(game.View.transform.Find("Authored Frontier Terrain/French settlement streets"),
                    "The unobserved French opening should have no street layer");
#if UNITY_EDITOR
                using var meshData = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(streets.GetComponent<MeshFilter>().sharedMesh);
                using var points = new Unity.Collections.NativeArray<Vector3>(meshData[0].vertexCount, Unity.Collections.Allocator.Temp);
                using var colors = new Unity.Collections.NativeArray<Color32>(points.Length, Unity.Collections.Allocator.Temp);
                meshData[0].GetVertices(points);
                meshData[0].GetColors(colors);
                foreach (var building in new[] { town, mosque, house, barracks })
                {
                    var door = building.position - Vector2.up * (building.def.depth * .46f + 1.14f);
                    Assert.IsTrue(Enumerable.Range(0, points.Length).Any(i => colors[i].a > 24 &&
                        Vector2.Distance(new Vector2(points[i].x, points[i].z), door) < .85f),
                        "Road should meet the entrance of " + building.def.id);
                }
#endif
            }
            yield return Capture(world, mosque.position, 4.8f, Path.Combine(output, "mosque.png"));
            yield return Capture(world, house.position, 4.8f, Path.Combine(output, "house.png"));
            yield return Capture(world, town.position, 5.7f, Path.Combine(output, "town.png"));
            yield return Capture(world, barracks.position, 4.8f, Path.Combine(output, "barracks.png"));
            yield return Capture(world, town.position + new Vector2(0, 1.5f), 11.5f, Path.Combine(output, "settlement.png"));

            var evidence = new SceneEvidence
            {
                map = world.MapId, seed = world.Seed, civilization = player.civilization,
                opponent = world.Players[1].civilization, age = player.age, town = town.position, townId = town.id,
                mosque = mosque.position, mosqueId = mosque.id, barracks = barracks.position, barracksId = barracks.id,
                house = house.position, houseId = house.id, simulationSteps = steps,
                lightEuler = sun.transform.eulerAngles, lightIntensity = sun.intensity,
                mosqueWood = mosque.paidConstruction.wood, houseWood = house.paidConstruction.wood,
                barracksWood = barracks.paidConstruction.wood, mosqueStage = mosqueStage, milletWood = milletWood,
                recruitSecondsBefore = recruitSecondsBefore, recruitSecondsAfter = recruitSecondsAfter,
                janissaryId = janissary.id, newSettlerId = newSettlerId
            };

            void TickUntil(Func<bool> done)
            {
                for (int limit = steps + 2200; !done() && steps < limit; steps++) world.Tick(.1f);
                Assert.IsTrue(done(), "Timed out waiting for a match action");
            }

            EntityState Build(string id, Vector2 near)
            {
                world.Fog.Tick(world.Entities);
                var offsets = from x in Enumerable.Range(-4, 9)
                              from z in Enumerable.Range(-4, 9)
                              orderby x * x + z * z, x, z
                              select new Vector2(x, z);
                var site = offsets.Select(offset => near + offset)
                    .First(point => world.CanBuild(0, id, point) == "");
                var worker = world.Entities.Where(e => e.owner == 0 && e.Worker && !e.orders.Any(order => order.kind == OrderKind.Build))
                    .OrderBy(e => (e.position - site).sqrMagnitude).First();
                Accept(world.Issue(new GameCommand
                {
                    player = 0, kind = CommandKind.Build, item = id, point = site, actors = new[] { worker.id }
                }));
                return world.Entities.Single(e => e.owner == 0 && e.def.id == id);
            }

            void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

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
