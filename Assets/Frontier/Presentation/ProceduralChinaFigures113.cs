using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static readonly Color BannerLeather113 = new Color(.25f, .13f, .085f);
        private static readonly Color BannerLinen113 = new Color(.82f, .72f, .55f);
        private static readonly Color BannerSkin113 = new Color(.75f, .52f, .34f);

        private static bool TryChinaFieldFigure113(Transform root, UnitRig rig, EntityState entity, Color team)
        {
            string id = entity.def.id;
            bool pike = id == "qiang_pikeman";
            bool archer = id == "keshik";
            bool mounted = archer || id == "steppe_rider";
            if (!pike && !mounted && id != "chu_ko_nu") return false;

            rig.RiderSeatHeight = .95f;
            float seat = mounted ? rig.RiderSeatHeight : 0;
            var figure = Pivot(root, "Banner field uniform", Vector3.up * seat);
            Color coat = pike ? new Color(.44f, .20f, .14f) : archer ? new Color(.28f, .43f, .32f)
                : mounted ? new Color(.58f, .42f, .23f) : new Color(.30f, .45f, .49f);
            if (mounted) ChinaFieldHorse113(root, rig, team, archer);

            ChinaShape113(figure, "Single tailored coat", coat,
                Ring113(.47f, .28f, .19f, .02f), Ring113(.53f, .33f, .22f, .02f),
                Ring113(.76f, .24f, .18f), Ring113(.89f, .21f, .175f),
                Ring113(1.07f, .26f, .20f, .015f), Ring113(1.23f, .31f, .185f, .01f),
                Ring113(1.32f, .26f, .15f), Ring113(1.37f, .115f, .115f));
            ChinaShape113(figure, "Shaped wrap belt", team,
                Ring113(.78f, .248f, .187f), Ring113(.81f, .247f, .193f),
                Ring113(.90f, .23f, .186f), Ring113(.92f, .227f, .182f));
            ChinaShape113(figure, "Curved collar lining", BannerLinen113,
                Ring113(1.31f, .142f, .13f, .045f), Ring113(1.35f, .13f, .12f, .025f),
                Ring113(1.41f, .105f, .105f, .025f));
            ChinaFigureArmor113(figure, pike, mounted, team);
            ChinaFigureHead113(figure, pike, mounted, archer, team);

            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = Pivot(root, side < 0 ? "Left shoulder" : "Right shoulder", new Vector3(side * .30f, 1.25f + seat, .05f));
                var elbow = Pivot(shoulder, "Elbow", Vector3.down * .36f);
                var hand = Pivot(elbow, "Hand", Vector3.down * .34f);
                var leg = Pivot(root, side < 0 ? "Left leg" : "Right leg", new Vector3(side * (mounted ? .40f : .17f), .65f + seat, mounted ? -.08f : 0));
                var knee = Pivot(leg, "Knee", Vector3.down * .34f);
                if (side < 0)
                {
                    rig.LeftShoulder = shoulder;
                    rig.LeftElbow = elbow;
                    rig.LeftHand = hand;
                    rig.LeftLeg = leg;
                    rig.LeftKnee = knee;
                }
                else
                {
                    rig.RightShoulder = shoulder;
                    rig.RightElbow = elbow;
                    rig.RightHand = hand;
                    rig.RightLeg = leg;
                    rig.RightKnee = knee;
                }
                ChinaShape113(shoulder, "Continuous sleeve", coat,
                    Ring113(-.38f, .081f, .088f), Ring113(-.30f, .094f, .10f, .015f),
                    Ring113(-.14f, .12f, .117f), Ring113(-.04f, .142f, .126f),
                    Ring113(.025f, .111f, .096f), Ring113(.052f, .049f, .05f));
                if (pike)
                    ChinaShape113(shoulder, "Domed shoulder guard", ChinaSteel113,
                        Ring113(-.14f, .139f, .130f), Ring113(-.11f, .153f, .143f),
                        Ring113(-.024f, .144f, .133f), Ring113(.035f, .103f, .092f),
                        Ring113(.06f, .043f, .045f));
                ChinaShape113(elbow, "Tapered forearm and rolled cuff", coat,
                    Ring113(-.347f, .064f, .075f), Ring113(-.303f, .087f, .090f),
                    Ring113(-.22f, .084f, .084f), Ring113(-.08f, .096f, .104f),
                    Ring113(.035f, .078f, .088f));
                ChinaShape113(hand, "Curled hand", BannerSkin113,
                    Ring113(-.068f, .057f, .045f, .027f), Ring113(-.038f, .079f, .077f, .022f),
                    Ring113(.023f, .071f, .07f), Ring113(.069f, .052f, .057f));
                ChinaShape113(leg, "Folded riding trousers", mounted ? new Color(.51f, .43f, .30f) : new Color(.46f, .42f, .32f),
                    Ring113(-.37f, .08f, .09f, .012f), Ring113(-.26f, .104f, .101f, .027f),
                    Ring113(-.11f, .114f, .119f), Ring113(.035f, .111f, .109f));
                ChinaShape113(knee, "Continuous leather boot and toe", BannerLeather113,
                    Ring113(-.30f, .091f, .153f, .067f), Ring113(-.271f, .105f, .162f, .066f),
                    Ring113(-.224f, .097f, .144f, .055f), Ring113(-.17f, .073f, .096f, .012f),
                    Ring113(-.07f, .082f, .086f), Ring113(.037f, .102f, .105f));
                if (mounted)
                {
                    leg.localRotation = Quaternion.Euler(-65, 0, side * 8);
                    knee.localRotation = Quaternion.Euler(65, 0, 0);
                }
            }

            if (pike || !mounted)
            {
                rig.WeaponPivot = Pivot(rig.RightHand, "Weapon pivot", Vector3.zero);
                if (pike) ChinaFieldPike113(rig, team);
                else ChinaFieldCrossbow113(rig);
            }
            else Equip(entity, rig, true);
            return true;
        }

        private static void ChinaFigureArmor113(Transform figure, bool pike, bool mounted, Color team)
        {
            Color facing = pike ? new Color(.47f, .44f, .36f) : mounted ? new Color(.38f, .235f, .12f)
                : new Color(.30f, .32f, .30f);
            ChinaShape113(figure, pike ? "Fitted lamellar cuirass" : "Fitted quilted vest", facing,
                Ring113(.916f, .223f, .187f), Ring113(.945f, .256f, .216f),
                Ring113(1.06f, .285f, .231f), Ring113(1.18f, .287f, .225f),
                Ring113(1.275f, .238f, .17f), Ring113(1.317f, .171f, .144f));
            if (pike)
            {
                for (int band = 0; band < 3; band++)
                {
                    float height = 1.014f + band * .083f;
                    ChinaRibbon113(figure, "Bound lamellar seam", ChinaBrass113, .022f,
                        new Vector3(-.221f, height + .022f, .144f), new Vector3(-.13f, height, .21f),
                        new Vector3(0, height - .005f, .244f), new Vector3(.13f, height, .21f),
                        new Vector3(.221f, height + .022f, .144f));
                }
            }
            else
            {
                ChinaRibbon113(figure, "Cloth vest closure", BannerLinen113, .056f,
                    new Vector3(-.134f, 1.32f, .131f), new Vector3(-.041f, 1.237f, .213f),
                    new Vector3(.074f, 1.14f, .236f), new Vector3(.146f, 1.02f, .206f));
                var quiver = Pivot(figure, "Tapered back case", new Vector3(-.18f, 1.12f, -.24f));
                quiver.localRotation = Quaternion.Euler(9, 0, -22);
                ChinaShape113(quiver, "Bound leather case", BannerLeather113,
                    Ring113(-.24f, .062f, .073f), Ring113(-.205f, .083f, .092f),
                    Ring113(.18f, .091f, .092f), Ring113(.245f, .102f, .102f));
                ChinaShape113(quiver, "Case mouth rim", ChinaBrass113,
                    Ring113(.22f, .103f, .104f), Ring113(.26f, .103f, .103f));
            }
            foreach (float side in new[] { -1f, 1f })
            {
                ChinaRibbon113(figure, "Team shoulder facing", team, .09f,
                    new Vector3(side * .17f, 1.06f, .205f), new Vector3(side * .188f, 1.223f, .182f),
                    new Vector3(side * .171f, 1.322f, .104f), new Vector3(side * .154f, 1.342f, -.03f),
                    new Vector3(side * .17f, 1.26f, -.132f), new Vector3(side * .18f, 1.103f, -.188f));
            }
        }

        private static void ChinaFigureHead113(Transform figure, bool pike, bool mounted, bool archer, Color team)
        {
            ChinaShape113(figure, "Sculpted face and jaw", BannerSkin113,
                Ring113(1.374f, .083f, .09f, .047f), Ring113(1.427f, .104f, .114f, .054f),
                Ring113(1.49f, .136f, .133f, .033f), Ring113(1.57f, .148f, .136f, .026f),
                Ring113(1.65f, .138f, .131f, .008f), Ring113(1.695f, .11f, .106f, .005f));
            var nose = Pivot(figure, "Faceted bridge of nose", new Vector3(0, 1.52f, .147f));
            ChinaShape113(nose, "Shaped nose", BannerSkin113,
                Ring113(-.044f, .027f, .027f, .012f), Ring113(-.029f, .032f, .048f, .021f),
                Ring113(.015f, .025f, .036f, .013f), Ring113(.05f, .016f, .021f));
            Color shell = pike ? new Color(.47f, .49f, .48f) : mounted
                ? archer ? new Color(.54f, .39f, .21f) : new Color(.38f, .25f, .14f)
                : new Color(.25f, .31f, .33f);
            ChinaShape113(figure, pike ? "Pointed guard helmet" : mounted ? "Tapered steppe felt cap" : "Flared field cap", shell,
                Ring113(1.596f, pike ? .167f : .183f, .152f, -.012f),
                Ring113(1.628f, pike ? .188f : .207f, .179f),
                Ring113(1.674f, .179f, .167f), Ring113(1.755f, pike ? .135f : .16f, .134f, -.016f),
                Ring113(pike ? 1.866f : 1.805f, .074f, .072f, -.029f),
                Ring113(pike ? 1.905f : 1.816f, .026f, .028f, -.023f));
            ChinaShape113(figure, mounted ? "Swept fur brow" : "Bound hat rim", mounted ? BannerLeather113 : ChinaBrass113,
                Ring113(1.609f, pike ? .184f : .208f, .171f), Ring113(1.642f, pike ? .192f : .211f, .181f),
                Ring113(1.662f, pike ? .185f : .195f, .176f));
            if (pike)
                ChinaShape113(figure, "Wind-swept horsehair plume", team,
                    Ring113(1.886f, .033f, .028f, -.023f), Ring113(1.942f, .057f, .044f, -.043f),
                    Ring113(2.018f, .045f, .036f, -.106f), Ring113(2.043f, .012f, .012f, -.155f));
            else if (mounted)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    var flap = Pivot(figure, "Felt cap ear flap", new Vector3(side * .147f, 1.595f, -.027f));
                    flap.localRotation = Quaternion.Euler(0, 0, -side * 14);
                    ChinaShape113(flap, "Tapered cheek flap", shell,
                        Ring113(-.171f, .031f, .058f, -.036f), Ring113(-.086f, .052f, .084f),
                        Ring113(.026f, .053f, .071f, .012f));
                }
            }
        }

        private static void ChinaFieldPike113(UnitRig rig, Color team)
        {
            var pike = rig.Weapon = Pivot(rig.WeaponPivot, "Qiang leaf-bladed spear", Vector3.zero);
            ChinaShape113(pike, "Tapered ash spear shaft", BannerLeather113,
                Ring113(-.58f, .035f, .035f), Ring113(-.42f, .035f, .035f),
                Ring113(.28f, .031f, .031f), Ring113(2.32f, .022f, .022f));
            ChinaShape113(pike, "Forged leaf with central ridge", new Color(.68f, .73f, .72f),
                Ring113(2.23f, .037f, .035f), Ring113(2.37f, .05f, .037f),
                Ring113(2.49f, .104f, .038f), Ring113(2.67f, .057f, .021f),
                Ring113(2.83f, .003f, .003f));
            ChinaShape113(pike, "Draped dyed tassel", team,
                Ring113(2.04f, .073f, .044f, -.092f), Ring113(2.125f, .091f, .049f, -.065f),
                Ring113(2.23f, .048f, .047f, -.02f), Ring113(2.30f, .03f, .03f));
        }

        private static void ChinaFieldCrossbow113(UnitRig rig)
        {
            var bow = rig.Weapon = Pivot(rig.WeaponPivot, "Chu Ko Nu repeating crossbow", Vector3.zero);
            var stock = Pivot(bow, "Repeater stock", Vector3.zero);
            stock.localRotation = Quaternion.Euler(90, 0, 0);
            ChinaShape113(stock, "Shaped wooden crossbow stock", new Color(.49f, .26f, .11f),
                Ring113(-.52f, .063f, .089f, .029f), Ring113(-.46f, .094f, .102f, .022f),
                Ring113(-.20f, .08f, .075f, .016f), Ring113(.04f, .074f, .062f),
                Ring113(.47f, .071f, .049f), Ring113(.61f, .045f, .038f));
            ChinaShape113(stock, "Tapered repeating bolt magazine", new Color(.43f, .24f, .12f),
                Ring113(-.19f, .068f, .072f, -.107f), Ring113(-.14f, .103f, .099f, -.112f),
                Ring113(.36f, .097f, .095f, -.116f), Ring113(.46f, .065f, .067f, -.107f));
            ChinaShape113(stock, "Forged magazine nose band", ChinaSteel113,
                Ring113(.368f, .097f, .096f, -.117f), Ring113(.408f, .086f, .087f, -.114f));
            foreach (int side in new[] { -1, 1 })
            {
                var limb = Pivot(bow, "Swept crossbow limb", new Vector3(0, .033f, .40f));
                limb.localRotation = Quaternion.Euler(0, 0, -side * 90);
                ChinaShape113(limb, "Laminated tapered bow limb", BannerLeather113,
                    Ring113(0, .044f, .065f), Ring113(.22f, .039f, .057f, .025f),
                    Ring113(.43f, .027f, .043f, -.023f), Ring113(.56f, .014f, .027f, -.114f));
                Beam(bow, "Bow string", new Vector3(side * .56f, .033f, .286f), new Vector3(0, .035f, -.12f), .013f, .013f, BannerLinen113);
            }
            Beam(bow, "Cock and feed lever", new Vector3(0, .131f, -.20f), new Vector3(0, .273f, .13f), .053f, .048f, ChinaSteel113);
            Beam(bow, "Crosswise lever grip", new Vector3(-.098f, .273f, .13f), new Vector3(.098f, .273f, .13f), .057f, .058f, BannerLeather113);
        }

        private static void ChinaFieldHorse113(Transform root, UnitRig rig, Color team, bool archer)
        {
            Color hide = archer ? new Color(.43f, .31f, .22f) : new Color(.56f, .35f, .21f);
            var barrel = Pivot(root, "Horse barrel axis", new Vector3(0, 1.02f, 0));
            barrel.localRotation = Quaternion.Euler(90, 0, 0);
            ChinaShape113(barrel, "Shaped croup, flank and chest", hide,
                Ring113(-.71f, .085f, .117f, -.017f), Ring113(-.58f, .285f, .246f),
                Ring113(-.37f, .361f, .292f), Ring113(-.13f, .34f, .288f),
                Ring113(.15f, .335f, .299f), Ring113(.38f, .324f, .294f, -.023f),
                Ring113(.55f, .226f, .223f, -.041f), Ring113(.62f, .105f, .151f, -.055f));
            ChinaShape113(root, "Swept anatomical neck", hide,
                Ring113(.93f, .228f, .185f, .425f), Ring113(1.07f, .272f, .265f, .453f),
                Ring113(1.27f, .235f, .225f, .542f), Ring113(1.46f, .192f, .176f, .655f),
                Ring113(1.66f, .139f, .137f, .756f), Ring113(1.72f, .095f, .098f, .773f));
            ChinaShape113(root, "Tapered raised mane", BannerLeather113,
                Ring113(1.22f, .076f, .09f, .26f), Ring113(1.39f, .088f, .106f, .362f),
                Ring113(1.58f, .074f, .104f, .492f), Ring113(1.72f, .062f, .082f, .629f),
                Ring113(1.77f, .039f, .044f, .694f));
            rig.HorseHead = Pivot(root, "Horse head pivot", new Vector3(0, 1.62f, .79f));
            var head = Pivot(rig.HorseHead, "Head profile axis", Vector3.zero);
            head.localRotation = Quaternion.Euler(112, 0, 0);
            ChinaShape113(head, "Continuous cheek, nasal bridge and muzzle", hide,
                Ring113(-.12f, .117f, .117f), Ring113(-.05f, .161f, .179f, .012f),
                Ring113(.10f, .156f, .159f), Ring113(.22f, .114f, .115f, -.019f),
                Ring113(.348f, .13f, .102f, -.026f), Ring113(.411f, .111f, .086f, -.012f),
                Ring113(.436f, .082f, .061f));
            ChinaShape113(head, "Fitted noseband", BannerLeather113,
                Ring113(.285f, .126f, .118f, -.022f), Ring113(.324f, .137f, .112f, -.024f));
            foreach (int side in new[] { -1, 1 })
            {
                var eye = Pivot(head, "Horse eye", new Vector3(side * .148f, .103f, -.031f));
                eye.localRotation = Quaternion.Euler(0, 0, side * -21);
                ChinaShape113(eye, "Almond-shaped dark eye", new Color(.103f, .067f, .039f),
                    Ring113(-.037f, .011f, .01f), Ring113(-.009f, .021f, .024f),
                    Ring113(.018f, .019f, .021f), Ring113(.039f, .007f, .007f));
                var ear = Pivot(rig.HorseHead, "Swept ear", new Vector3(side * .105f, .113f, -.066f));
                ear.localRotation = Quaternion.Euler(-11, 0, -side * 13);
                ChinaShape113(ear, "Pointed ear", hide, Ring113(0, .061f, .048f),
                    Ring113(.099f, .046f, .041f, -.023f), Ring113(.19f, .009f, .013f, -.040f));
                var fore = Pivot(root, "Horse foreleg pivot", new Vector3(side * .25f, .91f, .43f));
                var rear = Pivot(root, "Horse hindleg pivot", new Vector3(side * .25f, .91f, -.45f));
                ChinaHorseLeg113(fore, hide, false);
                ChinaHorseLeg113(rear, hide, true);
                if (side < 0)
                {
                    rig.LeftHorseLeg = fore;
                    rig.RearLeftHorseLeg = rear;
                }
                else
                {
                    rig.RightHorseLeg = fore;
                    rig.RearRightHorseLeg = rear;
                }
                Beam(root, "Leather reins", new Vector3(-.17f, rig.RiderSeatHeight + 1.04f, .45f),
                    new Vector3(side * .115f, 1.51f, 1.037f), .024f, .027f, BannerLeather113);
            }
            rig.HorseTail = Pivot(root, "Horse tail pivot", new Vector3(0, 1.12f, -.60f));
            ChinaShape113(rig.HorseTail, "Tapered hair tail", BannerLeather113,
                Ring113(-.51f, .032f, .036f, -.41f), Ring113(-.39f, .079f, .069f, -.34f),
                Ring113(-.24f, .093f, .081f, -.224f), Ring113(-.09f, .065f, .069f, -.135f),
                Ring113(0, .06f, .072f, -.024f));
            ChinaShape113(barrel, "Team cloth draped over saddle", team,
                Ring113(-.34f, .318f, .141f, -.183f), Ring113(-.27f, .382f, .193f, -.184f),
                Ring113(.07f, .371f, .197f, -.185f), Ring113(.19f, .311f, .149f, -.178f));
            ChinaShape113(root, "Shaped saddle seat", BannerLeather113,
                Ring113(1.31f, .221f, .251f, -.079f), Ring113(1.377f, .225f, .248f, -.071f),
                Ring113(1.46f, .173f, .187f, -.061f));
        }

        private static void ChinaHorseLeg113(Transform leg, Color hide, bool rear)
        {
            float hock = rear ? -.09f : .025f;
            ChinaShape113(leg, "Shaped equine leg", hide,
                Ring113(-.815f, .063f, .07f, .016f), Ring113(-.68f, .061f, .063f),
                Ring113(-.47f, .061f, .07f, hock), Ring113(-.35f, .08f, .081f, hock),
                Ring113(-.17f, .097f, .112f, rear ? .032f : .008f), Ring113(.04f, .125f, .129f));
            ChinaShape113(leg, "Beveled dark hoof", BannerLeather113,
                Ring113(-.913f, .083f, .108f, .036f), Ring113(-.895f, .094f, .113f, .039f),
                Ring113(-.831f, .081f, .091f, .035f), Ring113(-.797f, .063f, .07f, .016f));
        }

        private readonly struct ChinaProfile113
        {
            public readonly float height, halfWidth, halfDepth, offsetZ;
            public ChinaProfile113(float height, float halfWidth, float halfDepth, float offsetZ)
            {
                this.height = height;
                this.halfWidth = halfWidth;
                this.halfDepth = halfDepth;
                this.offsetZ = offsetZ;
            }
        }

        private static ChinaProfile113 Ring113(float height, float halfWidth, float halfDepth, float offsetZ = 0)
            => new ChinaProfile113(height, halfWidth, halfDepth, offsetZ);

        private static void ChinaShape113(Transform parent, string name, Color color, params ChinaProfile113[] rings)
        {
            const int sides = 10;
            var vertices = new Vector3[rings.Length * sides + 2];
            var triangles = new int[rings.Length * sides * 6];
            int bottom = vertices.Length - 2, top = vertices.Length - 1;
            int lastRing = rings.Length - 1;
            vertices[bottom] = new Vector3(0, rings[0].height, rings[0].offsetZ);
            vertices[top] = new Vector3(0, rings[lastRing].height, rings[lastRing].offsetZ);
            int index = 0;
            for (int side = 0; side < sides; side++)
            {
                float angle = side * Mathf.PI * 2 / sides;
                float x = Mathf.Sin(angle), z = Mathf.Cos(angle);
                int next = (side + 1) % sides;
                for (int row = 0; row < rings.Length; row++)
                {
                    var ring = rings[row];
                    vertices[row * sides + side] = new Vector3(x * ring.halfWidth, ring.height, ring.offsetZ + z * ring.halfDepth);
                }
                for (int row = 0; row < lastRing; row++)
                {
                    int low = row * sides, high = low + sides;
                    triangles[index++] = low + side;
                    triangles[index++] = low + next;
                    triangles[index++] = high + next;
                    triangles[index++] = low + side;
                    triangles[index++] = high + next;
                    triangles[index++] = high + side;
                }
                triangles[index++] = bottom;
                triangles[index++] = next;
                triangles[index++] = side;
                triangles[index++] = top;
                triangles[index++] = lastRing * sides + side;
                triangles[index++] = lastRing * sides + next;
            }
            MeshPart(parent, name, vertices, triangles, color);
        }

        private static void ChinaRibbon113(Transform parent, string name, Color color, float width, params Vector3[] centers)
        {
            var vertices = new Vector3[centers.Length * 2];
            var triangles = new int[(centers.Length - 1) * 6];
            for (int i = 0; i < centers.Length; i++)
            {
                Vector3 tangent = centers[Mathf.Min(i + 1, centers.Length - 1)] - centers[Mathf.Max(i - 1, 0)];
                Vector3 outside = centers[i] - new Vector3(0, 1.10f, 0);
                Vector3 edge = Vector3.Cross(tangent, outside).normalized * (width * .5f);
                vertices[i * 2] = centers[i] + edge;
                vertices[i * 2 + 1] = centers[i] - edge;
            }
            for (int i = 0; i < centers.Length - 1; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3, j = i * 6;
                triangles[j] = a;
                triangles[j + 1] = d;
                triangles[j + 2] = b;
                triangles[j + 3] = a;
                triangles[j + 4] = c;
                triangles[j + 5] = d;
            }
            MeshPart(parent, name, vertices, triangles, color);
        }
    }
}
