using UnityEngine;

namespace Frontier
{
    // Use the same cutout branches as the resource trees. Each spray is added
    // to its host's mesh, so picking, construction and fog need no extra proxy.
    internal static class SettlementPlanting
    {
        static Material leaves, flowers;
        static bool loaded;
        static readonly int[] Face = { 0,1,2,0,2,3 };
        // Top-left and lower centre sprays in the existing two-row atlas.
        static readonly Vector2[][] Atlas =
        {
            new[] {new Vector2(.02f,.51f),new Vector2(.02f,.99f),new Vector2(.245f,.99f),new Vector2(.245f,.51f)},
            new[] {new Vector2(.52f,.02f),new Vector2(.52f,.48f),new Vector2(.75f,.48f),new Vector2(.75f,.02f)}
        };

        static Material Branches(bool pink)
        {
            if (!loaded)
            {
                leaves = Resources.Load<Material>("Environment142/Leaves");
                loaded = true;
            }
            if (!pink || leaves == null) return leaves;
            if (flowers != null) return flowers;
            flowers = new Material(leaves) { name = "Flowering orchard sprays" };
            flowers.SetFloat("_Hue", .215f);
            flowers.SetFloat("_Saturation", .59f);
            flowers.SetFloat("_Value", 2.6f);
            return flowers;
        }

        public static void Spray(ArchitecturalGeometry batch, Vector3 foot, float span, float height,
            int seed, int count, bool flowering = false)
        {
            var cover = Branches(flowering);
            if (cover == null) return;
            // A loose spiral of canted branches gives both the overhead and
            // low camera an irregular silhouette. Span is a hard radial limit.
            for (int k = 0; k < count; k++)
            {
                float theta = seed * .631f + 2.39996f * k;
                var outwards = new Vector3(Mathf.Cos(theta), 0, Mathf.Sin(theta));
                float reach = .34f + .51f * ((k * 7 + seed) & 7) / 7;
                var across = new Vector3(-outwards.z, 0, outwards.x) * (span * .47f);
                var sprout = outwards * (span * reach) + Vector3.up * (height * (1.23f - .75f * reach));
                var lower = foot + outwards * (span * .045f);
                var top = lower + sprout;
                var n = Vector3.Cross(sprout, across).normalized;
                batch.AddSurface(new[] {lower-across,top-across,top+across,lower+across},
                    new[] {n,n,n,n},Atlas[k & 1],Face,cover);
            }
        }
    }
}
