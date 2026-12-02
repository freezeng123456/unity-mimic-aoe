using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static readonly Color IndiaSkin117=new Color(.60f,.38f,.25f);
        private static readonly Color IndiaLinen117=new Color(.86f,.77f,.58f);
        private static readonly Color IndiaLeather117=new Color(.24f,.15f,.093f);
        private static readonly Color IndiaBrass117=new Color(.71f,.53f,.25f);
        private static readonly Color IndiaSteel117=new Color(.57f,.61f,.60f);

        private static bool TryIndianFieldFigure117(Transform root,UnitRig rig,EntityState e,Color team,bool skinned=false)
        {
            string id=e.def.id;
            if(id=="sacred_cow")
            {
                IndiaQuadruped117(root,rig,team,false);
                return true;
            }
            bool mounted=id is "sowar" or "zamburak";
            bool worker=id=="indian_villager";
            bool officer=id=="sepoy_mansabdar";
            bool guard=id=="rajput";
            if(!mounted&&!worker&&!officer&&!guard&&id is not ("sepoy" or "gurkha"))return false;

            Color cloth=id switch
            {
                "sepoy"=>new Color(.65f,.25f,.19f),
                "sepoy_mansabdar"=>new Color(.43f,.17f,.24f),
                "gurkha"=>new Color(.31f,.42f,.32f),
                "rajput"=>new Color(.69f,.45f,.20f),
                "sowar"=>new Color(.56f,.32f,.19f),
                "zamburak"=>new Color(.26f,.43f,.44f),
                _=>new Color(.72f,.63f,.46f)
            };
            Color wrap=id switch
            {
                "sepoy"=>new Color(.76f,.40f,.15f),
                "sepoy_mansabdar"=>new Color(.77f,.45f,.18f),
                "rajput"=>new Color(.85f,.52f,.16f),
                "sowar"=>new Color(.67f,.24f,.16f),
                "gurkha"=>new Color(.29f,.34f,.24f),
                _=>IndiaLinen117
            };
            rig.RiderSeatHeight=mounted?1.39f:0;
            float seat=rig.RiderSeatHeight;
            if(mounted)IndiaQuadruped117(root,rig,team,true);
            var figure=Pivot(root,"Indian field uniform",Vector3.up*(skinned&&mounted?seat-.10f:seat));
            if(skinned)
            {
                rig.TorsoKit=figure;
                AddHumanoidJoints(root,rig,mounted,seat,null);
            }
            else
            {
                float hem=mounted?.57f:worker?.49f:.54f;
                ChinaShape113(figure,"Continuous tailored tunic",cloth,
                    Ring113(hem,.30f,.19f,.01f),Ring113(hem+.10f,.326f,.205f),
                    Ring113(.80f,.251f,.173f),Ring113(.94f,.235f,.180f),
                    Ring113(1.12f,.293f,.20f,.014f),Ring113(1.27f,.299f,.169f,.014f),
                    Ring113(1.35f,.195f,.131f),Ring113(1.39f,.103f,.10f));
                ChinaShape113(figure,"Dyed team sash",team,
                    Ring113(.80f,.257f,.188f),Ring113(.84f,.259f,.194f),Ring113(.94f,.242f,.189f));
                ChinaRibbon113(figure,"Overlapping tunic binding",IndiaLinen117,.054f,
                    new Vector3(-.14f,1.33f,.114f),new Vector3(-.061f,1.262f,.182f),
                    new Vector3(.063f,1.18f,.22f),new Vector3(.131f,.95f,.173f));
            }
            if(guard||officer)
            {
                ChinaShape113(figure,"Padded armored vest",guard?IndiaLeather117:cloth,
                    Ring113(.934f,.242f,.201f),Ring113(.98f,.285f,.23f),
                    Ring113(1.15f,.302f,.218f,.018f),Ring113(1.27f,.279f,.19f),
                    Ring113(1.307f,.207f,.145f));
                for(int row=0;row<3;row++)
                {
                    float y=1.0f+row*.087f;
                    ChinaRibbon113(figure,"Brass binding on quilted armor",IndiaBrass117,.021f,
                        new Vector3(-.25f,y,.12f),new Vector3(-.135f,y-.013f,.214f),
                        new Vector3(.08f,y-.014f,.235f),new Vector3(.25f,y,.139f));
                }
            }
            else if(!worker)
            {
                ChinaRibbon113(figure,"Diagonal ammunition sling",IndiaLeather117,.076f,
                    new Vector3(-.197f,1.31f,.139f),new Vector3(-.103f,1.245f,.209f),
                    new Vector3(.053f,1.067f,.224f),new Vector3(.169f,.929f,.161f));
            }

            if(!skinned)
            {
                IndiaHead117(figure,wrap,team,officer,id=="gurkha");
                for(int side=-1;side<=1;side+=2)
                    IndiaFigureLimbs117(root,rig,side,seat,cloth,worker);
            }
            if(worker)
            {
                Equip(e,rig,false);
                return true;
            }
            rig.WeaponPivot=Pivot(rig.RightHand,"Weapon pivot",Vector3.zero);
            rig.Weapon=Pivot(rig.WeaponPivot,id switch
            {
                "sowar"=>"Talwar sabre",
                "zamburak"=>"Brass camel gun",
                "rajput"=>"Pata gauntlet sword",
                "gurkha"=>"Long rifled musket",
                _=>"Sepoy matchlock"
            },Vector3.zero);
            if(guard||id=="sowar")
            {
                IndiaBlade117(rig.Weapon,guard?.92f:1.09f,!guard);
                if(guard)
                {
                    var other=Pivot(rig.LeftHand,"Second pata gauntlet",Vector3.zero);
                    other.localRotation=Quaternion.Euler(-12,6,10);
                    IndiaBlade117(other,.79f,false);
                    if(skinned)
                    {
                        rig.DualBlades=true;
                        rig.SecondaryWeapon=other;
                    }
                }
            }
            else
            {
                IndiaFirearm117(rig.Weapon,id=="gurkha",id=="zamburak");
                rig.MeleeWeapon=Pivot(rig.WeaponPivot,id=="gurkha"?"Kukri sidearm":"Military sidearm",Vector3.zero);
                IndiaBlade117(rig.MeleeWeapon,id=="gurkha"?.56f:.69f,true);
                rig.MeleeWeapon.gameObject.SetActive(false);
            }
            return true;
        }

        private static void IndiaHead117(Transform figure,Color wrap,Color team,bool officer,bool rifleman)
        {
            ChinaShape113(figure,"Sculpted jaw and brow",IndiaSkin117,
                Ring113(1.34f,.09f,.091f,.024f),Ring113(1.408f,.121f,.123f,.034f),
                Ring113(1.486f,.153f,.146f,.023f),Ring113(1.565f,.15f,.139f,.009f),
                Ring113(1.634f,.131f,.119f));
            ChinaShape113(figure,"Folded head wrap",wrap,
                Ring113(1.55f,.159f,.147f,.011f),Ring113(1.595f,.192f,.158f,.006f),
                Ring113(1.662f,.202f,.179f,-.008f),Ring113(1.72f,.174f,.151f,-.025f),
                Ring113(rifleman?1.741f:1.776f,.095f,.092f,-.037f),Ring113(rifleman?1.754f:1.79f,.034f,.038f,-.032f));
            ChinaRibbon113(figure,"Wrapped team cloth fold",team,.049f,
                new Vector3(-.16f,1.633f,.092f),new Vector3(-.11f,1.643f,.15f),
                new Vector3(.005f,1.626f,.177f),new Vector3(.111f,1.611f,.141f),
                new Vector3(.171f,1.614f,.076f));
            if(officer)
            {
                var crest=Pivot(figure,"Officer plume",new Vector3(.044f,1.70f,.058f));
                crest.localRotation=Quaternion.Euler(-16,0,-21);
                ChinaShape113(crest,"Ochre officer plume",IndiaBrass117,
                    Ring113(0,.037f,.027f),Ring113(.11f,.057f,.025f),Ring113(.21f,.038f,.020f,-.01f),
                    Ring113(.27f,.006f,.008f,-.023f));
            }
        }

        private static void IndiaFigureLimbs117(Transform root,UnitRig rig,int side,float seat,Color cloth,bool worker)
        {
            bool mounted=seat>0;
            var shoulder=Pivot(root,side<0?"Left shoulder":"Right shoulder",new Vector3(side*.30f,1.25f+seat,.05f));
            var elbow=Pivot(shoulder,"Elbow",Vector3.down*.36f);
            var hand=Pivot(elbow,"Hand",Vector3.down*.34f);
            var leg=Pivot(root,side<0?"Left leg":"Right leg",new Vector3(side*(mounted?.39f:.17f),.65f+seat,mounted?-.07f:0));
            var knee=Pivot(leg,"Knee",Vector3.down*.34f);
            if(side<0)
            {rig.LeftShoulder=shoulder;rig.LeftElbow=elbow;rig.LeftHand=hand;rig.LeftLeg=leg;rig.LeftKnee=knee;}
            else
            {rig.RightShoulder=shoulder;rig.RightElbow=elbow;rig.RightHand=hand;rig.RightLeg=leg;rig.RightKnee=knee;}
            ChinaShape113(shoulder,"Gathered tunic sleeve",cloth,
                Ring113(-.38f,.075f,.084f),Ring113(-.27f,.103f,.109f),
                Ring113(-.10f,.119f,.124f,-.016f),Ring113(.02f,.105f,.103f),Ring113(.055f,.062f,.064f));
            ChinaShape113(elbow,"Rolled forearm sleeve",worker?IndiaSkin117:cloth,
                Ring113(-.343f,.058f,.070f),Ring113(-.273f,.073f,.085f,.008f),
                Ring113(-.084f,.09f,.10f,-.01f),Ring113(.033f,.078f,.083f));
            ChinaShape113(hand,"Curled hand",IndiaSkin117,
                Ring113(-.057f,.061f,.065f,.025f),Ring113(-.014f,.078f,.074f,.013f),
                Ring113(.059f,.059f,.061f));
            Color trousers=mounted?new Color(.56f,.43f,.31f):IndiaLinen117;
            ChinaShape113(leg,"Folded trousers",trousers,
                Ring113(-.368f,.077f,.083f,.021f),Ring113(-.25f,.096f,.099f,.021f),
                Ring113(-.079f,.112f,.121f),Ring113(.031f,.102f,.108f));
            ChinaShape113(knee,"Tapered leggings and shoe",IndiaLeather117,
                Ring113(-.30f,.085f,.137f,.058f),Ring113(-.258f,.094f,.152f,.061f),
                Ring113(-.194f,.082f,.117f,.036f),Ring113(-.113f,.069f,.084f),
                Ring113(.038f,.092f,.096f));
            if(mounted)
            {
                leg.localRotation=Quaternion.Euler(-64,0,side*8);
                knee.localRotation=Quaternion.Euler(64,0,0);
            }
        }

        private static void IndiaBlade117(Transform weapon,float length,bool curved)
        {
            const int rings=5;
            var vertices=new Vector3[rings*4];
            var triangles=new int[(rings-1)*24+12];
            int next=0;
            for(int i=0;i<rings;i++)
            {
                float t=i/(float)(rings-1),bend=curved?.22f*t*t:0;
                float width=(i==rings-1?.009f:.084f*(1-.39f*t));
                float y=.087f+t*length;
                int j=i*4;
                vertices[j]=new Vector3(bend-width,y,0);
                vertices[j+1]=new Vector3(bend,y,.027f*(1-.68f*t));
                vertices[j+2]=new Vector3(bend+width,y,0);
                vertices[j+3]=new Vector3(bend,y,-.027f*(1-.68f*t));
                if(i==0)continue;
                for(int side=0;side<4;side++)
                {
                    int a=j-4+side,b=j-4+(side+1)%4,c=j+(side+1)%4,d=j+side;
                    triangles[next++]=a;triangles[next++]=b;triangles[next++]=c;
                    triangles[next++]=a;triangles[next++]=c;triangles[next++]=d;
                }
            }
            foreach(int i in new[]{0,2,1,0,3,2,16,17,18,16,18,19})triangles[next++]=i;
            MeshPart(weapon,"Forged steel blade",vertices,triangles,IndiaSteel117);
            ChinaShape113(weapon,curved?"Brass disk guard":"Pata iron gauntlet",curved?IndiaBrass117:IndiaSteel117,
                Ring113(curved?-.015f:-.16f,.085f,.06f),
                Ring113(.015f,curved?.125f:.085f,.07f),
                Ring113(.066f,.076f,.05f));
            ChinaShape113(weapon,"Leather sword grip",IndiaLeather117,
                Ring113(-.178f,.038f,.037f),Ring113(-.144f,.052f,.047f),Ring113(-.014f,.045f,.041f));
        }

        private static void IndiaFirearm117(Transform weapon,bool rifle,bool camelGun)
        {
            var stock=Pivot(weapon,"Stock axis",new Vector3(0,.018f,0));
            stock.localRotation=Quaternion.Euler(90,0,0);
            ChinaShape113(stock,"Tapered hardwood stock",IndiaLeather117,
                Ring113(-.53f,.075f,.102f,-.04f),Ring113(-.47f,.075f,.101f,-.035f),
                Ring113(-.29f,.057f,.063f,-.014f),Ring113(.02f,.064f,.064f),
                Ring113(.35f,.049f,.052f),Ring113(.67f,.033f,.038f));
            float length=rifle?1.17f:camelGun?.73f:.96f;
            float caliber=camelGun?.16f:.075f;
            var barrel=Tube(weapon,camelGun?"Bronze camel gun barrel":"Bored steel gun barrel",
                new Vector3(0,.066f,length*.46f),caliber,length,camelGun?.023f:.012f,camelGun?IndiaBrass117:IndiaSteel117);
            barrel.localRotation=Quaternion.Euler(90,0,0);
            var band=Tube(weapon,"Brass barrel band",new Vector3(0,.067f,length*.65f),caliber*1.2f,.065f,.013f,IndiaBrass117);
            band.localRotation=Quaternion.Euler(90,0,0);
            ChinaRibbon113(weapon,"Curved ignition lever",IndiaBrass117,.024f,
                new Vector3(.072f,.013f,-.045f),new Vector3(.103f,.053f,-.012f),
                new Vector3(.084f,.081f,.046f),new Vector3(.068f,.082f,.103f));
        }

        private static void IndiaQuadruped117(Transform root,UnitRig rig,Color team,bool camel,Color? coat=null,bool longHorns=false)
        {
            Color hide=coat??(camel?new Color(.64f,.43f,.26f):new Color(.84f,.80f,.69f));
            Color shade=camel?new Color(.38f,.26f,.18f):new Color(.52f,.48f,.42f);
            float baseHeight=camel?1.13f:.83f;
            float stretch=camel?1f:.83f;
            var body=Pivot(root,camel?"Camel body axis":"Zebu body axis",new Vector3(0,baseHeight,0));
            body.localRotation=Quaternion.Euler(90,0,0);
            ChinaShape113(body,"Closed barrel, flank and hump",hide,
                Ring113(-.84f*stretch,.099f,.119f),Ring113(-.73f*stretch,.275f,.248f),
                Ring113(-.50f*stretch,.376f,.314f,-.027f),Ring113(-.24f*stretch,.401f,.352f,-.084f),
                Ring113(.013f*stretch,.374f,.403f,-.13f),Ring113(.26f*stretch,.34f,.37f,-.09f),
                Ring113(.55f*stretch,.298f,.297f,-.06f),Ring113(.71f*stretch,.223f,.225f,-.05f),
                Ring113(.80f*stretch,.139f,.157f,-.025f));
            float headHeight=camel?1.94f:1.02f;
            float headForward=camel?1.05f:.81f;
            if(camel)
            {
                ChinaShape113(root,"Long curved camel neck",hide,
                    Ring113(.99f,.216f,.207f,.49f),Ring113(1.18f,.236f,.245f,.57f),
                    Ring113(1.38f,.191f,.20f,.67f),Ring113(1.57f,.143f,.157f,.78f),
                    Ring113(1.76f,.127f,.133f,.892f),Ring113(1.92f,.118f,.119f,.996f),
                    Ring113(2.02f,.085f,.093f,1.04f));
                ChinaShape113(body,"Dyed riding saddlecloth",team,
                    Ring113(-.34f,.337f,.202f,-.232f),Ring113(-.24f,.414f,.266f,-.204f),
                    Ring113(.04f,.416f,.296f,-.195f),Ring113(.27f,.361f,.235f,-.188f));
                ChinaShape113(root,"Shaped leather saddle",IndiaLeather117,
                    Ring113(1.49f,.195f,.226f,-.092f),Ring113(1.56f,.246f,.248f,-.101f),
                    Ring113(1.62f,.175f,.197f,-.092f));
            }
            else
            {
                rig.PickBody=true;
                ChinaShape113(root,"Zebu shoulder and hanging dewlap",hide,
                    Ring113(.54f,.087f,.085f,.53f),Ring113(.68f,.122f,.130f,.571f),
                    Ring113(.86f,.192f,.207f,.57f),Ring113(1.05f,.223f,.221f,.544f),
                    Ring113(1.26f,.142f,.155f,.43f),Ring113(1.36f,.067f,.08f,.394f));
            }
            rig.HorseHead=Pivot(root,camel?"Camel head joint":"Cattle head joint",new Vector3(0,headHeight,headForward));
            var head=Pivot(rig.HorseHead,"Muzzle axis",Vector3.zero);
            head.localRotation=Quaternion.Euler(camel?91:120,0,0);
            ChinaShape113(head,camel?"Camel cheek and split muzzle":"Zebu cheek and blunt muzzle",hide,
                Ring113(-.146f,.104f,.104f),Ring113(-.058f,.153f,.143f,-.016f),
                Ring113(.093f,.132f,.134f),Ring113(.225f,camel?.097f:.137f,.099f,.024f),
                Ring113(.326f,.114f,.086f,.025f),Ring113(.362f,.082f,.057f,.025f));
            ChinaShape113(head,camel?"Leather noseband":"Warm gray nose",camel?IndiaLeather117:shade,
                Ring113(.259f,.11f,.102f,.022f),Ring113(.300f,.12f,.099f,.026f),
                Ring113(.365f,.090f,.060f,.025f));
            var gait=camel?null:DetailedEnvironment.AnimalGait(root,.90f,.11f);
            for(int side=-1;side<=1;side+=2)
            {
                var eye=Pivot(head,"Eye",new Vector3(side*.131f,.091f,-.041f));
                ChinaShape113(eye,"Dark eye",IndiaLeather117,
                    Ring113(-.027f,.013f,.01f),Ring113(-.007f,.022f,.019f),
                    Ring113(.014f,.019f,.016f),Ring113(.026f,.008f,.007f));
                var ear=Pivot(rig.HorseHead,"Raised ear",new Vector3(side*.104f,.11f,-.069f));
                ear.localRotation=Quaternion.Euler(-16,0,-side*(camel?24:64));
                ChinaShape113(ear,"Tapered ear",hide,
                    Ring113(0,.038f,.049f),Ring113(.086f,.050f,.038f,-.012f),Ring113(.162f,.009f,.015f,-.024f));
                if(!camel)
                {
                    var horn=Pivot(rig.HorseHead,"Horn",new Vector3(side*.104f,.15f,-.086f));
                    horn.localRotation=Quaternion.Euler(-16,0,-side*(longHorns?57:33));
                    if(longHorns)horn.localScale=new Vector3(1,1.75f,1);
                    ChinaShape113(horn,"Curved pale horn",IndiaLinen117,
                        Ring113(0,.051f,.055f),Ring113(.071f,.045f,.041f,-.014f),
                        Ring113(.151f,.03f,.028f,-.049f),Ring113(.209f,.007f,.008f,-.057f));
                }
                var foreHip=new Vector3(side*.235f,baseHeight-.17f,.54f*stretch);
                var rearHip=new Vector3(side*.249f,baseHeight-.17f,-.59f*stretch);
                if(gait!=null)
                {
                    DetailedEnvironment.AddAnimalLeg(gait,side,false,foreHip,foreHip+new Vector3(0,-.30f,.072f),
                        new Vector3(foreHip.x,.062f,foreHip.z+.030f),.108f,.054f,.127f,hide,shade);
                    DetailedEnvironment.AddAnimalLeg(gait,side,true,rearHip,rearHip+new Vector3(0,-.30f,-.088f),
                        new Vector3(rearHip.x,.062f,rearHip.z-.026f),.120f,.052f,.124f,hide,shade);
                    continue;
                }
                var fore=Pivot(root,"Front leg joint",foreHip);
                var rear=Pivot(root,"Rear leg joint",rearHip);
                IndiaQuadrupedLeg117(fore,hide,shade,baseHeight-.17f,false);
                IndiaQuadrupedLeg117(rear,hide,shade,baseHeight-.17f,true);
                if(side<0){rig.LeftHorseLeg=fore;rig.RearLeftHorseLeg=rear;}
                else{rig.RightHorseLeg=fore;rig.RearRightHorseLeg=rear;}
            }
            rig.HorseTail=Pivot(root,"Tail joint",new Vector3(0,baseHeight+.086f,-.78f*stretch));
            ChinaShape113(rig.HorseTail,"Tapered tail and tuft",shade,
                Ring113(-.53f,.021f,.02f,-.32f),Ring113(-.44f,.045f,.048f,-.294f),
                Ring113(-.29f,.028f,.03f,-.22f),Ring113(-.14f,.036f,.038f,-.138f),Ring113(0,.046f,.043f,-.021f));
        }

        private static void IndiaQuadrupedLeg117(Transform leg,Color hide,Color hoof,float height,bool rear)
        {
            float bend=rear?-.084f:.035f;
            ChinaShape113(leg,"Jointed upper leg and narrow shin",hide,
                Ring113(-height+.074f,.056f,.068f,.023f),
                Ring113(-height*.76f,.049f,.062f,.004f),
                Ring113(-height*.53f,.065f,.071f,bend),
                Ring113(-height*.27f,.091f,.098f,bend*.32f),
                Ring113(.10f,.118f,.124f));
            ChinaShape113(leg,"Rounded split hoof",hoof,
                Ring113(-height,.073f,.098f,.039f),Ring113(-height+.027f,.086f,.106f,.041f),
                Ring113(-height+.068f,.078f,.087f,.032f),Ring113(-height+.107f,.054f,.067f,.017f));
        }
    }
}
