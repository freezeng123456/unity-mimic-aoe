using UnityEngine;
using UnityEngine.Rendering;

namespace Frontier
{
    // A world-facing layer under the building. It is parented beside the
    // selectable model so visibility and pooling follow the building.
    internal static class SettlementBuildingGround
    {
        const string ChildName = "Settlement foundation wear";
        const float GroundOffset = .034f;

        public static void Attach(World world, EntityState entity, Transform visualRoot, ArchitectureModel architecture)
        {
            if (architecture == null || !Supports(architecture.Civilization, entity.def.id)) return;

            var patch = visualRoot.Find(ChildName);
            var mesh = BuildMesh(world.Layout, entity, visualRoot);
            if (patch == null)
            {
                if (mesh == null) return;
                var go = new GameObject(ChildName);
                patch = go.transform;
                patch.SetParent(visualRoot, false);
                go.AddComponent<MeshFilter>();
                go.AddComponent<ProceduralMeshLifetime>();
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = SurfaceMaterial(architecture.Civilization);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", architecture.Civilization switch
                {
                    "ottoman" => new Color(.70f, .59f, .43f),
                    "coast" => new Color(.60f, .53f, .41f),
                    "river" => new Color(.66f, .47f, .36f),
                    _ => new Color(.56f, .465f, .33f)
                });
                renderer.SetPropertyBlock(tint);
            }

            var lifetime = patch.GetComponent<ProceduralMeshLifetime>();
            lifetime.ReleaseOwnedMesh();
            patch.GetComponent<MeshFilter>().sharedMesh = mesh;
            lifetime.OwnedMesh = mesh;
            patch.gameObject.SetActive(mesh != null);
        }

        public static bool Supports(string civilization, string id) => civilization switch
        {
            "france" => id is "house" or "town" or "barracks" or "market" or "stable" or "foundry",
            "ottoman" => id is "house" or "town" or "barracks" or "mosque",
            "coast" => id is "house" or "town" or "market",
            "river" => id is "house" or "town" or "market" or "bank",
            _ => false
        };

        public static Material SurfaceMaterial(string civilization) => civilization == "river"
            ? LandscapePresentation.DutchPavingMaterial() : LandscapePresentation.RoadMaterial();

        public static Vector2 Entrance(EntityState entity) =>
            entity.position - Vector2.up * (entity.def.depth * .46f + 1.14f);

        static Mesh BuildMesh(MapLayout layout, EntityState entity, Transform visualRoot)
        {
            var center = entity.position;
            var plinth = new Vector2(entity.def.width, entity.def.depth) * .46f;
            var (pathLength, pathHalfWidth) = entity.def.id switch
            {
                "town" => (2.35f, .86f),
                "barracks" => (2.50f, 1.08f),
                "market" => (2.05f, 1.23f),
                "bank" => (2.15f, .84f),
                "mosque" => (2.20f, .90f),
                "stable" => (2.65f, 1.11f),
                "foundry" => (2.55f, .98f),
                _ => (1.72f, .59f)
            };
            Vector2 min = center - plinth - new Vector2(1f, pathLength + .28f);
            Vector2 max = center + plinth + Vector2.one;
            return TerrainOverlayMesh.Build(layout, TerrainOverlayMesh.Cells(layout, min, max),
                (_, point) => WearOpacity(point - center, point, plinth, pathLength, pathHalfWidth),
                "Terrain fitted building entrance", GroundOffset, visualRoot);
        }

        static float WearOpacity(Vector2 local, Vector2 point, Vector2 plinth, float pathLength, float pathHalfWidth)
        {
            var edge = new Vector2(Mathf.Abs(local.x), Mathf.Abs(local.y)) - plinth;
            float distance = Vector2.Max(edge, Vector2.zero).magnitude + Mathf.Min(0, Mathf.Max(edge.x, edge.y));
            float brokenEdge = Mathf.PerlinNoise(point.x * 1.22f, point.y * 1.22f) - .5f;
            float shade = Mathf.Lerp(.26f, .49f, Mathf.InverseLerp(plinth.y, -plinth.y, local.y));
            float wallWear = shade * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.01f, .74f, distance + brokenEdge * .38f)));

            // These entrances face local -Z. The track widens slightly
            // away from the threshold and fades into the surrounding turf.
            float along = -local.y - plinth.y;
            float curve = .17f * Mathf.Sin(along * 1.35f);
            float width = pathHalfWidth + .13f * Mathf.Clamp01(along);
            float lateral = Mathf.Abs(local.x - curve) + brokenEdge * .25f;
            float acrossFade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(width * .43f, width, lateral));
            float endFade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(pathLength * .46f, pathLength, along + brokenEdge * .26f));
            float entry = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.36f, .02f, along));
            return Mathf.Max(wallWear, .70f * acrossFade * endFade * entry);
        }
    }
}
