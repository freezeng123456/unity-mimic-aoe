using UnityEngine;
using S = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            bool DutchSettlementBuilding => dutch && entity.def.id is "house" or "town" or "market" or "bank";

            void DutchHouse()
            {
                float half = w * .69f, depth = d * .72f, z = d * .10f;
                float eave = 1.88f + (age - 1) * .075f, rise = .89f + (age - 1) * .042f;
                float front = z - depth;
                DutchMasonryShell(0, z, half, depth, eave);
                Door(new Vector3(-half * .57f, .23f, front - .032f), .36f, .87f, 0, false);
                Steps(new Vector3(-half * .57f, .23f, front - .20f), .64f, .38f);
                Window(new Vector3(half * .48f, .87f, front - .034f), .43f, .43f, 0, false);
                foreach (int side in new[] { -1, 1 })
                {
                    Window(new Vector3(side * half * .51f, eave - .43f, front - .038f), .34f, .49f, 0, false);
                    Window(new Vector3(side * (half + .035f), eave - .43f, z + .21f), .37f, .48f, side < 0 ? 90 : -90, false);
                }
                Window(new Vector3(0, eave + rise * .32f, front - .097f), .30f, .34f, 0, false);
                DutchGabledRoof(new Vector3(0, eave, z), half + .055f, depth, rise);
                var steppedGables = new ArchitecturalGeometry();
                const int steps = 6;
                foreach (int side in new[] { -1, 1 })
                for (int step = 0; step < steps; step++)
                {
                    float width = 2 * (half + .08f) * (1 - step / (float)steps);
                    float tier = (rise + .13f) / steps;
                    float edge = z + side * (depth + .027f);
                    steppedGables.Box(new Vector3(0, eave + (step + .5f) * tier, edge),
                        new Vector3(width, tier + .008f, .12f), facade);
                    // Leave the central brick face uninterrupted up to the coping.
                    foreach (int end in new[] { -1, 1 })
                        steppedGables.Box(new Vector3(end * (width * .5f - .081f), eave + (step + 1) * tier, edge),
                            new Vector3(.19f, .057f, .16f), trim);
                }
                Feature(steppedGables, "Brick stair gables", 2);
                float ridge = eave + rise;
                roof.Beam(new Vector3(0, ridge + .03f, front - .02f),
                    new Vector3(0, ridge + .03f, front - .31f), .09f, .08f, wood);
                detail.Beam(new Vector3(0, ridge, front - .30f), new Vector3(0, ridge - .24f, front - .30f), .023f, .023f, iron);
                FlowerBox(new Vector3(half * .47f, .55f, front - .122f));
                Barrel(new Vector3(w * .79f, .23f, front - .14f), .13f, .36f);
                Flag(new Vector3(w * .57f, eave - .035f, d * .52f));
                AddHallConstruction(new Vector3(0, 0, z), half, depth, eave - .23f, rise);
            }

            void DutchBank()
            {
                float half = w * .88f, depth = d * .72f, z = d * .095f;
                float eave = 2.13f + (age - 1) * .065f, rise = .82f;
                float front = z - depth;
                DutchMasonryShell(0, z, half, depth, eave);
                var slate = BuildingMaterial(S.Slate, new Color(.25f, .29f, .32f));
                DutchGabledRoof(new Vector3(0, eave, z), half + .04f, depth, rise, slate);
                var bell = new ArchitecturalGeometry();
                foreach (int side in new[] { -1, 1 })
                {
                    float edge = z + side * (depth + .036f);
                    const int tiers = 16;
                    // Paired curves form the shoulders of the bell gable.
                    float Width(float t)
                    {
                        float curved = (1 - Mathf.SmoothStep(0, 1, t)) * .72f + .23f;
                        float peaked = Mathf.Clamp01((1f - t) / .18f);
                        return half * curved * Mathf.Lerp(.08f, 1, peaked);
                    }
                    for (int i = 0; i < tiers; i++)
                    {
                        float low = i / (float)tiers, high = (i + 1) / (float)tiers;
                        float bottom = Width(low), top = Width(high);
                        float y0 = eave + low * 1.14f, y1 = eave + high * 1.14f;
                        var a = new Vector3(-side * bottom, y0, edge);
                        var b = new Vector3(-side * top, y1, edge);
                        var c = new Vector3(side * top, y1, edge);
                        var e = new Vector3(side * bottom, y0, edge);
                        var normal = side * Vector3.forward;
                        var thickness = normal * .095f;
                        BrickFace(e, c, b, a, normal);
                        BrickFace(a - thickness, b - thickness, c - thickness, e - thickness, -normal);

                        void BrickFace(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth, Vector3 direction)
                        {
                            bell.AddSurface(new[] { first, second, third, fourth },
                                new[] { direction, direction, direction, direction },
                                new[] { new Vector2(first.x, first.y), new Vector2(second.x, second.y),
                                    new Vector2(third.x, third.y), new Vector2(fourth.x, fourth.y) },
                                new[] { 0, 1, 2, 0, 2, 3 }, facade);
                        }
                        foreach (int edgeSide in new[] { -1, 1 })
                            bell.Beam(new Vector3(edgeSide * bottom, y0, edge + side * .008f),
                                new Vector3(edgeSide * top, y1, edge + side * .008f), .075f, .11f, trim);
                    }
                    bell.Box(new Vector3(0, eave + 1.164f, edge), new Vector3(.24f, .068f, .17f), trim);
                }
                Feature(bell, "Counting house bell gables", 2);

                // The stone portal and golden scales read from the normal game camera.
                Door(new Vector3(0, .23f, front - .034f), .57f, 1.10f, 0, false);
                detail.Arch(new Vector3(0, .235f, front - .088f), .72f, 1.01f, .28f, .11f, .18f, trim, 14);
                Steps(new Vector3(0, .24f, front - .21f), 1.01f, .45f);
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * half * .69f;
                    Window(new Vector3(x, 1.07f, front - .036f), .37f, .55f, 0, true);
                    Window(new Vector3(x, eave - .35f, front - .036f), .38f, .43f, 0, false);
                    Window(new Vector3(side * (half + .038f), eave - .58f, z + .37f), .41f, .65f, side < 0 ? 90 : -90, false);
                }
                var sign = new ArchitecturalGeometry();
                var plate = new Vector3(0, eave + .39f, front - .066f);
                sign.Cylinder(plate, .27f, .071f, dark, 22, Quaternion.Euler(90, 0, 0));
                var scale = plate - Vector3.forward * .05f;
                sign.Beam(scale + Vector3.down * .155f, scale + Vector3.up * .17f, .042f, .044f, brass);
                sign.Beam(scale + new Vector3(-.184f, .082f, 0), scale + new Vector3(.184f, .082f, 0), .038f, .038f, brass);
                foreach (int side in new[] { -1, 1 })
                {
                    var hook = scale + new Vector3(side * .15f, .064f, 0);
                    sign.Beam(hook, hook + new Vector3(-.060f, -.13f, 0), .017f, .017f, brass);
                    sign.Beam(hook, hook + new Vector3(.060f, -.13f, 0), .017f, .017f, brass);
                    sign.Cylinder(hook + Vector3.down * .135f, .071f, .023f, brass, 12);
                }
                Feature(sign, "Gilded merchant balance", 3);
                Flag(new Vector3(w * .82f, eave, d * .47f));
                AddHallConstruction(new Vector3(0, 0, z), half, depth, eave - .23f, rise);
            }

            void DutchTown()
            {
                float half = w * .87f, depth = d * .70f, z = d * .11f;
                float eave = 2.64f + (age - 1) * .08f, front = z - depth;
                DutchMasonryShell(0, z, half, depth, eave);
                var center = new Vector3(0, 0, front - .10f);
                wall.Box(center + Vector3.up * ((eave + .23f) * .5f),
                    new Vector3(half * .80f, eave - .23f, .21f), trim);
                Door(center + new Vector3(0, .23f, -.116f), .73f, 1.12f, 0, true);
                Steps(center + new Vector3(0, .24f, -.28f), 1.46f, .55f);
                for (int i = -2; i <= 2; i++)
                {
                    float x = i * half * .38f;
                    Window(new Vector3(x, eave - .45f, front - (i == 0 ? .242f : .037f)), .41f, .62f, 0, true);
                    if (i != 0)
                        Window(new Vector3(x, .91f, front - .037f), .42f, .52f, 0, false);
                }
                foreach (int side in new[] { -1, 1 })
                {
                    wall.Box(center + new Vector3(side * half * .38f, (eave + .23f) * .5f, -.11f),
                        new Vector3(.11f, eave - .23f, .085f), trim);
                    foreach (float offset in new[] { -.67f, .18f, .94f })
                        Window(new Vector3(side * (half + .034f), eave - .51f, z + offset), .42f, .60f, side < 0 ? 90 : -90, true);
                }

                const float roofRise = .70f;
                roof.Box(new Vector3(0, eave, z), new Vector3(half * 2 + .18f, .13f, depth * 2 + .20f), trim);
                RoofFrustum(new Vector3(0, eave + .06f, z), half + .095f, depth + .09f, half * .57f,
                    depth * .41f, roofRise, roofMat);
                Pediment(center + new Vector3(0, eave + .025f, -.034f), half * .48f, .45f, .23f);

                var cupola = new ArchitecturalGeometry();
                var foot = new Vector3(0, eave + roofRise + .055f, z);
                cupola.Cylinder(foot + Vector3.up * .07f, .42f, .16f, trim, 8);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    var post = foot + new Vector3(Mathf.Cos(angle) * .31f, .11f, Mathf.Sin(angle) * .31f);
                    cupola.Beam(post, post + Vector3.up * .60f, .079f, .079f, trim);
                }
                cupola.Cylinder(foot + Vector3.up * .70f, .43f, .14f, trim, 8);
                cupola.Lathe(foot, new[] { new Vector2(.44f, .76f), new Vector2(.39f, .90f),
                    new Vector2(.28f, 1.01f), new Vector2(.11f, 1.11f), new Vector2(.026f, 1.19f) }, roofMat, 16);
                cupola.Cylinder(foot + Vector3.up * 1.19f, .053f, .13f, brass, 10);
                Feature(cupola, "Town hall cupola", 2);
                Flag(new Vector3(w * .77f, eave + .11f, d * .32f));
                AddHallConstruction(new Vector3(0, 0, z), half, depth, eave - .23f, roofRise, false, true);
            }

            void DutchMarket()
            {
                float half = w * .82f, depth = d * .51f, z = d * .29f;
                float front = z - depth;
                const float eave = 1.55f;
                float towerHalf = w * .32f, towerX = -w * .51f, towerZ = z + depth * .33f;
                DutchMasonryShell(towerX, towerZ, towerHalf, d * .37f, 2.20f);
                RoofFrustum(new Vector3(towerX, 2.22f, towerZ), towerHalf + .08f, d * .41f,
                    .065f, .11f, .68f, roofMat);
                Window(new Vector3(towerX, 1.85f, towerZ - d * .37f - .037f), .31f, .41f, 0, true);
                Door(new Vector3(towerX, .23f, towerZ - d * .37f - .032f), .38f, .76f, 0, false);

                float shedLeft = towerX + towerHalf * .79f;
                float shedRight = half;
                for (int bay = 0; bay <= 3; bay++)
                {
                    float x = Mathf.Lerp(shedLeft, shedRight, bay / 3f);
                    foreach (float edge in new[] { front, z + depth })
                    {
                        var post = new Vector3(x, .30f, edge);
                        wall.Box(post - Vector3.up * .02f, new Vector3(.155f, .18f, .17f), stone);
                        wall.Beam(post, post + Vector3.up * (eave - .30f), .098f, .105f, wood);
                    }
                }
                float shedHalf = (shedRight - shedLeft) * .5f;
                var canopy = new ArchitecturalGeometry();
                Vector3 P(float x, float y, float along) => new Vector3((shedRight + shedLeft) * .5f + x, y, z + along);
                canopy.Quad(P(-shedHalf - .08f, eave, -depth - .17f), P(-shedHalf - .08f, eave + .54f, 0),
                    P(shedHalf + .10f, eave + .54f, 0), P(shedHalf + .10f, eave, -depth - .17f), roofMat);
                canopy.Quad(P(shedHalf + .10f, eave, depth + .085f), P(shedHalf + .10f, eave + .54f, 0),
                    P(-shedHalf - .08f, eave + .54f, 0), P(-shedHalf - .08f, eave, depth + .085f), roofMat);
                canopy.Beam(P(-shedHalf - .08f, eave, -depth - .17f), P(shedHalf + .10f, eave, -depth - .17f), .103f, .095f, wood);
                Feature(canopy, "Covered weighing stalls", 2);

                var equipment = new ArchitecturalGeometry();
                var bench = new Vector3(w * .48f, .66f, front + .13f);
                equipment.Box(bench, new Vector3(.66f, .10f, .54f), wood);
                foreach (int side in new[] { -1, 1 })
                    equipment.Box(bench + new Vector3(side * .24f, -.20f, 0), new Vector3(.092f, .37f, .44f), wood);
                var scale = bench + Vector3.up * .11f;
                equipment.Beam(scale, scale + Vector3.up * .39f, .034f, .034f, iron);
                equipment.Beam(scale + new Vector3(-.228f, .31f, 0), scale + new Vector3(.228f, .31f, 0), .032f, .033f, iron);
                foreach (int side in new[] { -1, 1 })
                {
                    var hook = scale + new Vector3(side * .205f, .30f, 0);
                    equipment.Beam(hook, hook - Vector3.up * .19f, .018f, .018f, iron);
                    equipment.Cylinder(hook - Vector3.up * .21f, .094f, .028f, brass, 12);
                }
                Feature(equipment, "Market scales and benches", 3);
                Crate(new Vector3(-w * .52f, .23f, -d * .56f), .35f, .27f, .38f);
                Barrel(new Vector3(w * .73f, .23f, d * .59f), .15f, .36f);
                Flag(new Vector3(towerX, 2.19f, towerZ + .17f));
                AddHallConstruction(new Vector3(towerX, 0, towerZ), towerHalf, d * .37f, 1.97f, .68f);
                AddHallConstruction(new Vector3((shedLeft + shedRight) * .5f, 0, z),
                    shedHalf, depth, eave - .23f, .54f, true, true);
            }

            void DutchMasonryShell(float x, float z, float halfWidth, float halfDepth, float eave)
            {
                const float baseHeight = .23f;
                wall.Box(new Vector3(x, (eave + baseHeight) * .5f, z),
                    new Vector3(halfWidth * 2, eave - baseHeight, halfDepth * 2), facade);
                foreach (float height in new[] { .40f, eave * .58f, eave - .064f })
                    wall.Box(new Vector3(x, height, z),
                        new Vector3(halfWidth * 2 + .065f, .064f, halfDepth * 2 + .06f), trim);
                foreach (int side in new[] { -1, 1 })
                    for (float height = .66f; height < eave - .15f; height += .28f)
                        wall.Box(new Vector3(x + side * (halfWidth - .035f), height, z - halfDepth),
                            new Vector3(.126f, .103f, .086f), trim);
            }

            void DutchGabledRoof(Vector3 eave, float halfWidth, float halfDepth, float rise, Material material = null)
            {
                var tiles = material ?? roofMat;
                Vector3 P(float x, float y, float z) => eave + new Vector3(x, y, z);
                roof.Quad(P(-halfWidth, 0, -halfDepth), P(-halfWidth, 0, halfDepth),
                    P(0, rise, halfDepth), P(0, rise, -halfDepth), tiles);
                roof.Quad(P(0, rise, -halfDepth), P(0, rise, halfDepth),
                    P(halfWidth, 0, halfDepth), P(halfWidth, 0, -halfDepth), tiles);
                roof.Triangle(P(-halfWidth, 0, -halfDepth), P(0, rise, -halfDepth), P(halfWidth, 0, -halfDepth), facade);
                roof.Triangle(P(halfWidth, 0, halfDepth), P(0, rise, halfDepth), P(-halfWidth, 0, halfDepth), facade);
                roof.Beam(P(0, rise + .024f, -halfDepth), P(0, rise + .024f, halfDepth), .073f, .085f, tiles);
                foreach (int side in new[] { -1, 1 })
                    roof.Beam(P(side * halfWidth, -.028f, -halfDepth), P(side * halfWidth, -.028f, halfDepth), .093f, .092f, wood);
            }
        }
    }
}
