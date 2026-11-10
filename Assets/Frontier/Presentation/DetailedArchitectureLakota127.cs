using UnityEngine;
using S = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void LakotaTribalMarketplace127()
            {
                // A shallow hide awning shelters the exchange counter. The
                // front remains open, so it reads as a workplace at RTS scale.
                float halfWidth = w * .78f, near = -d * .15f, far = d * .77f;
                Vector3 Awning(float x, float z)
                {
                    float sag = Mathf.Sin(x * Mathf.PI) * .085f;
                    return new Vector3(Mathf.Lerp(-halfWidth, halfWidth, x), Mathf.Lerp(1.46f, 1.16f, z) - sag,
                        Mathf.Lerp(near, far, z));
                }
                foreach (float x in new[] { 0f, 1f })
                foreach (float z in new[] { 0f, 1f })
                {
                    var top = Awning(x, z);
                    var foot = new Vector3(top.x * .94f, .025f, top.z);
                    wall.Beam(foot, top + Vector3.up * .11f, .09f, .09f, CampPole126);
                    detail.Cylinder(top + Vector3.up * .01f, .064f, .06f, CampWeathered126, 8);
                }
                roof.Beam(Awning(0, 0), Awning(1, 0), .067f, .067f, CampPole126);
                roof.Beam(Awning(0, 1), Awning(1, 1), .063f, .063f, CampPole126);
                for (int panel = 0; panel < 8; panel++)
                {
                    float a = panel / 8f, b = (panel + 1) / 8f;
                    var hide = panel is 1 or 6 ? CampWeathered126 : panel % 2 == 0 ? CampHide126 : CampPaleHide126;
                    roof.Quad(Awning(a, 0), Awning(a, 1), Awning(b, 1), Awning(b, 0), hide, 2.7f);
                    roof.Quad(Awning(b, 0) - Vector3.up * .014f, Awning(b, 1) - Vector3.up * .014f,
                        Awning(a, 1) - Vector3.up * .014f, Awning(a, 0) - Vector3.up * .014f, CampWeathered126, 2.7f);
                    var left = Awning(a, 0) - Vector3.forward * .012f;
                    var right = Awning(b, 0) - Vector3.forward * .012f;
                    roof.Quad(left - Vector3.up * .19f, left, right, right - Vector3.up * .19f, team, 2f);
                }

                var counter = new Vector3(-w * .08f, .53f, -d * .28f);
                wall.Box(counter, new Vector3(w * 1.16f, .12f, .39f), CampPole126);
                foreach (int side in new[] { -1, 1 })
                {
                    var leg = counter + Vector3.right * (side * w * .44f);
                    wall.Beam(leg - Vector3.up * .50f, leg, .104f, .10f, wood);
                }
                detail.Box(counter + new Vector3(w * .22f, .075f, 0), new Vector3(.34f, .036f, .27f), CampWeathered126,
                    Quaternion.Euler(0, -10, 0));
                detail.Box(counter + new Vector3(w * .22f, .096f, 0), new Vector3(.085f, .012f, .275f), team,
                    Quaternion.Euler(0, -10, 0));
                var goods = new Vector3(-w * .62f, .025f, -d * .63f);
                detail.Lathe(goods, new[] { new Vector2(.16f, 0), new Vector2(.21f, .09f), new Vector2(.17f, .24f),
                    new Vector2(.11f, .29f), new Vector2(0, .29f) }, CampHide126, 10);
                detail.Cylinder(goods + Vector3.up * .247f, .143f, .029f, CampWeathered126, 10);

                var tray = counter + new Vector3(-w * .28f, .083f, -.024f);
                detail.Box(tray, new Vector3(.34f, .056f, .25f), wood);
                var mineral = ArchitecturalMaterials.Get(S.Stone, new Color(.63f, .51f, .27f));
                for (int fragment = 0; fragment < 4; fragment++)
                {
                    var offset = new Vector3((fragment - 1.5f) * .073f, .048f, fragment % 2 == 0 ? -.035f : .036f);
                    detail.Box(tray + offset, new Vector3(.09f, .071f, .077f), mineral,
                        Quaternion.Euler(21 + fragment * 15, fragment * 43, 12));
                }
                highest = Mathf.Max(highest, 1.57f);
            }

            void LakotaCommunityPlaza127()
            {
                var tread = ArchitecturalMaterials.Get(S.Earth, new Color(.49f, .37f, .235f));
                var clearing = ArchitecturalMaterials.Get(S.Earth, new Color(.69f, .55f, .35f));
                float radius = Mathf.Min(w, d);
                const int segments = 32;
                Vector3 At(float fraction, float angle, float elevation)
                {
                    float distance = fraction * radius;
                    return new Vector3(Mathf.Cos(angle) * distance, elevation, Mathf.Sin(angle) * distance);
                }

                // Circular tread, two open approaches, and a quiet centre
                // frame the gathering area without closing it off as a corral.
                var center = Vector3.up * .034f;
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                    ground.Triangle(center, At(.58f, b, center.y), At(.58f, a, center.y), clearing);
                    if (i is 6 or 7 or 8 or 9 or 22 or 23 or 24 or 25)
                        ground.Quad(At(.58f, a, .034f), At(.58f, b, .034f), At(.98f, b, .034f), At(.98f, a, .034f), clearing);
                    else
                        ground.Quad(At(.60f, a, .034f), At(.60f, b, .034f), At(.84f, b, .034f), At(.84f, a, .034f), tread);
                }
                LakotaFire126(new Vector3(0, .04f, 0), radius * .16f);

                // Seat sections are aligned to the ring and leave the two
                // worn approaches empty.
                foreach (int index in new[] { 0, 3, 13, 16, 19, 29 })
                {
                    float angle = index * Mathf.PI * 2 / segments;
                    var a = At(.82f, angle - .17f, .27f);
                    var b = At(.82f, angle + .17f, .27f);
                    wall.Beam(a, b, .16f, .23f, CampPole126);
                    foreach (float end in new[] { .13f, .87f })
                    {
                        var support = Vector3.Lerp(a, b, end);
                        wall.Beam(support - Vector3.up * .234f, support, .12f, .12f, wood);
                    }
                    if (index is 3 or 19)
                    {
                        var cloth = Vector3.Lerp(a, b, .5f) + Vector3.up * .112f;
                        detail.Box(cloth, new Vector3(.30f, .032f, .24f), team, Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0));
                    }
                }

                var pole = At(.80f, Mathf.PI * .23f, .034f);
                wall.Beam(pole, pole + Vector3.up * .74f, .071f, .071f, CampPole126);
                detail.Quad(pole + new Vector3(.02f, .47f, -.012f), pole + new Vector3(.02f, .72f, -.012f),
                    pole + new Vector3(.35f, .66f, -.025f), pole + new Vector3(.31f, .49f, -.021f), team, 2f);
                highest = Mathf.Max(highest, .80f);
            }
        }
    }
}
