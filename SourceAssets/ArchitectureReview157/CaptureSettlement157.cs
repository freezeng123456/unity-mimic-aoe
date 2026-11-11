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
    public sealed class CaptureSettlement157
    {
        GameObject session;
        Camera camera;
        AmbientMode oldAmbientMode;
        Color oldAmbientLight;

        [Serializable]
        sealed class SceneEvidence
        {
            public string map, civilization, opponent;
            public int seed, age, townId, manorId, marketId, simulationSteps, newSettlerId;
            public Vector2 town, manor, market, newSettler;
            public Vector3 lightEuler;
            public float lightIntensity, manorWood, marketWood, purchaseWood, purchaseCoin;
            public float[] manorStages;
        }

        [UnityTest]
        public IEnumerator CaptureBritishOpening()
        {
            string output = Environment.GetEnvironmentVariable("FRONTIER_SETTLEMENT157_OUTPUT");
            Assert.That(output, Is.Not.Null.And.Not.Empty);
            Directory.CreateDirectory(output);
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.TypeOf<UniversalRenderPipelineAsset>());
            oldAmbientMode = RenderSettings.ambientMode;
            oldAmbientLight = RenderSettings.ambientLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.57f, .63f, .65f);
            session = new GameObject("157 actual WorldView settlement");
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
            game.PlayerCivilization = "coast";
            game.OpponentCivilization = "river";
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
            var manor = Build("house", town.position + new Vector2(-6, 1));
            bool candidate = Environment.GetEnvironmentVariable("FRONTIER_BRITISH157_VERIFY") == "1";
            var stages = new[] { .07f, .26f, .61f, .85f, 1f };
            var progress = new float[stages.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                TickUntil(() => manor.construction >= stages[i]);
                progress[i] = manor.construction;
                yield return null;
                if (candidate)
                {
                    var model = Model(manor);
                    var frame = model.Scaffold.Find("Raised timber frame");
                    var shell = model.Scaffold.Find("Open masonry and roof trusses");
                    var ladder = model.Scaffold.Find("Roof finishing scaffold and ladder");
                    Assert.IsNotNull(frame);
                    Assert.IsNotNull(shell);
                    Assert.IsNotNull(ladder);
                    Assert.AreEqual(i == 1 || i == 2, frame.gameObject.activeInHierarchy);
                    Assert.AreEqual(i == 2, shell.gameObject.activeInHierarchy);
                    Assert.AreEqual(i == 3, ladder.gameObject.activeInHierarchy);
                    Assert.AreEqual(i >= 3, model.Roofs.gameObject.activeInHierarchy);
                    Assert.AreEqual(i == 4, model.Details.gameObject.activeInHierarchy);
                }
                if (i < 4)
                    yield return Capture(world, manor.position, 3.15f, Path.Combine(output, "manor-stage-" + i + ".png"));
            }
            TickUntil(() => world.Events.Any(e => e.kind == "ManorWorkerProduced" && e.entity == manor.id));
            var birth = world.Events.Single(e => e.kind == "ManorWorkerProduced" && e.entity == manor.id);
            var settler = world.Get(birth.target);
            Assert.IsTrue(settler.Alive && settler.Worker && settler.owner == 0);
            var market = Build("market", town.position + new Vector2(6, -1));
            TickUntil(() => market.Complete);
            Cost before = player.resources;
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Market, actors = new[] { market.id }, item = "wood", index = 1, count = 1
            }));
            Assert.AreEqual(100, player.resources.wood - before.wood);
            Assert.Greater(before.coin - player.resources.coin, 0);
            Assert.AreEqual(135, manor.paidConstruction.wood);
            Assert.AreEqual(100, market.paidConstruction.wood);

            yield return new WaitForSecondsRealtime(.46f);
            if (candidate)
            {
                Assert.IsNotNull(Model(manor).Roofs.Find("Manor cross-wing and peg-tile roof"));
                Assert.IsNotNull(Model(town).Roofs.Find("Civic bell turret"));
                Assert.IsNotNull(Model(market).Roofs.Find("Octagonal market roof"));
                var street = game.View.transform.Find("Authored Frontier Terrain/British settlement streets");
                Assert.IsNotNull(street);
                Assert.IsEmpty(street.GetComponentsInChildren<Collider>());
#if UNITY_EDITOR
                using var mesh = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(street.GetComponent<MeshFilter>().sharedMesh);
                using var vertices = new Unity.Collections.NativeArray<Vector3>(mesh[0].vertexCount, Unity.Collections.Allocator.Temp);
                using var colors = new Unity.Collections.NativeArray<Color32>(vertices.Length, Unity.Collections.Allocator.Temp);
                mesh[0].GetVertices(vertices);
                mesh[0].GetColors(colors);
                foreach (var building in new[] { town, manor, market })
                {
                    var door = building.position - Vector2.up * (building.def.depth * .46f + 1.14f);
                    Assert.IsTrue(Enumerable.Range(0, vertices.Length).Any(i => colors[i].a > 24 &&
                        Vector2.Distance(new Vector2(vertices[i].x, vertices[i].z), door) < .85f), building.def.id);
                }
#endif
            }

            yield return Capture(world, manor.position, 3.15f, Path.Combine(output, "manor.png"));
            yield return Capture(world, town.position, 4.45f, Path.Combine(output, "town.png"));
            yield return Capture(world, market.position, 3.35f, Path.Combine(output, "market.png"));
            yield return Capture(world, town.position, 8.5f, Path.Combine(output, "settlement.png"));

            var evidence = new SceneEvidence
            {
                map = world.MapId, seed = world.Seed, civilization = player.civilization,
                opponent = world.Players[1].civilization, age = player.age, town = town.position, townId = town.id,
                manor = manor.position, manorId = manor.id, market = market.position, marketId = market.id,
                simulationSteps = steps, newSettlerId = settler.id, newSettler = settler.position,
                manorWood = manor.paidConstruction.wood, marketWood = market.paidConstruction.wood,
                purchaseWood = player.resources.wood - before.wood, purchaseCoin = before.coin - player.resources.coin,
                manorStages = progress, lightEuler = sun.transform.eulerAngles, lightIntensity = sun.intensity
            };

            ArchitectureModel Model(EntityState building)
            {
                var view = game.View.transform.Find("Simulation Entity Views/Entity " + building.id);
                Assert.IsNotNull(view, building.def.id);
                var model = view.GetComponentInChildren<ArchitectureModel>();
                Assert.IsNotNull(model, building.def.id);
                return model;
            }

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
