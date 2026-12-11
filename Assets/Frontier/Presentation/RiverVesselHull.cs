using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        static void BuildRiverHull(ArchitecturalGeometry geometry, float width, float length, Color team, string role)
        {
            bool ironclad = role=="monitor"||World.IsIronclad(role);
            var (bowTaper, sternFullness, sternLift, bowLift, freeboard) = role switch
            {
                "fishing_boat" => (.29f, .08f, .08f, .13f, .38f),
                "gunboat" => (.43f, .02f, .07f, .11f, .40f),
                World.FederalSloop => (.49f, .12f, .25f, .19f, .45f),
                "transport_ship" => (.18f, .32f, .10f, .12f, .43f),
                "frigate" => (.37f, .18f, .24f, .17f, .47f),
                World.TexasIronclad or World.AmericanIronclad => (.22f, .35f, .08f, .045f, .40f),
                World.TexasSteamer or World.AmericanSteamer => (.28f, .35f, .11f, .12f, .47f),
                World.Galleass => (.48f, .12f, .20f, .13f, .42f),
                World.Xebec => (.58f, .04f, .22f, .16f, .37f),
                World.Galleon => (.45f, .18f, .35f, .21f, .56f),
                _ => (.09f, .28f, .022f, .034f, .345f)
            };
            var belt = ironclad ? Iron : ArchitecturalMaterials.Get(Surface.Wood,
                role == "frigate" ? new Color(.22f, .28f, .28f) : Color.Lerp(team, DarkWood.color, .52f));
            var upper = role switch
            {
                "fishing_boat" => ArchitecturalMaterials.Get(Surface.Wood, new Color(.52f, .40f, .23f)),
                "gunboat" => DarkWood,
                "frigate" => Wood,
                "monitor" or World.TexasIronclad or World.AmericanIronclad => Iron,
                _ => PaleWood
            };
            var finishes = new[] { DarkWood, Wood, ironclad ? Iron : Wood, belt, upper };
            var beams = ironclad ? new[] { .56f, .80f, .98f, 1f, .97f, .94f }
                : new[] { .42f, .66f, .86f, .96f, 1f, .97f };
            var heights = new[] { -.27f, -.165f, -.055f, .115f, freeboard - .095f, freeboard };
            const int segments = 24;
            int rim = heights.Length - 1;
            Vector3 Section(int step, int band)
            {
                float angle = step * Mathf.PI * 2 / segments;
                float cosine = Mathf.Cos(angle), forward = Mathf.Max(0, cosine), aft = Mathf.Max(0, -cosine);
                float sheer = bowLift * forward * forward * forward + sternLift * aft * aft * aft;
                float side = Mathf.Sin(angle) * width * beams[band] * (1 - bowTaper * forward);
                // A rounded, fuller run leaves more width towards the stern of
                // a carrier or ironclad, with the same overall beam.
                float stern = aft * (1 + sternFullness * (1 - aft * aft));
                float longitudinal = (forward - stern) * length * Mathf.Lerp(.76f, 1, band / (float)rim);
                return new Vector3(side, heights[band] + sheer * band / rim, longitudinal);
            }

            for (int band = 0; band < rim; band++)
            {
                int columns = segments + 1;
                var points = new Vector3[columns * 2];
                var normals = new Vector3[points.Length];
                var uv = new Vector2[points.Length];
                var triangles = new int[segments * 6];
                float arc = 0;
                for (int step = 0; step <= segments; step++)
                {
                    if (step > 0) arc += Vector3.Distance(Section(step - 1, rim), Section(step, rim));
                    for (int edge = 0; edge <= 1; edge++)
                    {
                        int level = band + edge, at = step + edge * columns;
                        points[at] = Section(step, level);
                        var up = Section(step, Mathf.Min(rim, level + 1)) - Section(step, Mathf.Max(0, level - 1));
                        var across = Section(step - 1, level) - Section(step + 1, level);
                        normals[at] = Vector3.Cross(up, across).normalized;
                        uv[at] = new Vector2(arc, points[at].y);
                    }
                    if (step == segments) continue;
                    int start = step * 6;
                    triangles[start] = step + 1; triangles[start + 1] = step + columns + 1; triangles[start + 2] = step + columns;
                    triangles[start + 3] = step + 1; triangles[start + 4] = step + columns; triangles[start + 5] = step;
                }
                geometry.AddSurface(points, normals, uv, triangles, finishes[band]);
            }

            var deck = new Vector3[segments + 2];
            var deckNormals = new Vector3[deck.Length];
            var deckUv = new Vector2[deck.Length];
            var deckFaces = new int[segments * 3];
            deck[0] = Vector3.up * .319f;
            deckNormals[0] = Vector3.up;
            for (int step = 0; step < segments; step++)
            {
                var a = Section(step, rim);
                var b = Section(step + 1, rim);
                var insideA = new Vector3(a.x * .88f, .319f, a.z * .96f);
                var insideB = new Vector3(b.x * .88f, .319f, b.z * .96f);
                geometry.Quad(a, b, insideB, insideA, ironclad ? Iron : Wood);
                geometry.Beam(a, b, .045f, .055f, ironclad ? Iron : upper);
                deck[step + 1] = insideA;
                deckNormals[step + 1] = Vector3.up;
                deckUv[step + 1] = new Vector2(insideA.x, insideA.z);
                int at = step * 3;
                deckFaces[at] = 0; deckFaces[at + 1] = step + 1; deckFaces[at + 2] = step + 2;
            }
            deck[segments + 1] = deck[1];
            deckNormals[segments + 1] = deckNormals[1];
            deckUv[segments + 1] = deckUv[1];
            geometry.AddSurface(deck, deckNormals, deckUv, deckFaces, ironclad ? Iron : PaleWood);
            geometry.Beam(new Vector3(0, -.15f, length * .83f), Section(0, rim),
                .065f, .065f, ironclad ? Iron : upper);
        }
    }
}
