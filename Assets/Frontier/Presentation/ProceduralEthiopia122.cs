using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        static readonly Color EthiopiaSkin122=new Color(.49f,.31f,.21f);
        static readonly Color EthiopiaLinen122=new Color(.84f,.78f,.65f);
        static readonly Color EthiopiaLeather122=new Color(.24f,.17f,.12f);
        static readonly Color EthiopiaSteel122=new Color(.57f,.63f,.62f);
        static readonly Color EthiopiaBrass122=new Color(.79f,.58f,.31f);
        static readonly Color EthiopiaIndigo122=new Color(.24f,.35f,.49f);

        internal static bool EthiopianJavelin122(string id)=>id=="gascenya"||id=="ethiopian_somali_javelin"||id=="ally_somali_javelineer";

        static bool TryEthiopianFigure122(Transform root,UnitRig rig,EntityState e,Color team,string civilization,bool skinned)
        {
            string id=e.def.id;
            if(id=="sebastopol_mortar"){Sebastopol122(root,rig,team);return true;}
            bool abun=id=="abun",shotel=id=="shotel_warrior",mounted=id=="oromo_warrior";
            bool javelin=EthiopianJavelin122(id),neftenya=id=="neftenya",portuguese=id=="ethiopian_portuguese_musketeer";
            bool localCommon=civilization=="ethiopia"&&(e.Worker||id=="explorer");
            if(!abun&&!shotel&&!mounted&&!javelin&&!neftenya&&!portuguese&&!localCommon)return false;

            var cloth=id switch
            {
                "abun"=>new Color(.39f,.24f,.30f),
                "gascenya"=>new Color(.64f,.53f,.36f),
                "shotel_warrior"=>new Color(.64f,.32f,.24f),
                "neftenya"=>EthiopiaIndigo122,
                "oromo_warrior"=>new Color(.45f,.49f,.35f),
                "ethiopian_portuguese_musketeer"=>new Color(.53f,.27f,.24f),
                "ethiopian_somali_javelin"=>new Color(.50f,.42f,.61f),
                "ally_somali_javelineer"=>new Color(.33f,.49f,.48f),
                _=>new Color(.69f,.63f,.49f)
            };
            float seat=mounted?.91f:0;
            rig.RiderSeatHeight=seat;
            if(mounted)
            {
                Horse(root,rig,team,new Color(.46f,.28f,.17f));
                EthiopiaSaddle122(root,rig,team);
            }
            var figure=Pivot(root,abun?"Abun robe pivot":"Highland field dress",Vector3.up*(skinned&&mounted?seat-.10f:seat));
            if(skinned)
            {
                rig.TorsoKit=figure;
                AddHumanoidJoints(root,rig,mounted,seat,null);
            }
            else
            {
                float hem=abun?.27f:shotel?.67f:.56f;
                ChinaShape113(figure,abun?"Long layered vestment":"Wrapped cotton tunic",cloth,
                    Ring113(hem,.321f,.225f,-.022f),Ring113(hem+.094f,.330f,.217f),
                    Ring113(.845f,.276f,.191f),Ring113(.986f,.249f,.181f),
                    Ring113(1.172f,.300f,.205f),Ring113(1.288f,.287f,.171f),Ring113(1.373f,.137f,.11f));
                ChinaShape113(figure,abun?"Ivory shoulder shawl":"Woven waist sash",abun?EthiopiaLinen122:team,
                    abun?Ring113(1.122f,.337f,.212f):Ring113(.819f,.281f,.194f),
                    abun?Ring113(1.250f,.335f,.198f):Ring113(.882f,.279f,.202f),
                    abun?Ring113(1.390f,.154f,.132f):Ring113(.916f,.263f,.193f));
                EthiopiaHead122(figure,team,abun,portuguese,javelin,shotel);
                for(int side=-1;side<=1;side+=2)EthiopiaLimbs122(root,rig,side,cloth,team);
            }
            if(abun)
                ChinaRibbon113(figure,"Team-coloured stole",team,.099f,
                    new Vector3(-.208f,1.321f,.153f),new Vector3(-.146f,1.109f,.229f),
                    new Vector3(-.152f,.826f,.218f),new Vector3(-.169f,.545f,.236f));
            else if(neftenya||portuguese||mounted)
            {
                ChinaRibbon113(figure,"Musket bandolier",EthiopiaLeather122,.073f,
                    new Vector3(.202f,1.313f,.115f),new Vector3(.127f,1.203f,.206f),
                    new Vector3(-.034f,1.049f,.203f),new Vector3(-.208f,.879f,.15f));
                Section(figure,"Leather cartridge box",new Vector3(-.241f,.828f,.156f),
                    new Vector2(.21f,.13f),new Vector2(.22f,.15f),.19f,EthiopiaLeather122);
            }

            if(localCommon)
            {
                Equip(e,rig,false);
                return true;
            }
            rig.WeaponPivot=Pivot(rig.RightHand,"Weapon pivot",Vector3.zero);
            if(abun)
            {
                EthiopianAbunEquipment122(root,rig,figure);
                return true;
            }
            if(shotel)
            {
                rig.DualBlades=true;
                rig.Weapon=Pivot(rig.WeaponPivot,"Right curved shotel",Vector3.zero);
                Shotel122(rig.Weapon,1);
                var second=Pivot(rig.LeftHand,"Left curved shotel",Vector3.zero);
                second.localRotation=Quaternion.Euler(16,0,7);
                Shotel122(second,-1);
                if(skinned)rig.SecondaryWeapon=second;
                return true;
            }
            if(javelin)
            {
                rig.JavelinThrow=true;
                rig.SwordAndShield=true;
                rig.Weapon=Pivot(rig.WeaponPivot,"Throwing javelin",Vector3.zero);
                EthiopiaJavelin122(rig.Weapon,team,id=="gascenya"?1.31f:1.16f);
                rig.Shield=skinned
                    ?Pivot(rig.LeftHand,"Embossed hide shield",new Vector3(-.04f,.09f,.11f))
                    :Pivot(rig.LeftElbow,"Embossed hide shield",new Vector3(-.089f,-.224f,.129f));
                EthiopiaShield122(rig.Shield,team,id=="gascenya"?.33f:.26f);
                return true;
            }
            rig.Weapon=Pivot(rig.WeaponPivot,mounted?"Oromo cavalry musket":"Long trade musket",Vector3.zero);
            IndiaFirearm117(rig.Weapon,neftenya,false);
            rig.MeleeWeapon=Pivot(rig.WeaponPivot,"Sidearm",Vector3.zero);
            IndiaBlade117(rig.MeleeWeapon,mounted?1.07f:.65f,true);
            rig.MeleeWeapon.gameObject.SetActive(false);
            return true;
        }

        static void EthiopiaHead122(Transform figure,Color team,bool abun,bool portuguese,bool javelin,bool shotel)
        {
            ChinaShape113(figure,"Sculpted head",EthiopiaSkin122,
                Ring113(1.378f,.097f,.103f,.034f),Ring113(1.447f,.135f,.135f,.024f),
                Ring113(1.533f,.153f,.142f,.013f),Ring113(1.610f,.137f,.134f,.005f),
                Ring113(1.659f,.104f,.102f,-.005f));
            Beam(figure,"Nose profile",new Vector3(0,1.472f,.151f),new Vector3(0,1.550f,.166f),.049f,.058f,EthiopiaSkin122);
            if(portuguese)
            {
                var cap=Pivot(figure,"Soft felt hat",new Vector3(0,1.603f,-.021f));
                cap.localRotation=Quaternion.Euler(0,0,-11);
                ChinaShape113(cap,"Low brim and felt crown",EthiopiaLeather122,
                    Ring113(0,.266f,.204f),Ring113(.036f,.261f,.201f),Ring113(.061f,.177f,.163f),
                    Ring113(.194f,.156f,.148f),Ring113(.216f,.093f,.109f));
                ChinaShape113(cap,"Team hat ribbon",team,Ring113(.054f,.177f,.166f),Ring113(.086f,.174f,.163f));
                return;
            }
            if(shotel)
            {
                ChinaShape113(figure,"Short curled hair",EthiopiaLeather122,
                    Ring113(1.579f,.159f,.151f,-.009f),Ring113(1.662f,.159f,.142f,-.008f),
                    Ring113(1.736f,.112f,.114f,-.008f),Ring113(1.769f,.054f,.059f));
                ChinaShape113(figure,"Narrow fighting headband",team,Ring113(1.585f,.162f,.153f),Ring113(1.628f,.163f,.152f));
                return;
            }
            ChinaShape113(figure,abun?"High linen turban":"Folded cotton head wrap",abun?EthiopiaLinen122:javelin?EthiopiaIndigo122:EthiopiaLinen122,
                Ring113(1.572f,.156f,.148f),Ring113(1.631f,abun?.214f:.182f,.166f,-.006f),
                Ring113(1.716f,abun?.201f:.168f,.147f,-.017f),
                Ring113(abun?1.860f:1.785f,abun?.122f:.082f,.099f,-.023f));
            ChinaRibbon113(figure,"Diagonal fold in head cloth",abun?EthiopiaLinen122*.82f:team,.045f,
                new Vector3(-.149f,1.660f,.087f),new Vector3(-.069f,1.704f,.156f),
                new Vector3(.062f,1.716f,.154f),new Vector3(.145f,1.688f,.088f));
            if(abun)
                ChinaShape113(figure,"Short beard",EthiopiaLeather122,Ring113(1.343f,.060f,.068f,.110f),
                    Ring113(1.401f,.088f,.084f,.095f),Ring113(1.475f,.109f,.086f,.069f));
        }

        static void EthiopiaLimbs122(Transform root,UnitRig rig,int side,Color cloth,Color team)
        {
            float seat=rig.RiderSeatHeight;
            bool mounted=seat>0;
            var shoulder=Pivot(root,side<0?"Left shoulder":"Right shoulder",new Vector3(side*.292f,1.25f+seat,.039f));
            var elbow=Pivot(shoulder,"Elbow",Vector3.down*.36f);
            var hand=Pivot(elbow,"Hand",Vector3.down*.34f);
            var leg=Pivot(root,side<0?"Left leg":"Right leg",new Vector3(side*(mounted?.386f:.166f),.65f+seat,mounted?-.075f:0));
            var knee=Pivot(leg,"Knee",Vector3.down*.34f);
            if(side<0){rig.LeftShoulder=shoulder;rig.LeftElbow=elbow;rig.LeftHand=hand;rig.LeftLeg=leg;rig.LeftKnee=knee;}
            else{rig.RightShoulder=shoulder;rig.RightElbow=elbow;rig.RightHand=hand;rig.RightLeg=leg;rig.RightKnee=knee;}
            ChinaShape113(shoulder,"Folded shoulder sleeve",cloth,Ring113(-.371f,.087f,.091f),Ring113(-.232f,.113f,.111f),Ring113(-.084f,.120f,.118f),Ring113(.037f,.083f,.083f));
            ChinaShape113(elbow,"Fitted forearm sleeve",cloth,Ring113(-.335f,.072f,.073f),Ring113(-.151f,.086f,.088f),Ring113(.022f,.102f,.095f));
            ChinaShape113(elbow,"Textile cuff",team,Ring113(-.336f,.077f,.080f),Ring113(-.281f,.081f,.083f));
            ChinaShape113(hand,"Hand",EthiopiaSkin122,Ring113(-.065f,.058f,.060f,.022f),Ring113(-.015f,.073f,.070f,.011f),Ring113(.054f,.051f,.058f));
            ChinaShape113(leg,"Tapered trousers",EthiopiaLinen122,
                Ring113(-.372f,.076f,.078f),Ring113(-.234f,.101f,.099f),Ring113(-.071f,.117f,.110f),Ring113(.039f,.090f,.090f));
            ChinaShape113(knee,"Tied leather footwear",EthiopiaLeather122,
                Ring113(-.315f,.082f,.139f,.062f),Ring113(-.266f,.093f,.143f,.066f),
                Ring113(-.112f,.081f,.083f,.010f),Ring113(.031f,.084f,.090f));
            if(mounted){leg.localRotation=Quaternion.Euler(-63,0,side*8);knee.localRotation=Quaternion.Euler(63,0,0);}
        }

        static void EthiopianAbunEquipment122(Transform root,UnitRig rig,Transform figure)
        {
            rig.HealerBody=figure;
            rig.Unarmed=true;
            rig.HealerBook=Pivot(rig.LeftHand,"Bound manuscript",Vector3.zero);
            Section(rig.HealerBook,"Leather binding",Vector3.zero,new Vector2(.265f,.28f),new Vector2(.25f,.26f),.054f,EthiopiaLeather122);
            Section(rig.HealerBook,"Cream manuscript pages",new Vector3(0,.032f,0),new Vector2(.229f,.24f),new Vector2(.226f,.239f),.028f,EthiopiaLinen122);
            var cross=Pivot(rig.WeaponPivot,"Abun processional cross",Vector3.zero);
            rig.SupplyCollectorWeapon=cross;
            Beam(cross,"Cross shaft",new Vector3(0,-.19f,0),new Vector3(0,.53f,0),.038f,.038f,EthiopiaLeather122);
            Beam(cross,"Gilt cross stem",new Vector3(0,.48f,0),new Vector3(0,.85f,0),.044f,.042f,EthiopiaBrass122);
            Beam(cross,"Gilt cross arms",new Vector3(-.17f,.71f,0),new Vector3(.17f,.71f,0),.042f,.044f,EthiopiaBrass122);
            foreach(int side in new[]{-1,1})
            {
                Beam(cross,"Cross tracery",new Vector3(side*.064f,.627f,0),new Vector3(side*.126f,.768f,0),.020f,.022f,EthiopiaBrass122);
                Beam(cross,"Cross tracery",new Vector3(side*.063f,.767f,0),new Vector3(side*.125f,.629f,0),.020f,.022f,EthiopiaBrass122);
            }
            rig.WorkerEquipment=root.gameObject.AddComponent<WorkerEquipment>();
            rig.WorkerEquipment.InitializeMiningOnly(rig);
        }

        static void Shotel122(Transform weapon,int side)
        {
            // A continuous inward-curving profile gives the shotel its hook
            // at the tip. Each edge tapers to a narrow diamond section.
            var centre=new[]{new Vector2(0,.079f),new Vector2(.052f,.30f),new Vector2(.158f,.52f),
                new Vector2(.293f,.698f),new Vector2(.442f,.799f),new Vector2(.563f,.803f),new Vector2(.662f,.733f)};
            var vertices=new Vector3[centre.Length*4];
            var triangles=new int[(centre.Length-1)*24+12];
            int next=0;
            for(int i=0;i<centre.Length;i++)
            {
                var tangent=(centre[Mathf.Min(centre.Length-1,i+1)]-centre[Mathf.Max(0,i-1)]).normalized;
                var normal=new Vector2(-tangent.y,tangent.x);
                float t=i/(float)(centre.Length-1);
                float edge=Mathf.Lerp(.063f,.008f,t),ridge=Mathf.Lerp(.020f,.004f,t);
                var a=centre[i]+normal*edge;var b=centre[i]-normal*edge;
                int n=i*4;
                vertices[n]=new Vector3(side*a.x,a.y,0);
                vertices[n+1]=new Vector3(side*centre[i].x,centre[i].y,ridge);
                vertices[n+2]=new Vector3(side*b.x,b.y,0);
                vertices[n+3]=new Vector3(side*centre[i].x,centre[i].y,-ridge);
                if(i==0)continue;
                for(int j=0;j<4;j++)
                {
                    int low=n-4+j,lowNext=n-4+(j+1)%4,high=n+j,highNext=n+(j+1)%4;
                    triangles[next++]=low;triangles[next++]=lowNext;triangles[next++]=highNext;
                    triangles[next++]=low;triangles[next++]=highNext;triangles[next++]=high;
                }
            }
            int tip=vertices.Length-4;
            foreach(int index in new[]{0,2,1,0,3,2,tip,tip+1,tip+2,tip,tip+2,tip+3})triangles[next++]=index;
            if(side<0)for(int i=0;i<triangles.Length;i+=3)(triangles[i],triangles[i+1])=(triangles[i+1],triangles[i]);
            MeshPart(weapon,"Single forged hooked blade",vertices,triangles,EthiopiaSteel122);
            ChinaShape113(weapon,"Wrapped sword grip",EthiopiaLeather122,
                Ring113(-.192f,.042f,.034f),Ring113(-.162f,.048f,.040f),Ring113(.049f,.045f,.040f));
            ChinaShape113(weapon,"Low brass hilt",EthiopiaBrass122,Ring113(.031f,.069f,.051f),Ring113(.070f,.067f,.049f));
        }

        static void EthiopiaJavelin122(Transform weapon,Color team,float length)
        {
            Beam(weapon,"Seasoned javelin shaft",new Vector3(0,-.51f,0),Vector3.up*length,.042f,.043f,EthiopiaLeather122);
            ChinaShape113(weapon,"Woven javelin binding",team,Ring113(-.19f,.040f,.039f),Ring113(.12f,.038f,.039f));
            Section(weapon,"Hammered leaf point",Vector3.up*(length+.096f),new Vector2(.123f,.058f),new Vector2(.008f,.009f),.27f,EthiopiaSteel122);
        }

        static void EthiopiaShield122(Transform shield,Color team,float radius)
        {
            // Profile varies in thickness to read as domed stretched hide.
            var shell=Pivot(shield,"Shaped shield face",Vector3.zero);
            shell.localRotation=Quaternion.Euler(90,0,0);
            ChinaShape113(shell,"Dark hide convex shell",EthiopiaLeather122,
                Ring113(-.024f,radius*.96f,radius*.96f),Ring113(.017f,radius,radius),
                Ring113(.084f,radius*.71f,radius*.71f),Ring113(.110f,radius*.34f,radius*.34f),
                Ring113(.112f,.014f,.014f));
            Tube(shield,"Bound shield rim",new Vector3(0,-.008f,.022f),radius*2.02f,.042f,.039f,team).localRotation=Quaternion.Euler(90,0,0);
            Section(shield,"Repoussé brass boss",new Vector3(0,0,.133f),new Vector2(.181f,.166f),new Vector2(.118f,.108f),.105f,EthiopiaBrass122).localRotation=Quaternion.Euler(90,0,0);
            for(int j=0;j<8;j++)
            {
                float angle=j*Mathf.PI*.25f;
                var p=new Vector3(Mathf.Cos(angle)*radius*.75f,Mathf.Sin(angle)*radius*.75f,.075f);
                Section(shield,"Shield rim stud",p,new Vector2(.044f,.031f),new Vector2(.031f,.026f),.041f,EthiopiaBrass122);
            }
        }

        static void EthiopiaSaddle122(Transform root,UnitRig rig,Color team)
        {
            root=Pivot(root,"Mounted horse clothing",Vector3.zero);
            rig.HorseBarding=root;
            foreach(int side in new[]{-1,1})
            {
                ChinaRibbon113(root,"Striped highland saddle cloth",team,.24f,
                    new Vector3(side*.367f,.946f,-.443f),new Vector3(side*.417f,1.024f,-.231f),
                    new Vector3(side*.429f,1.045f,.126f),new Vector3(side*.352f,1.077f,.324f));
                ChinaRibbon113(root,"Pale woven saddle border",EthiopiaLinen122,.044f,
                    new Vector3(side*.345f,.810f,-.443f),new Vector3(side*.403f,.876f,-.251f),
                    new Vector3(side*.406f,.897f,.153f),new Vector3(side*.341f,.941f,.321f));
            }
        }

        static void Sebastopol122(Transform root,UnitRig rig,Color team)
        {
            Color oak=new Color(.32f,.22f,.13f),iron=new Color(.23f,.27f,.25f);
            rig.PickBody=true;
            rig.Carriage=Section(root,"Heavy reinforced mortar bed",new Vector3(0,.322f,-.24f),
                new Vector2(1.61f,2.18f),new Vector2(1.52f,2.09f),.32f,oak);
            rig.Barrel=Tube(root,"Cast mortar barrel",new Vector3(0,1.062f,.125f),1.02f,1.17f,.13f,iron);
            rig.Barrel.localRotation=Quaternion.Euler(36,0,0);
            rig.ArtilleryTravelTilt=12;
            rig.ArtilleryRecoil=.17f;
            Tube(rig.Barrel,"Iron muzzle collar",new Vector3(0,.501f,0),1.14f,.178f,.154f,iron);
            Tube(rig.Barrel,"Raised bronze proofing band",new Vector3(0,.18f,0),1.069f,.085f,.054f,EthiopiaBrass122);
            Tube(rig.Barrel,"Raised breech reinforcing band",new Vector3(0,-.383f,0),1.088f,.137f,.058f,EthiopiaBrass122);
            Section(rig.Barrel,"Mortar closed breech",new Vector3(0,-.617f,0),new Vector2(1.02f,1.02f),new Vector2(.92f,.92f),.132f,iron);
            foreach(int side in new[]{-1,1})
            {
                Beam(root,"Bed side iron brace",new Vector3(side*.704f,.36f,-1.19f),new Vector3(side*.704f,.48f,.62f),.125f,.119f,iron);
                Beam(root,"Barrel cheek support",new Vector3(side*.45f,.476f,.04f),new Vector3(side*.49f,.913f,.053f),.19f,.22f,oak);
                var wheel=Pivot(root,"Low reinforced mortar wheel",new Vector3(side*.869f,.36f,-.218f));
                wheel.localRotation=Quaternion.Euler(0,0,90);
                Tube(wheel,"Iron wheel tire",Vector3.zero,.72f,.147f,.088f,iron);
                Tube(wheel,"Brass axle cap",Vector3.zero,.212f,.177f,.05f,EthiopiaBrass122);
                for(int j=0;j<4;j++)
                    Section(wheel,"Thick oak spoke",Vector3.zero,new Vector2(.111f,.078f),new Vector2(.103f,.072f),.604f,oak)
                        .localRotation=Quaternion.Euler(0,j*45,90);
                if(side<0)rig.LeftWheel=wheel;else rig.RightWheel=wheel;
            }
            Section(root,"Crew identification panel",new Vector3(0,.421f,-1.302f),new Vector2(.69f,.073f),new Vector2(.69f,.071f),.154f,team);
        }
    }
}
