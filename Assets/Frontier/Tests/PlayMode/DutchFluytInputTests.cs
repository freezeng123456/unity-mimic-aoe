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
    public sealed class DutchFluytInputTests : NativeInputFixture
    {
        [Serializable]
        sealed class Voyage
        {
            public string map;
            public int seed, age, dock, ship, pikeman, hussar;
            public float shipWood, shipCoin, infantryFood, infantryWood, cavalryFood, cavalryCoin;
            public Vector2 mooring, landing;
        }

        [UnityTest]
        public IEnumerator PaidFluytRecruitsWithNativeInputAndFerriesTheSameCavalryAcrossTheRiver()
        {
            game.PlayerCivilization = "river";
            game.OpponentCivilization = "coast";
            game.SelectedMap = MapTopology.River;
            game.MatchSeed = 314159;
            game.StartMatch();
            var world = game.World;
            var player = world.Players[0];
            player.resources = new Cost(4000, 4000, 4000);
            var town = world.Entities.Single(entity => entity.owner == 0 && entity.def.id == "town");
            var worker = world.Entities.First(entity => entity.owner == 0 && entity.Worker);
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.AdvanceAge, choice = "river_banking_2", actors = new[] { town.id }
            }));
            Until(() => player.age == 2, 155, "Pay for the Commerce Age");

            var dockSite = new Vector2(55, 28);
            var approach = new Vector2(50, 28);
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Order, order = OrderKind.Move, point = approach, actors = new[] { worker.id }
            }));
            Until(() => Vector2.Distance(worker.position, approach) < 1, 55, "Worker walks to the river");
            Assert.AreEqual("", world.CanBuild(0, "dock", dockSite));
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Build, item = "dock", point = dockSite, actors = new[] { worker.id }
            }));
            var dock = world.Entities.Single(entity => entity.owner == 0 && entity.def.id == "dock");
            Until(() => dock.Complete, 66, "The worker builds a paid dock");
            Assert.AreEqual(200, dock.paidConstruction.wood);

            Cost beforeShip = player.resources;
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Train, item = World.Fluyt, actors = new[] { dock.id }, count = 1
            }));
            float shipWood = beforeShip.wood - player.resources.wood, shipCoin = beforeShip.coin - player.resources.coin;
            Assert.AreEqual(300, shipWood);
            Assert.AreEqual(200, shipCoin);
            Until(() => world.Entities.Any(entity => entity.owner == 0 && entity.def.id == World.Fluyt), 65, "Paid Fluyt launches");
            var ship = world.Entities.Single(entity => entity.owner == 0 && entity.def.id == World.Fluyt);
            var launch = ship.position;
            Assert.IsTrue(world.IsWater(launch));
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Order, order = OrderKind.Move, point = new Vector2(60, 18), actors = new[] { ship.id }
            }));
            Until(() => Vector2.Distance(launch, ship.position) > 1.8f, 10, "The Fluyt sails downstream");
            yield return Ready();
            yield return Capture(world, ship.position, 5.4f, "under-way");
            Until(() => ship.orders.Count == 0, 35, "The Fluyt reaches its mooring");
            var mooring = ship.position;

            game.Controls.Focus(mooring);
            yield return Ready();
            var point = ScreenPoint(mooring, MapTopology.WaterHeight + 1.05f);
            AssertWorldPoint(point);
            yield return Click(point);
            Assert.AreEqual(ship.id, game.Controls.FirstSelected?.id);
            yield return Click(ButtonCenter(FindButton("RECRUIT TROOPS")));
            Cost beforePike = player.resources;
            yield return Click(ButtonCenter(FindButton("Pikeman ×1")));
            Assert.AreEqual("pike", ship.queue.Single().item);
            float infantryFood = beforePike.food - player.resources.food, infantryWood = beforePike.wood - player.resources.wood;
            Assert.AreEqual(60, infantryFood);
            Assert.AreEqual(40, infantryWood);
            Cost beforeHussar = player.resources;
            yield return new WaitForSecondsRealtime(.25f);
            var hussarButton = FindButton("Hussar ×1");
            Assert.IsTrue(hussarButton.interactable, hussarButton.name);
            yield return Click(ButtonCenter(hussarButton));
            CollectionAssert.AreEqual(new[] { "pike", "hussar" }, ship.queue.Select(job => job.item));
            float cavalryFood = beforeHussar.food - player.resources.food, cavalryCoin = beforeHussar.coin - player.resources.coin;
            Assert.AreEqual(120, cavalryFood);
            Assert.AreEqual(80, cavalryCoin);
            yield return Click(ButtonCenter(FindButton("BACK TO FIELD")));
            Until(() => ship.queue.Count == 0, 64, "Paid infantry and cavalry land");
            Assert.AreEqual(mooring, ship.position);
            var pikeman = world.Entities.Single(entity => entity.owner == 0 && entity.def.id == "pike");
            var hussar = world.Entities.Single(entity => entity.owner == 0 && entity.def.id == "hussar");
            Assert.IsFalse(world.IsWater(pikeman.position));
            Assert.IsFalse(world.IsWater(hussar.position));
            Assert.IsTrue(world.Events.Any(ev => ev.kind == "UnitTrained" && ev.entity == ship.id && ev.target == hussar.id));
            yield return Ready();
            yield return Capture(world, (ship.position + hussar.position) * .5f, 5.25f, "recruits-ashore");

            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Embark, actors = new[] { hussar.id }, target = ship.id, point = new Vector2(55, 18)
            }));
            Until(() => hussar.garrisonedIn == ship.id, 45, "The trained Hussar physically boards");
            Assert.AreEqual(hussar.def.population, world.TransportLoad(ship));
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Disembark, actors = new[] { ship.id }, point = new Vector2(73, 18)
            }));
            Until(() => hussar.garrisonedIn == 0, 45, "The same Hussar lands across the river");
            Assert.Greater(hussar.position.x, MapTopology.RiverMaxX);
            Assert.IsTrue(world.Navigation.IsWalkable(hussar.position, hussar.def.radius));
            Assert.AreEqual(0, world.TransportLoad(ship));
            yield return Ready();
            yield return Capture(world, (ship.position + hussar.position) * .5f, 5.25f, "opposite-bank");

            string output = Environment.GetEnvironmentVariable("FRONTIER_FLUYT159_OUTPUT");
            if (!string.IsNullOrEmpty(output))
            {
                var voyage = new Voyage
                {
                    map = world.MapId, seed = world.Seed, age = player.age, dock = dock.id, ship = ship.id,
                    pikeman = pikeman.id, hussar = hussar.id, shipWood = shipWood, shipCoin = shipCoin,
                    infantryFood = infantryFood, infantryWood = infantryWood, cavalryFood = cavalryFood,
                    cavalryCoin = cavalryCoin, mooring = mooring, landing = hussar.position
                };
                File.WriteAllText(Path.Combine(output, "voyage.json"), JsonUtility.ToJson(voyage, true) + "\n");
            }

            void Until(Func<bool> ready, float timeout, string purpose)
            {
                for (int step = 0; step < Mathf.CeilToInt(timeout * 10) && !ready(); step++) world.Tick(.1f);
                Assert.IsTrue(ready(), purpose + " at " + world.Time);
            }
        }

        static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        IEnumerator Capture(World world, Vector2 point, float zoom, string name)
        {
            string output = Environment.GetEnvironmentVariable("FRONTIER_FLUYT159_OUTPUT");
            if (string.IsNullOrEmpty(output)) yield break;
            Directory.CreateDirectory(output);
            var cameraObject = new GameObject("Fluyt gameplay capture camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.GetUniversalAdditionalCameraData().renderShadows = true;
            const int width = 1280, height = 720;
            var focus = new Vector3(point.x, world.SurfaceHeight(point) + .7f, point.y);
            camera.transform.position = focus + new Vector3(-13, 19, -18);
            camera.transform.LookAt(focus);
            camera.orthographic = true;
            camera.orthographicSize = zoom;
            camera.aspect = (float)width / height;
            var target = new RenderTexture(width, height, 24);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var previousAmbientMode = RenderSettings.ambientMode;
            var previousAmbientColor = RenderSettings.ambientLight;
            var daylight = new GameObject("Fluyt capture daylight");
            var sun = daylight.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .95f, .86f);
            sun.intensity = 1.52f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(47, -31, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.55f, .61f, .64f);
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
                File.WriteAllBytes(Path.Combine(output, name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                target.Release();
                RenderSettings.ambientMode = previousAmbientMode;
                RenderSettings.ambientLight = previousAmbientColor;
                daylight.SetActive(false);
                UnityEngine.Object.Destroy(daylight);
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(pixels);
                UnityEngine.Object.Destroy(cameraObject);
            }
        }

    }
}
