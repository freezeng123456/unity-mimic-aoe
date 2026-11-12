using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        static readonly Color LakotaHide126 = new Color(.65f, .49f, .31f);
        static readonly Color LakotaLightHide126 = new Color(.80f, .674f, .46f);
        static readonly Color LakotaHair126 = new Color(.14f, .102f, .087f);
        static readonly Color LakotaWood126 = new Color(.40f, .257f, .139f);
        static readonly Color LakotaIron126 = new Color(.51f, .55f, .53f);

        static bool TryLakotaFigure126(Transform root, UnitRig rig, EntityState entity, Color team, string civilization, bool skinned)
        {
            string id = entity.def.id;
            bool chief = id == "lakota_war_chief";
            bool tokala = id == "lakota_tokala";
            bool axe = id == "lakota_axe_rider";
            bool rifle = id == "lakota_rifle_rider";
            bool bowRider = id == "lakota_bow_rider";
            bool bowman = id == "lakota_cetan_bow";
            bool club = id == "lakota_club_warrior";
            bool rider = chief || tokala || axe || rifle || bowRider;
            bool worker = civilization == "lakota" && entity.Worker;
            if (!rider && !bowman && !club && !worker) return false;

            var leather = chief ? new Color(.57f, .392f, .24f)
                : tokala ? new Color(.53f, .374f, .29f)
                : rifle ? new Color(.37f, .41f, .41f)
                : bowRider || bowman ? new Color(.71f, .556f, .365f)
                : LakotaHide126;
            var skin = Color.Lerp(new Color(.57f, .354f, .244f), new Color(.70f, .489f, .348f), ((uint)entity.id % 7) / 6f);
            rig.RiderSeatHeight = rider ? .94f : 0;
            if (rider)
            {
                Color horseCoat = chief ? new Color(.69f, .635f, .541f)
                    : tokala ? new Color(.261f, .192f, .142f)
                    : rifle ? new Color(.396f, .315f, .24f)
                    : axe ? new Color(.51f, .32f, .204f)
                    : new Color(.61f, .422f, .25f);
                Horse(root, rig, team, horseCoat);
            }
            float seat = rig.RiderSeatHeight;
            var body = Pivot(root, "Plains hide clothing", Vector3.up * (skinned && rider ? seat - .10f : seat));
            if (skinned)
            {
                rig.TorsoKit = body;
                AddHumanoidJoints(root, rig, rider, seat, null);
            }
            else
            {
                ChinaShape113(body, "Soft-cut leather tunic", leather,
                    Ring113(.54f, .253f, .169f, -.020f), Ring113(.68f, .278f, .191f),
                    Ring113(.83f, .250f, .174f), Ring113(1.01f, .261f, .19f),
                    Ring113(1.20f, .302f, .211f), Ring113(1.29f, .297f, .187f), Ring113(1.38f, .112f, .101f));
                ChinaShape113(body, "Team cloth sash", team,
                    Ring113(.745f, .274f, .197f), Ring113(.805f, .271f, .193f), Ring113(.87f, .251f, .182f));
                LakotaHead126(body, skin, team, chief);
                for (int side = -1; side <= 1; side += 2) LakotaLimbs126(root, rig, side, skin, leather, team);
            }
            if (chief || tokala)
            {
                ChinaRibbon113(body, "Beaded sash across chest", team, .107f, new Vector3(-.223f, 1.296f, .109f),
                    new Vector3(-.102f, 1.207f, .206f), new Vector3(.061f, 1.065f, .218f),
                    new Vector3(.203f, .916f, .148f));
                for (int i = -3; i <= 3; i++)
                {
                    float x = i * .048f;
                    var start = new Vector3(x, .57f, .173f);
                    Beam(body, "Fringed hide hem", start, start + new Vector3(.011f, -.122f - i % 2 * .022f, .026f),
                        .023f, .028f, LakotaLightHide126);
                }
            }

            if (bowRider || bowman)
            {
                HausaQuiver121(body);
                Equip(entity, rig, rider);
            }
            else if (worker || rifle) Equip(entity, rig, rider);
            else
            {
                rig.WeaponPivot = Pivot(rig.RightHand, "Weapon pivot", Vector3.zero);
                rig.Weapon = Pivot(rig.WeaponPivot, chief ? "War chief spear"
                    : tokala ? "Tokala riding lance" : axe ? "Riding axe" : "Stone-headed club", Vector3.zero);
                if (chief || tokala) LakotaLance126(rig.Weapon, team, tokala ? 2.22f : 1.53f);
                else if (axe) LakotaAxe126(rig.Weapon);
                else LakotaClub126(rig.Weapon);
            }
            return true;
        }

        static void LakotaHead126(Transform body, Color skin, Color team, bool chief)
        {
            ChinaShape113(body, "Modeled jaw and cheek planes", skin,
                Ring113(1.35f, .087f, .082f), Ring113(1.419f, .123f, .111f, .022f),
                Ring113(1.514f, .162f, .140f, .020f), Ring113(1.634f, .171f, .146f),
                Ring113(1.714f, .130f, .118f, -.012f), Ring113(1.752f, .046f, .048f, -.013f));
            ChinaShape113(body, "Swept hair", LakotaHair126,
                Ring113(1.599f, .168f, .130f, -.032f), Ring113(1.665f, .178f, .150f, -.024f),
                Ring113(1.738f, .141f, .127f, -.016f), Ring113(1.771f, .073f, .081f, -.016f),
                Ring113(1.784f, .022f, .026f, -.014f));
            ChinaShape113(body, "Woven headband", chief ? team : LakotaLightHide126,
                Ring113(1.647f, .177f, .153f, -.013f), Ring113(1.682f, .182f, .154f, -.013f));
            Beam(body, "Nose bridge", new Vector3(0,1.516f,.156f), new Vector3(0,1.581f,.171f), .050f, .058f, skin);
            for (int side = -1; side <= 1; side += 2)
            {
                var a = new Vector3(side * .117f, 1.650f, -.110f);
                var b = new Vector3(side * .132f, 1.374f, -.178f);
                var c = new Vector3(side * .155f, 1.175f, -.199f);
                Beam(body, "Tied hair braid", a, b, .070f, .072f, LakotaHair126);
                Beam(body, "Tapered hair braid", b, c, .053f, .052f, LakotaHair126);
                Beam(body, "Braided hair tie", c + Vector3.up * .03f, c - Vector3.up * .014f, .061f, .061f, team);
            }
        }

        static void LakotaLimbs126(Transform root, UnitRig rig, int side, Color skin, Color leather, Color team)
        {
            float seat = rig.RiderSeatHeight;
            bool mounted = seat > 0;
            var shoulder = Pivot(root, side < 0 ? "Left shoulder" : "Right shoulder", new Vector3(side * .288f, 1.25f + seat, .05f));
            var elbow = Pivot(shoulder, "Elbow", Vector3.down * .36f);
            var hand = Pivot(elbow, "Hand", Vector3.down * .34f);
            var leg = Pivot(root, side < 0 ? "Left leg" : "Right leg", new Vector3(side * (mounted ? .39f : .17f), .65f + seat, -.05f));
            var knee = Pivot(leg, "Knee", Vector3.down * .34f);
            if (side < 0)
            {
                rig.LeftShoulder = shoulder; rig.LeftElbow = elbow; rig.LeftHand = hand; rig.LeftLeg = leg; rig.LeftKnee = knee;
            }
            else
            {
                rig.RightShoulder = shoulder; rig.RightElbow = elbow; rig.RightHand = hand; rig.RightLeg = leg; rig.RightKnee = knee;
            }

            ChinaShape113(shoulder, "Tapered hide sleeve", leather,
                Ring113(-.362f, .078f, .082f), Ring113(-.242f, .094f, .101f), Ring113(-.096f, .105f, .110f), Ring113(.045f, .091f, .088f));
            ChinaShape113(elbow, "Exposed forearm", skin,
                Ring113(-.346f, .059f, .066f), Ring113(-.212f, .076f, .081f), Ring113(-.058f, .082f, .087f), Ring113(.023f, .073f, .078f));
            ChinaShape113(elbow, "Wrist wrap", team,
                Ring113(-.325f, .066f, .074f), Ring113(-.278f, .073f, .078f));
            ChinaShape113(hand, "Closed hand", skin,
                Ring113(-.057f, .059f, .064f, .019f), Ring113(-.017f, .072f, .072f), Ring113(.059f, .051f, .057f));
            ChinaShape113(leg, "Leather leggings", LakotaLightHide126,
                Ring113(-.365f, .083f, .095f), Ring113(-.253f, .102f, .106f),
                Ring113(-.116f, .115f, .117f), Ring113(.042f, .099f, .101f));
            ChinaShape113(knee, "Stitched leggings and moccasin", LakotaHide126,
                Ring113(-.311f, .089f, .127f, .062f), Ring113(-.242f, .099f, .133f, .058f),
                Ring113(-.163f, .080f, .086f, .014f), Ring113(.036f, .092f, .091f));
            if (mounted)
            {
                leg.localRotation = Quaternion.Euler(-64, 0, side * 8);
                knee.localRotation = Quaternion.Euler(64, 0, 0);
            }
        }

        static void LakotaLance126(Transform grip, Color team, float length)
        {
            Beam(grip, "Tapering wooden shaft", new Vector3(0, -.32f, 0), Vector3.up * length, .052f, .058f, LakotaWood126);
            Section(grip, "Leaf-shaped spear point", Vector3.up * (length + .083f),
                new Vector2(.126f, .062f), new Vector2(.014f, .013f), .28f, LakotaIron126);
            ChinaRibbon113(grip, "Small team pennant at binding", team, .133f,
                new Vector3(.026f, length - .22f, 0), new Vector3(.171f, length - .283f, -.018f),
                new Vector3(.261f, length - .367f, -.042f));
        }

        static void LakotaAxe126(Transform grip)
        {
            Beam(grip, "Axe hardwood handle", new Vector3(0, -.23f, 0), new Vector3(.027f, .87f, 0), .070f, .071f, LakotaWood126);
            var face = new[]
            {
                new Vector3(-.045f,.674f,-.049f),new Vector3(.212f,.62f,-.037f),
                new Vector3(.360f,.705f,-.020f),new Vector3(.374f,.835f,-.020f),
                new Vector3(.303f,.965f,-.026f),new Vector3(-.039f,.861f,-.049f)
            };
            var blade = new Vector3[face.Length * 2];
            for (int i = 0; i < face.Length; i++)
            {
                blade[i] = face[i];
                blade[i + face.Length] = new Vector3(face[i].x, face[i].y, -face[i].z);
            }
            var triangles = new System.Collections.Generic.List<int>();
            for (int i = 1; i < face.Length - 1; i++)
            {
                triangles.AddRange(new[] { 0, i + 1, i });
                triangles.AddRange(new[] { face.Length, face.Length + i, face.Length + i + 1 });
            }
            for (int i = 0; i < face.Length; i++)
            {
                int next = (i + 1) % face.Length;
                triangles.AddRange(new[] { i, next, i + face.Length, next, next + face.Length, i + face.Length });
            }
            MeshPart(grip, "Forged axe head", blade, triangles.ToArray(), LakotaIron126);
        }

        static void LakotaClub126(Transform grip)
        {
            Beam(grip, "Wooden club haft", new Vector3(0, -.18f, 0), new Vector3(0, .74f, 0), .079f, .079f, LakotaWood126);
            ChinaShape113(grip, "Stone club head", new Color(.55f, .522f, .457f),
                Ring113(.59f, .083f, .064f), Ring113(.673f, .173f, .123f),
                Ring113(.764f, .191f, .132f), Ring113(.857f, .151f, .100f), Ring113(.918f, .065f, .052f));
            foreach (float y in new[] { .697f, .771f })
                ChinaShape113(grip, "Rawhide lashing", LakotaHide126,
                    Ring113(y, .174f, .134f), Ring113(y + .033f, .184f, .140f));
        }
    }
}
