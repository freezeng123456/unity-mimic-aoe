using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static readonly Color JapanLinen114 = new Color(.86f, .79f, .63f);
        private static readonly Color JapanLeather114 = new Color(.31f, .19f, .12f);
        private static readonly Color JapanSkin114 = new Color(.75f, .53f, .36f);

        private static bool TryJapaneseFieldFigure114(Transform root, UnitRig rig, EntityState entity, Color team, bool skinned = false)
        {
            string id = entity.def.id;
            bool matchlock = id == "ashigaru";
            bool mounted = id == "naginata" || id == "yabusame";
            bool armored = id == "samurai" || id == "naginata" || skinned && id == "consulate_hatamoto";
            bool pike = skinned && id == "consulate_yamabushi";
            bool archer = id == "yumi" || id == "yabusame";
            if (!matchlock && !armored && !archer && !pike) return false;

            rig.RiderSeatHeight = .95f;
            float seat = mounted ? rig.RiderSeatHeight : 0;
            if (mounted) ChinaFieldHorse113(root, rig, team, archer, false, false);
            var body = Pivot(root, "Japanese field uniform", Vector3.up * seat);
            Color cloth = JapaneseCloth107(id);
            Color lacquer = armored ? Color.Lerp(JapanLacquer107, cloth, .62f) : JapanLacquer107;
            if (skinned)
            {
                FitFieldUniform(body, mounted, seat);
                rig.TorsoKit = body;
                AddHumanoidJoints(root, rig, mounted, seat, null);
                if (armored) AddSkinnedJapaneseShoulders(rig, team, lacquer);
            }
            else
            {
                ChinaShape113(body, "Folded kosode and tapered waist", cloth,
                    Ring113(.48f, .29f, .19f), Ring113(.56f, .33f, .216f), Ring113(.72f, .27f, .197f),
                    Ring113(.88f, .223f, .176f), Ring113(1.04f, .267f, .205f, .014f),
                    Ring113(1.22f, .307f, .177f), Ring113(1.32f, .248f, .147f), Ring113(1.37f, .113f, .103f));
                ChinaShape113(body, "Wide woven team obi", team,
                    Ring113(.782f, .246f, .193f), Ring113(.805f, .246f, .198f),
                    Ring113(.891f, .236f, .188f), Ring113(.912f, .229f, .181f));
                ChinaRibbon113(body, "Overlapping linen collar", JapanLinen114, .045f,
                    new Vector3(-.116f, 1.353f, .093f), new Vector3(-.074f, 1.28f, .156f),
                    new Vector3(.025f, 1.185f, .192f), new Vector3(.13f, 1.34f, .096f));
            }
            if (archer) JapaneseQuiver114(body, team);
            else JapaneseArmor114(body, team, lacquer, armored, mounted);
            if (!skinned)
            {
                JapaneseFigureHead114(body, team, lacquer, armored, archer, mounted);
                for (int side = -1; side <= 1; side += 2)
                    JapaneseFigureLimbs114(root, rig, seat, side, cloth, lacquer, team, armored, mounted);
            }

            if (archer || pike) Equip(entity, rig, mounted);
            else
            {
                rig.WeaponPivot = Pivot(rig.RightHand, "Weapon pivot", Vector3.zero);
                if (matchlock) JapaneseMatchlock114(rig);
                else
                {
                    rig.Weapon = Pivot(rig.WeaponPivot, mounted ? "Naginata polearm" : "Samurai katana", Vector3.zero);
                    if (mounted)
                    {
                        ChinaShape113(rig.Weapon, "Tapered lacquered pole", JapanLeather114,
                            Ring113(-.80f, .027f, .027f), Ring113(-.66f, .031f, .031f),
                            Ring113(.02f, .036f, .036f), Ring113(1.53f, .027f, .027f));
                        ChinaShape113(rig.Weapon, "Naginata brass ferrule", JapanBrass107,
                            Ring113(1.43f, .037f, .035f), Ring113(1.61f, .038f, .035f));
                    }
                    JapaneseSweptBlade114(rig.Weapon, mounted ? 1.56f : 0, mounted ? .74f : 1.19f, mounted);
                }
            }
            return true;
        }

        private static void AddSkinnedJapaneseShoulders(UnitRig rig,Color team,Color lacquer)
        {
            foreach(bool left in new[]{true,false})
            {
                var joint=left?rig.LeftShoulder:rig.RightShoulder;
                var armor=Pivot(joint,"Laced shoulder guard",Vector3.zero);
                if(left)rig.LeftShoulderKit=armor;
                else rig.RightShoulderKit=armor;
                for(int plate=0;plate<3;plate++)
                {
                    float y=.026f-plate*.065f;
                    ChinaShape113(armor,"Curved lacquer shoulder plate",plate==1?team:lacquer,
                        Ring113(y-.05f,.109f,.12f,.009f),Ring113(y-.034f,.129f,.133f,.007f),
                        Ring113(y,.125f,.127f),Ring113(y+.018f,.106f,.108f));
                }
            }
        }

        private static void JapaneseFigureLimbs114(Transform root, UnitRig rig, float seat, int side,
            Color cloth, Color lacquer, Color team, bool armored, bool mounted)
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
            ChinaShape113(shoulder, "Curved hanging kosode sleeve", cloth,
                Ring113(-.365f, .081f, .088f), Ring113(-.30f, .106f, .124f, -.014f),
                Ring113(-.16f, .124f, .139f, -.012f), Ring113(-.044f, .138f, .122f),
                Ring113(.038f, .103f, .096f), Ring113(.059f, .05f, .053f));
            if (armored)
            {
                var sode = Pivot(shoulder, "Flared sode shoulder defense", new Vector3(side * .047f, 0, -.012f));
                sode.localRotation = Quaternion.Euler(-9, 0, side * 13);
                ChinaShape113(sode, "Curved lacquer shoulder shell", lacquer,
                    Ring113(-.263f, .126f, .123f), Ring113(-.218f, .155f, .149f),
                    Ring113(-.104f, .155f, .149f), Ring113(.014f, .128f, .126f),
                    Ring113(.067f, .074f, .075f));
                for (int row = 0; row < 3; row++)
                {
                    float y = -.222f + row * .064f;
                    ChinaRibbon113(sode, "Curved shoulder silk binding", team, .020f,
                        new Vector3(-.132f, y, .076f), new Vector3(-.073f, y + .011f, .135f),
                        new Vector3(.043f, y + .011f, .147f), new Vector3(.135f, y, .069f));
                }
            }
            ChinaShape113(elbow, "Tapered wrapped forearm", armored ? lacquer : cloth,
                Ring113(-.351f, .06f, .072f), Ring113(-.302f, .08f, .088f),
                Ring113(-.199f, .083f, .086f), Ring113(-.065f, .091f, .103f), Ring113(.038f, .077f, .085f));
            ChinaShape113(elbow, "Linen wrist wrap", JapanLinen114,
                Ring113(-.326f, .073f, .086f), Ring113(-.302f, .084f, .095f), Ring113(-.28f, .084f, .093f));
            ChinaShape113(hand, "Shaped fingers and palm", JapanSkin114,
                Ring113(-.061f, .049f, .044f, .024f), Ring113(-.031f, .071f, .071f, .02f),
                Ring113(.026f, .065f, .067f), Ring113(.062f, .052f, .056f));
            ChinaShape113(leg, "Folded hakama trouser leg", Color.Lerp(cloth, JapanLeather114, .30f),
                Ring113(-.369f, .08f, .095f), Ring113(-.265f, .116f, .111f, .023f),
                Ring113(-.115f, .132f, .121f), Ring113(.028f, .112f, .106f));
            ChinaShape113(knee, "Shaped gaiter and rounded sandal", mounted ? JapanLeather114 : lacquer,
                Ring113(-.305f, .094f, .143f, .062f), Ring113(-.275f, .102f, .154f, .067f),
                Ring113(-.218f, .082f, .118f, .035f), Ring113(-.13f, .079f, .081f),
                Ring113(.035f, .098f, .10f));
            if (mounted)
            {
                leg.localRotation = Quaternion.Euler(-65, 0, side * 8);
                knee.localRotation = Quaternion.Euler(65, 0, 0);
            }
        }

        private static void JapaneseArmor114(Transform body, Color team, Color lacquer, bool armored, bool mounted)
        {
            ChinaShape113(body, "Fitted lacquered do cuirass", lacquer,
                Ring113(.918f, .225f, .192f), Ring113(.955f, .263f, .216f),
                Ring113(1.075f, .282f, .233f), Ring113(1.177f, .285f, .224f),
                Ring113(1.279f, .246f, .173f), Ring113(1.316f, .177f, .141f));
            int rows = armored ? 4 : 2;
            for (int row = 0; row < rows; row++)
            {
                float y = .984f + row * (armored ? .061f : .115f);
                float depth = row < 2 ? .23f : .218f;
                ChinaRibbon113(body, "Silk lacing across lacquer plates", team, armored ? .032f : .023f,
                    new Vector3(-.228f, y + .022f, .143f), new Vector3(-.127f, y, depth),
                    new Vector3(0, y - .014f, depth + .011f), new Vector3(.127f, y, depth),
                    new Vector3(.228f, y + .022f, .143f));
            }
            if (armored)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var skirt = Pivot(body, "Suspended kusazuri skirt panel", new Vector3(side * .207f, .81f, .16f));
                    skirt.localRotation = Quaternion.Euler(-13, side * 35, side * 11);
                    ChinaShape113(skirt, "Flared lacquer skirt profile", lacquer,
                        Ring113(mounted ? -.20f : -.29f, .091f, .048f),
                        Ring113(-.156f, .113f, .056f), Ring113(-.061f, .105f, .048f), Ring113(.005f, .075f, .031f));
                    ChinaRibbon113(skirt, "Skirt panel silk braid", team, .027f,
                        new Vector3(-.091f, -.154f, .034f), new Vector3(0, -.166f, .06f),
                        new Vector3(.091f, -.154f, .034f));
                }
            }
            else
            {
                var mast = Pivot(body, "Sashimono mount", new Vector3(-.20f, .86f, -.27f));
                mast.localRotation = Quaternion.Euler(-6, 0, -8);
                ChinaShape113(mast, "Lacquered sashimono pole", JapanLeather114,
                    Ring113(0, .024f, .023f), Ring113(1.45f, .017f, .017f), Ring113(1.5f, .012f, .012f));
                var top = new Vector3(0, 1.44f, 0);
                Beam(mast, "Sashimono crosspiece", top, top + Vector3.right * .47f, .026f, .026f, JapanLeather114);
                MeshPart(mast, "Curved team sashimono", new[]
                {
                    new Vector3(.015f,1.42f,.004f), new Vector3(.225f,1.41f,-.027f), new Vector3(.455f,1.425f,-.002f),
                    new Vector3(.015f,.82f,.005f), new Vector3(.24f,.84f,-.082f), new Vector3(.45f,.79f,-.042f)
                }, new[]{0,3,1,1,3,4,1,4,2,2,4,5,0,1,3,1,4,3,1,2,4,2,5,4}, team);
                var mon = Pivot(mast, "Sashimono ivory crest", new Vector3(.23f, 1.16f, -.04f));
                mon.localRotation = Quaternion.Euler(90, 0, 0);
                ChinaShape113(mon, "Ivory crest disk", JapanLinen114, Ring113(-.061f, .082f, .082f), Ring113(.042f, .082f, .082f));
            }
        }

        private static void JapaneseFigureHead114(Transform body, Color team, Color lacquer, bool armored, bool archer, bool mounted)
        {
            ChinaShape113(body, "Shaped face and jaw", JapanSkin114,
                Ring113(1.359f, .082f, .084f, .027f), Ring113(1.407f, .117f, .111f, .036f),
                Ring113(1.482f, .154f, .135f, .025f), Ring113(1.586f, .154f, .146f, .025f),
                Ring113(1.681f, .12f, .119f, .015f));
            ChinaShape113(body, "Face profile nose", JapanSkin114,
                Ring113(1.48f, .031f, .033f, .156f), Ring113(1.532f, .033f, .045f, .158f),
                Ring113(1.574f, .021f, .022f, .158f));
            if (armored)
            {
                var neckGuard = Pivot(body, "Kabuto neck guard", new Vector3(0, 1.60f, -.052f));
                neckGuard.localRotation = Quaternion.Euler(16, 0, 0);
                ChinaShape113(neckGuard, "Flared lacquer shikoro", lacquer,
                    Ring113(-.151f, .207f, .117f, -.058f), Ring113(-.123f, .223f, .15f, -.053f),
                    Ring113(-.038f, .192f, .158f, -.038f), Ring113(.037f, .175f, .144f, -.022f));
                for (int row = 0; row < 2; row++)
                {
                    float y = -.104f + row * .052f;
                    ChinaRibbon113(neckGuard, "Kabuto rear silk braid", team, .021f,
                        new Vector3(-.195f, y, -.106f), new Vector3(-.106f, y, -.181f),
                        new Vector3(0, y, -.2f), new Vector3(.106f, y, -.181f),
                        new Vector3(.195f, y, -.106f));
                }
                ChinaShape113(body, "Rounded lacquer kabuto bowl", lacquer,
                    Ring113(1.599f, .174f, .161f, .015f), Ring113(1.63f, .199f, .183f, .016f),
                    Ring113(1.714f, .182f, .168f), Ring113(1.789f, .143f, .125f, -.008f),
                    Ring113(1.833f, .083f, .08f, -.012f), Ring113(1.854f, .025f, .028f, -.012f));
                ChinaShape113(body, "Swept helmet brow", JapanLacquer107,
                    Ring113(1.602f, .175f, .178f, .046f), Ring113(1.621f, .198f, .192f, .04f),
                    Ring113(1.647f, .171f, .153f, .022f));
                for (int side = -1; side <= 1; side += 2)
                {
                    ChinaRibbon113(body, "Raised lacquer helmet ribs", Color.Lerp(lacquer, JapanSteel107, .30f), .017f,
                        new Vector3(side * .156f, 1.665f, .093f), new Vector3(side * .128f, 1.756f, .091f),
                        new Vector3(side * .057f, 1.83f, .058f), new Vector3(0, 1.859f, .013f));
                    ChinaRibbon113(body, mounted ? "Kabuto gilded horn" : "Kabuto gilt crescent",
                        JapanBrass107, mounted ? .061f : .046f, new Vector3(0, 1.73f, .206f),
                        new Vector3(side * .10f, 1.76f, .216f), new Vector3(side * .185f, 1.828f, .204f),
                        new Vector3(side * (mounted ? .201f : .211f), mounted ? 2.031f : 1.924f, .175f));
                }
                return;
            }
            var hat = Pivot(body, mounted ? "Swept yabusame cap" : "Shaped jingasa", new Vector3(0, 1.64f, .01f));
            if (mounted) hat.localRotation = Quaternion.Euler(-16, 0, 0);
            Color shell = archer && !mounted ? new Color(.66f, .51f, .29f) : JapanLacquer107;
            float width = mounted ? .21f : archer ? .354f : .309f;
            ChinaShape113(hat, "Curved brim and tapered crown", shell,
                Ring113(-.028f, width * .94f, width * .82f), Ring113(-.009f, width, width * .89f),
                Ring113(.022f, width * .88f, width * .78f), Ring113(.08f, width * .65f, width * .68f, -.008f),
                Ring113(.151f, width * .40f, width * .56f, -.018f), Ring113(.188f, width * .16f, width * .27f, -.027f));
            ChinaShape113(hat, "Woven team brim binding", team,
                Ring113(-.03f, width * .94f, width * .82f), Ring113(-.013f, width * 1.02f, width * .90f),
                Ring113(.008f, width * .96f, width * .85f));
        }

        private static void JapaneseQuiver114(Transform body, Color team)
        {
            var quiver = Pivot(body, "Carried curved arrow quiver", new Vector3(.202f, 1.12f, -.247f));
            quiver.localRotation = Quaternion.Euler(13, 0, -17);
            ChinaShape113(quiver, "Tapered lacquer quiver", JapanLacquer107,
                Ring113(-.36f, .047f, .044f), Ring113(-.29f, .08f, .074f),
                Ring113(.09f, .09f, .084f), Ring113(.272f, .115f, .096f), Ring113(.308f, .107f, .089f));
            ChinaShape113(quiver, "Quiver braided team lip", team,
                Ring113(.263f, .118f, .097f), Ring113(.302f, .122f, .098f), Ring113(.322f, .113f, .092f));
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * .039f, y = .485f + i * .029f;
                Beam(quiver, "Visible bamboo arrow", new Vector3(x, .26f, .013f), new Vector3(x, y, .013f), .015f, .015f, JapanLeather114);
                ChinaRibbon113(quiver, "Visible ivory fletching", JapanLinen114, .027f,
                    new Vector3(x, y - .13f, .013f), new Vector3(x + .012f, y - .068f, .019f), new Vector3(x, y, .013f));
            }
            ChinaRibbon113(body, "Fitted leather archer's chest strap", JapanLeather114, .066f,
                new Vector3(.225f, 1.306f, .102f), new Vector3(.15f, 1.21f, .179f),
                new Vector3(-.017f, 1.046f, .228f), new Vector3(-.189f, .90f, .125f));
        }

        private static void JapaneseMatchlock114(UnitRig rig)
        {
            rig.Weapon = Pivot(rig.WeaponPivot, "Tanegashima matchlock", Vector3.zero);
            var stock = Pivot(rig.Weapon, "Shaped matchlock stock", Vector3.zero);
            stock.localRotation = Quaternion.Euler(90, 0, 0);
            ChinaShape113(stock, "Contoured wood cheek and hand grip", JapanLeather114,
                Ring113(-.55f, .062f, .069f, .094f), Ring113(-.49f, .087f, .101f, .085f),
                Ring113(-.3f, .076f, .09f, .055f), Ring113(-.14f, .058f, .06f, .01f),
                Ring113(.12f, .069f, .066f, -.006f), Ring113(.48f, .052f, .042f, -.018f),
                Ring113(.62f, .035f, .032f, -.023f));
            var barrel = Pivot(rig.Weapon, "Matchlock barrel axis", Vector3.up * .065f);
            barrel.localRotation = Quaternion.Euler(90, 0, 0);
            var iron = Color.Lerp(JapanLacquer107, JapanSteel107, .20f);
            ChinaShape113(barrel, "Tapered forged barrel", iron,
                Ring113(.002f, .043f, .043f), Ring113(.52f, .037f, .037f),
                Ring113(.90f, .035f, .035f), Ring113(.96f, .038f, .038f));
            for (int band = 0; band < 2; band++)
            {
                float y = .355f + band * .315f;
                ChinaShape113(barrel, "Matchlock brass barrel band", JapanBrass107,
                    Ring113(y, .046f, .047f), Ring113(y + .034f, .046f, .047f));
            }
            ChinaRibbon113(rig.Weapon, "Curved brass serpentine lock", JapanBrass107, .036f,
                new Vector3(.072f, -.012f, .094f), new Vector3(.079f, .078f, .143f),
                new Vector3(.081f, .126f, .106f), new Vector3(.077f, .109f, .061f));
            rig.MeleeWeapon = Pivot(rig.WeaponPivot, "Ashigaru short sword", Vector3.zero);
            JapaneseSweptBlade114(rig.MeleeWeapon, 0, .72f, false);
            rig.MeleeWeapon.gameObject.SetActive(false);
        }

        private static void JapaneseSweptBlade114(Transform weapon, float offset, float length, bool polearm)
        {
            if (!polearm)
            {
                ChinaShape113(weapon, "Wrapped oval sword grip", JapanLacquer107,
                    Ring113(-.226f, .036f, .033f), Ring113(-.181f, .046f, .039f), Ring113(.055f, .039f, .034f));
                ChinaShape113(weapon, "Oval brass tsuba", JapanBrass107,
                    Ring113(.045f, .087f, .064f), Ring113(.061f, .108f, .079f), Ring113(.083f, .103f, .075f));
            }
            float bend = polearm ? .205f : .156f;
            float width = polearm ? .094f : .075f;
            var spine = new[] { new Vector2(.018f,.09f), new Vector2(.025f,.38f), new Vector2(.056f,.66f),
                new Vector2(bend*.63f,.89f), new Vector2(bend,1) };
            var vertices = new Vector3[spine.Length * 4];
            var faces = new int[(spine.Length - 1) * 24];
            for (int i = 0; i < spine.Length; i++)
            {
                float x = spine[i].x, y = offset + spine[i].y * length;
                float halfWidth = i == spine.Length - 1 ? .001f : width * (i == 3 ? .66f : 1);
                float halfDepth = i == spine.Length - 1 ? .001f : .019f;
                int k = i * 4;
                vertices[k] = new Vector3(x - halfWidth, y, 0);
                vertices[k + 1] = new Vector3(x, y, -halfDepth);
                vertices[k + 2] = new Vector3(x + halfWidth, y, 0);
                vertices[k + 3] = new Vector3(x, y, halfDepth);
                if (i == 0) continue;
                for (int side = 0; side < 4; side++)
                {
                    int a = k - 4 + side, b = k - 4 + (side + 1) % 4, t = (i - 1) * 24 + side * 6;
                    faces[t] = a; faces[t + 1] = a + 4; faces[t + 2] = b;
                    faces[t + 3] = b; faces[t + 4] = a + 4; faces[t + 5] = b + 4;
                }
            }
            MeshPart(weapon, "Continuous curved steel blade", vertices, faces, JapanSteel107);
        }
    }
}
