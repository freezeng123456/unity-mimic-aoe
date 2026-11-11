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
    public sealed class CaptureSettlement158
    {
        GameObject session;
        Camera camera;
        AmbientMode oldAmbientMode;
        Color oldAmbientLight;

        [Serializable]
        sealed class SceneEvidence
        {
            public string map, civilization, opponent;
            public int seed, age, townId, bankId, houseId, marketId, trainedWorkerId, simulationSteps, bankLimit;
            public Vector2 town, bank, house, market;
            public Vector3 lightEuler;
            public float lightIntensity, bankFood, bankWood, houseWood, marketWood, bankIncome, rate, settlerCoin;
            public float[] bankStages;
        }

        [UnityTest]
        public IEnumerator CaptureDutchOpening()
        {
            string output = Environment.GetEnvironmentVariable("FRONTIER_SETTLEMENT158_OUTPUT");
            Assert.That(output, Is.Not.Null.And.Not.Empty);
            Directory.CreateDirectory(output);
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.TypeOf<UniversalRenderPipelineAsset>());
            oldAmbientMode = RenderSettings.ambientMode;
            oldAmbientLight = RenderSettings.ambientLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.57f, .63f, .65f);
            session = new GameObject("158 actual WorldView settlement");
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
            game.PlayerCivilization = "river";
            game.OpponentCivilization = "coast";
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
            var house = Build("house", town.position + new Vector2(-6, 1));
            var market = Build("market", town.position + new Vector2(6, -1));
            TickUntil(() => house.Complete && market.Complete);
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.AdvanceAge, actors = new[] { town.id }, choice = "river_banking_2"
            }));
            TickUntil(() => player.age == 2);
            var bank = Build("bank", town.position + new Vector2(-1, -6));
            bool candidate = Environment.GetEnvironmentVariable("FRONTIER_DUTCH158_VERIFY") == "1";
            var stages = new[] { .07f, .26f, .61f, .85f, 1f };
            var progress = new float[stages.Length];
            var hudEvidence = new System.Collections.Generic.List<string>();
            for (int i = 0; i < stages.Length; i++)
            {
                TickUntil(() => bank.construction >= stages[i]);
                progress[i] = bank.construction;
                yield return null;
                if (candidate)
                {
                    var model = Model(bank);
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
                    if (i == 1)
                        yield return CheckBankPanel($"Construction {bank.construction:P0}");
                    if (i == 4)
                        yield return CheckBankPanel($"Coin +{world.CountingHouseRate(0):0.##}/s");
                }
                if (i < 4)
                    yield return Capture(world, bank.position, 3.05f, Path.Combine(output, "bank-stage-" + i + ".png"), bankView: true);
            }

            Assert.AreEqual(350, bank.paidConstruction.food);
            Assert.AreEqual(350, bank.paidConstruction.wood);
            // Isolate a bank-funded settler. Opening workers have never received a gather order.
            player.resources.coin = 0;
            TickUntil(() => player.resources.coin >= 100);
            float bankIncome = player.resources.coin;
            Assert.IsTrue(world.Events.Any(e => e.kind == "BankIncome" && e.entity == bank.id));
            Assert.IsFalse(world.Events.Any(e => e.player == 0 && e.kind == "Gather" && e.message == "Coin"));
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Train, actors = new[] { town.id }, item = "villager", count = 1
            }));
            float settlerCoin = bankIncome - player.resources.coin;
            Assert.AreEqual(100, settlerCoin);
            TickUntil(() => world.Events.Any(e => e.kind == "UnitTrained" && e.entity == town.id));
            var trained = world.Events.Single(e => e.kind == "UnitTrained" && e.entity == town.id);
            Assert.IsTrue(world.Get(trained.target).Worker);

            yield return new WaitForSecondsRealtime(.46f);
            if (candidate)
            {
                Assert.IsNotNull(Model(bank).Roofs.Find("Counting house bell gables"));
                Assert.IsNotNull(Model(house).Roofs.Find("Brick stair gables"));
                Assert.IsNotNull(Model(town).Roofs.Find("Town hall cupola"));
                Assert.IsNotNull(Model(market).Details.Find("Market scales and benches"));
                var street = game.View.transform.Find("Authored Frontier Terrain/Dutch settlement streets");
                Assert.IsNotNull(street);
                Assert.IsEmpty(street.GetComponentsInChildren<Collider>());
                Assert.AreEqual("Dutch brick paving", street.GetComponent<Renderer>().sharedMaterial.name);
#if UNITY_EDITOR
                using var mesh = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(street.GetComponent<MeshFilter>().sharedMesh);
                using var vertices = new Unity.Collections.NativeArray<Vector3>(mesh[0].vertexCount, Unity.Collections.Allocator.Temp);
                using var colors = new Unity.Collections.NativeArray<Color32>(vertices.Length, Unity.Collections.Allocator.Temp);
                mesh[0].GetVertices(vertices);
                mesh[0].GetColors(colors);
                foreach (var building in new[] { town, bank, house, market })
                {
                    var door = building.position - Vector2.up * (building.def.depth * .46f + 1.14f);
                    Assert.IsTrue(Enumerable.Range(0, vertices.Length).Any(i => colors[i].a > 24 &&
                        Vector2.Distance(new Vector2(vertices[i].x, vertices[i].z), door) < .85f), building.def.id);
                }
#endif
            }

            yield return Capture(world, bank.position, 3.05f, Path.Combine(output, "bank.png"), bankView: true);
            yield return Capture(world, house.position, 3.10f, Path.Combine(output, "house.png"));
            yield return Capture(world, town.position, 4.45f, Path.Combine(output, "town.png"));
            yield return Capture(world, market.position, 3.35f, Path.Combine(output, "market.png"));
            yield return Capture(world, town.position - Vector2.up * 2, 9.75f, Path.Combine(output, "settlement.png"));

            var evidence = new SceneEvidence
            {
                map = world.MapId, seed = world.Seed, civilization = player.civilization,
                opponent = world.Players[1].civilization, age = player.age, town = town.position, townId = town.id,
                bank = bank.position, bankId = bank.id, house = house.position, houseId = house.id,
                market = market.position, marketId = market.id, simulationSteps = steps, trainedWorkerId = trained.target,
                bankFood = bank.paidConstruction.food, bankWood = bank.paidConstruction.wood,
                houseWood = house.paidConstruction.wood, marketWood = market.paidConstruction.wood,
                rate = world.CountingHouseRate(0), bankLimit = world.CountingHouseLimit(0),
                bankIncome = bankIncome, settlerCoin = settlerCoin,
                bankStages = progress, lightEuler = sun.transform.eulerAngles, lightIntensity = sun.intensity
            };

            IEnumerator CheckBankPanel(string firstLine)
            {
                string expected = firstLine + $"\nBanks 1 / {world.CountingHouseLimit(0)}";
                game.Controls.Selected.Clear();
                game.Controls.Selected.Add(bank.id);
                UnityEngine.UI.Text label = null;
                for (int frame = 0; frame < 20 && label == null; frame++)
                {
                    yield return null;
                    label = game.Hud.GetComponentsInChildren<UnityEngine.UI.Text>()
                        .FirstOrDefault(item => item.text == expected && item.transform.parent.name == "Selected object");
                }
                Assert.IsNotNull(label, expected);
                hudEvidence.Add(label.text);
                game.Controls.Selected.Clear();
                yield return null;
            }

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

            if (candidate) File.WriteAllLines(Path.Combine(output, "bank-hud.txt"), hudEvidence);
            File.WriteAllText(Path.Combine(output, "scene.json"), JsonUtility.ToJson(evidence, true) + "\n");
        }

        IEnumerator Capture(World world, Vector2 point, float zoom, string path, bool bankView = false)
        {
            const int width = 1280, height = 720;
            var focus = new Vector3(point.x, world.SurfaceHeight(point) + 1f, point.y);
            camera.transform.position = focus + (bankView ? new Vector3(11, 17, -22) : new Vector3(-10, 19, -22));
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
