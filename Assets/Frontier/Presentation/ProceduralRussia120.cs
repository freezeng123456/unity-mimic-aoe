using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        static readonly Color RussianLeather120=new Color(.21f,.145f,.10f);
        static readonly Color RussianLinen120=new Color(.78f,.71f,.54f);
        static readonly Color RussianSkin120=new Color(.76f,.57f,.42f);
        static readonly Color RussianFelt120=new Color(.18f,.16f,.15f);
        static readonly Color RussianBrass120=new Color(.72f,.56f,.28f);

        static bool TryRussianFieldFigure120(Transform root,UnitRig rig,EntityState entity,Color team,bool skinned=false)
        {
            string unit=entity.def.id;
            if(unit is not ("strelet" or "russian_musketeer" or "cossack" or "oprichnik" or World.RussianPoleGuard))return false;
            bool mounted=unit is "cossack" or "oprichnik";
            bool strelet=unit=="strelet",oprichnik=unit=="oprichnik";
            bool poleGuard=unit==World.RussianPoleGuard;
            Color coat=unit switch
            {
                "strelet"=>new Color(.59f,.235f,.18f),
                "russian_musketeer"=>new Color(.26f,.37f,.26f),
                "cossack"=>new Color(.24f,.37f,.42f),
                World.RussianPoleGuard=>new Color(.28f,.33f,.24f),
                _=>new Color(.235f,.205f,.22f)
            };
            float seat=mounted?.88f:0;
            rig.RiderSeatHeight=seat;
            if(mounted)
            {
                Color horse=oprichnik?new Color(.225f,.202f,.185f):new Color(.54f,.33f,.20f);
                Horse(root,rig,team,horse);
                RussianSaddle120(root,rig,oprichnik,team);
            }

            if(skinned)
            {
                AddHumanoidJoints(root,rig,mounted,seat,null);
                if(oprichnik)
                {
                    rig.TorsoKit=Pivot(root,"Rider's mantle",Vector3.up*(seat-.08f));
                    RussianMantle120(rig.TorsoKit,team);
                }
                if(poleGuard)
                {
                    rig.TorsoKit=Pivot(root,"Pole guard field kit",Vector3.zero);
                    ChinaRibbon113(rig.TorsoKit,"Olive leather crossbelt",coat,.13f,
                        new Vector3(-.22f,1.29f,.11f),new Vector3(-.10f,1.20f,.207f),
                        new Vector3(.09f,1.02f,.211f),new Vector3(.23f,.81f,.147f));
                }
            }
            else
            {
                var figure=Pivot(root,"Russian field uniform",Vector3.up*seat);
                float hem=mounted?.57f:strelet?.42f:.50f;
                ChinaShape113(figure,"Tailored field coat",coat,
                    Ring113(hem,mounted?.33f:.32f,.20f,-.035f),Ring113(hem+.095f,.334f,.215f,-.022f),
                    Ring113(.79f,.26f,.179f,-.006f),Ring113(.92f,.243f,.183f),Ring113(1.09f,.289f,.219f,.012f),
                    Ring113(1.24f,.304f,.188f,.008f),Ring113(1.33f,.199f,.132f),Ring113(1.395f,.112f,.102f));
                ChinaShape113(figure,"Dyed team waist sash",team,
                    Ring113(.79f,.271f,.188f,-.005f),Ring113(.842f,.265f,.198f),Ring113(.952f,.259f,.203f));
                ChinaShape113(figure,"Raised wool collar",oprichnik?RussianFelt120:RussianLinen120,
                    Ring113(1.30f,.193f,.134f,.016f),Ring113(1.365f,.143f,.124f,.012f),Ring113(1.42f,.108f,.100f));
                if(oprichnik)RussianMantle120(figure,team);
                else
                {
                    ChinaRibbon113(figure,"Folded team coat facing",team,.076f,
                        new Vector3(-.086f,1.34f,.126f),new Vector3(-.053f,1.237f,.197f),
                        new Vector3(.024f,1.14f,.239f),new Vector3(.08f,.968f,.204f));
                    for(int row=0;row<4;row++)
                    {
                        float y=1.022f+row*.068f;
                        Beam(figure,"Coat braid and button",new Vector3(-.084f,y,.211f+row*.005f),
                            new Vector3(.079f,y+.012f,.228f),.022f,.027f,RussianBrass120);
                    }
                }
                if(!mounted)
                {
                    ChinaRibbon113(figure,"Ammunition belt",RussianLeather120,.061f,
                        new Vector3(.18f,1.31f,.158f),new Vector3(.103f,1.23f,.221f),
                        new Vector3(-.088f,1.04f,.216f),new Vector3(-.211f,.88f,.134f));
                    Section(figure,"Leather ammunition bag",new Vector3(-.265f,.801f,.136f),
                        new Vector2(.224f,.139f),new Vector2(.21f,.162f),.20f,RussianLeather120);
                }
                RussianHead120(figure,unit,team);
                for(int side=-1;side<=1;side+=2)RussianLimbs120(root,rig,side,coat,team,mounted);
            }

            rig.WeaponPivot=Pivot(rig.RightHand,"Weapon pivot",Vector3.zero);
            if(poleGuard)
            {
                rig.Weapon=BuildSovnya(rig.WeaponPivot,false);
                rig.TwoHandedBlade=true;
                return true;
            }
            rig.Weapon=Pivot(rig.WeaponPivot,mounted?"Rider's sabre":strelet?"Matchlock musket":"Long service musket",Vector3.zero);
            if(mounted)IndiaBlade117(rig.Weapon,oprichnik?1.04f:.91f,true);
            else
            {
                IndiaFirearm117(rig.Weapon,!strelet,false);
                rig.MeleeWeapon=Pivot(rig.WeaponPivot,strelet?"Bardiche":"Infantry hanger",Vector3.zero);
                if(strelet)RussianBardiche120(rig.MeleeWeapon);
                else IndiaBlade117(rig.MeleeWeapon,.63f,false);
                if(strelet)AddSovnyaSidearm(rig,false);
                rig.MeleeWeapon.gameObject.SetActive(false);
            }
            return true;
        }

        static void RussianHead120(Transform parent,string unit,Color team)
        {
            ChinaShape113(parent,"Faceted brow, jaw and cheeks",RussianSkin120,
                Ring113(1.385f,.087f,.102f,.028f),Ring113(1.445f,.128f,.128f,.029f),
                Ring113(1.517f,.151f,.141f,.018f),Ring113(1.583f,.146f,.133f,.012f),Ring113(1.66f,.111f,.114f));
            Beam(parent,"Bridge of the nose",new Vector3(0,1.465f,.144f),new Vector3(0,1.549f,.184f),.058f,.067f,RussianSkin120);
            bool soldier=unit=="russian_musketeer",strelet=unit=="strelet",oprichnik=unit=="oprichnik";
            if(soldier)
            {
                RussianTricorne120(parent,team);
                return;
            }
            Color fur=unit=="cossack"?new Color(.55f,.43f,.32f):RussianFelt120;
            float top=strelet?1.89f:oprichnik?2.005f:1.842f;
            float width=strelet?.204f:oprichnik?.183f:.213f;
            ChinaShape113(parent,strelet?"Strelet fur-edged cap":"Rider's fur cap",fur,
                Ring113(1.588f,width*.87f,.158f),Ring113(1.645f,width,.171f,-.010f),
                Ring113(strelet?1.715f:top-.07f,width*.98f,.167f,-.015f),Ring113(top-.045f,width*.70f,.139f,-.034f));
            ChinaShape113(parent,"Dyed cap crown",team,
                Ring113(top-.073f,width*.77f,.151f,-.029f),Ring113(top-.027f,width*.65f,.135f,-.039f),
                Ring113(top,width*(strelet?.32f:.56f),.097f,-.052f));
            if(strelet||oprichnik)
                ChinaShape113(parent,"Trimmed beard",RussianLeather120,
                    Ring113(1.34f,.058f,.062f,.122f),Ring113(1.385f,.106f,.072f,.108f),
                    Ring113(1.459f,.125f,.066f,.096f));
        }

        static void RussianTricorne120(Transform parent,Color team)
        {
            ChinaShape113(parent,"Tricorne felt crown",RussianFelt120,
                Ring113(1.593f,.181f,.175f),Ring113(1.66f,.188f,.178f),Ring113(1.761f,.149f,.153f));
            var rim=new[]{new Vector3(0,1.745f,.295f),new Vector3(.324f,1.732f,-.15f),new Vector3(-.324f,1.732f,-.15f)};
            var center=new Vector3(0,1.62f,-.005f);
            RussianTwoSided120(parent,"Folded tricorne brim",new[]{center,rim[0],rim[1],rim[2]},
                new[]{0,1,2,0,2,3,0,3,1},RussianFelt120);
            for(int i=0;i<rim.Length;i++)
                Beam(parent,"Tricorne linen edging",rim[i],rim[(i+1)%rim.Length],.029f,.032f,RussianLinen120);
            ChinaShape113(parent,"Team cockade",team,
                Ring113(1.73f,.081f,.044f,.190f),Ring113(1.797f,.075f,.040f,.191f),Ring113(1.835f,.044f,.029f,.171f));
        }

        static void RussianLimbs120(Transform root,UnitRig rig,int side,Color coat,Color team,bool mounted)
        {
            float seat=rig.RiderSeatHeight;
            var shoulder=Pivot(root,side<0?"Left shoulder":"Right shoulder",new Vector3(side*.30f,1.25f+seat,.05f));
            var elbow=Pivot(shoulder,"Elbow",Vector3.down*.36f);
            var hand=Pivot(elbow,"Hand",Vector3.down*.34f);
            var leg=Pivot(root,side<0?"Left leg":"Right leg",new Vector3(side*(mounted?.395f:.17f),.65f+seat,mounted?-.082f:0));
            var knee=Pivot(leg,"Knee",Vector3.down*.34f);
            if(side<0){rig.LeftShoulder=shoulder;rig.LeftElbow=elbow;rig.LeftHand=hand;rig.LeftLeg=leg;rig.LeftKnee=knee;}
            else{rig.RightShoulder=shoulder;rig.RightElbow=elbow;rig.RightHand=hand;rig.RightLeg=leg;rig.RightKnee=knee;}
            ChinaShape113(shoulder,"Folded outer sleeve",coat,
                Ring113(-.37f,.077f,.086f),Ring113(-.28f,.104f,.100f),Ring113(-.12f,.116f,.115f),
                Ring113(.015f,.107f,.106f),Ring113(.058f,.059f,.060f));
            ChinaShape113(elbow,"Tapered forearm sleeve",coat,
                Ring113(-.339f,.069f,.076f),Ring113(-.23f,.079f,.090f),Ring113(-.104f,.094f,.096f),Ring113(.029f,.080f,.083f));
            ChinaShape113(elbow,"Team cuff band",team,
                Ring113(-.339f,.073f,.081f),Ring113(-.273f,.080f,.090f));
            ChinaShape113(hand,"Closed hand",RussianSkin120,
                Ring113(-.061f,.057f,.058f,.029f),Ring113(-.021f,.078f,.072f,.014f),Ring113(.064f,.059f,.062f));
            ChinaShape113(leg,"Gathered breeches",mounted?RussianFelt120:RussianLinen120,
                Ring113(-.362f,.079f,.084f,.023f),Ring113(-.22f,.107f,.106f),Ring113(-.061f,.113f,.111f),Ring113(.038f,.094f,.109f));
            ChinaShape113(knee,"Folded leather boot",RussianLeather120,
                Ring113(-.311f,.077f,.136f,.067f),Ring113(-.248f,.097f,.155f,.061f),
                Ring113(-.164f,.083f,.097f,.017f),Ring113(-.043f,.079f,.085f),Ring113(.045f,.094f,.101f));
            if(mounted)
            {
                leg.localRotation=Quaternion.Euler(-62,0,side*9);
                knee.localRotation=Quaternion.Euler(62,0,0);
            }
        }

        static void RussianMantle120(Transform figure,Color team)
        {
            var cloth=new[]{new Vector3(-.30f,1.31f,-.099f),new Vector3(0,1.353f,-.145f),new Vector3(.30f,1.31f,-.099f),
                new Vector3(-.39f,.92f,-.301f),new Vector3(0,.88f,-.317f),new Vector3(.39f,.92f,-.301f),
                new Vector3(-.37f,.64f,-.428f),new Vector3(0,.59f,-.447f),new Vector3(.37f,.64f,-.428f)};
            RussianTwoSided120(figure,"Folded horseman's mantle",cloth,
                new[]{0,1,4,0,4,3,1,2,5,1,5,4,3,4,7,3,7,6,4,5,8,4,8,7},RussianFelt120);
            for(int i=6;i<8;i++)Beam(figure,"Mantle hem binding",cloth[i],cloth[i+1],.048f,.037f,team);
            Beam(figure,"Mantle chest clasp",new Vector3(-.19f,1.274f,.153f),new Vector3(.18f,1.253f,.163f),.031f,.031f,RussianBrass120);
        }

        static void RussianSaddle120(Transform root,UnitRig rig,bool oprichnik,Color team)
        {
            root=Pivot(root,"Mounted horse clothing",Vector3.zero);
            rig.HorseBarding=root;
            foreach(int side in new[]{-1,1})
            {
                var vertices=new[]{new Vector3(side*.405f,1.34f,-.42f),new Vector3(side*.414f,1.34f,.19f),
                    new Vector3(side*.462f,oprichnik?.94f:1.02f,.12f),new Vector3(side*.462f,oprichnik?.88f:.99f,-.38f)};
                RussianTwoSided120(root,"Team riding blanket over the flank",vertices,new[]{0,1,2,0,2,3},team);
                Beam(root,"Saddlecloth bound edge",vertices[2],vertices[3],.056f,.045f,RussianLinen120);
            }
        }

        static void RussianBardiche120(Transform weapon)
        {
            Beam(weapon,"Bardiche wooden haft",new Vector3(0,-.40f,0),new Vector3(0,.91f,0),.049f,.050f,RussianLeather120);
            var blade=new[]{new Vector3(.027f,.43f,0),new Vector3(.26f,.53f,0),new Vector3(.33f,.77f,0),
                new Vector3(.185f,1.038f,0),new Vector3(.039f,.90f,0),new Vector3(.12f,.73f,.033f)};
            RussianTwoSided120(weapon,"Crescent bardiche steel blade",blade,new[]{0,1,5,1,2,5,2,3,5,3,4,5,4,0,5},new Color(.61f,.64f,.63f));
        }

        static void RussianTwoSided120(Transform parent,string name,Vector3[] surface,int[] faces,Color color)
        {
            int n=surface.Length,m=faces.Length;
            var vertices=new Vector3[n*2];var triangles=new int[m*2];
            System.Array.Copy(surface,vertices,n);System.Array.Copy(surface,0,vertices,n,n);
            System.Array.Copy(faces,triangles,m);
            for(int i=0;i<m;i+=3)
            {
                triangles[m+i]=n+faces[i];
                triangles[m+i+1]=n+faces[i+2];
                triangles[m+i+2]=n+faces[i+1];
            }
            MeshPart(parent,name,vertices,triangles,color);
        }
    }
}
