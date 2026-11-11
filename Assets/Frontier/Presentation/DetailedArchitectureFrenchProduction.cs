using UnityEngine;
using S = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            bool FrenchProduction => french && entity.def.id is "barracks" or "market" or "stable" or "foundry";

            void FrenchBarracks()
            {
                float hallZ = d * .34f, halfWidth = w * .92f, halfDepth = d * .56f;
                float height = 2.13f + (age - 2) * .065f;
                Hall(new Vector3(0, 0, hallZ), halfWidth, halfDepth, height, age >= 3);
                ReadableEaves085(new Vector3(0, height + .275f, hallZ), halfWidth + .065f, halfDepth + .065f);

                float front = hallZ - halfDepth;
                float gateway = Mathf.Min(.74f, w * .44f);
                float gateTop = height * .70f + .39f;
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * gateway;
                    wall.Box(new Vector3(x, .23f + (gateTop - .23f) * .5f, front - .115f),
                        new Vector3(.18f, gateTop - .23f, .22f), trim);
                    wall.Box(new Vector3(x, .36f, front - .13f), new Vector3(.26f, .26f, .27f), stone);
                }
                roof.Box(new Vector3(0, gateTop, front - .115f), new Vector3(gateway * 2 + .20f, .14f, .34f), trim);
                roof.Box(new Vector3(0, gateTop + .09f, front - .115f),
                    new Vector3(gateway * 2 + .26f, .11f, .40f), roofMat);
                detail.Box(new Vector3(0, gateTop + .24f, front - .050f),
                    new Vector3(.54f, .19f, .11f), wood);
                detail.Box(new Vector3(0, gateTop + .24f, front - .112f),
                    new Vector3(.42f, .11f, .025f), team);

                var yard = BuildingMaterial(S.Stone, new Color(.67f, .60f, .48f));
                ground.Box(new Vector3(0, .232f, -d * .60f), new Vector3(w * 1.80f, .026f, d * .70f), yard);
                float run = d * .76f;
                ground.Box(new Vector3(0, .244f, front - run * .5f),
                    new Vector3(gateway * 1.36f, .016f, run), trim);
                foreach (int side in new[] { -1, 1 })
                    FrenchDrillRack(side * w * .61f, -d * .58f);
                Flag(new Vector3(w * .75f, height + .62f, d * .48f));
            }

            void FrenchDrillRack(float x, float z)
            {
                float span = Mathf.Min(.74f, w * .40f);
                const float rackHeight = 1.04f;
                var rackWood = BuildingMaterial(S.Wood, new Color(.53f, .38f, .24f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float end = x + side * span * .5f;
                    detail.Beam(new Vector3(end, .25f, z - .21f), new Vector3(end, rackHeight, z + .08f),
                        .086f, .085f, wood);
                    detail.Beam(new Vector3(end, .25f, z + .28f), new Vector3(end, rackHeight, z + .08f),
                        .086f, .085f, wood);
                }
                detail.Box(new Vector3(x, rackHeight - .10f, z + .025f), new Vector3(span + .14f, .12f, .13f), rackWood);
                for (int i = -1; i <= 1; i++)
                {
                    float handle = x + i * span * .27f;
                    var knee = new Vector3(handle, 1.14f + .065f * (i + 1), z + .10f);
                    detail.Beam(new Vector3(handle - .05f, .28f, z - .16f), knee, .055f, .063f, rackWood);
                    detail.Beam(knee, knee + new Vector3(.015f, .25f, .085f), .042f, .047f, iron);
                }
            }

            void FrenchMarket()
            {
                float hallZ = d * .48f, halfWidth = w * .83f, halfDepth = d * .40f;
                float height = 1.60f + (age - 1) * .04f;
                Hall(new Vector3(0, 0, hallZ), halfWidth, halfDepth, height);
                ReadableEaves085(new Vector3(0, height + .275f, hallZ), halfWidth + .065f, halfDepth + .065f);

                float aisleHalfWidth = w * .27f;
                float aisleLength = d * .99f;
                ground.Box(new Vector3(0, .238f, d * .08f - aisleLength * .5f),
                    new Vector3(aisleHalfWidth * 2, .026f, aisleLength), trim);
                var rust = ArchitecturalMaterials.Get(S.Cloth, new Color(.69f, .30f, .17f));
                var indigo = ArchitecturalMaterials.Get(S.Cloth, new Color(.23f, .40f, .49f));
                var fruit = ArchitecturalMaterials.Get(S.Cloth, new Color(.80f, .52f, .16f));
                float center = (w * .92f + aisleHalfWidth) * .5f;
                float awningHalfWidth = (w * .92f - aisleHalfWidth) * .5f;
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * center;
                    Material accent = side < 0 ? rust : indigo;
                    FrenchMarketAwning(x, awningHalfWidth, side < 0 ? 1.50f : 1.65f, accent);
                    float counterZ = -d * .54f;
                    detail.Box(new Vector3(x, .68f, counterZ),
                        new Vector3(awningHalfWidth * 1.76f, .12f, .36f), wood);
                    foreach (int end in new[] { -1, 1 })
                        detail.Box(new Vector3(x + end * awningHalfWidth * .70f, .46f, counterZ),
                            new Vector3(.075f, .43f, .27f), wood);
                    for (int basket = -1; basket <= 1; basket++)
                    {
                        float trayWidth = awningHalfWidth * .48f;
                        float trayX = x + basket * trayWidth * 1.18f;
                        var tray = new Vector3(trayX, .74f, counterZ - .03f);
                        Crate(tray, trayWidth, .12f, .29f);
                        for (int piece = 0; piece < 4; piece++)
                            detail.Cylinder(tray + new Vector3((piece % 2 - .5f) * trayWidth * .41f, .15f, (piece / 2 - .5f) * .11f),
                                .039f, .067f, basket == 0 ? canvas : side < 0 ? fruit : leaf, 7);
                    }
                    Barrel(new Vector3(side * w * .77f, .23f, -d * .11f), .14f, .34f);
                }
                Flag(new Vector3(w * .71f, height + .49f, d * .48f));
            }

            void FrenchMarketAwning(float center, float halfWidth, float frontY, Material accent)
            {
                float front = -d * .91f, back = -d * .13f;
                const float rise = .34f;
                foreach (int side in new[] { -1, 1 })
                {
                    float x = center + side * (halfWidth - .04f);
                    wall.Beam(new Vector3(x, .23f, front + .065f),
                        new Vector3(x, frontY, front + .065f), .075f, .075f, wood);
                    wall.Beam(new Vector3(x, .23f, back - .06f),
                        new Vector3(x, frontY + rise, back - .06f), .075f, .075f, wood);
                    wall.Beam(new Vector3(x, frontY - .37f, front + .065f),
                        new Vector3(x, frontY - .055f, front + .35f), .055f, .055f, wood);
                }
                detail.Box(new Vector3(center, frontY - .044f, front + .065f),
                    new Vector3(halfWidth * 2, .060f, .065f), wood);

                const int bands = 7;
                Vector3 ClothPoint(float x, float fraction) => new Vector3(x,
                    frontY + rise * fraction - .10f * Mathf.Sin(Mathf.PI * fraction),
                    Mathf.Lerp(front, back, fraction));
                for (int band = 0; band < bands; band++)
                {
                    float x0 = center + Mathf.Lerp(-halfWidth, halfWidth, band / (float)bands);
                    float x1 = center + Mathf.Lerp(-halfWidth, halfWidth, (band + 1f) / bands);
                    var cloth = band % 2 == 0 ? canvas : accent;
                    for (int section = 0; section < 4; section++)
                    {
                        float t0 = section / 4f, t1 = (section + 1) / 4f;
                        var a = ClothPoint(x0, t0);
                        var b = ClothPoint(x0, t1);
                        var c = ClothPoint(x1, t1);
                        var e = ClothPoint(x1, t0);
                        roof.Quad(a, b, c, e, cloth);
                        roof.Quad(e, c, b, a, cloth);
                    }
                    var left = new Vector3(x0, frontY, front);
                    var right = new Vector3(x1, frontY, front);
                    var hem = new Vector3((x0 + x1) * .5f, frontY - .155f, front - .026f);
                    var leftHem = left + new Vector3(0, -.075f, -.014f);
                    var rightHem = right + new Vector3(0, -.075f, -.014f);
                    roof.Quad(leftHem, left, right, rightHem, cloth);
                    roof.Triangle(leftHem, rightHem, hem, cloth);
                    roof.Quad(rightHem, right, left, leftHem, cloth);
                    roof.Triangle(hem, rightHem, leftHem, cloth);
                }
            }
        }
    }
}
