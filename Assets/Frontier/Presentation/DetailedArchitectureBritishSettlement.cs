using UnityEngine;
using S = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            bool BritishSettlementBuilding => civ == "coast" && entity.def.id is "house" or "town" or "market";

            void BritishManor()
            {
                var tile = BuildingMaterial(S.Tile, new Color(.53f, .26f, .17f));
                var chimney = BuildingMaterial(S.Brick, new Color(.55f, .27f, .19f));
                float left = -w * .31f, right = w * .49f;
                float mainHalf = w * .53f, wingHalf = w * .34f;
                float mainFront = -d * .61f, mainBack = d * .69f;
                float wingFront = -d * .87f, wingBack = d * .66f;
                float mainDepth = (mainBack - mainFront) * .5f, wingDepth = (wingBack - wingFront) * .5f;
                float mainZ = (mainFront + mainBack) * .5f, wingZ = (wingFront + wingBack) * .5f;
                const float jetty = 1.22f, mainEave = 1.93f, wingEave = 2.22f;
                float mainRise = .72f + (age - 1) * .055f, wingRise = .71f + (age - 1) * .06f;

                ManorRange(left, mainHalf, mainFront, mainBack, jetty, mainEave, true);
                ManorRange(right, wingHalf, wingFront, wingBack, jetty, wingEave, false);

                Door(new Vector3(-.10f, .24f, mainFront - .021f), .40f, .78f, 0, false);
                Steps(new Vector3(-.10f, .23f, mainFront - .13f), .66f, .55f);
                LeadedWindow(new Vector3(left - mainHalf * .43f, .83f, mainFront - .025f), .31f, .38f);
                LeadedWindow(new Vector3(left, 1.61f, mainFront - .11f), .64f, .40f);
                LeadedWindow(new Vector3(right, .86f, wingFront - .032f), .47f, .42f);
                LeadedWindow(new Vector3(right, 1.69f, wingFront - .129f), .50f, .47f);
                LeadedWindow(new Vector3(left - mainHalf - .112f, 1.61f, mainZ), .54f, .40f, 90);

                var canopy = new ArchitecturalGeometry();
                TimberGable(canopy, new Vector3(left, mainEave, mainZ - .053f), mainDepth + .19f,
                    mainHalf + .10f, mainRise, tile, Quaternion.Euler(0, 90, 0));
                TimberGable(canopy, new Vector3(right, wingEave, wingZ - .062f), wingHalf + .11f,
                    wingDepth + .16f, wingRise, tile, Quaternion.identity);
                Feature(canopy, "Manor cross-wing and peg-tile roof", 2);

                foreach (float x in new[] { left - .40f, left - .18f })
                {
                    var stack = new Vector3(x, mainEave + .23f, mainZ + .25f);
                    roof.Box(stack + Vector3.up * .35f, new Vector3(.24f, .91f, .30f), chimney);
                    roof.Box(stack + Vector3.up * .81f, new Vector3(.30f, .085f, .37f), chimney);
                    roof.Box(stack + Vector3.up * .861f, new Vector3(.17f, .022f, .20f), dark);
                    if (age >= 3)
                        roof.Cylinder(stack + Vector3.up * .924f, .055f, .13f, chimney, 10);
                }
                FlowerBox(new Vector3(right, .66f, wingFront - .12f));
                Barrel(new Vector3(-w * .83f, .22f, -d * .78f), .12f, .31f);
                Flag(new Vector3(w * .79f, 2.15f, d * .42f));

                AddHallConstruction(new Vector3(left, 0, mainZ), mainHalf, mainDepth,
                    mainEave - .23f, mainRise, false, true);
                AddHallConstruction(new Vector3(right, 0, wingZ), wingHalf, wingDepth,
                    wingEave - .23f, wingRise);
            }

            void ManorRange(float x, float half, float front, float back, float jetty, float eave, bool westWall)
            {
                const float sill = .23f;
                float depth = back - front;
                wall.Box(new Vector3(x, (sill + jetty) * .5f, (back + front) * .5f),
                    new Vector3(half * 2, jetty - sill, depth), facade);
                wall.Box(new Vector3(x, (jetty + eave) * .5f, (back + front - .10f) * .5f),
                    new Vector3(half * 2 + .075f, eave - jetty, depth + .14f), facade);

                Frame(new Vector3(x, 0, front - .03f), Vector3.right, half, sill, jetty, false);
                Frame(new Vector3(x, 0, front - .142f), Vector3.right, half + .04f, jetty, eave, true);
                Frame(new Vector3(x, 0, back + .032f), Vector3.right, half, sill, jetty, false);
                Frame(new Vector3(x, 0, back + .046f), Vector3.right, half + .04f, jetty, eave, true);
                float side = westWall ? -1 : 1;
                Frame(new Vector3(x + side * (half + .024f), 0, (back + front) * .5f),
                    Vector3.forward, depth * .5f, sill, jetty, false);
                Frame(new Vector3(x + side * (half + .06f), 0, (back + front - .10f) * .5f),
                    Vector3.forward, depth * .5f + .07f, jetty, eave, true);

                void Frame(Vector3 origin, Vector3 axis, float span, float low, float high, bool upper)
                {
                    Vector3 Point(float along, float height) => origin + axis * along + Vector3.up * height;
                    wall.Beam(Point(-span, low), Point(span, low), .091f, .095f, wood);
                    wall.Beam(Point(-span, high), Point(span, high), .093f, .101f, wood);
                    foreach (float edge in new[] { -1f, 1f })
                    {
                        wall.Beam(Point(edge * span, low), Point(edge * span, high), .078f, .088f, wood);
                        wall.Beam(Point(edge * span, low + (high - low) * .35f),
                            Point(edge * span * .65f, high), .058f, .064f, wood);
                    }
                    float spacing = upper ? .26f : .43f;
                    for (float p = -span + spacing; p < span - spacing * .65f; p += spacing)
                        wall.Beam(Point(p, low), Point(p, high), .052f, .054f, wood);
                }
            }

            void TimberGable(ArchitecturalGeometry geometry, Vector3 origin, float halfWidth, float halfDepth,
                float rise, Material tile, Quaternion rotation)
            {
                Vector3 P(float x, float y, float z) => origin + rotation * new Vector3(x, y, z);
                geometry.Quad(P(-halfWidth, 0, -halfDepth), P(-halfWidth, 0, halfDepth),
                    P(0, rise, halfDepth), P(0, rise, -halfDepth), tile, 1.3f);
                geometry.Quad(P(0, rise, -halfDepth), P(0, rise, halfDepth),
                    P(halfWidth, 0, halfDepth), P(halfWidth, 0, -halfDepth), tile, 1.3f);
                geometry.Beam(P(0, rise + .031f, -halfDepth), P(0, rise + .031f, halfDepth), .098f, .079f, tile);
                foreach (int side in new[] { -1, 1 })
                {
                    float gable = side * (halfDepth - .065f), edge = side * halfDepth;
                    geometry.Triangle(P(side * halfWidth, 0, gable), P(0, rise, gable),
                        P(-side * halfWidth, 0, gable), facade);
                    geometry.Beam(P(-halfWidth, -.012f, edge), P(0, rise, edge), .077f, .087f, wood);
                    geometry.Beam(P(halfWidth, -.012f, edge), P(0, rise, edge), .077f, .087f, wood);
                    geometry.Beam(P(0, 0, gable + side * .021f), P(0, rise, gable + side * .021f), .075f, .065f, wood);
                    geometry.Beam(P(side * halfWidth, -.028f, -halfDepth), P(side * halfWidth, -.028f, halfDepth),
                        .10f, .103f, wood);
                }
            }

            void LeadedWindow(Vector3 point, float width, float height, float yaw = 0)
            {
                var rotation = Quaternion.Euler(0, yaw, 0);
                Vector3 P(float x, float y, float z) => point + rotation * new Vector3(x, y, z);
                detail.Box(point, new Vector3(width + .10f, height + .095f, .11f), wood, rotation);
                detail.Box(P(0, 0, -.063f), new Vector3(width, height, .035f), glass, rotation);
                foreach (float column in new[] { -.22f, .22f })
                    detail.Beam(P(column * width, -height * .49f, -.09f),
                        P(column * width, height * .49f, -.09f), .018f, .018f, iron);
                detail.Beam(P(-width * .5f, 0, -.09f), P(width * .5f, 0, -.09f), .021f, .017f, iron);
                detail.Box(P(0, -height * .5f - .027f, -.062f),
                    new Vector3(width + .15f, .058f, .14f), trim, rotation);
            }

            void BritishTown()
            {
                float half = w * .87f, halfDepth = d * .71f, z = d * .10f;
                float front = z - halfDepth;
                const float archTop = 1.50f;
                float eave = 2.83f + (age - 1) * .081f;
                float upperWindows = Mathf.Lerp(archTop, eave, .48f);
                wall.Box(new Vector3(0, .86f, z + .27f),
                    new Vector3(half * 2, 1.25f, halfDepth * 2 - .54f), facade);
                wall.Box(new Vector3(0, (archTop + eave) * .5f, z),
                    new Vector3(half * 2, eave - archTop, halfDepth * 2), facade);
                ground.Box(new Vector3(0, .254f, front + .14f), new Vector3(half * 2, .07f, .86f), stone);
                Steps(new Vector3(0, .24f, front - .52f), half * 1.64f, .51f);

                float bay = half * .63f;
                for (int slot = -1; slot <= 1; slot++)
                {
                    float x = slot * bay;
                    wall.Arch(new Vector3(x, .27f, front + .025f), bay - .23f, .86f, .31f, .104f, .32f, trim, 12);
                    Window(new Vector3(x, upperWindows, front - .035f), .52f, .73f, 0, true);
                    Door(new Vector3(x, .27f, front + .525f), .61f, 1.01f, 0, false);
                }
                foreach (int side in new[] { -1, 1 })
                {
                    wall.Box(new Vector3(side * (half - .09f), .89f, front + .02f),
                        new Vector3(.22f, 1.29f, .40f), trim);
                    Window(new Vector3(side * (half + .025f), upperWindows, z - .55f), .49f, .73f, side == -1 ? 90 : -90, true);
                    Window(new Vector3(side * (half + .025f), upperWindows, z + .57f), .49f, .73f, side == -1 ? 90 : -90, true);
                }
                wall.Box(new Vector3(0, 1.56f, z), new Vector3(half * 2 + .13f, .11f, halfDepth * 2 + .16f), trim);
                roof.Box(new Vector3(0, eave, z), new Vector3(half * 2 + .22f, .13f, halfDepth * 2 + .19f), trim);
                const float rise = .82f;
                RoofFrustum(new Vector3(0, eave + .056f, z), half + .13f, halfDepth + .13f,
                    half * .46f, halfDepth * .37f, rise, roofMat);
                BritishBell(new Vector3(0, eave + rise + .04f, z - .08f), .34f, "Civic bell turret");
                Flag(new Vector3(w * .78f, eave + .075f, d * .22f));
                AddHallConstruction(new Vector3(0, 0, z), half, halfDepth, eave - .23f, rise, true);
            }

            void BritishMarket()
            {
                const int sides = 8;
                const float baseHeight = .23f, eave = 1.52f;
                var center = new Vector3(0, 0, d * .06f);
                Vector3 Ring(int i, float size, float height)
                {
                    float angle = (i - .5f) * Mathf.PI * 2 / sides;
                    return center + new Vector3(Mathf.Sin(angle) * w * size, height, -Mathf.Cos(angle) * d * size);
                }

                EnsureConstructionGeometry();
                var canopy = new ArchitecturalGeometry();
                for (int i = 0; i < sides; i++)
                {
                    var foot = Ring(i, .81f, baseHeight);
                    var post = Ring(i, .81f, eave);
                    var next = Ring(i + 1, .81f, eave);
                    wall.Box(foot + Vector3.up * .10f, new Vector3(.23f, .21f, .23f), trim);
                    wall.Beam(foot + Vector3.up * .08f, post, .133f, .133f, wood);
                    wall.Beam(post, next, .135f, .132f, wood);
                    wall.Beam(post - Vector3.up * .42f, Vector3.Lerp(post, next, .35f), .091f, .091f, wood);
                    wall.Beam(next - Vector3.up * .42f, Vector3.Lerp(next, post, .35f), .091f, .091f, wood);
                    constructionTimber.Beam(foot, post, .13f, .13f, constructionWood);
                    constructionTimber.Beam(post, next, .12f, .12f, constructionWood);
                    constructionShell.Beam(post, Ring(i, .34f, 2.15f), .105f, .105f, constructionWood);
                    constructionShell.Beam(Ring(i, .34f, 2.15f), Ring(i + 1, .34f, 2.15f), .10f, .10f, constructionWood);

                    var a = Ring(i, .98f, eave + .015f);
                    var b = Ring(i + 1, .98f, eave + .015f);
                    var c = Ring(i, .42f, 2.06f);
                    var d0 = Ring(i + 1, .42f, 2.06f);
                    canopy.Quad(a, c, d0, b, roofMat);
                    canopy.Quad(b - Vector3.up * .045f, d0 - Vector3.up * .045f,
                        c - Vector3.up * .045f, a - Vector3.up * .045f, wood);
                    canopy.Quad(c, Ring(i, .14f, 2.29f), Ring(i + 1, .14f, 2.29f), d0, roofMat);
                    canopy.Beam(a, b, .116f, .10f, wood);
                    canopy.Beam(a + Vector3.up * .023f, c + Vector3.up * .023f, .065f, .069f, roofMat);
                }
                wall.Cylinder(center + Vector3.up * 1.27f, .15f, 2.11f, stone, 8);
                Feature(canopy, "Octagonal market roof", 2);
                BritishBell(center + Vector3.up * 2.26f, .22f, "Market bell lantern");
                Steps(new Vector3(0, .23f, -d * .93f), .95f, .30f);

                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * w * .54f;
                    var counter = new Vector3(x, .61f, -d * .31f);
                    detail.Box(counter, new Vector3(.59f, .082f, .49f), wood);
                    foreach (int end in new[] { -1, 1 })
                        detail.Box(counter + new Vector3(end * .22f, -.19f, 0), new Vector3(.07f, .37f, .42f), wood);
                    var wool = side < 0 ? canvas : team;
                    detail.Box(counter + new Vector3(-.095f, .076f, -.016f), new Vector3(.28f, .066f, .39f), wool);
                    detail.Box(counter + new Vector3(-.095f, .002f, -.23f), new Vector3(.28f, .20f, .032f), wool);
                    detail.Cylinder(counter + new Vector3(.16f, .115f, -.025f), .081f, .26f, canvas, 12,
                        Quaternion.Euler(90, 0, 0));
                    Barrel(new Vector3(x, .22f, d * .49f), .125f, .32f);
                }
            }

            void BritishBell(Vector3 basePoint, float half, string name)
            {
                var turret = new ArchitecturalGeometry();
                float height = half * 1.80f;
                turret.Box(basePoint + Vector3.up * .055f, new Vector3(half * 2.1f, .16f, half * 2.1f), wood);
                foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    var foot = basePoint + new Vector3(x * half * .80f, .08f, z * half * .80f);
                    turret.Beam(foot, foot + Vector3.up * height, .079f, .079f, wood);
                }
                turret.Lathe(basePoint, new[] { new Vector2(half * .48f, height * .31f),
                    new Vector2(half * .43f, height * .37f), new Vector2(half * .25f, height * .63f),
                    new Vector2(half * .20f, height * .81f), new Vector2(0, height * .89f) }, brass, 12);
                RoofFrustum(basePoint + Vector3.up * (height + .065f), half * 1.14f, half * 1.14f,
                    .018f, .018f, half * .95f, roofMat, turret);
                turret.Cylinder(basePoint + Vector3.up * (height + .08f + half * 1.10f), .029f, half * .40f, iron, 8);
                Feature(turret, name, 2);
            }
        }
    }
}
