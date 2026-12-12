using UnityEngine;
using S = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            bool OttomanSettlementBuilding => ottoman && entity.def.id is "house" or "town" or "mosque" or "barracks";

            static Material ottomanLead, ottomanLeadJoint;

            static Material OttomanLead()
            {
                if (ottomanLead != null) return ottomanLead;
                ottomanLead = new Material(ArchitecturalMaterials.Get(S.Metal, new Color(.34f, .42f, .43f)))
                    { name = "Ottoman weathered lead sheet" };
                ottomanLead.SetFloat("_Smoothness", .25f);
                ottomanLead.SetFloat("_Metallic", .44f);
                return ottomanLead;
            }

            void OttomanTown()
            {
                float halfWidth = w * .71f, halfDepth = d * .58f, z = d * .22f;
                float height = 2.23f + age * .055f;
                Hall(new Vector3(0, 0, z), halfWidth, halfDepth, height, true);
                ReadableEaves085(new Vector3(0, height + .275f, z), halfWidth + .065f, halfDepth + .065f);
                foreach (int side in new[] { -1, 1 })
                    Hall(new Vector3(side * w * .77f, 0, d * .17f), w * .19f, d * .51f, 1.58f, false, false);

                var cupola = new Vector3(0, height + .275f + halfWidth * .45f + .15f, z);
                float radius = w * (age >= 4 ? .416f : .267f);
                float crown = age >= 5 ? 1.12f : age >= 4 ? .88f : .34f;
                roof.Cylinder(cupola - Vector3.up * .14f, radius * .90f, .27f, trim, 20);
                Dome(cupola, radius, crown, "Civic roof lantern", OttomanLead());
                Finial(cupola + Vector3.up * crown);
                OttomanPortico(new Vector3(0, .23f, -d * .59f), w * 1.67f, d * .43f, 1.39f);
                Flag(new Vector3(w * .74f, 2.31f, -d * .40f));
            }

            void OttomanHouse()
            {
                float halfWidth = w * .83f, halfDepth = d * .73f, z = d * .09f;
                float height = 1.91f + (age >= 3 ? .23f : 0);
                Hall(new Vector3(0, 0, z), halfWidth, halfDepth, height);
                ReadableEaves085(new Vector3(0, height + .275f, z), halfWidth + .065f, halfDepth + .065f);

                float front = z - halfDepth, bayZ = front - .105f, bayY = height * .74f;
                float width = Mathf.Min(1.08f, halfWidth * 1.26f);
                wall.Box(new Vector3(0, bayY + .14f, bayZ), new Vector3(width, .66f, .28f), wood);
                wall.Box(new Vector3(0, bayY + .18f, bayZ - .15f), new Vector3(width * .91f, .54f, .035f), facade);
                detail.Box(new Vector3(0, bayY - .18f, bayZ - .005f), new Vector3(width + .09f, .10f, .34f), wood);
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * width * .37f;
                    detail.Beam(new Vector3(x, bayY - .48f, front), new Vector3(x, bayY - .18f, bayZ - .13f),
                        .074f, .08f, wood);
                }
                for (int i = -1; i <= 1; i++)
                    Window(new Vector3(i * width * .29f, bayY + .16f, bayZ - .175f), .15f, .29f, 0, true);
                roof.Box(new Vector3(0, bayY + .52f, bayZ - .027f), new Vector3(width + .14f, .08f, .38f), wood);
                roof.Box(new Vector3(0, bayY + .58f, bayZ - .015f), new Vector3(width + .10f, .09f, .34f), roofMat);
                Steps(new Vector3(0, .23f, front - .13f), .76f, .35f);
                Barrel(new Vector3(w * .67f, .23f, front - .17f), .14f, .34f);
                Flag(new Vector3(w * .65f, height + .41f, d * .13f));
            }

            void OttomanMosque()
            {
                float z = d * .22f, halfWidth = w * .67f, halfDepth = d * .61f;
                const float height = 1.94f;
                Hall(new Vector3(0, 0, z), halfWidth, halfDepth, height, false, false);
                OttomanPortico(new Vector3(0, .23f, -d * .66f), w * 1.41f, d * .35f, 1.10f);
                Steps(new Vector3(0, .23f, -d * .84f), .82f, .26f);

                float radius = Mathf.Min(halfWidth * .89f, halfDepth * .87f);
                const float rise = .82f;
                var dome = new Vector3(0, 2.47f, z + .03f);
                roof.Cylinder(dome - Vector3.up * .15f, radius * .94f, .31f, facade, 24);
                roof.Cylinder(dome - Vector3.up * .22f, radius * .99f, .062f, trim, 24);
                OttomanPaneledDome(dome, radius, rise);
                Finial(dome + Vector3.up * rise);

                var minaret = new Vector3(w * .75f, .23f, d * .47f);
                wall.Box(minaret + Vector3.up * .34f, new Vector3(.40f, .68f, .40f), stone);
                wall.Lathe(minaret, new[] { new Vector2(.166f, .58f), new Vector2(.136f, 2.80f),
                    new Vector2(.248f, 2.94f), new Vector2(.248f, 3.02f), new Vector2(.127f, 3.03f),
                    new Vector2(.112f, 3.57f) }, trim, 24);
                roof.Lathe(minaret, new[] { new Vector2(.145f, 3.55f), new Vector2(.146f, 3.61f),
                    new Vector2(.091f, 3.80f), new Vector2(.014f, 4.12f) }, OttomanLead(), 24);
                Finial(minaret + Vector3.up * 4.09f);

                constructionShell.Cylinder(dome - Vector3.up * .18f, radius * .86f, .26f, stone, 20);
                foreach (int side in new[] { -1, 1 })
                {
                    constructionShell.Beam(new Vector3(side * halfWidth * .54f, .30f, z + halfDepth * .51f),
                        dome + new Vector3(side * radius * .47f, -.29f, radius * .41f), .094f, .094f, constructionWood);
                    constructionShell.Beam(new Vector3(side * halfWidth * .54f, .30f, z - halfDepth * .51f),
                        dome + new Vector3(side * radius * .47f, -.29f, -radius * .41f), .094f, .094f, constructionWood);
                }
                for (int rib = 0; rib < 8; rib++)
                {
                    float angle = rib * Mathf.PI / 4f;
                    var outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    for (int segment = 0; segment < 6; segment++)
                        constructionShell.Beam(DomePoint(dome, outward, radius, rise, segment * Mathf.PI / 12),
                            DomePoint(dome, outward, radius, rise, (segment + 1) * Mathf.PI / 12),
                            .064f, .066f, constructionWood);
                }
                constructionShell.Box(minaret + Vector3.up * .28f, new Vector3(.37f, .56f, .37f), stone);
                constructionShell.Cylinder(minaret + Vector3.up * .89f, .15f, .70f, trim, 20);
            }

            void OttomanPaneledDome(Vector3 center, float radius, float rise)
            {
                var lead = OttomanLead();
                if (ottomanLeadJoint == null)
                    ottomanLeadJoint = new Material(lead) { name = "Ottoman lead joints", color = new Color(.27f, .36f, .37f) };
                const int panels = 12, rings = 12;
                var divisions = new[] { 0f, .065f, .36f, .68f, 1f };
                var shell = new ArchitecturalGeometry();
                var triangles = new[] { 0, 1, 2, 0, 2, 3 };
                for (int panel = 0; panel < panels; panel++)
                for (int strip = 0; strip < divisions.Length - 1; strip++)
                for (int ring = 0; ring < rings; ring++)
                {
                    float a = (panel + divisions[strip]) * Mathf.PI * 2 / panels;
                    float b = (panel + divisions[strip + 1]) * Mathf.PI * 2 / panels;
                    float y0 = ring * Mathf.PI * .5f / rings, y1 = (ring + 1) * Mathf.PI * .5f / rings;
                    var left = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var right = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                    shell.AddSurface(
                        new[] { Point(left, y0), Point(left, y1), Point(right, y1), Point(right, y0) },
                        new[] { Normal(left, y0), Normal(left, y1), Normal(right, y1), Normal(right, y0) },
                        new[] { new Vector2(a * radius, y0 * rise), new Vector2(a * radius, y1 * rise),
                            new Vector2(b * radius, y1 * rise), new Vector2(b * radius, y0 * rise) },
                        triangles, strip == 0 ? ottomanLeadJoint : lead);
                }
                Feature(shell, "Lead roof of the prayer hall", 2);
                roof.Cylinder(center - Vector3.up * .035f, radius * 1.018f, .084f, trim, 32);

                Vector3 Point(Vector3 outward, float angle) =>
                    center + outward * (Mathf.Max(0, Mathf.Cos(angle)) * radius) + Vector3.up * (Mathf.Sin(angle) * rise);
                Vector3 Normal(Vector3 outward, float angle) =>
                    (outward * (Mathf.Cos(angle) / radius) + Vector3.up * (Mathf.Sin(angle) / rise)).normalized;
            }

            void OttomanBarracks()
            {
                float z = d * .35f, halfWidth = w * .88f, halfDepth = d * .53f;
                const float height = 1.97f;
                Hall(new Vector3(0, 0, z), halfWidth, halfDepth, height, age >= 3);
                ReadableEaves085(new Vector3(0, height + .275f, z), halfWidth + .065f, halfDepth + .065f);
                float front = z - halfDepth;
                foreach (int side in new[] { -1, 1 })
                    wall.Box(new Vector3(side * .54f, 1.16f, front - .10f), new Vector3(.17f, 1.86f, .29f), trim);
                roof.Box(new Vector3(0, 2.11f, front - .10f), new Vector3(1.38f, .19f, .39f), stone);
                roof.Box(new Vector3(0, 2.25f, front - .12f), new Vector3(1.44f, .11f, .43f), roofMat);
                detail.Box(new Vector3(0, 1.84f, front - .16f), new Vector3(.52f, .17f, .10f), team);
                ground.Box(new Vector3(0, .236f, -d * .60f), new Vector3(w * 1.78f, .029f, d * .67f), stone);
                DrillRack(-w * .58f, -d * .61f);
                var target = new Vector3(w * .58f, 1.04f, -d * .76f);
                detail.Beam(target + Vector3.down * .79f, target, .078f, .078f, wood);
                detail.Cylinder(target, .24f, .060f, wood, 24, Quaternion.Euler(90, 0, 0));
                detail.Cylinder(target + Vector3.back * .039f, .16f, .025f, canvas, 24, Quaternion.Euler(90, 0, 0));
                detail.Cylinder(target + Vector3.back * .058f, .076f, .019f, team, 20, Quaternion.Euler(90, 0, 0));
                Flag(new Vector3(w * .74f, height + .42f, d * .44f));
            }

            void OttomanPortico(Vector3 p, float width, float depth, float height)
            {
                const int bays = 3, segments = 10;
                float span = width / bays, radius = span * .39f;
                float spring = height * .58f, rise = height * .24f;
                float front = -depth * .42f;
                Vector3 thickness = Vector3.forward * .15f;
                ground.Box(p + Vector3.up * .014f, new Vector3(width + .085f, .054f, depth), trim);
                for (int post = 0; post <= bays; post++)
                {
                    float x = -width * .5f + post * span;
                    foreach (float z in new[] { front + .075f, depth * .38f })
                    {
                        wall.Box(p + new Vector3(x, height * .5f, z), new Vector3(span * .20f, height, .14f), facade);
                        wall.Box(p + new Vector3(x, .080f, z), new Vector3(span * .27f, .16f, .23f), stone);
                    }
                }
                for (int bay = 0; bay < bays; bay++)
                {
                    float x = -width * .5f + (bay + .5f) * span;
                    for (int segment = 0; segment < segments; segment++)
                    {
                        Vector3 a = ArchPoint(segment, 0), b = ArchPoint(segment + 1, 0);
                        Vector3 outerA = ArchPoint(segment, .064f), outerB = ArchPoint(segment + 1, .064f);
                        var band = segment % 3 == 1 ? stone : trim;
                        wall.Quad(a, outerA, outerB, b, band);
                        wall.Quad(b + thickness, outerB + thickness, outerA + thickness, a + thickness, band);
                        wall.Quad(a, b, b + thickness, a + thickness, band);
                        var inset = Vector3.forward * .018f;
                        wall.Quad(outerA + inset, new Vector3(outerA.x, p.y + height, outerA.z) + inset,
                            new Vector3(outerB.x, p.y + height, outerB.z) + inset, outerB + inset, facade);
                    }

                    Vector3 ArchPoint(int segment, float border)
                    {
                        float angle = Mathf.PI * (1 - segment / (float)segments);
                        return p + new Vector3(x + Mathf.Cos(angle) * (radius + border),
                            spring + Mathf.Sin(angle) * (rise + border), front);
                    }
                }
                roof.Box(p + new Vector3(0, height + .03f, 0), new Vector3(width + .11f, .11f, depth + .06f), wood);
                HipRoof(p + Vector3.up * (height + .088f), width * .5f + .058f, depth * .5f + .045f,
                    .21f, .16f, roofMat);
            }

            static Vector3 DomePoint(Vector3 center, Vector3 outward, float radius, float rise, float angle) =>
                center + outward * (Mathf.Cos(angle) * radius) + Vector3.up * (Mathf.Sin(angle) * rise);
        }
    }
}
