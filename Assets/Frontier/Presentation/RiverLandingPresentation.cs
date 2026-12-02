using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frontier
{
    // Draws the dry approach to the map's existing public landing points.
    // Dock buildings and movement rules use their own authoritative geometry.
    internal static class RiverLandingPresentation
    {
        public static bool HasRegionalBanks(MapLayout layout) => !layout.HasScenario &&
            layout.Id is MapTopology.Tropical or MapTopology.Tributaries or MapTopology.Estuary;

        public static bool NearApproach(MapLayout layout, Vector2 point, float margin)
        {
            foreach (var bank in layout.LandingSites)
            foreach (var anchor in bank)
            {
                var landward = -layout.WaterDirection(anchor);
                var offset = point - anchor;
                float along = Vector2.Dot(offset, landward);
                float lateral = Vector2.Dot(offset, new Vector2(-landward.y, landward.x));
                if (along > -1.6f - margin && along < InlandLength(layout.Id) + margin &&
                    Mathf.Abs(lateral) < 2.3f + margin) return true;
            }
            return false;
        }

        static float InlandLength(string map) => map == MapTopology.Estuary ? 7.4f : 5.6f;

        public static void Build(Transform parent, MapLayout layout)
        {
            if (!HasRegionalBanks(layout)) return;
            var sites = new HashSet<Vector2>();
            foreach (var bank in layout.LandingSites)
                foreach (var point in bank) sites.Add(point);
            if (sites.Count == 0) return;

            bool tropical = layout.Id == MapTopology.Tropical;
            bool estuary = layout.Id == MapTopology.Estuary;
            float length = InlandLength(layout.Id);
            var approaches = new List<(Vector2 Anchor, Vector2 Landward, Vector2 Side)>();
            var cells = new HashSet<Vector2Int>();
            foreach (var site in sites)
            {
                var landward = -layout.WaterDirection(site);
                if (landward == Vector2.zero || layout.IsWater(site)) continue;
                var tip = site + landward * length;
                var edge = site - landward * 1.6f;
                var padding = Vector2.one * 2.55f;
                approaches.Add((site, landward, new Vector2(-landward.y, landward.x)));
                cells.UnionWith(TerrainOverlayMesh.Cells(layout,
                    Vector2.Min(edge, tip) - padding, Vector2.Max(edge, tip) + padding));
            }
            var mesh = TerrainOverlayMesh.Build(layout, cells, (_, point) =>
            {
                if (layout.IsTerrainBlocked(point)) return 0;
                float paint = 0;
                foreach (var (anchor, landward, side) in approaches)
                {
                    var offset = point - anchor;
                    float along = Vector2.Dot(offset, landward);
                    if (along < -1.6f || along > length) continue;
                    float shift = Mathf.Sin((along + .8f) * .46f) * .36f;
                    float width = Mathf.Lerp(tropical ? 2.35f : 2.1f, .86f,
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.8f, length, along)));
                    float irregularity = (Mathf.PerlinNoise(point.x * 1.26f, point.y * 1.26f) - .5f) * .42f;
                    float distance = Mathf.Abs(Vector2.Dot(offset, side) - shift) + irregularity;
                    float edgeFade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(width * .48f, width, distance));
                    float inlandFade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(length * .53f, length, along));
                    float beachFade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1.6f, -.62f, along));
                    paint = Mathf.Max(paint, (estuary ? .64f : .75f) * edgeFade * inlandFade * beachFade);
                }
                return paint;
            }, "Terrain fitted public landing approaches", .022f);
            if (mesh == null) return;

            var layer = new GameObject("Worn public landing approaches");
            layer.transform.SetParent(parent, false);
            layer.AddComponent<MeshFilter>().sharedMesh = mesh;
            layer.AddComponent<ProceduralMeshLifetime>().OwnedMesh = mesh;
            var renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LandscapePresentation.RoadMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", tropical ? new Color(.73f, .61f, .39f)
                : estuary ? new Color(.53f, .51f, .39f) : new Color(.61f, .54f, .43f));
            renderer.SetPropertyBlock(tint);
        }
    }
}
