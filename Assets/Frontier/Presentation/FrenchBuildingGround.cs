using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frontier
{
    // A world-facing layer under the building. It is parented beside the
    // selectable model so visibility and pooling follow the building.
    internal static class FrenchBuildingGround
    {
        const string ChildName = "French foundation wear";
        const float GroundOffset = .034f;

        public static void Attach(World world, EntityState entity, Transform visualRoot, ArchitectureModel architecture)
        {
            if (architecture == null || architecture.Civilization != "france" ||
                entity.def.id is not ("house" or "town" or "barracks" or "market" or "stable" or "foundry")) return;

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
                renderer.sharedMaterial = LandscapePresentation.RoadMaterial();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", new Color(.56f, .465f, .33f));
                renderer.SetPropertyBlock(tint);
            }

            var lifetime = patch.GetComponent<ProceduralMeshLifetime>();
            lifetime.ReleaseOwnedMesh();
            patch.GetComponent<MeshFilter>().sharedMesh = mesh;
            lifetime.OwnedMesh = mesh;
            patch.gameObject.SetActive(mesh != null);
        }

        static Mesh BuildMesh(MapLayout layout, EntityState entity, Transform visualRoot)
        {
            var center = entity.position;
            // The rendered stone plinth uses 46% of the full building width/depth.
            var plinth = new Vector2(entity.def.width, entity.def.depth) * .46f;
            var (pathLength, pathHalfWidth) = entity.def.id switch
            {
                "town" => (2.35f, .86f),
                "barracks" => (2.50f, 1.08f),
                "market" => (2.05f, 1.23f),
                "stable" => (2.65f, 1.11f),
                "foundry" => (2.55f, .98f),
                _ => (1.72f, .59f)
            };
            Vector2 min = center - plinth - new Vector2(1f, pathLength + .28f);
            Vector2 max = center + plinth + Vector2.one;

            // Subdivide each existing terrain cell along its original diagonal.
            // Sample its triangle planes, including on coarse sculpted slopes.
            float cell = layout.Id == MapTopology.Winding && !layout.HasScenario ? .5f : 1f;
            int subdivisions = cell < 1 ? 2 : 4;
            int stride = subdivisions + 1;
            int mapCells = Mathf.RoundToInt(128f / cell);
            int left = Mathf.Max(0, Mathf.FloorToInt(min.x / cell));
            int right = Mathf.Min(mapCells, Mathf.CeilToInt(max.x / cell));
            int front = Mathf.Max(0, Mathf.FloorToInt(min.y / cell));
            int back = Mathf.Min(mapCells, Mathf.CeilToInt(max.y / cell));
            bool checkDiagonal = !layout.HasScenario && ConfluenceContent082.Applies(layout);
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var indices = new List<int>();
            var cellVertices = new Vector3[stride * stride];
            var cellOpacity = new byte[stride * stride];
            for (int z = front; z < back; z++)
            for (int x = left; x < right; x++)
            {
                Vector2 origin = new Vector2(x, z) * cell;
                float a = layout.BankHeight(origin);
                float b = layout.BankHeight(origin + Vector2.up * cell);
                float c = layout.BankHeight(origin + Vector2.one * cell);
                float d = layout.BankHeight(origin + Vector2.right * cell);
                bool reverse = false;
                if (checkDiagonal)
                {
                    float middle = layout.BankHeight(origin + Vector2.one * (.5f * cell));
                    reverse = Mathf.Abs((b + d) * .5f - middle) + .000001f < Mathf.Abs((a + c) * .5f - middle);
                }

                bool visible = false;
                for (int row = 0; row <= subdivisions; row++)
                for (int col = 0; col <= subdivisions; col++)
                {
                    var fraction = new Vector2(col, row) / subdivisions;
                    Vector2 point = origin + fraction * cell;
                    float opacity = WearOpacity(point - center, point, plinth, pathLength, pathHalfWidth);
                    if (opacity > 0 && layout.HasWater)
                    {
                        opacity *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.20f, .65f, layout.SignedBankDistance(point)));
                        if (opacity > 0 && (layout.IsBridgeApproach(point) || layout.IsBridgeSideBarrier(point))) opacity = 0;
                    }
                    int index = row * stride + col;
                    cellOpacity[index] = (byte)Mathf.RoundToInt(255 * opacity);
                    visible |= cellOpacity[index] > 0;
                    float y = TriangleHeight(fraction.x, fraction.y, a, b, c, d, reverse) + GroundOffset;
                    cellVertices[index] = new Vector3(point.x, y, point.y);
                }

                if (!visible) continue;
                int first = vertices.Count;
                for (int i = 0; i < cellVertices.Length; i++)
                {
                    vertices.Add(visualRoot.InverseTransformPoint(cellVertices[i]));
                    colors.Add(new Color32(255, 255, 255, cellOpacity[i]));
                }
                for (int row = 0; row < subdivisions; row++)
                for (int col = 0; col < subdivisions; col++)
                {
                    int v0 = row * stride + col, v1 = v0 + stride, v2 = v1 + 1, v3 = v0 + 1;
                    if (reverse) { AddFace(v0, v1, v3); AddFace(v1, v2, v3); }
                    else { AddFace(v0, v1, v2); AddFace(v0, v2, v3); }
                }
                void AddFace(int i, int j, int k)
                {
                    if (cellOpacity[i] == 0 && cellOpacity[j] == 0 && cellOpacity[k] == 0) return;
                    indices.Add(first + i);
                    indices.Add(first + j);
                    indices.Add(first + k);
                }
            }

            if (indices.Count == 0) return null;
            var mesh = new Mesh { name = "Terrain fitted French entrance" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        static float TriangleHeight(float x, float z, float a, float b, float c, float d, bool reverse)
        {
            if (reverse)
                return x + z <= 1 ? a + (d - a) * x + (b - a) * z :
                    c + (b - c) * (1 - x) + (d - c) * (1 - z);
            return z >= x ? a + (b - a) * z + (c - b) * x :
                a + (d - a) * x + (c - d) * z;
        }

        static float WearOpacity(Vector2 local, Vector2 point, Vector2 plinth, float pathLength, float pathHalfWidth)
        {
            var edge = new Vector2(Mathf.Abs(local.x), Mathf.Abs(local.y)) - plinth;
            float distance = Vector2.Max(edge, Vector2.zero).magnitude + Mathf.Min(0, Mathf.Max(edge.x, edge.y));
            float brokenEdge = Mathf.PerlinNoise(point.x * 1.22f, point.y * 1.22f) - .5f;
            float shade = Mathf.Lerp(.26f, .49f, Mathf.InverseLerp(plinth.y, -plinth.y, local.y));
            float wallWear = shade * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.01f, .74f, distance + brokenEdge * .38f)));

            // French entrances face local -Z. The track widens slightly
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
