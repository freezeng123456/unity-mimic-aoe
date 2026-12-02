#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class FrenchSettlementStreetsTests : NativeInputFixture
    {
        Transform StreetLayer => game.View.transform.Find("Authored Frontier Terrain/French settlement streets");
        Mesh StreetMesh => StreetLayer == null ? null : StreetLayer.GetComponent<MeshFilter>().sharedMesh;

        [UnityTest]
        public IEnumerator StreetAppearsAfterCompletionRoutesAroundFoundationAndClearsAfterDemolition()
        {
            game.PlayerCivilization = "france";
            game.StartMatch();
            var world = game.World;
            var west = SpawnHere("house", 0, new Vector2(72, 26));
            var east = SpawnHere("house", 0, new Vector2(82, 26), false);
            var tower = SpawnHere("tower", 0, new Vector2(77, 23.5f), false);
            yield return new WaitForSecondsRealtime(.44f);
            Assert.IsNull(StreetMesh, "An unfinished endpoint should not create a street");

            east.construction = 1;
            int navigationVersion = world.Navigation.Version;
            yield return new WaitForSecondsRealtime(.44f);
            var road = StreetMesh;
            Assert.IsNotNull(road, "Two nearby completed doors should have a route around the foundation");
            Assert.IsEmpty(StreetLayer.GetComponentsInChildren<Collider>());
            var surface = PaintedVertices(road);
            Assert.IsTrue(surface.Any(v => v.x < west.position.x + .7f));
            Assert.IsTrue(surface.Any(v => v.x > east.position.x - .7f));
            var half = new Vector2(tower.def.width, tower.def.depth) * .5f;
            var footprint = new Rect(tower.position - half, half * 2);
            Assert.IsFalse(surface.Any(v => footprint.Contains(new Vector2(v.x, v.z))));
            Assert.AreEqual(navigationVersion, world.Navigation.Version, "Decorating roads must leave unit routing unchanged");

            Assert.IsTrue(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Demolish, actors = new[] { east.id }
            }).accepted);
            yield return new WaitForSecondsRealtime(.44f);
            Assert.IsNull(StreetMesh);
            Assert.IsTrue(road == null, "Replacing the road should release the old mesh");
        }

        [UnityTest]
        public IEnumerator CompletedAngledDockJoinsDryRoadAndDemolitionClearsIt()
        {
            game.PlayerCivilization = "france";
            game.OpponentCivilization = "ottoman";
            game.SelectedMap = MapTopology.Winding;
            game.MatchSeed = 314159;
            game.StartMatch();
            var world = game.World;
            var town = world.Entities.First(entity => entity.owner == 0 && entity.def.id == "town");
            var point = (from x in Enumerable.Range(37, 12)
                         from z in Enumerable.Range(15, 18)
                         let location = new Vector2(x, z)
                         where Mathf.Abs(world.DockWaterDirection(location).y) >= .20f &&
                            world.ScenarioPlacementReason("dock", location) == ""
                         orderby (town.position - location).sqrMagnitude
                         select location).First();
            var dock = SpawnHere("dock", 0, point, false);
            yield return new WaitForSecondsRealtime(.44f);
            Assert.IsNull(StreetMesh, "A dock foundation does not create a street");

            dock.construction = 1;
            int navigationVersion = world.Navigation.Version;
            yield return new WaitForSecondsRealtime(.44f);
            var road = StreetMesh;
            Assert.IsNotNull(road, "A completed dock should join the settlement from its landward side");
            var surface = PaintedVertices(road);
            Vector2 rear = point - world.DockWaterDirection(point) * dock.def.width * .5f;
            Assert.IsTrue(surface.Any(v => Vector2.Distance(new Vector2(v.x, v.z), rear) <= .44f),
                "The visible road meets the rotated dock threshold");
            Assert.IsTrue(surface.All(v => !world.IsWater(new Vector2(v.x, v.z)) &&
                !world.IsBridgeApproach(new Vector2(v.x, v.z))));
            Assert.IsEmpty(StreetLayer.GetComponentsInChildren<Collider>());
            Assert.AreEqual(navigationVersion, world.Navigation.Version);

            Assert.IsTrue(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Demolish, actors = new[] { dock.id }
            }).accepted);
            yield return new WaitForSecondsRealtime(.44f);
            Assert.IsNull(StreetMesh);
            Assert.IsTrue(road == null);
        }

        [UnityTest]
        public IEnumerator RegionalRiverMapsKeepPublicLandingsClearAndConnectCompletedDocks()
        {
            game.PlayerCivilization = "france";
            game.OpponentCivilization = "ottoman";
            game.MatchSeed = 314159;
            foreach (string map in new[] { MapTopology.Tropical, MapTopology.Tributaries, MapTopology.Estuary })
            {
                game.SelectedMap = map;
                game.StartMatch();
                var world = game.World;
                Transform terrain = game.View.transform.Find("Authored Frontier Terrain/Sculpted " + map + " terrain");
                var layer = terrain.Find("Worn public landing approaches");
                Assert.IsNotNull(layer, map);
                var mesh = layer.GetComponent<MeshFilter>().sharedMesh;
                var painted = PaintedVertices(mesh);
                Assert.IsEmpty(layer.GetComponentsInChildren<Collider>());
                Assert.That(mesh.vertexCount, Is.InRange(1, 6400));
                Assert.IsTrue(painted.All(v =>
                {
                    var p = new Vector2(v.x, v.z);
                    return !world.IsWater(p) && !world.IsBridgeApproach(p) && !world.Layout.IsBridgeSideBarrier(p);
                }), map);
                foreach (var anchor in world.Layout.LandingSites.SelectMany(bank => bank).Distinct())
                    Assert.IsTrue(painted.Any(v => (new Vector2(v.x, v.z) - anchor).sqrMagnitude <= 1.2f * 1.2f),
                        map + " landing " + anchor);

                var town = world.Entities.First(e => e.owner == 0 && e.def.id == "town");
                Vector2 site = world.Layout.DockSites[0].Where(p => world.ScenarioPlacementReason("dock", p) == "")
                    .OrderBy(p => (p - town.position).sqrMagnitude).First();
                var dock = SpawnHere("dock", 0, site);
                int landVersion = world.Navigation.Version, waterVersion = world.WaterNavigation.Version;
                yield return new WaitForSecondsRealtime(.48f);
                Assert.IsNotNull(StreetMesh, map);
                Vector2 rear = dock.position - world.DockWaterDirection(dock.position) * dock.def.width * .5f;
                Assert.IsTrue(PaintedVertices(StreetMesh).Any(v => Vector2.Distance(new Vector2(v.x, v.z), rear) <= .5f), map);
                Assert.AreEqual(landVersion, world.Navigation.Version);
                Assert.AreEqual(waterVersion, world.WaterNavigation.Version);
            }
        }

        [UnityTest]
        public IEnumerator OpponentLinkRequiresBothVisibleEndpoints()
        {
            game.PlayerCivilization = "coast";
            game.OpponentCivilization = "france";
            game.StartMatch();
            var world = game.World;
            var west = world.Spawn("house", 1, new Vector2(72, 26));
            var east = world.Spawn("house", 1, new Vector2(82, 26));
            world.Fog.Tick(world.Entities);
            world.Fog.Reveal(0, west.position, 2);
            Assert.IsTrue(world.IsVisible(0, west));
            Assert.IsFalse(world.IsVisible(0, east));
            yield return new WaitForSecondsRealtime(.44f);
            Assert.IsNull(StreetMesh);

            world.Fog.Reveal(0, east.position, 2);
            yield return new WaitForSecondsRealtime(.44f);
            Assert.IsNotNull(StreetMesh);
            var terrain = StreetLayer.parent;
            int roadQueue = StreetLayer.GetComponent<Renderer>().sharedMaterial.renderQueue;
            int fogQueue = terrain.Find("Three-state visibility surface").GetComponent<Renderer>().sharedMaterial.renderQueue;
            Assert.Less(roadQueue, fogQueue, "The terrain fog must cover streets beyond the visible cells");

            world.Fog.Tick(world.Entities);
            world.Fog.Reveal(0, west.position, 2);
            yield return new WaitForSecondsRealtime(.44f);
            Assert.IsNull(StreetMesh);
        }

        [UnityTest]
        public IEnumerator RoadFollowsSlopedBankWithoutConnectingAcrossNarrowChannel()
        {
            var document = new ScenarioDocument
            {
                id = "street-test-bank", name = "Narrow bank fixture",
                rulesHash = SnapshotCodec.RulesHash(game.Rules),
                heightsCm = Enumerable.Range(0, 129 * 129).Select(i => 100 + 3 * (i / 129)).ToArray(),
                starts = new[]
                {
                    new ScenarioStart { player = 0, team = 0, civilization = "france", town = new Vector2(20, 20),
                        explorer = new Vector2(25, 20), workers = new[] { new Vector2(23, 16) } },
                    new ScenarioStart { player = 1, team = 1, civilization = "ottoman", town = new Vector2(108, 108),
                        explorer = new Vector2(102, 108), workers = new[] { new Vector2(104, 102) } }
                },
                rivers = new[]
                {
                    new ScenarioRiver { id = "channel", points = new[] { new Vector2(64, 1), new Vector2(64, 127) },
                        halfWidths = new[] { 2f, 2f } }
                }
            };
            Assert.IsTrue(game.SelectAuthoredScenario(document), game.Notice);
            game.StartMatch();
            var world = game.World;
            Assert.IsTrue(world.Layout.HasWater);
            // Keep the doors on firm ground on both sides of the carved bank.
            SpawnHere("house", 0, new Vector2(57.5f, 65));
            SpawnHere("house", 0, new Vector2(70.5f, 65));
            yield return new WaitForSecondsRealtime(.44f);
            Assert.IsNull(StreetMesh, "A short cross-river distance alone must not create a road");

            SpawnHere("house", 0, new Vector2(57.5f, 73));
            yield return new WaitForSecondsRealtime(.44f);
            Assert.IsNotNull(StreetMesh, "Same-bank neighbors should connect");
            var surface = PaintedVertices(StreetMesh);
            Assert.IsNotEmpty(surface);
            Assert.IsTrue(surface.All(v => v.x < 62 && !world.IsWater(new Vector2(v.x, v.z))));
            Assert.Greater(surface.Max(v => v.y) - surface.Min(v => v.y), .12f, "Mesh should follow the authored slope");
            Assert.IsTrue(surface.All(v => Mathf.Abs(v.y - world.SurfaceHeight(new Vector2(v.x, v.z))) < .10f));
            game.ReturnToMenu();
            Assert.IsNull(StreetMesh);
        }

        static Vector3[] PaintedVertices(Mesh mesh)
        {
            using var snapshot = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var positions = new NativeArray<Vector3>(snapshot[0].vertexCount, Allocator.Temp);
            using var colors = new NativeArray<Color32>(positions.Length, Allocator.Temp);
            snapshot[0].GetVertices(positions);
            snapshot[0].GetColors(colors);
            return Enumerable.Range(0, positions.Length).Where(i => colors[i].a > 8).Select(i => positions[i]).ToArray();
        }
    }
}
#endif
