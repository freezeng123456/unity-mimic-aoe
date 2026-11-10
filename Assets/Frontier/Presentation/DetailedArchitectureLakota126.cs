using UnityEngine;
using S = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            bool Lakota => civ == "lakota";
            bool LakotaCamp => entity.def.id is "lakota_teepee" or "lakota_war_hut" or "lakota_corral"
                or "lakota_tribal_marketplace" or "lakota_community_plaza" || Lakota && entity.def.id == "town";
            Material CampHide126 => ArchitecturalMaterials.Get(S.Cloth, new Color(.78f, .655f, .46f));
            Material CampPaleHide126 => ArchitecturalMaterials.Get(S.Cloth, new Color(.89f, .785f, .59f));
            Material CampWeathered126 => ArchitecturalMaterials.Get(S.Cloth, new Color(.68f, .545f, .37f));
            Material CampPole126 => ArchitecturalMaterials.Get(S.Wood, new Color(.52f, .37f, .23f));

            void LakotaGround126()
            {
                var center = new Vector3(0, .021f, 0);
                var soil = ArchitecturalMaterials.Get(S.Earth, new Color(.61f, .49f, .33f));
                const int edges = 28;
                Vector3 Edge(int i)
                {
                    float angle = i * Mathf.PI * 2 / edges;
                    float rough = 1 + Mathf.Cos(angle * 5) * .025f;
                    return center + new Vector3(Mathf.Cos(angle) * w * rough, 0, Mathf.Sin(angle) * d * rough);
                }
                for (int i = 0; i < edges; i++)
                    ground.Triangle(center, Edge(i + 1), Edge(i), soil);
            }

            void LakotaTown126()
            {
                LakotaTipi126(new Vector3(-w * .30f, .023f, d * .19f), Mathf.Min(w, d) * .57f, 2.31f + age * .07f, -9);
                LakotaTipi126(new Vector3(w * .58f, .023f, d * .46f), Mathf.Min(w, d) * .31f, 1.53f, 20);
                LakotaFire126(new Vector3(w * .13f, .023f, -d * .46f), .30f);
                wall.Beam(new Vector3(-w * .16f, .25f, -d * .74f), new Vector3(w * .42f, .25f, -d * .74f), .19f, .18f, CampPole126);
                Flag(new Vector3(w * .77f, 1.48f, -d * .50f));
            }

            void LakotaWarHut126()
            {
                LakotaTipi126(new Vector3(0, .025f, d * .16f), Mathf.Min(w, d) * .77f, 2.12f + age * .07f, 0);
                foreach (int side in new[] { -1, 1 })
                {
                    var a = new Vector3(side * w * .81f, .03f, -d * .73f);
                    var b = new Vector3(side * w * .81f, .03f, -d * .13f);
                    LakotaFence126(a, b, 2);
                    wall.Beam(a, a + Vector3.up * 1.18f, .09f, .09f, CampPole126);
                    detail.Box(a + new Vector3(0, .87f, -.026f), new Vector3(.27f, .42f, .06f), team);
                }
            }

            void LakotaCorral126()
            {
                float width = w * .83f, front = -d * .80f, rear = d * .80f;
                LakotaFence126(new Vector3(-width, .025f, front), new Vector3(-width, .025f, rear), 4);
                LakotaFence126(new Vector3(width, .025f, front), new Vector3(width, .025f, rear), 4);
                LakotaFence126(new Vector3(-width, .025f, rear), new Vector3(width, .025f, rear), 4);
                foreach (int side in new[] { -1, 1 })
                    LakotaFence126(new Vector3(side * width, .025f, front), new Vector3(side * width * .44f, .025f, front), 2);

                // An open-sided shade and a trough leave the entrance readable.
                float half = width * .91f, near = d * .20f, far = d * .72f;
                var frontLeft = new Vector3(-half, 1.49f, near);
                var frontRight = new Vector3(half, 1.49f, near);
                var rearLeft = new Vector3(-half, 1.14f, far);
                var rearRight = new Vector3(half, 1.14f, far);
                foreach (var point in new[] { frontLeft, frontRight, rearLeft, rearRight })
                    wall.Beam(new Vector3(point.x, .02f, point.z), point, .09f, .09f, CampPole126);
                roof.Quad(frontLeft, rearLeft, rearRight, frontRight, CampPaleHide126, 2f);
                roof.Beam(frontLeft, frontRight, .075f, .075f, CampPole126);
                detail.Box(new Vector3(0, 1.40f, near - .023f), new Vector3(half * 1.85f, .18f, .032f), team);
                var trough = new Vector3(width * .61f, .155f, d * .12f);
                detail.Box(trough, new Vector3(.36f, .20f, .73f), wood);
                detail.Box(trough + Vector3.up * .108f, new Vector3(.30f, .025f, .65f), CampWeathered126);
                highest = Mathf.Max(highest, 1.53f);
            }

            void LakotaTipi126(Vector3 center, float radius, float height, float rotation)
            {
                const int sides = 24;
                Vector3 Profile(int i, float t, float offset = 0)
                {
                    float angle = (i * 360f / sides + rotation) * Mathf.Deg2Rad;
                    float falloff = Mathf.Lerp(1, .067f, t);
                    float r = radius * falloff * (1 + Mathf.Cos(angle * 5 + .4f) * .017f) + offset;
                    return center + new Vector3(Mathf.Sin(angle) * r + t * radius * .08f, height * t, -Mathf.Cos(angle) * r * .90f + t * radius * .13f);
                }

                float hem = .105f, door = .31f, shoulder = .66f;
                for (int i = 0; i < sides; i++)
                {
                    bool entrance = i == 0 || i == sides - 1;
                    var hide = i % 7 == 0 ? CampWeathered126 : i % 5 == 0 ? CampPaleHide126 : CampHide126;
                    if (!entrance)
                    {
                        roof.Quad(Profile(i, 0), Profile(i, hem), Profile(i + 1, hem), Profile(i + 1, 0), team, 2);
                        roof.Quad(Profile(i, hem), Profile(i, door), Profile(i + 1, door), Profile(i + 1, hem), hide, 2);
                    }
                    else
                    {
                        var hinge = Profile(i == 0 ? i + 1 : i, door, .008f);
                        var foot = Profile(i == 0 ? i + 1 : i, 0, .016f);
                        detail.Beam(foot, hinge, .04f, .033f, CampPole126);
                    }
                    roof.Quad(Profile(i, door), Profile(i, shoulder), Profile(i + 1, shoulder), Profile(i + 1, door), hide, 2);
                    roof.Quad(Profile(i, shoulder), Profile(i, 1), Profile(i + 1, 1), Profile(i + 1, shoulder), hide, 2);
                    if (i % 4 == 0)
                        detail.Beam(Profile(i, door, .012f), Profile(i, shoulder, .012f), .018f, .021f, CampPaleHide126);
                    if (i % 3 != 0) continue;

                    var low = Profile(i, .012f, -.025f);
                    var top = Profile(i, 1, -.015f);
                    wall.Beam(low, top + (top - low).normalized * (.34f + i % 5 * .049f),
                        .058f, .053f, CampPole126);
                    var peg = Profile(i, .018f, .058f);
                    detail.Beam(peg, peg + new Vector3(.019f, .14f, -.023f), .044f, .043f, CampPole126);
                }
                var vent = Profile(3, .84f, .028f);
                var ventEdge = Profile(1, .98f, .12f) + Vector3.forward * .08f;
                roof.Triangle(vent, ventEdge, Profile(5, .99f, .045f), CampPaleHide126);
                roof.Triangle(Profile(5, .99f, .045f), ventEdge, vent, CampPaleHide126);
                var threshold = Profile(0, .015f, .02f);
                ground.Box(threshold + Vector3.up * .005f, new Vector3(radius * .47f, .027f, radius * .35f), CampWeathered126,
                    Quaternion.Euler(0, rotation, 0));
                highest = Mathf.Max(highest, height + .55f);
            }

            void LakotaFence126(Vector3 start, Vector3 end, int segments)
            {
                for (int i = 0; i <= segments; i++)
                {
                    var p = Vector3.Lerp(start, end, (float)i / segments);
                    wall.Beam(p, p + new Vector3(.012f, .72f + i % 3 * .036f, -.018f), .098f, .094f, CampPole126);
                    if (i == 0) continue;
                    var previous = Vector3.Lerp(start, end, (float)(i - 1) / segments);
                    foreach (float rail in new[] { .27f, .55f })
                        wall.Beam(previous + Vector3.up * (rail + .023f), p + Vector3.up * rail, .075f, .085f, CampPole126);
                }
                highest = Mathf.Max(highest, .79f);
            }

            void LakotaFire126(Vector3 center, float radius)
            {
                var ash = ArchitecturalMaterials.Get(S.Earth, new Color(.24f, .215f, .18f));
                ground.Cylinder(center + Vector3.up * .03f, radius, .05f, ash, 11);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    var p = center + new Vector3(Mathf.Cos(a) * radius, .067f, Mathf.Sin(a) * radius);
                    ground.Box(p, new Vector3(.118f, .102f, .09f), stone, Quaternion.Euler(10, i * 45, 15));
                }
                detail.Beam(center + new Vector3(-.14f, .06f, -.12f), center + new Vector3(.14f, .085f, .11f), .061f, .073f, wood);
                detail.Beam(center + new Vector3(.13f, .075f, -.14f), center + new Vector3(-.12f, .099f, .13f), .057f, .069f, wood);
            }
        }
    }
}
