using UnityEngine;

namespace Frontier
{
    public static partial class DetailedEnvironment
    {
        private static void Acacia(Model model)
        {
            var bark = model.Layer("Acacia sweeping trunk and boughs", new Color(.39f, .287f, .187f), WoodlandFinish.Bark);
            var roots = model.Layer("Acacia exposed roots", new Color(.47f, .34f, .22f), WoodlandFinish.Bark);
            var shade = model.Layer("Acacia umbrella shaded foliage", new Color(.215f, .29f, .115f), WoodlandFinish.Foliage);
            var leaves = model.Layer("Acacia umbrella foliage", new Color(.35f, .438f, .17f), WoodlandFinish.Foliage);
            var tips = model.Layer("Acacia umbrella sunlit edges", new Color(.46f, .528f, .235f), WoodlandFinish.Foliage);
            float phase = model.Range(0, 2 * Mathf.PI);
            float height = model.Range(3.05f, 3.55f);
            var lean = new Vector3(model.Range(-.26f, .26f), 0, model.Range(-.23f, .23f));
            var fork = Vector3.up * (height * .58f) + lean;
            var crown = Vector3.up * height + lean;
            model.Mark("Trunk", fork);
            model.Mark("Crown", crown);
            WoodySweep(bark, 10, phase, (Vector3.down * .045f, .29f), (Vector3.up * .37f, .21f),
                (Vector3.up * 1.18f + lean * .26f, .145f), (fork, .124f), (crown, .026f));
            for (int i = 0; i < 4; i++)
            {
                float angle = phase + i * Mathf.PI * .5f;
                var root = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * model.Range(.43f, .64f);
                WoodySweep(roots, 6, angle, (root + Vector3.up * .025f, .018f),
                    (root * .53f + Vector3.up * .10f, .065f), (Vector3.up * .29f, .085f));
            }

            // The trunk fans out into low, forked limbs. Flattened lobes overlap
            // near the center and leave shallow notches around the umbrella rim.
            for (int i = 0; i < 5; i++)
            {
                float angle = phase + i * (2 * Mathf.PI / 5) + model.Range(-.15f, .15f);
                var outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle) * .78f);
                var elbow = Vector3.Lerp(fork, crown, .44f) + outward * .73f;
                var branch = crown + outward * model.Range(1.06f, 1.43f) - Vector3.up * model.Range(.06f, .24f);
                var twig = branch + outward * .38f + new Vector3(-outward.z, 0, outward.x) * .33f;
                WoodySweep(bark, 7, angle, (fork - Vector3.up * .14f, .098f), (elbow, .065f),
                    (branch - Vector3.up * .27f, .037f), (branch + Vector3.up * .10f, .012f));
                WoodySweep(bark, 5, angle, (elbow, .040f),
                    (Vector3.Lerp(elbow, twig, .68f) - Vector3.up * .15f, .025f), (twig, .007f));
                CrownLobe(shade, branch - Vector3.up * .08f, new Vector3(.82f, .27f, .69f), angle, false);
                CrownLobe(i % 2 == 0 ? tips : leaves, branch + Vector3.up * .18f,
                    new Vector3(.78f, .25f, .66f), angle + .48f, false);
                CrownLobe(leaves, twig + Vector3.up * .12f, new Vector3(.46f, .21f, .42f), angle - .76f, false);
            }
            CrownLobe(leaves, crown + Vector3.up * .25f, new Vector3(1.09f, .33f, .88f), phase, false);
            CrownLobe(tips, crown + Vector3.up * .42f, new Vector3(.66f, .21f, .51f), phase + 1, false);
        }

        private static void Gazelle(Model model,int id)
        {
            var tan = model.Layer("Gazelle sand-colored coat", new Color(.69f, .464f, .258f));
            var pale = model.Layer("Gazelle pale throat and belly", new Color(.87f, .796f, .631f));
            var dark = model.Layer("Gazelle dark flanks and hooves", new Color(.22f, .155f, .105f));
            model.Mark("Gazelle body", new Vector3(0, .89f, 0));
            model.Mark("Gazelle head", new Vector3(0, 1.45f, .59f));
            var sections = new[]
            {
                new Section(new Vector3(0,.93f,-.53f),.075f,.11f),
                new Section(new Vector3(0,.91f,-.35f),.175f,.245f),
                new Section(new Vector3(0,.90f,-.04f),.187f,.239f),
                new Section(new Vector3(0,.95f,.24f),.153f,.26f),
                new Section(new Vector3(0,1.02f,.40f),.106f,.147f)
            };
            GazelleCoat(sections,tan,pale,dark);
            var throat = new Vector3(0, 1.33f, .49f);
            WoodySweep(tan, 10, 0, (new Vector3(0, 1.015f, .27f), .135f),
                (new Vector3(0, 1.20f, .42f), .101f), (throat + Vector3.up * .09f, .078f));
            pale.Tube(new Vector3(0, 1.09f, .41f), throat + new Vector3(0, .025f, .085f), .059f, .048f, 8);
            tan.LoftZ(new[]
            {
                new Section(new Vector3(0,1.46f,.43f),.068f,.078f),
                new Section(new Vector3(0,1.45f,.55f),.090f,.105f),
                new Section(new Vector3(0,1.38f,.73f),.047f,.048f)
            }, 9);
            dark.Ovoid(new Vector3(0, 1.378f, .746f), new Vector3(.047f, .036f, .03f), 8, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                dark.Ovoid(new Vector3(side * .078f, 1.478f, .563f), new Vector3(.016f, .021f, .025f), 6, 4);
                var ear = new Vector3(side * .06f, 1.514f, .458f);
                LeafBlade(tan, pale, ear, ear + new Vector3(side * .16f, .148f, -.095f), .048f);
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end < 0 ? -.36f : .245f;
                    var foot = new Vector3(side * .133f, .054f, z + side * .035f);
                    var joint = new Vector3(side * .121f, .43f, z + (end < 0 ? -.12f : .026f));
                    WoodySweep(tan, 7, 0, (new Vector3(side * .115f, .85f, z), end < 0 ? .069f : .053f),
                        (joint, .023f), (foot + Vector3.up * .035f, .017f));
                    dark.Box(foot, new Vector3(.056f, .076f, .085f));
                }
                float hornLength = (uint)id % 3 == 1 ? .26f : .47f;
                var horn = new Vector3(side * .051f, 1.525f, .502f);
                WoodySweep(dark, 7, side, (horn, .035f),
                    (horn + new Vector3(side * .046f, hornLength * .37f, -.077f), .026f),
                    (horn + new Vector3(side * .07f, hornLength * .75f, -.115f), .016f),
                    (horn + new Vector3(side * .065f, hornLength, -.053f), .003f));
            }
            dark.Tube(new Vector3(0, 1.02f, -.48f), new Vector3(0, .88f, -.64f), .039f, .014f, 7);
        }

        private static void GazelleCoat(Section[] sections,Batch tan,Batch pale,Batch dark)
        {
            const int sides = 16;
            Vector3 Point(Section section,int side)
            {
                float angle = side * (2 * Mathf.PI / sides);
                return section.center + new Vector3(section.width * Mathf.Cos(angle),section.height * Mathf.Sin(angle),0);
            }
            for (int side = 0; side < sides; side++)
            {
                var coat = side == 8 || side == 15 ? dark : side > 8 && side < 15 ? pale : tan;
                for (int row = 0; row < sections.Length - 1; row++)
                    coat.Quad(Point(sections[row],side),Point(sections[row],side + 1),
                        Point(sections[row + 1],side + 1),Point(sections[row + 1],side));
                coat.Tri(sections[0].center,Point(sections[0],side + 1),Point(sections[0],side));
                var front = sections[sections.Length - 1];
                coat.Tri(front.center,Point(front,side),Point(front,side + 1));
            }
        }
    }
}
