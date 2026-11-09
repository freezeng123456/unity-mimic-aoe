using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static partial class DetailedUnits
    {
        enum UnitFinish { Plain, Cloth, Leather, Wood, Steel, Brass, Lacquer }

        const int SwatchSize = 16;
        const int SwatchInset = 2;
        const int SwatchesAcross = 64;
        const int AtlasSize = SwatchSize * SwatchesAcross;

        static readonly Dictionary<(Color32, UnitFinish), int> palette = new Dictionary<(Color32, UnitFinish), int>();
        static readonly UnitFinish[] swatchFinishes = new UnitFinish[SwatchesAcross * SwatchesAcross];
        static readonly Color[] albedoTile = new Color[SwatchSize * SwatchSize];
        static Texture2D atlas;
        static Material material, metalMaterial;
        static bool atlasDirty;

        // Authored detail meshes carry their palette swatch in UV0 before the rig bake.
        static Vector2 PaletteUV(Color color) => PaletteUV(color, SurfaceFinish(string.Empty, color));

        static Vector2 PaletteUV(Color color, UnitFinish finish)
        {
            if (atlas == null)
            {
                palette.Clear();
                // End mip generation while each swatch still has a four-texel square
                // and its own gutter. Team colours never filter into adjacent swatches.
                atlas = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, 3, false)
                {
                    name = "Unit fabric, grain and metal colour",
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    name = "Original unit surface atlas",
                    color = Color.white,
                    mainTexture = atlas,
                    enableInstancing = true
                };
                material.SetFloat("_Smoothness", .19f);
                metalMaterial = new Material(material) { name = "Original unit forged metal atlas" };
                metalMaterial.SetFloat("_Metallic", .32f);
                metalMaterial.SetFloat("_Smoothness", .48f);
            }
            var key = ((Color32)color, finish);
            if (!palette.TryGetValue(key, out int index))
            {
                index = palette.Count;
                if (index >= SwatchesAcross * SwatchesAcross)
                    throw new InvalidOperationException("Original unit palette exhausted");
                palette.Add(key, index);
                swatchFinishes[index] = finish;
                WriteUnitSwatch(index, color, finish);
            }
            return new Vector2((index % SwatchesAcross + .5f) / SwatchesAcross,
                (index / SwatchesAcross + .5f) / SwatchesAcross);
        }

        static UnitFinish FinishAt(Vector2 center)
        {
            int index = (int)(center.y * SwatchesAcross) * SwatchesAcross + (int)(center.x * SwatchesAcross);
            return swatchFinishes[index];
        }

        static void UploadUnitAtlas()
        {
            if (!atlasDirty) return;
            atlas.Apply(true, false);
            atlasDirty = false;
        }

        static void WriteUnitSwatch(int index, Color color, UnitFinish finish)
        {
            for (int row = 0; row < SwatchSize; row++)
            for (int column = 0; column < SwatchSize; column++)
            {
                const float span = SwatchSize - 2 * SwatchInset - 1;
                float x = Mathf.Clamp01((column - SwatchInset) / span);
                float y = Mathf.Clamp01((row - SwatchInset) / span);
                float tone = UnitSurfaceTone(finish, x, y);
                int pixel = row * SwatchSize + column;
                albedoTile[pixel] = new Color(color.r * tone, color.g * tone, color.b * tone, color.a);
            }
            int xStart = index % SwatchesAcross * SwatchSize;
            int yStart = index / SwatchesAcross * SwatchSize;
            atlas.SetPixels(xStart, yStart, SwatchSize, SwatchSize, albedoTile);
            atlasDirty = true;
        }

        static float UnitSurfaceTone(UnitFinish finish, float x, float y)
        {
            float variation = Mathf.PerlinNoise(x * 3.4f + 3.2f, y * 3.1f + 8.5f) - .5f;
            float fine = Mathf.PerlinNoise(x * 10.8f + 7.2f, y * 10.4f + 2.8f) - .5f;
            float edge = Mathf.Pow(Mathf.Abs(x * 2f - 1f), 3);
            switch (finish)
            {
                case UnitFinish.Cloth:
                    float fibres = Mathf.Sin(x * 21f + y * .8f) * Mathf.Cos(y * 19f + x * .6f);
                    return .99f + variation * .30f + fibres * .12f;
                case UnitFinish.Leather:
                    return .95f + variation * .43f + fine * .20f + edge * .18f;
                case UnitFinish.Wood:
                    float grain = Mathf.Sin(x * 25f + variation * 2f) * .20f;
                    return .99f + variation * .24f + grain;
                case UnitFinish.Steel:
                    return 1.04f + variation * .26f + edge * .38f;
                case UnitFinish.Brass:
                    return 1.04f + variation * .32f + edge * .28f;
                case UnitFinish.Lacquer:
                    return 1.01f + variation * .29f + edge * .24f;
                default:
                    return 1f + variation * .10f;
            }
        }

        static UnitFinish SurfaceFinish(string part, Color color)
        {
            // Source parts are named for their physical construction. Keep team markings
            // and the shared colour constants for authored detail meshes deterministic.
            if (part.Contains("team ") || color == Linen) return UnitFinish.Cloth;
            if (color == Brass || part.Contains("brass") || part.Contains("bronze") ||
                part.Contains("gilt") || part.Contains("gold")) return UnitFinish.Brass;
            if (part.Contains("lacquer") || part.Contains("kabuto") || part.Contains("jingasa")) return UnitFinish.Lacquer;
            if (part.Contains("wood") || part.Contains("stock") || part.Contains("shaft") ||
                part.Contains("haft") || part.Contains("bow limb") || part.Contains("bamboo")) return UnitFinish.Wood;
            if (color == Leather || part.Contains("leather") || part.Contains("boot") || part.Contains("saddle seat") ||
                part.Contains("rein") || part.Contains("pouch") || part.Contains("noseband") || part.Contains("sandal") ||
                part.Contains("wrapped grip")) return UnitFinish.Leather;
            if (part.Contains("nasal bridge")) return UnitFinish.Plain;
            if (color == Steel || part.Contains("steel") || part.Contains("blade") || part.Contains("forged") ||
                part.Contains("barrel") || part.Contains("muzzle") || part.Contains("helmet") ||
                part.Contains("lamellar") || part.Contains("armored") || part.Contains("iron")) return UnitFinish.Steel;
            if (color == Skin || color == Dark || part.Contains("skin") || part.Contains("hair") || part.Contains("mane") ||
                part.Contains("jaw") || part.Contains("eye") || part.Contains("face") || part.Contains("hand") ||
                part.Contains("hoof") || part.Contains("nose") || part.Contains("equine") ||
                part.Contains("croup") || part.Contains("anatomical neck")) return UnitFinish.Plain;
            return UnitFinish.Cloth;
        }

        readonly struct UnitSurfaceProjection
        {
            readonly Vector3 center, inverseSize;

            public UnitSurfaceProjection(Bounds bounds)
            {
                center = bounds.center;
                Vector3 size = bounds.size;
                float floor = Mathf.Max(.001f, Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * .15f);
                inverseSize = new Vector3(1f / Mathf.Max(size.x, floor), 1f / Mathf.Max(size.y, floor),
                    1f / Mathf.Max(size.z, floor));
            }

            public Vector2 Offset(Vector3 point, UnitFinish finish)
            {
                Vector3 p = Vector3.Scale(point - center, inverseSize);
                // A diagonal projection gives fabric and leather uninterrupted coordinates
                // around curved seams. Grain follows the longest axis of the wooden part.
                if (finish == UnitFinish.Wood)
                {
                    if (inverseSize.z < inverseSize.y && inverseSize.z < inverseSize.x)
                        p = new Vector3(p.x, p.z, p.y);
                    else if (inverseSize.x < inverseSize.y)
                        p = new Vector3(p.z, p.x, p.y);
                }
                const float usable = (SwatchSize - SwatchInset * 2 - 1) / (float)AtlasSize;
                return new Vector2((p.x + p.z * .65f) / 1.65f, (p.y - p.z * .3f) / 1.3f) * usable;
            }
        }
    }
}
