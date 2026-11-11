using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frontier
{
    // Draws a surface a little above the same triangles as the map terrain.
    internal static class TerrainOverlayMesh
    {
        static float CellSize(MapLayout layout) =>
            layout.Id == MapTopology.Winding && !layout.HasScenario ? .5f : 1f;

        public static IEnumerable<Vector2Int> Cells(MapLayout layout, Vector2 min, Vector2 max)
        {
            float size = CellSize(layout);
            int count = Mathf.RoundToInt(128f / size);
            int left = Mathf.Max(0, Mathf.FloorToInt(min.x / size));
            int right = Mathf.Min(count, Mathf.CeilToInt(max.x / size));
            int front = Mathf.Max(0, Mathf.FloorToInt(min.y / size));
            int back = Mathf.Min(count, Mathf.CeilToInt(max.y / size));
            for (int z = front; z < back; z++)
            for (int x = left; x < right; x++)
                yield return new Vector2Int(x, z);
        }

        public static float BankCoverage(MapLayout layout, Vector2 point)
        {
            if (!layout.HasWater) return 1;
            if (layout.IsBridgeApproach(point) || layout.IsBridgeSideBarrier(point)) return 0;
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.20f, .65f, layout.SignedBankDistance(point)));
        }

        public static Mesh Build(MapLayout layout, IEnumerable<Vector2Int> cells,
            Func<Vector2Int, Vector2, float> coverage, string name, float offset, Transform localSpace = null)
        {
            // Subdivide each existing terrain cell along its original diagonal.
            // Sample its triangle planes, including on coarse sculpted slopes.
            float cell = CellSize(layout);
            int subdivisions = cell < 1 ? 2 : 4;
            int stride = subdivisions + 1;
            bool checkDiagonal = !layout.HasScenario && ConfluenceContent082.Applies(layout);
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var indices = new List<int>();
            var cellVertices = new Vector3[stride * stride];
            var cellOpacity = new byte[stride * stride];
            foreach (Vector2Int coordinate in cells)
            {
                Vector2 origin = (Vector2)coordinate * cell;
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
                    float opacity = Mathf.Clamp01(coverage(coordinate, point));
                    if (opacity > 0) opacity *= BankCoverage(layout, point);
                    int index = row * stride + col;
                    cellOpacity[index] = (byte)Mathf.RoundToInt(255 * opacity);
                    visible |= cellOpacity[index] > 0;
                    float y = TriangleHeight(fraction.x, fraction.y, a, b, c, d, reverse) + offset;
                    cellVertices[index] = new Vector3(point.x, y, point.y);
                }

                if (!visible) continue;
                int first = vertices.Count;
                for (int i = 0; i < cellVertices.Length; i++)
                {
                    vertices.Add(localSpace == null ? cellVertices[i] : localSpace.InverseTransformPoint(cellVertices[i]));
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
            var mesh = new Mesh
            {
                name = name,
                indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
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
    }
}
