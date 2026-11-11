using System.Collections.Generic;
using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    // Serialized bases keep the URP map variants available in player builds.
    // Variants share textures and preserve the tint chosen by the model builder.
    internal static class ScannedBuildingMaterials
    {
        private static readonly Dictionary<Surface, Material> Bases = new Dictionary<Surface, Material>();
        private static readonly Dictionary<(Surface, Color32), Material> Tinted =
            new Dictionary<(Surface, Color32), Material>();

        public static Material Get(Surface surface, Color tint)
        {
            if (surface is not (Surface.Plaster or Surface.Slate or Surface.Stone or Surface.Wood))
                return ArchitecturalMaterials.Get(surface, tint);
            var key = (surface, (Color32)tint);
            if (Tinted.TryGetValue(key, out var material) && material != null)
                return material;
            if (!Bases.TryGetValue(surface, out var basis))
                Bases.Add(surface, basis = Resources.Load<Material>("Architecture151/" + surface));
            if (basis == null) return ArchitecturalMaterials.Get(surface, tint);
            material = new Material(basis)
            {
                name = basis.name + " / " + ColorUtility.ToHtmlStringRGBA(tint),
                color = tint
            };
            Tinted[key] = material;
            return material;
        }
    }
}
