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
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                Dress(renderer, architecture.Civilization, architecture.Age);
            }

            var lifetime = patch.GetComponent<ProceduralMeshLifetime>();
            lifetime.ReleaseOwnedMesh();
            patch.GetComponent<MeshFilter>().sharedMesh = mesh;
            lifetime.OwnedMesh = mesh;
            patch.gameObject.SetActive(mesh != null);
        }

        public static bool Supports(string civilization, string id)
        {
            if (id is "town" or "house" or "barracks" or "market" or "stable" or "foundry" or
                "church" or "trade_post" or World.Consulate or World.Dojo or "toshogu_shrine" or "war_academy" or
                World.IncaHouse or World.IncaPlaza or World.DanishRoundChurch) return true;
            return World.DevelopmentFor(civilization)?.building == id;
        }

        public static void Dress(MeshRenderer renderer, string civilization, int age)
        {
            // At a distance the important difference is the value of the paving.
            // Joint spacing and stagger are visible when zooming in.
            var (pigment, length, width, masonry) = civilization switch
            {
                "river" => (new Color(.73f,.51f,.39f), .38f,.18f,.10f),
                "inca" => (new Color(.64f,.59f,.49f), .82f,.51f,.15f),
                "chinese" => (new Color(.62f,.60f,.54f), .70f,.36f,1f),
                "japanese" => (new Color(.68f,.62f,.50f), .91f,.48f,.78f),
                "ottoman" or "indian" or "wayfarer" => (new Color(.80f,.68f,.49f), .49f,.32f,.89f),
                "hausa" or "ethiopia" or "mexico" => (new Color(.75f,.52f,.35f), .62f,.39f,.45f),
                "lakota" or "haudenosaunee" => (new Color(.66f,.49f,.32f), .5f,.31f,0f),
                "german" or "swedish" or "russia" or "poland" or "denmark" or "highland" =>
                    (new Color(.59f,.51f,.42f), .46f,.31f,.71f),
                "italian" or "malta" or "portuguese" or "spanish" or "aztec" =>
                    (new Color(.77f,.65f,.52f), .67f,.43f,1f),
                _ => (new Color(.69f,.59f,.47f), .42f,.27f,.91f)
            };
            float finish = age >= 4 ? 1f : age == 3 ? .62f : .08f;
            renderer.sharedMaterial = civilization switch
            {
                "river" => LandscapePresentation.DutchPavingMaterial(),
                "inca" => LandscapePresentation.IncaPavingMaterial(),
                _ => LandscapePresentation.RoadMaterial()
            };
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", Color.Lerp(new Color(.61f,.466f,.305f), pigment, .32f + finish * .68f));
            tint.SetVector("_Paving", new Vector4(1 / length, 1 / width, finish * masonry, 0));
            renderer.SetPropertyBlock(tint);
        }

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
            float shade = Mathf.Lerp(.53f, .77f, Mathf.InverseLerp(plinth.y, -plinth.y, local.y));
            float wallWear = shade * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.14f, .97f, distance + brokenEdge * .51f)));

            // These entrances face local -Z. The track widens slightly
            // away from the threshold and fades into the surrounding turf.
            float along = -local.y - plinth.y;
            float curve = .17f * Mathf.Sin(along * 1.35f);
            float width = pathHalfWidth + .13f * Mathf.Clamp01(along);
            float lateral = Mathf.Abs(local.x - curve) + brokenEdge * .25f;
            float acrossFade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(width * .43f, width, lateral));
            float endFade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(pathLength * .46f, pathLength, along + brokenEdge * .26f));
            float entry = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.36f, .02f, along));
            return Mathf.Max(wallWear, .95f * acrossFade * endFade * entry);
        }
    }
}
