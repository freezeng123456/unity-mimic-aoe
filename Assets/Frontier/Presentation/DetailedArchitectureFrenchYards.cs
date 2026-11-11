using UnityEngine;
using S = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            const float YardFloor = .23f;

            void FrenchStable()
            {
                float halfWidth = w * .88f, halfDepth = d * .58f, centerZ = d * .29f;
                float front = centerZ - halfDepth, back = centerZ + halfDepth;
                float height = 1.74f + .035f * (age - 2);
                float eave = YardFloor + height, rise = Mathf.Min(.74f, halfDepth * .77f);
                var basePoint = new Vector3(0, 0, centerZ);
                var straw = ArchitecturalMaterials.Get(S.Earth, new Color(.75f, .56f, .25f));
                var strawLight = ArchitecturalMaterials.Get(S.Earth, new Color(.85f, .68f, .37f));

                wall.Box(new Vector3(0, YardFloor + height * .5f, back - .06f),
                    new Vector3(halfWidth * 2, height, .16f), facade);
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * (halfWidth - .07f);
                    wall.Box(new Vector3(x, YardFloor + height * .5f, centerZ + halfDepth * .30f),
                        new Vector3(.15f, height, halfDepth * 1.40f), facade);
                    detail.Box(new Vector3(x, YardFloor + .28f, centerZ + halfDepth * .25f),
                        new Vector3(.17f, .55f, halfDepth * 1.51f), wood);
                }

                foreach (int post in new[] { -1, 0, 1 })
                {
                    float x = post * (halfWidth - .07f);
                    wall.Box(new Vector3(x, YardFloor + height * .5f, front),
                        new Vector3(.14f, height, .16f), wood);
                    wall.Box(new Vector3(x, YardFloor + .08f, front), new Vector3(.21f, .16f, .24f), stone);
                    if (post <= 0) StableBrace(x, 1);
                    if (post >= 0) StableBrace(x, -1);
                }
                wall.Box(new Vector3(0, eave - .075f, front), new Vector3(halfWidth * 2.06f, .17f, .19f), wood);
                FrenchYardRoof(new Vector3(0, eave + .04f, centerZ), halfWidth, halfDepth, rise, wood);
                AddFrenchHallConstruction(basePoint, halfWidth, halfDepth, height, rise,
                    openFront: true, crosswiseRidge: true);

                var yardStone = BuildingMaterial(S.Stone, new Color(.65f, .57f, .43f));
                ground.Box(new Vector3(0, .232f, -d * .59f), new Vector3(w * 1.82f, .024f, d * .75f), yardStone);
                float fenceStart = -d * .90f;
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * w * .86f;
                    foreach (float z in new[] { fenceStart, Mathf.Lerp(fenceStart, front, .56f), front })
                        detail.Box(new Vector3(x, .57f, z), new Vector3(.095f, .66f, .10f), wood);
                    foreach (float y in new[] { .47f, .71f })
                        detail.Beam(new Vector3(x, y, fenceStart), new Vector3(x, y, front),
                            .065f, .057f, wood);
                }
                Trough(new Vector3(-w * .55f, YardFloor, -d * .71f), Mathf.Min(.75f, w * .58f), .27f);
                for (int bale = 0; bale < 3; bale++)
                {
                    float x = w * .53f - (bale == 1 ? .32f : 0);
                    float y = .37f + (bale == 2 ? .22f : 0);
                    float z = centerZ + (bale == 1 ? -.17f : .08f);
                    var rotation = Quaternion.Euler(0, (bale - 1) * 11f, 0);
                    detail.Box(new Vector3(x, y, z), new Vector3(.38f, .23f, .31f),
                        bale == 2 ? strawLight : straw, rotation);
                    foreach (int side in new[] { -1, 1 })
                        detail.Box(new Vector3(x, y, z) + rotation * new Vector3(side * .105f, .003f, 0),
                            new Vector3(.023f, .237f, .322f), wood, rotation);
                }
                Flag(new Vector3(w * .71f, eave + rise * .39f, centerZ + halfDepth * .31f));

                void StableBrace(float x, int side)
                {
                    wall.Beam(new Vector3(x, eave - .41f, front), new Vector3(x + side * .31f, eave - .12f, front),
                        .082f, .073f, wood);
                }
            }

            void FrenchFoundry()
            {
                float halfWidth = w * .88f, halfDepth = d * .58f, centerZ = d * .27f;
                float front = centerZ - halfDepth, back = centerZ + halfDepth;
                float height = 2.15f + .045f * (age - 3);
                float eave = YardFloor + height, rise = Mathf.Min(.73f, halfDepth * .72f);
                float opening = Mathf.Min(.61f, halfWidth * .57f);
                const float spring = 1.13f, archRise = .51f, archDepth = .19f;
                var brick = ArchitecturalMaterials.Get(S.Brick, new Color(.49f, .29f, .21f));
                var ironBrick = ArchitecturalMaterials.Get(S.Brick, new Color(.34f, .23f, .18f));
                var wallTint = BuildingMaterial(S.Plaster, new Color(.71f, .63f, .52f));
                var stoneTint = BuildingMaterial(S.Stone, new Color(.67f, .60f, .50f));

                wall.Box(new Vector3(0, YardFloor + height * .5f, back - .07f),
                    new Vector3(halfWidth * 2, height, .17f), wallTint);
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * (halfWidth - .07f);
                    wall.Box(new Vector3(x, YardFloor + height * .5f, centerZ),
                        new Vector3(.16f, height, halfDepth * 2), wallTint);
                    wall.Box(new Vector3(x, YardFloor + .18f, centerZ),
                        new Vector3(.20f, .36f, halfDepth * 2), stone);
                    float jambWidth = halfWidth - opening;
                    wall.Box(new Vector3(side * (opening + jambWidth * .5f), YardFloor + height * .5f, front + .04f),
                        new Vector3(jambWidth, height, archDepth), wallTint);
                }
                const float border = .16f;
                const int segments = 12;
                float archFront = front - .19f;
                Vector3 depth = Vector3.forward * .19f;
                foreach (int side in new[] { -1, 1 })
                    wall.Box(new Vector3(side * (opening + border * .5f), YardFloor + spring * .5f, archFront + .095f),
                        new Vector3(border, spring, .19f), stoneTint);
                for (int section = 0; section < segments; section++)
                {
                    Vector3 a = ArchPoint(section, 0);
                    Vector3 b = ArchPoint(section + 1, 0);
                    Vector3 outerA = ArchPoint(section, border), outerB = ArchPoint(section + 1, border);
                    Material block = section % 3 == 1 ? trim : stoneTint;
                    wall.Quad(a, outerA, outerB, b, block);
                    wall.Quad(b + depth, outerB + depth, outerA + depth, a + depth, block);
                    wall.Quad(a, b, b + depth, a + depth, block);
                    wall.Quad(outerA, outerA + depth, outerB + depth, outerB, block);

                    // The wall fills the region above the opening behind the stone ring.
                    Vector3 inset = Vector3.forward * .135f;
                    var aTop = new Vector3(a.x, eave, a.z) + inset;
                    var bTop = new Vector3(b.x, eave, b.z) + inset;
                    wall.Quad(a + inset, aTop, bTop, b + inset, wallTint);
                    wall.Quad(b + inset + depth, bTop + depth, aTop + depth, a + inset + depth, wallTint);
                }
                wall.Box(new Vector3(0, YardFloor + spring + archRise + .095f, archFront + .074f),
                    new Vector3(.18f, .24f, .19f), trim);
                detail.Box(new Vector3(0, YardFloor + .93f, back - .21f), new Vector3(opening * 1.82f, 1.86f, .12f), dark);
                var hearth = ArchitecturalMaterials.Get(S.Metal, new Color(.59f, .22f, .082f));
                detail.Box(new Vector3(-opening * .43f, YardFloor + .22f, centerZ + .10f),
                    new Vector3(opening * .78f, .44f, .45f), ironBrick);
                detail.Box(new Vector3(-opening * .43f, YardFloor + .449f, centerZ + .10f),
                    new Vector3(opening * .65f, .032f, .33f), hearth);

                FrenchYardRoof(new Vector3(0, eave + .04f, centerZ), halfWidth, halfDepth, rise, brick);
                AddFrenchHallConstruction(new Vector3(0, 0, centerZ), halfWidth, halfDepth, height, rise, crosswiseRidge: true);
                foreach (int side in new[] { -1, 1 })
                {
                    float shaftWidth = side < 0 ? .48f : .39f;
                    float baseY = eave + .20f, topY = eave + rise + (side < 0 ? 1.13f : .78f);
                    var shaft = new Vector3(side * halfWidth * .65f, baseY, centerZ + halfDepth * .56f);
                    float shaftHeight = topY - baseY;
                    roof.Box(shaft + Vector3.up * (shaftHeight * .5f),
                        new Vector3(shaftWidth, shaftHeight, shaftWidth), brick);
                    roof.Box(shaft + Vector3.up * (shaftHeight - .11f),
                        new Vector3(shaftWidth + .10f, .13f, shaftWidth + .10f), ironBrick);
                    roof.Box(shaft + Vector3.up * shaftHeight, new Vector3(shaftWidth + .15f, .12f, shaftWidth + .15f), stoneTint);
                    roof.Box(shaft + Vector3.up * (shaftHeight + .07f),
                        new Vector3(shaftWidth * .65f, .025f, shaftWidth * .65f), dark);
                }

                var paving = BuildingMaterial(S.Stone, new Color(.56f, .52f, .45f));
                float apronDepth = d * .63f;
                ground.Box(new Vector3(0, .234f, front - apronDepth * .49f),
                    new Vector3(w * 1.83f, .027f, apronDepth), paving);
                Wheel(new Vector3(-w * .65f, .59f, -d * .67f), .34f);
                Crate(new Vector3(w * .61f, YardFloor, -d * .68f), .43f, .29f, .42f);
                Barrel(new Vector3(w * .65f, YardFloor, -d * .39f), .16f, .43f);
                Flag(new Vector3(w * .70f, eave + .16f, centerZ - halfDepth * .57f));

                Vector3 ArchPoint(int segment, float thickness)
                {
                    float angle = Mathf.PI * (1f - segment / (float)segments);
                    return new Vector3(Mathf.Cos(angle) * (opening + thickness),
                        YardFloor + spring + Mathf.Sin(angle) * (archRise + thickness), archFront);
                }
            }

            void FrenchYardRoof(Vector3 center, float halfWidth, float halfDepth, float rise, Material gable)
            {
                float roofWidth = halfWidth + .065f, roofDepth = halfDepth + .085f;
                ReadableEaves085(center, roofWidth, roofDepth);
                RoofFrustum(center, roofWidth, roofDepth, roofWidth - .045f, .04f, rise, roofMat);
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * (halfWidth + .006f);
                    var a = center + new Vector3(x, -.012f, -halfDepth);
                    var b = center + new Vector3(x, rise - .055f, 0);
                    var c = center + new Vector3(x, -.012f, halfDepth);
                    if (side < 0) roof.Triangle(a, c, b, gable);
                    else roof.Triangle(a, b, c, gable);
                    roof.Beam(a, b, .08f, .073f, wood);
                    roof.Beam(b, c, .08f, .073f, wood);
                }
                roof.Box(center + Vector3.up * (rise + .012f), new Vector3(roofWidth * 1.97f, .052f, .12f), roofMat);
            }
        }
    }
}
