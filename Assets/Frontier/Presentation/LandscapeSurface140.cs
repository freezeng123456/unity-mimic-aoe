using UnityEngine;

namespace Frontier
{
    internal static class LandscapeSurface140
    {
        private static Texture2D grass, grassNormal, soil, soilNormal;

        internal static void Apply(Material material)
        {
            if (material == null || !material.HasProperty("_SurfaceStrength")) return;
            if (grass == null) grass = Resources.Load<Texture2D>("Environment140/GrassAlbedo");
            if (grassNormal == null) grassNormal = Resources.Load<Texture2D>("Environment140/GrassNormal");
            if (soil == null) soil = Resources.Load<Texture2D>("Environment140/SoilAlbedo");
            if (soilNormal == null) soilNormal = Resources.Load<Texture2D>("Environment140/SoilNormal");
            material.SetFloat("_SurfaceStrength", 0);
            if (grass == null || grassNormal == null || soil == null || soilNormal == null) return;

            material.SetTexture("_SurfaceGrass", grass);
            material.SetTexture("_SurfaceGrassNormal", grassNormal);
            material.SetTexture("_SurfaceSoil", soil);
            material.SetTexture("_SurfaceSoilNormal", soilNormal);
            material.SetFloat("_SurfaceGrassMetres", 40);
            material.SetFloat("_SurfaceSoilMetres", 9);
            material.SetColor("_SurfaceGrassTint", new Color(.88f, 1.00f, 1.04f));
            material.SetFloat("_SurfaceNormalStrength", .32f);
            material.SetFloat("_SurfaceSoilDetail", .30f);
            material.SetFloat("_SurfaceStrength", 1);
        }
    }
}
