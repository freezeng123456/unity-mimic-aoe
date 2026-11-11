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
    public sealed class CaptureSettlement153
    {
        GameObject session;
        Camera camera;
        AmbientMode oldAmbientMode;
        Color oldAmbientLight;

        [Serializable]
        sealed class SceneEvidence
        {
            public string map, civilization, opponent;
            public int seed, age, townId, marketId, barracksId, houseId, stableId, foundryId, simulationSteps, cuirassierId, cannonId;
            public Vector2 town, market, barracks, house, stable, foundry;
            public Vector3 lightEuler;
            public float lightIntensity, stableWood, foundryWood, stableStage, foundryStage, mountedFood, mountedCoin, cannonWood, cannonCoin;
        }

        [UnityTest]
        public IEnumerator CaptureFrenchCavalryAndArtillery()
        {
            string output = Environment.GetEnvironmentVariable("FRONTIER_SETTLEMENT153_OUTPUT");
            Assert.That(output, Is.Not.Null.And.Not.Empty);
            Directory.CreateDirectory(output);
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.TypeOf<UniversalRenderPipelineAsset>());
            oldAmbientMode = RenderSettings.ambientMode;
            oldAmbientLight = RenderSettings.ambientLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.57f, .63f, .65f);
            session = new GameObject("153 actual WorldView settlement");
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
            var player = world.Players[0];
            player.resources = new Cost(4300, 2200, 3000);
            int steps = 0;
            AdvanceTo(2);
            var barracks = Build("barracks", town.position + new Vector2(-6, 4));
            var market = Build("market", town.position + new Vector2(5, 4));
            var house = Build("house", town.position + new Vector2(0, 9));
            var stable = Build("stable", town.position + new Vector2(-6, -4));
            TickUntil(() => stable.construction >= .62f);
            float stableStage = stable.construction;
            Assert.Less(stableStage, .78f);
            yield return null;
            yield return Capture(world, stable.position, 5.6f, Path.Combine(output, "stable-construction.png"));
            TickUntil(() => barracks.Complete && market.Complete && house.Complete && stable.Complete);

            AdvanceTo(3);
            var foundry = Build("foundry", town.position + new Vector2(6, -4));
            TickUntil(() => foundry.construction >= .62f);
            float foundryStage = foundry.construction;
            Assert.Less(foundryStage, .78f);
            yield return null;
            yield return Capture(world, foundry.position, 5.6f, Path.Combine(output, "foundry-construction.png"));
            TickUntil(() => foundry.Complete);

            Cost beforeMount = player.resources;
            Train(stable, "cuirassier");
            Cost afterMount = player.resources;
            Train(foundry, "cannon");
            Cost afterCannon = player.resources;
            Assert.Less(afterMount.food, beforeMount.food);
            Assert.Less(afterMount.coin, beforeMount.coin);
            Assert.Less(afterCannon.wood, afterMount.wood);
            Assert.Less(afterCannon.coin, afterMount.coin);
            TickUntil(() => Produced("cuirassier") != null && Produced("cannon") != null);
            var cuirassier = Produced("cuirassier");
            var cannon = Produced("cannon");
            yield return null;
            yield return Capture(world, stable.position, 5.6f, Path.Combine(output, "stable.png"));
            yield return Capture(world, foundry.position, 5.6f, Path.Combine(output, "foundry.png"));
            yield return Capture(world, town.position + new Vector2(0, 1.5f), 13f, Path.Combine(output, "settlement.png"));

            var evidence = new SceneEvidence
            {
                map = world.MapId, seed = world.Seed, civilization = player.civilization,
                opponent = world.Players[1].civilization, age = player.age, town = town.position, townId = town.id,
                market = market.position, marketId = market.id, barracks = barracks.position, barracksId = barracks.id,
                house = house.position, houseId = house.id, stable = stable.position, stableId = stable.id,
                foundry = foundry.position, foundryId = foundry.id, simulationSteps = steps,
                lightEuler = sun.transform.eulerAngles, lightIntensity = sun.intensity,
                stableWood = stable.paidConstruction.wood, foundryWood = foundry.paidConstruction.wood,
                stableStage = stableStage, foundryStage = foundryStage, cuirassierId = cuirassier.id, cannonId = cannon.id,
                mountedFood = beforeMount.food - afterMount.food, mountedCoin = beforeMount.coin - afterMount.coin,
                cannonWood = afterMount.wood - afterCannon.wood, cannonCoin = afterMount.coin - afterCannon.coin
            };

            void AdvanceTo(int age)
            {
                var choice = world.Rules.ageChoices.First(a => a.civilization == "france" && a.age == age && a.count == 0);
                Accept(world.Issue(new GameCommand
                {
                    player = 0, kind = CommandKind.AdvanceAge, actors = new[] { town.id }, choice = choice.id
                }));
                TickUntil(() => player.age == age);
            }

            void Train(EntityState building, string unit) => Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Train, actors = new[] { building.id }, item = unit, count = 1
            }));

            EntityState Produced(string unit) => world.Entities.FirstOrDefault(e => e.Alive && e.owner == 0 && e.def.id == unit);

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
