using UnityEngine;

namespace Frontier
{
    internal static class RockSurfaceArt
    {
        internal enum Finish { Outcrop, Slate, Shale, Quartz, Ore }

        private static readonly Material[] Materials = new Material[5];
        private static Texture2D pigment;
        private static Texture2D relief;

        internal static Material MaterialFor(Finish finish)
        {
            if (finish == Finish.Outcrop && AuthoredOutcrop140.Material is Material authored) return authored;
            int index = (int)finish;
            if (Materials[index] != null) return Materials[index];

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                name = "Field stone / " + finish,
                color = finish switch
                {
                    Finish.Outcrop => new Color(.45f, .445f, .38f),
                    Finish.Slate => new Color(.43f, .455f, .425f),
                    Finish.Shale => new Color(.29f, .325f, .315f),
                    Finish.Quartz => new Color(.69f, .64f, .48f),
                    _ => new Color(.79f, .60f, .28f)
                },
                enableInstancing = true
            };
            material.SetFloat("_Smoothness", finish == Finish.Ore ? .37f : finish == Finish.Quartz ? .23f : .11f);
            if (finish == Finish.Ore) material.SetFloat("_Metallic", .26f);
            if (finish is Finish.Outcrop or Finish.Slate or Finish.Shale)
            {
                if (pigment == null) MakeStoneMaps();
                material.SetTexture("_BaseMap", pigment);
                material.SetTexture("_BumpMap", relief);
                material.SetFloat("_BumpScale", .64f);
                material.EnableKeyword("_NORMALMAP");
            }
            return Materials[index] = material;
        }

        internal static void ProjectBeds(Mesh mesh, int phase = 0)
        {
            var vertices = mesh.vertices;
            var uv = new Vector2[vertices.Length];
            // A single oblique projection keeps beds continuous across facets
            // and exposed on both the upper shelves and their side walls.
            for (int i = 0; i < uv.Length; i++)
            {
                var p = vertices[i];
                uv[i] = new Vector2(.54f * (p.x + p.z * .37f) + phase * .31f,
                    .68f * (p.y + p.z * .43f - p.x * .16f) + phase * .17f);
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
        }

        private static void MakeStoneMaps()
        {
            const int size = 128;
            const float turn = Mathf.PI * 2f;
            var color = new Color32[size * size];
            var heights = new float[size * size];
            var normals = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float wash = Mathf.Sin(turn * (u + v * 2)) * Mathf.Sin(turn * (u * 2 - v)) * .5f;
                float grit = Grain(x, y) - .5f;
                float offset = Mathf.Sin(turn * u) * .07f + Mathf.Sin(turn * (u * 3 + v)) * .015f;
                float beds = (v + offset) * 5 + .24f * Mathf.Sin(turn * v) + .13f * Mathf.Sin(turn * (u * 2 - v));
                float seam = Mathf.Repeat(beds, 1f);
                float ledge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.018f, .24f, Mathf.Min(seam, 1 - seam)));
                float fault = Mathf.Repeat(u * 2 + Mathf.Sin(turn * v) * .23f + .13f * Mathf.Sin(turn * (v * 2 + u)), 1);
                float faultFace = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.018f, .08f, Mathf.Min(fault, 1 - fault)));
                float weathering = .74f + .26f * Mathf.Sin(turn * (u * 2 + v)) * Mathf.Sin(turn * (v - u));
                float value = .70f + ledge * .17f * weathering + faultFace * .061f + wash * .19f + grit * .11f;
                int index = x + y * size;
                color[index] = new Color(value + wash * .045f, value, value - wash * .036f);
                heights[index] = ledge * .38f * weathering + faultFace * .15f + wash * .28f + grit * .036f;
            }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = heights[(x + 1) % size + y * size] - heights[(x + size - 1) % size + y * size];
                float dy = heights[x + (y + 1) % size * size] - heights[x + (y + size - 1) % size * size];
                var n = new Vector3(-dx * 1.8f, -dy * 1.8f, 1f).normalized * .5f + Vector3.one * .5f;
                normals[x + y * size] = new Color(n.x, n.y, n.z);
            }
            pigment = StoneMap("Rock weathered beds and fractures", color, false);
            relief = StoneMap("Rock bed and fracture relief", normals, true);

            Texture2D StoneMap(string name, Color32[] pixels, bool linear)
            {
                var map = new Texture2D(size, size, TextureFormat.RGBA32, true, linear)
                {
                    name = name,
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Trilinear,
                    anisoLevel = 4
                };
                map.SetPixels32(pixels);
                map.Apply(true, true);
                return map;
            }
        }

        private static float Grain(int x, int y)
        {
            unchecked
            {
                uint bits = ((uint)x * 0x9e3779b9u) ^ ((uint)y * 0x85ebca6bu);
                bits = (bits ^ (bits >> 16)) * 0x7feb352du;
                return ((bits ^ (bits >> 15)) & 0xffffu) / 65535f;
            }
        }
    }
}
