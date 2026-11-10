using UnityEngine;

namespace Frontier
{
    // Presentation-only opacity field. Fade into known terrain over several
    // cells, retaining an opaque apron around every unknown cell for bilinear
    // sampling. Entity eligibility and the simulation visibility never change.
    internal sealed class FogVeil113
    {
        internal const int Cells = 128;
        private const int Scale = 4;
        private const int Radius = 3;
        private const int Diameter = Radius * 2 + 1;
        internal const int Resolution = Cells * Scale;
        internal static readonly Color32 Colour = new Color32(12, 21, 25, 255);
        private static readonly byte[,] unknownWeights = Weights(2.85f, .21f);
        private static readonly byte[,] exploredWeights = Weights(1.6f, .18f);
        private readonly Color32[] pixels = new Color32[Resolution * Resolution];
        private readonly byte[] neighbours = new byte[Diameter * Diameter];

        internal void Upload(Texture2D texture, Color32[] cells)
        {
            for (int z = 0; z <= Cells; z++)
            for (int x = 0; x <= Cells; x++)
            {
                int cellX = Mathf.Min(x, Cells - 1), cellZ = Mathf.Min(z, Cells - 1);
                byte opacity = cells[cellX + cellZ * Cells].a;
                bool blend = opacity != 255 && ReadNeighbours(cells, x, z, opacity);
                int left = x * Scale - Scale / 2, bottom = z * Scale - Scale / 2;
                for (int subZ = Mathf.Max(0, -bottom); subZ < Mathf.Min(Scale, Resolution - bottom); subZ++)
                for (int subX = Mathf.Max(0, -left); subX < Mathf.Min(Scale, Resolution - left); subX++)
                {
                    var colour = Colour;
                    colour.a = blend ? Blend(opacity, subX + subZ * Scale) : opacity;
                    pixels[left + subX + (bottom + subZ) * Resolution] = colour;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        private bool ReadNeighbours(Color32[] cells, int x, int z, byte opacity)
        {
            bool blend = false;
            for (int dz = -Radius; dz <= Radius; dz++)
            for (int dx = -Radius; dx <= Radius; dx++)
            {
                int nx = Mathf.Clamp(x + dx, 0, Cells - 1), nz = Mathf.Clamp(z + dz, 0, Cells - 1);
                byte neighbour = cells[nx + nz * Cells].a;
                neighbours[dx + Radius + (dz + Radius) * Diameter] = neighbour;
                blend |= neighbour > opacity;
            }
            return blend;
        }

        private byte Blend(byte opacity, int sample)
        {
            int strongest = opacity;
            for (int i = 0; i < neighbours.Length; i++)
            {
                byte other = neighbours[i];
                if (other <= strongest) continue;
                int weight = (other == 255 ? unknownWeights : exploredWeights)[sample, i];
                strongest = Mathf.Max(strongest, opacity + (other - opacity) * weight / 255);
            }
            return (byte)strongest;
        }

        private static byte[,] Weights(float reach, float safeBorder)
        {
            var weights = new byte[Scale * Scale, Diameter * Diameter];
            for (int subZ = 0; subZ < Scale; subZ++)
            for (int subX = 0; subX < Scale; subX++)
            {
                float x = (subX + .5f) / Scale - .5f, z = (subZ + .5f) / Scale - .5f;
                for (int dz = -Radius; dz <= Radius; dz++)
                for (int dx = -Radius; dx <= Radius; dx++)
                {
                    float gapX = Mathf.Max(0, Mathf.Abs(x - dx) - .5f), gapZ = Mathf.Max(0, Mathf.Abs(z - dz) - .5f);
                    float gap = Mathf.Sqrt(gapX * gapX + gapZ * gapZ);
                    // A bilinear footprint extends at most sqrt(2)/(2*Scale)
                    // cells across a corner. The .21-cell unknown apron is
                    // wider, so all four taps stay opaque in unknown terrain.
                    float fade = Mathf.InverseLerp(safeBorder, reach, gap);
                    weights[subX + subZ * Scale, dx + Radius + (dz + Radius) * Diameter] =
                        (byte)Mathf.RoundToInt(255 * (1 - Mathf.SmoothStep(0, 1, fade)));
                }
            }
            return weights;
        }
    }
}
