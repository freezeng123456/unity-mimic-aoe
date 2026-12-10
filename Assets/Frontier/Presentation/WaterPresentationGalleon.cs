using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        private static void BuildPortugueseGalleon(Transform root, Color team, int owner)
        {
            const float length = 2.58f;
            var hull = new ArchitecturalGeometry();
            var deck = new ArchitecturalGeometry();
            var sails = new ArchitecturalGeometry();
            var motion = root.gameObject.AddComponent<BoatPresentationMotion>();
            var rig = root.gameObject.AddComponent<UnitRig>();
            var brass = ArchitecturalMaterials.Get(Surface.Metal, new Color(.67f, .47f, .23f));
            var glass = ArchitecturalMaterials.Get(Surface.Glass, new Color(.16f, .24f, .24f));
            var pennant = ArchitecturalMaterials.Get(Surface.Cloth, team);

            BuildRiverHull(hull, 1.1f, length, team, World.PortugueseGalleon);
            // The raised sterncastle and broad double square rigs separate this silhouette from the Fluyt.
            deck.Box(new Vector3(0, .74f, -1.71f), new Vector3(1.27f, .49f, .92f), DarkWood);
            deck.Box(new Vector3(0, 1.01f, -1.85f), new Vector3(1.12f, .14f, .71f), Wood);
            deck.Box(new Vector3(0, .99f, -2.21f), new Vector3(1.15f, .085f, .13f), brass);
            for (int i = -1; i <= 1; i++)
            {
                deck.Box(new Vector3(i * .29f, .81f, -2.182f), new Vector3(.23f, .21f, .04f), brass);
                deck.Box(new Vector3(i * .29f, .81f, -2.208f), new Vector3(.175f, .145f, .018f), glass);
            }
            deck.Beam(new Vector3(0, .73f, 2.01f), new Vector3(0, 1.25f, 2.94f), .09f, .08f, Wood);
            foreach (float side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = -.91f + i * .49f;
                    float x = side * (i < 3 ? 1.025f : .92f);
                    deck.Box(new Vector3(x, .45f, z), new Vector3(.12f, .19f, .27f), DarkWood);
                    deck.Cylinder(new Vector3(x, .54f, z), .09f, .41f, Iron, 10, Quaternion.Euler(0, 0, 90));
                }
                deck.Beam(new Vector3(side * .55f, 1.05f, -2.15f), new Vector3(side * .69f, .71f, -.9f), .04f, .07f, brass);
            }

            Mast(.94f, .70f, 2.65f);
            Mast(-.31f, .92f, 3.13f);
            var mizzenTop = new Vector3(0, 2.13f, -1.64f);
            var mizzenFoot = new Vector3(0, 1.2f, -2.27f);
            var mizzenClew = new Vector3(.32f, 1.15f, -1.15f);
            sails.Beam(new Vector3(0, .98f, -1.72f), mizzenTop, .052f, .052f, Wood);
            sails.Beam(mizzenFoot, mizzenTop, .032f, .032f, DarkWood);
            sails.Triangle(mizzenTop, mizzenFoot, mizzenClew, Canvas);
            sails.Triangle(mizzenClew, mizzenFoot, mizzenTop, Canvas);
            var top = new Vector3(0, 3.24f, -.31f);
            var tip = top + new Vector3(.53f, -.06f, -.04f);
            sails.Triangle(top, top - Vector3.up * .19f, tip, pennant);
            sails.Triangle(tip, top - Vector3.up * .19f, top, pennant);

            motion.SetMuzzle(new Vector3(1.23f, .66f, -.42f), true);
            motion.AddCrew(deck, new Vector3(.22f, 1.09f, -1.63f), owner, true);
            motion.AddCrew(deck, new Vector3(-.35f, .36f, .18f), owner, true);
            hull.Create(root, "Galleon plank-built hull");
            deck.CreateBoatFittings(root, "Galleon sterncastle and broadside", motion, BoatPresentationMotion.FloodingThreshold);
            sails.CreateBoatFittings(root, "Galleon square rigs and lateen mizzen", motion, BoatPresentationMotion.DamagedThreshold);
            BuildWake(root, motion, length);
            motion.HullLength = length;
            motion.Capture();
            rig.CaptureInitialPose();

            void Mast(float z, float halfWidth, float height)
            {
                sails.Beam(new Vector3(0, .31f, z), new Vector3(0, height + .12f, z), .061f, .061f, Wood);
                SquareSail(z, halfWidth, height - .70f, height - 1.48f);
                SquareSail(z, halfWidth * .69f, height, height - .59f);
                foreach (float side in new[] { -1f, 1f })
                    sails.Beam(new Vector3(0, height - .48f, z), new Vector3(side * .78f, .55f, z - .41f), .018f, .018f, Rope);
            }

            void SquareSail(float z, float width, float upper, float lower)
            {
                sails.Beam(new Vector3(-width - .08f, upper, z), new Vector3(width + .08f, upper, z), .041f, .041f, Wood);
                Vector3 Point(float across, float drop) => new Vector3(width * across * (1 - .17f * drop),
                    Mathf.Lerp(upper, lower, drop) + .05f * drop * across * across,
                    z + Mathf.Sin(drop * Mathf.PI * .81f) * (.21f - .11f * across * across));
                for (int i = 0; i < 6; i++) for (int j = 0; j < 3; j++)
                {
                    float left = i / 3f - 1, right = (i + 1) / 3f - 1;
                    var a = Point(left, j / 3f); var b = Point(right, j / 3f);
                    var c = Point(right, (j + 1) / 3f); var d = Point(left, (j + 1) / 3f);
                    sails.Quad(a, b, c, d, Canvas);
                    sails.Quad(d, c, b, a, Canvas);
                }
            }
        }
    }
}
