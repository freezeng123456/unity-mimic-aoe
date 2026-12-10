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
    public sealed class PortugueseGalleonInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator GalleonRecruitsInfantryThroughTheHudAndTransportsTheSameCavalryAcrossRiver()
        {
            game.PlayerCivilization = World.Portuguese;
            game.OpponentCivilization = "france";
            game.SelectedMap = MapTopology.River;
            game.MatchSeed = 314159;
            game.StartMatch();
            var world = game.World;
            var player = world.Players[0];
            player.age = 2;
            player.resources = new Cost(3500, 3500, 3500);
            var dock = world.Spawn("dock", 0, new Vector2(55, 28));
            world.Spawn("house", 0, world.OpeningTownPosition(0) + new Vector2(7, 6));

            game.Controls.Focus(dock.position);
            game.Controls.Select(dock);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Galleon")));
            Assert.AreEqual(World.PortugueseGalleon, dock.queue.Single().item);
            Assert.AreEqual(new Cost(0, 300, 300), dock.queue.Single().paid);
            Until(() => world.Entities.Any(e => e.def.id == World.PortugueseGalleon), 56);
            var ship = world.Entities.Single(e => e.def.id == World.PortugueseGalleon);
            Accept(Command(ship, CommandKind.Order, OrderKind.Move, new Vector2(60, 18)));
            Until(() => ship.orders.Count == 0, 40);

            var mooring = ship.position;
            game.Controls.Focus(mooring);
            yield return Ready();
            var screenPoint = ScreenPoint(mooring, MapTopology.WaterHeight + 1.05f);
            AssertWorldPoint(screenPoint);
            yield return Click(screenPoint);
            Assert.AreEqual(ship.id, game.Controls.FirstSelected?.id);
            var model = GameObject.Find("Entity " + ship.id);
            Assert.IsNotNull(model.GetComponentInChildren<BoatPresentationMotion>());
            Assert.IsTrue(model.GetComponentsInChildren<MeshRenderer>().Any(x => x.name.StartsWith("Galleon square rigs")));

            string captures = Environment.GetEnvironmentVariable("FRONTIER_GALLEON283_OUTPUT");
            yield return Click(ButtonCenter(FindButton("RECRUIT TROOPS")));
            yield return Click(ButtonCenter(FindButton("Crossbowman ×1")));
            Assert.AreEqual(new Cost(40, 40, 0), ship.queue.Single().paid);
            yield return Click(ButtonCenter(FindButton("Hussar ×1")));
            CollectionAssert.AreEqual(new[] { World.PortugueseCrossbowman, "hussar" }, ship.queue.Select(j => j.item));
            yield return Click(ButtonCenter(FindButton("BACK TO FIELD")));
            Until(() => ship.queue.Count == 0, 66);
            Assert.AreEqual(mooring, ship.position);
            var crossbow = world.Entities.Single(e => e.owner == 0 && e.def.id == World.PortugueseCrossbowman);
            var hussar = world.Entities.Single(e => e.owner == 0 && e.def.id == "hussar");
            Assert.IsFalse(world.IsWater(crossbow.position) || world.IsWater(hussar.position));
            yield return Capture((ship.position + hussar.position) * .5f);

            Accept(Command(hussar, CommandKind.Embark, point: new Vector2(55, 18), target: ship.id));
            Until(() => hussar.garrisonedIn == ship.id, 45);
            Assert.AreEqual(2, world.TransportLoad(ship));
            Accept(Command(ship, CommandKind.Disembark, point: new Vector2(73, 18)));
            Until(() => hussar.garrisonedIn == 0, 45);
            Assert.Greater(hussar.position.x, MapTopology.RiverMaxX);
            Assert.IsTrue(world.Navigation.IsWalkable(hussar.position, hussar.def.radius));
            Assert.AreEqual(0, world.TransportLoad(ship));
            TestContext.WriteLine($"GALLEON_NATIVE dock={dock.id} ship={ship.id} crossbow={crossbow.id} hussar={hussar.id} bank={hussar.position}");

            IEnumerator Capture(Vector2 point)
            {
                if (string.IsNullOrEmpty(captures)) yield break;
                yield return Ready();
                var cameraObject = new GameObject("Galleon proof camera");
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.orthographic = true;
                camera.orthographicSize = 6;
                camera.aspect = 16f / 9;
                var focus = new Vector3(point.x, world.SurfaceHeight(point) + .9f, point.y);
                camera.transform.position = focus + new Vector3(-13, 17, -16);
                camera.transform.LookAt(focus);
                const int width = 960, height = 540;
                var target = new RenderTexture(width, height, 24);
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                var previous = RenderTexture.active;
                var originalMode = RenderSettings.ambientMode;
                var originalAmbient = RenderSettings.ambientLight;
                var lightObject = new GameObject("Galleon proof daylight");
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.45f;
                light.color = new Color(1f, .95f, .87f);
                light.transform.rotation = Quaternion.Euler(48, -36, 0);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.58f, .63f, .68f);
                try
                {
                    var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                    Assert.IsTrue(RenderPipeline.SupportsRenderRequest(camera, request));
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    yield return null;
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    image.Apply(false);
                    Assert.IsTrue(image.GetPixels32().Any(pixel => pixel.g > 32), "Expected a rendered river scene");
                    Directory.CreateDirectory(captures);
                    File.WriteAllBytes(Path.Combine(captures, "galleon-recruits-ashore.png"), image.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderSettings.ambientMode = originalMode;
                    RenderSettings.ambientLight = originalAmbient;
                    UnityEngine.Object.Destroy(lightObject);
                    UnityEngine.Object.Destroy(image);
                    UnityEngine.Object.Destroy(target);
                    UnityEngine.Object.Destroy(cameraObject);
                }
            }

            CommandResult Command(EntityState actor, CommandKind kind, OrderKind order = default, Vector2 point = default, int target = 0)
                => world.Issue(new GameCommand { player = 0, kind = kind, actors = new[] { actor.id }, order = order, point = point, target = target });

            void Until(Func<bool> ready, int seconds)
            {
                for (int step = 0; step < seconds * 10 && !ready(); step++) world.Tick(.1f);
                Assert.IsTrue(ready(), "Simulation timed out at " + world.Time);
            }
        }

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);
    }
}
