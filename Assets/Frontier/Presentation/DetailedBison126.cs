using UnityEngine;

namespace Frontier
{
    public static partial class DetailedEnvironment
    {
        private static void Bison126(Model model)
        {
            var coat = model.Layer("Bison coat and hindquarters", new Color(.39f, .265f, .178f));
            var mane = model.Layer("Bison heavy shoulder and shag", new Color(.255f, .158f, .107f));
            var dark = model.Layer("Bison beard, muzzle and hooves", new Color(.122f, .083f, .065f));
            var horn = model.Layer("Bison curled horns", new Color(.53f, .489f, .397f));

            model.Mark("Bison hump", new Vector3(0, 1.61f, .35f));
            model.Mark("Bison head", new Vector3(0, 1.01f, .90f));
            coat.LoftZ(new[]
            {
                new Section(new Vector3(0,.95f,-.91f),.06f,.125f),
                new Section(new Vector3(0,.96f,-.77f),.25f,.31f),
                new Section(new Vector3(0,.99f,-.47f),.345f,.38f),
                new Section(new Vector3(0,1.04f,-.21f),.375f,.43f),
                new Section(new Vector3(0,1.06f,.10f),.315f,.39f)
            }, 16);
            mane.LoftZ(new[]
            {
                new Section(new Vector3(0,1.08f,-.29f),.36f,.42f),
                new Section(new Vector3(0,1.115f,-.09f),.407f,.498f),
                new Section(new Vector3(0,1.19f,.18f),.437f,.515f),
                new Section(new Vector3(0,1.21f,.39f),.437f,.491f),
                new Section(new Vector3(0,1.12f,.63f),.345f,.403f),
                new Section(new Vector3(0,1.035f,.76f),.245f,.284f)
            }, 18);
            mane.LoftZ(new[]
            {
                new Section(new Vector3(0,1.10f,.65f),.245f,.25f),
                new Section(new Vector3(0,1.075f,.83f),.258f,.281f),
                new Section(new Vector3(0,.998f,1.01f),.207f,.223f),
                new Section(new Vector3(0,.884f,1.17f),.143f,.126f)
            }, 14);
            dark.Ovoid(new Vector3(0,.876f,1.185f), new Vector3(.145f,.104f,.086f), 12, 6);
            dark.LoftZ(new[]
            {
                new Section(new Vector3(0,.788f,.79f),.117f,.173f),
                new Section(new Vector3(0,.744f,.92f),.151f,.247f),
                new Section(new Vector3(0,.771f,1.045f),.106f,.189f)
            }, 12);

            for (int side = -1; side <= 1; side += 2)
            {
                var brow = new Vector3(side * .220f, 1.115f, .969f);
                dark.Ovoid(brow, new Vector3(.021f, .037f, .039f), 9, 4);
                var baseHorn = new Vector3(side * .19f, 1.245f, .859f);
                WoodySweep(horn, 10, .7f, (baseHorn, .071f),
                    (baseHorn + new Vector3(side * .143f, .005f, .015f), .062f),
                    (baseHorn + new Vector3(side * .225f, .072f, .024f), .041f),
                    (baseHorn + new Vector3(side * .233f, .195f, .016f), .013f),
                    (baseHorn + new Vector3(side * .211f, .224f, .006f), .004f));
                var ear = new Vector3(side * .228f, 1.167f, .785f);
                LeafBlade(mane, dark, ear, ear + new Vector3(side * .16f, .034f, -.115f), .055f);

                var hindFoot = new Vector3(side * .238f, .081f, -.68f - side * .032f);
                WoodySweep(coat, 9, 0, (new Vector3(side * .243f,.842f,-.54f), .150f),
                    (new Vector3(side * .246f,.495f,-.48f), .105f),
                    (new Vector3(side * .244f,.317f,-.66f), .070f), (hindFoot + Vector3.up * .047f, .054f));
                var foreFoot = new Vector3(side * .252f, .088f, .451f + side * .061f);
                WoodySweep(mane, 9, 0, (new Vector3(side * .249f,.895f,.416f), .191f),
                    (new Vector3(side * .257f,.508f,.405f), .104f),
                    (new Vector3(side * .255f,.298f,.434f), .066f), (foreFoot + Vector3.up * .045f, .060f));
                foreach (var foot in new[] { foreFoot, hindFoot })
                    dark.Ovoid(foot, new Vector3(.077f,.084f,.102f), 10, 5);

                // Short uneven locks cut into the shoulder silhouette near the knees.
                for (int tuft = 0; tuft < 4; tuft++)
                {
                    var baseFur = new Vector3(side * (.333f + tuft % 2 * .02f), .76f, .03f + .15f * tuft);
                    var tip = baseFur + new Vector3(side * .035f, -model.Range(.13f,.22f), .04f);
                    mane.Tube(baseFur, tip, .074f, .005f, 6);
                }
            }
            WoodySweep(coat, 7, 0, (new Vector3(0, 1.075f, -.83f), .052f),
                (new Vector3(.068f,.86f,-.98f), .033f), (new Vector3(.13f,.69f,-.975f), .024f));
            dark.Ovoid(new Vector3(.127f,.669f,-.978f), new Vector3(.057f,.105f,.061f), 9, 5);
        }
    }
}
