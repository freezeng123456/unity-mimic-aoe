using UnityEngine;
using S = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        static void BuildFluyt(Transform root, Color team)
        {
            const float length = 2.49f;
            var hull = new ArchitecturalGeometry();
            var deck = new ArchitecturalGeometry();
            var carvedOak = ArchitecturalMaterials.Get(S.Wood, new Color(.27f, .18f, .106f));
            var paint = ArchitecturalMaterials.Get(S.Wood, new Color(.16f, .31f, .26f));
            var gold = ArchitecturalMaterials.Get(S.Metal, new Color(.68f, .47f, .22f));
            var trim = ArchitecturalMaterials.Get(S.Cloth, team);
            var seam = ArchitecturalMaterials.Get(S.Cloth, new Color(.64f, .55f, .38f));
            var glass = ArchitecturalMaterials.Get(S.Glass, new Color(.15f, .26f, .28f));
            const int segments = 32;
            // The broad waterline and the narrowed upper deck make the
            // fluyt's tumblehome visible from overhead as well as broadside.
            var beam = new[] { .42f, .70f, .96f, 1.04f, 1.04f, .98f, .89f, .79f, .72f };
            var heights = new[] { -.30f, -.22f, -.13f, -.035f, .085f, .21f, .35f, .49f, .63f };
            Vector3 Edge(int i, int tier)
            {
                float angle = i * Mathf.PI * 2 / segments;
                float cosine = Mathf.Cos(angle);
                float x = Mathf.Sin(angle) * beam[tier] * (cosine > 0 ? 1f - .31f * cosine : 1f + cosine * .11f);
                float z = cosine * length * (.83f + tier * .021f);
                float sheer = Mathf.Pow(Mathf.Abs(cosine), 4) * (cosine < 0 ? .34f : .16f);
                return new Vector3(x, heights[tier] + sheer * tier / 8f, z);
            }
            for (int i = 0; i < segments; i++)
            {
                for (int tier = 0; tier < heights.Length - 1; tier++)
                {
                    var material = tier == 6 ? paint : tier == 3 ? carvedOak : tier % 2 == 0 ? Wood : PaleWood;
                    hull.Quad(Edge(i + 1, tier), Edge(i + 1, tier + 1), Edge(i, tier + 1), Edge(i, tier), material);
                }
                var rail = Edge(i, 8);
                var next = Edge(i + 1, 8);
                hull.Beam(rail, next, .052f, .062f, carvedOak);
                var inner = Vector3.Scale(rail, new Vector3(.91f, 1, .97f)) - Vector3.up * .05f;
                var innerNext = Vector3.Scale(next, new Vector3(.91f, 1, .97f)) - Vector3.up * .05f;
                hull.Quad(rail, next, innerNext, inner, paint);
                hull.Triangle(new Vector3(0, .54f, 0), inner, innerNext, PaleWood);
            }

            // A carved, rising stern and two rows of colored windows stand
            // above the cargo hatch and recessed gun ports.
            deck.Box(new Vector3(0, .79f, -1.70f), new Vector3(.96f, .48f, .84f), paint);
            deck.Box(new Vector3(0, 1.03f, -1.72f), new Vector3(1.02f, .085f, .93f), PaleWood);
            deck.Box(new Vector3(0, .76f, -2.14f), new Vector3(.78f, .39f, .069f), carvedOak);
            for (int column = -1; column <= 1; column++)
            {
                var position = new Vector3(column * .226f, .80f, -2.185f);
                deck.Box(position, new Vector3(.20f, .16f, .037f), gold);
                deck.Box(position - Vector3.forward * .025f, new Vector3(.158f, .121f, .026f), glass);
                deck.Box(position - Vector3.forward * .042f, new Vector3(.015f, .127f, .024f), PaleWood);
            }
            foreach (int side in new[] { -1, 1 })
            {
                deck.Beam(new Vector3(side * .45f, .69f, -1.29f), new Vector3(side * .31f, .96f, -2.20f), .058f, .066f, gold);
                foreach (float z in new[] { -.60f, .04f, .68f })
                {
                    deck.Box(new Vector3(side * .779f, .44f, z), new Vector3(.065f, .19f, .23f), carvedOak);
                    deck.Cylinder(new Vector3(side * .817f, .49f, z), .060f, .26f, Iron, 12, Quaternion.Euler(0, 0, 90));
                }
            }
            deck.Box(new Vector3(0, .61f, -.29f), new Vector3(.69f, .125f, .70f), carvedOak);
            for (int plank = 0; plank < 6; plank++)
            {
                var slat = new Vector3(0, .68f, -.59f + plank * .12f);
                if (plank == 3)
                    BreakBoatBeam(deck, slat + Vector3.left * .32f, slat + Vector3.right * .32f, .037f, .068f, PaleWood, Vector3.up * .08f);
                else
                    deck.Box(slat, new Vector3(.64f, .037f, .068f), PaleWood);
            }
            Barrel(deck, new Vector3(-.36f, .60f, 1.31f), .11f, .26f);
            Barrel(deck, new Vector3(.32f, .60f, 1.40f), .10f, .25f);
            deck.Beam(new Vector3(0, .58f, 1.94f), new Vector3(0, 1.09f, 2.75f), .076f, .076f, carvedOak);
            deck.Beam(new Vector3(0, .36f, -2.20f), new Vector3(0, -.19f, -2.27f), .078f, .075f, carvedOak);

            var sails = new ArchitecturalGeometry();
            SquareRig(-.33f, .74f, 2.29f, 1.30f);
            SquareRig(.91f, .56f, 2.05f, 1.23f);
            // Smaller triangular mizzen, distinct from the frigate's paired square rigs.
            var high = new Vector3(0, 1.91f, -1.43f);
            var front = new Vector3(0, 1.10f, -.94f);
            var aft = new Vector3(.24f, 1.12f, -1.97f);
            sails.Beam(new Vector3(0, .97f, -1.57f), high, .058f, .057f, carvedOak);
            sails.Beam(high, front, .042f, .042f, carvedOak);
            sails.Triangle(high, front, aft, Canvas);
            sails.Triangle(aft, front, high, Canvas);
            sails.Beam(high, new Vector3(.64f, .68f, -1.94f), .018f, .018f, Rope);
            var flag = new Vector3(0, 2.30f, -.33f);
            var outer = flag + new Vector3(.40f, -.025f, -.07f);
            sails.Quad(flag, flag - Vector3.up * .17f, outer - Vector3.up * .17f, outer, trim);
            sails.Quad(outer, outer - Vector3.up * .17f, flag - Vector3.up * .17f, flag, trim);

            void SquareRig(float z, float halfWidth, float top, float foot)
            {
                sails.Beam(new Vector3(0, .57f, z), new Vector3(0, top + .031f, z), .071f, .071f, carvedOak);
                var yardA = new Vector3(-halfWidth - .065f, top - .09f, z);
                var yardB = new Vector3(halfWidth + .065f, top - .09f, z);
                sails.Beam(yardA, yardB, .046f, .046f, carvedOak);
                Vector3 Panel(float span, float height)
                {
                    float bend = Mathf.Sin(height * Mathf.PI * .89f) * (.20f + .12f * (1 - span * span));
                    return new Vector3(halfWidth * span * (1 - height * .20f),
                        Mathf.Lerp(top - .105f, foot, height) + height * .075f * span * span, z + bend);
                }
                const int panels = 8;
                void SailStrip(int i)
                {
                    float left = (i / (float)panels) * 2 - 1, right = ((i + 1f) / panels) * 2 - 1;
                    foreach (var band in new[] { 0f, .46f })
                    {
                        float end = band == 0 ? .46f : 1;
                        var a = Panel(left, band); var b = Panel(right, band);
                        var c = Panel(right, end); var d = Panel(left, end);
                        var cloth = i == 0 || i == panels - 1 ? seam : Canvas;
                        sails.Quad(a, b, c, d, cloth);
                        sails.Quad(d, c, b, a, cloth);
                    }
                }
                for (int i = 0; i < panels; i++)
                    if (i < 2 || i >= 6) SailStrip(i);
                sails.AddDamageAlternative(() => { for (int i = 2; i < 6; i++) SailStrip(i); },
                    () => CutPanelOpening(sails, (u, v) => Panel(u - .5f, v), Canvas));
                foreach (int side in new[] { -1, 1 })
                {
                    var tie = new Vector3(side * .68f, .67f, z - .46f);
                    sails.Beam(new Vector3(0, top - .01f, z), tie, .016f, .016f, Rope);
                    if(side < 0) BreakBoatBeam(sails, Panel(side, 1), tie, .016f, .016f, Rope, Vector3.down * .17f);
                    else sails.Beam(Panel(side, 1), tie, .016f, .016f, Rope);
                }
            }

            var motion = root.gameObject.AddComponent<BoatPresentationMotion>();
            hull.Create(root, "Fluyt / pear-shaped planked hull");
            deck.CreateBoatFittings(root, "Fluyt / cargo deck, gunports and stern gallery", motion, BoatPresentationMotion.FloodingThreshold);
            sails.CreateBoatFittings(root, "Fluyt / three masts and canvas rigging", motion, BoatPresentationMotion.DamagedThreshold);
            motion.HullLength = length;
            motion.SetMuzzle(new Vector3(.817f + .26f * .5f, .49f, .04f), true);
            BuildWake(root, motion, length);
            motion.Capture();
        }
    }
}
