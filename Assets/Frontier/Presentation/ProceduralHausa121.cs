using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        static readonly Color HausaSkin121=new Color(.47f,.29f,.18f);
        static readonly Color HausaLinen121=new Color(.81f,.72f,.51f);
        static readonly Color HausaIndigo121=new Color(.23f,.34f,.45f);
        static readonly Color HausaLeather121=new Color(.25f,.15f,.095f);
        static readonly Color HausaBronze121=new Color(.73f,.51f,.27f);
        static readonly Color HausaIron121=new Color(.32f,.34f,.33f);

        static bool TryHausaFieldFigure121(Transform root,UnitRig rig,EntityState entity,Color team,string civilization,bool skinned,bool tailored=false)
        {
            string id=entity.def.id;
            if(id=="hausa_zebu")
            {
                IndiaQuadruped117(root,rig,team,false,new Color(.69f,.58f,.41f),longHorns:true);
                ChinaShape113(rig.HorseHead,"Braided stock halter",team,
                    Ring113(-.035f,.168f,.157f,.026f),Ring113(.008f,.173f,.155f,.042f),Ring113(.042f,.156f,.137f,.059f));
                return true;
            }
            if(id=="hausa_imported_cannon")
            {
                Artillery(root,rig,false,team);
                foreach(float y in new[]{-.66f,.35f,.89f})
                    Tube(rig.Barrel,"Cast bronze reinforcing band",new Vector3(0,y,0),.452f,.11f,.043f,HausaBronze121);
                Beam(root,"Carriage tiller",new Vector3(0,.60f,-.70f),new Vector3(0,.33f,-1.41f),.12f,.13f,HausaLeather121);
                return true;
            }
            if(id==World.BerberSaltCamel)
            {
                IndiaQuadruped117(root,rig,team,true);
                for(int side=-1;side<=1;side+=2)
                {
                    var pack=Pivot(root,"Woven salt pannier",new Vector3(side*.38f,1.28f,-.16f));
                    ChinaShape113(pack,"Cloth-wrapped salt",HausaLinen121,
                        Ring113(-.22f,.14f,.25f),Ring113(-.13f,.20f,.29f),Ring113(.13f,.20f,.30f),Ring113(.22f,.14f,.25f));
                    ChinaRibbon113(pack,"Leather pack strap",HausaLeather121,.06f,
                        new Vector3(0,.23f,-.22f),new Vector3(side*.2f,.15f,-.22f),new Vector3(side*.21f,-.16f,-.19f));
                }
                return true;
            }
            bool localWorker=civilization=="hausa"&&entity.Worker;
            bool localScout=civilization=="hausa"&&id=="explorer";
            bool rotary=id is World.RotaryCamel or World.GatlingCamel;
            bool heavy=id is "lifidi_knight" or World.SennarHorseman or World.YorubaEsoRider;
            bool legionary=id==World.YorubaLegionary;
            bool guard=id is "maigadi" or World.DuneGuard;
            bool camel=rotary||id is "hausa_berber_camel" or "ally_berber_camel";
            bool mounted=heavy||camel||id is "hausa_raider" or World.DesertRider;
            bool archer=id is "fulani_archer" or World.DesertBowman;
            if(!mounted&&!guard&&!archer&&!legionary&&!localWorker&&!localScout&&id is not ("hausa_akan_musketeer" or World.LeviedGunner))return false;

            Color cloth=id switch
            {
                "maigadi"=>new Color(.71f,.62f,.43f),
                "fulani_archer"=>new Color(.65f,.39f,.25f),
                "lifidi_knight"=>new Color(.52f,.39f,.26f),
                "hausa_akan_musketeer"=>new Color(.73f,.45f,.25f),
                "hausa_berber_camel"=>HausaLinen121,
                World.BerberNomad=>new Color(.63f,.67f,.71f),
                "ally_berber_camel"=>new Color(.51f,.36f,.26f),
                "hausa_raider"=>new Color(.30f,.43f,.38f),
                World.DesertBowman or World.DesertRider=>new Color(.71f,.50f,.28f),
                World.DuneGuard or World.LeviedGunner=>new Color(.44f,.39f,.31f),
                World.SennarHorseman=>new Color(.27f,.28f,.38f),
                World.YorubaEsoRider=>new Color(.60f,.27f,.19f),
                World.YorubaLegionary=>new Color(.29f,.43f,.52f),
                World.RotaryCamel or World.GatlingCamel=>new Color(.57f,.52f,.36f),
                _=>new Color(.62f,.55f,.40f)
            };
            float seat=camel?1.39f:mounted?.90f:0;
            rig.RiderSeatHeight=seat;
            if(camel)IndiaQuadruped117(root,rig,team,true);
            else if(mounted)
            {
                Horse(root,rig,team,heavy?new Color(.33f,.23f,.17f):new Color(.49f,.33f,.20f));
                if(heavy)HausaHorseQuilt121(root,rig,team);
            }

            var figure=Pivot(root,"Hausa field dress",Vector3.up*(skinned&&mounted?seat-.10f:seat));
            if(skinned)
            {
                rig.TorsoKit=figure;
                AddHumanoidJoints(root,rig,mounted,seat,null);
            }
            else
            {
                float hem=mounted?.55f:guard?.43f:.54f;
                ChinaShape113(figure,"Folded cotton robe",cloth,
                    Ring113(hem,.324f,.22f,-.019f),Ring113(hem+.12f,.336f,.218f),
                    Ring113(.81f,.279f,.174f),Ring113(.95f,.261f,.18f),Ring113(1.11f,.309f,.211f),
                    Ring113(1.28f,.313f,.193f),Ring113(1.38f,.134f,.106f));
                ChinaShape113(figure,"Team cloth at the waist",team,
                    Ring113(.77f,.297f,.194f),Ring113(.824f,.289f,.195f),Ring113(.95f,.269f,.193f));
                HausaHead121(figure,team,guard||heavy,archer,camel);
                for(int side=-1;side<=1;side+=2)HausaLimbs121(root,rig,side,cloth,team);
            }
            if((guard||heavy)&&!tailored)HausaQuiltedCoat121(figure,cloth,team,guard);
            else if(!guard&&!heavy)
            {
                ChinaRibbon113(figure,"Cross-body woven wrap",archer?HausaLinen121:HausaIndigo121,.092f,
                    new Vector3(-.247f,1.317f,.109f),new Vector3(-.118f,1.227f,.205f),
                    new Vector3(.049f,1.103f,.231f),new Vector3(.185f,.915f,.152f));
            }

            if(archer)
            {
                HausaQuiver121(figure);
                Equip(entity,rig,false);
                if(id==World.FulaniArcher)
                {
                    rig.WorkerEquipment=root.gameObject.AddComponent<WorkerEquipment>();
                    rig.WorkerEquipment.InitializeGathering(rig);
                    rig.SupplyCollectorWeapon=rig.Weapon;
                }
                return true;
            }
            if(localWorker||localScout)
            {
                Equip(entity,rig,false);
                return true;
            }
            if(rotary)
            {
                rig.WeaponPivot=Pivot(root,"Saddle gun mount",new Vector3(.27f,seat+1.09f,.49f));
                rig.Weapon=Pivot(rig.WeaponPivot,"Rotary gun barrel cluster",Vector3.zero);
                Beam(rig.Weapon,"Saddle traverse rail",new Vector3(0,-.19f,-.43f),new Vector3(0,-.19f,.40f),.12f,.12f,HausaLeather121);
                for(int i=0;i<6;i++)
                {
                    float angle=i*Mathf.PI/3f;
                    var offset=new Vector3(Mathf.Cos(angle)*.085f,Mathf.Sin(angle)*.085f,0);
                    Beam(rig.Weapon,"Steel rotary barrel",offset+Vector3.back*.12f,offset+Vector3.forward*.70f,.041f,.041f,HausaIron121);
                }
                Part(rig.Weapon,"Brass breech",PrimitiveType.Cube,new Vector3(0,0,-.18f),new Vector3(.24f,.24f,.23f),HausaBronze121);
                Tube(rig.Weapon,"Barrel collar",new Vector3(0,0,.59f),.24f,.07f,.02f,HausaBronze121).localRotation=Quaternion.Euler(90,0,0);
                return true;
            }
            rig.WeaponPivot=Pivot(rig.RightHand,"Weapon pivot",Vector3.zero);
            if(legionary)
            {
                rig.JavelinThrow=true;
                rig.SwordAndShield=true;
                rig.Weapon=Pivot(rig.WeaponPivot,"Oyo throwing javelin",Vector3.zero);
                EthiopiaJavelin122(rig.Weapon,team,1.36f);
                rig.Shield=Pivot(rig.LeftHand,"Oyo hide shield",new Vector3(-.04f,.09f,.11f));
                EthiopiaShield122(rig.Shield,team,.35f);
                return true;
            }
            rig.Weapon=Pivot(rig.WeaponPivot,guard||id=="hausa_akan_musketeer"?"Long trade musket":
                heavy?"Mounted lance":camel&&id!=World.HausaBerberCamel?"Camel rider's carbine":"Light cavalry sabre",Vector3.zero);
            if(heavy)HausaLance121(rig.Weapon,team,2.48f);
            else if(camel&&id!=World.HausaBerberCamel)IndiaFirearm117(rig.Weapon,false,false);
            else if(mounted)IndiaBlade117(rig.Weapon,1.02f,true);
            else
            {
                IndiaFirearm117(rig.Weapon,guard,false);
                rig.MeleeWeapon=Pivot(rig.WeaponPivot,"Sidearm",Vector3.zero);
                IndiaBlade117(rig.MeleeWeapon,guard?.91f:.66f,true);
                rig.MeleeWeapon.gameObject.SetActive(false);
            }
            if(id==World.DuneGuard)
            {
                rig.Shield=Pivot(rig.LeftHand,"Round hide shield",new Vector3(-.04f,.06f,.12f));
                var face=Part(rig.Shield,"Hide shield face",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.58f,.05f,.58f),HausaLeather121);
                face.transform.localRotation=Quaternion.Euler(90,0,0);
                Tube(rig.Shield,"Shield rim",Vector3.zero,.65f,.065f,.045f,HausaBronze121).localRotation=Quaternion.Euler(90,0,0);
            }
            return true;
        }

        static void HausaHead121(Transform figure,Color team,bool armored,bool archer,bool camel)
        {
            ChinaShape113(figure,"Sculpted cheeks and brow",HausaSkin121,
                Ring113(1.375f,.097f,.108f,.033f),Ring113(1.442f,.133f,.137f,.031f),
                Ring113(1.518f,.151f,.144f,.020f),Ring113(1.591f,.147f,.134f,.010f),Ring113(1.639f,.121f,.111f));
            Beam(figure,"Nose and brow",new Vector3(0,1.466f,.147f),new Vector3(0,1.548f,.172f),.058f,.066f,HausaSkin121);
            if(archer)
            {
                ChinaShape113(figure,"Low conical woven cap",HausaLinen121,
                    Ring113(1.594f,.257f,.229f),Ring113(1.618f,.278f,.237f),
                    Ring113(1.682f,.181f,.158f,-.012f),Ring113(1.779f,.115f,.101f,-.018f),Ring113(1.84f,.032f,.033f,-.024f));
                ChinaShape113(figure,"Woven cap rim",team,
                    Ring113(1.582f,.249f,.224f),Ring113(1.61f,.272f,.239f));
                return;
            }
            var wrap=armored?HausaIron121:camel?HausaIndigo121:HausaLinen121;
            float crown=armored?1.862f:1.76f;
            ChinaShape113(figure,armored?"Tall padded riding cap":"Folded head wrap",wrap,
                Ring113(1.563f,.16f,.152f),Ring113(1.607f,.185f,.163f,-.005f),
                Ring113(crown-.073f,.17f,.139f,-.021f),Ring113(crown,.077f,.076f,-.027f));
            ChinaRibbon113(figure,"Headwrap team binding",team,.06f,
                new Vector3(-.163f,1.662f,.078f),new Vector3(-.093f,1.642f,.153f),
                new Vector3(.040f,1.651f,.171f),new Vector3(.155f,1.673f,.103f));
            if(armored)
            {
                foreach(int side in new[]{-1,1})
                    ChinaRibbon113(figure,"Padded ear and nape cover",HausaLinen121,.072f,
                        new Vector3(side*.163f,1.687f,-.021f),new Vector3(side*.158f,1.509f,-.098f),
                        new Vector3(side*.140f,1.412f,-.133f));
            }
            if(camel)
                ChinaRibbon113(figure,"Indigo face veil",HausaIndigo121,.075f,
                    new Vector3(-.133f,1.527f,.084f),new Vector3(0,1.477f,.169f),new Vector3(.139f,1.512f,.098f));
        }

        static void HausaQuiltedCoat121(Transform figure,Color cloth,Color team,bool guard)
        {
            ChinaShape113(figure,"Quilted cotton armor",cloth*.89f,
                Ring113(.57f,.334f,.232f),Ring113(.75f,.329f,.223f),Ring113(.966f,.287f,.214f),
                Ring113(1.14f,.336f,.238f),Ring113(1.27f,.323f,.207f),Ring113(1.33f,.211f,.145f));
            for(int row=0;row<4;row++)
            {
                float y=.80f+row*.114f;
                ChinaRibbon113(figure,"Quilt line and woven edging",row==1||row==3?team:HausaLinen121,.032f,
                    new Vector3(-.257f,y,.12f),new Vector3(-.148f,y+.018f,.225f),
                    new Vector3(.093f,y+.017f,.241f),new Vector3(.262f,y,.129f));
            }
            if(guard)
            {
                ChinaRibbon113(figure,"Guard cartridge belt",HausaLeather121,.076f,
                    new Vector3(.22f,1.306f,.129f),new Vector3(.128f,1.221f,.218f),
                    new Vector3(-.029f,1.079f,.255f),new Vector3(-.207f,.89f,.172f));
                Section(figure,"Guard's leather ammunition pouch",new Vector3(-.260f,.861f,.174f),
                    new Vector2(.22f,.16f),new Vector2(.20f,.14f),.21f,HausaLeather121);
            }
        }

        static void HausaLimbs121(Transform root,UnitRig rig,int side,Color cloth,Color team)
        {
            float seat=rig.RiderSeatHeight;
            bool mounted=seat>0;
            var shoulder=Pivot(root,side<0?"Left shoulder":"Right shoulder",new Vector3(side*.30f,1.25f+seat,.05f));
            var elbow=Pivot(shoulder,"Elbow",Vector3.down*.36f);
            var hand=Pivot(elbow,"Hand",Vector3.down*.34f);
            var leg=Pivot(root,side<0?"Left leg":"Right leg",new Vector3(side*(mounted?.395f:.17f),.65f+seat,mounted?-.082f:0));
            var knee=Pivot(leg,"Knee",Vector3.down*.34f);
            if(side<0){rig.LeftShoulder=shoulder;rig.LeftElbow=elbow;rig.LeftHand=hand;rig.LeftLeg=leg;rig.LeftKnee=knee;}
            else{rig.RightShoulder=shoulder;rig.RightElbow=elbow;rig.RightHand=hand;rig.RightLeg=leg;rig.RightKnee=knee;}
            ChinaShape113(shoulder,"Draped sleeve",cloth,
                Ring113(-.367f,.078f,.084f),Ring113(-.283f,.112f,.106f),
                Ring113(-.122f,.119f,.117f),Ring113(.044f,.086f,.079f));
            ChinaShape113(elbow,"Rolled forearm",cloth,
                Ring113(-.328f,.069f,.077f),Ring113(-.217f,.086f,.093f),Ring113(-.076f,.092f,.103f),Ring113(.027f,.085f,.090f));
            ChinaShape113(elbow,"Woven cuff",team,Ring113(-.334f,.077f,.084f),Ring113(-.276f,.082f,.092f));
            ChinaShape113(hand,"Closed hand",HausaSkin121,Ring113(-.061f,.064f,.066f,.022f),
                Ring113(-.018f,.079f,.073f,.013f),Ring113(.061f,.057f,.061f));
            ChinaShape113(leg,"Gathered trousers",HausaLinen121,
                Ring113(-.365f,.081f,.085f),Ring113(-.249f,.103f,.101f,.013f),
                Ring113(-.078f,.119f,.116f),Ring113(.041f,.094f,.103f));
            ChinaShape113(knee,"Folded leather boot",HausaLeather121,
                Ring113(-.312f,.077f,.136f,.067f),Ring113(-.247f,.097f,.150f,.061f),
                Ring113(-.142f,.081f,.096f,.017f),Ring113(.042f,.091f,.096f));
            if(mounted)
            {
                leg.localRotation=Quaternion.Euler(-64,0,side*8);
                knee.localRotation=Quaternion.Euler(64,0,0);
            }
        }

        static void HausaQuiver121(Transform figure)
        {
            var quiver=Pivot(figure,"Diagonal leather quiver",new Vector3(.189f,1.12f,-.24f));
            quiver.localRotation=Quaternion.Euler(-12,0,-26);
            ChinaShape113(quiver,"Closed quiver body",HausaLeather121,
                Ring113(-.49f,.069f,.072f),Ring113(-.34f,.106f,.090f),Ring113(.14f,.111f,.095f),Ring113(.233f,.102f,.091f));
            for(int i=0;i<3;i++)
            {
                var p=new Vector3((i-1)*.042f,.15f,-.011f+i*.012f);
                Beam(quiver,"Arrow shaft",p,p+new Vector3(0,.32f+i*.035f,0),.018f,.018f,HausaBronze121);
                Section(quiver,"Pale arrow feathers",p+new Vector3(0,.281f+i*.035f,0),
                    new Vector2(.051f,.031f),new Vector2(.028f,.028f),.103f,HausaLinen121);
            }
        }

        static void HausaHorseQuilt121(Transform root,UnitRig rig,Color team)
        {
            root=Pivot(root,"Mounted horse clothing",Vector3.zero);
            rig.HorseBarding=root;
            var flank=Pivot(root,"Full horse quilt",new Vector3(0,1.05f,0));
            flank.localRotation=Quaternion.Euler(90,0,0);
            ChinaShape113(flank,"Padded cavalry shabrack",team,
                Ring113(-.68f,.29f,.31f,.04f),Ring113(-.49f,.412f,.444f,.103f),
                Ring113(-.05f,.429f,.468f,.104f),Ring113(.37f,.393f,.423f,.08f),Ring113(.58f,.298f,.296f,.056f));
            foreach(int side in new[]{-1,1})
            {
                for(int row=0;row<3;row++)
                {
                    float y=.79f+row*.143f;
                    ChinaRibbon113(root,"Stitched horse armor bands",HausaLinen121,.039f,
                        new Vector3(side*.333f,y,-.55f),new Vector3(side*.414f,y-.027f,-.25f),
                        new Vector3(side*.430f,y-.021f,.16f),new Vector3(side*.368f,y+.06f,.48f));
                }
            }
            ChinaShape113(rig.HorseHead,"Padded horse brow guard",team,
                Ring113(-.052f,.159f,.090f,.199f),Ring113(.087f,.169f,.091f,.168f),
                Ring113(.205f,.13f,.077f,.090f),Ring113(.248f,.071f,.057f,.049f));
            rig.HorseHeadBarding=rig.HorseHead.Find("Padded horse brow guard");
        }

        static void HausaLance121(Transform weapon,Color team,float length)
        {
            Beam(weapon,"Tapered lance shaft",new Vector3(0,-.41f,0),new Vector3(0,length,0),.056f,.061f,HausaLeather121);
            Section(weapon,"Lance socket binding",new Vector3(0,length-.08f,0),
                new Vector2(.092f,.089f),new Vector2(.081f,.080f),.19f,team);
            Section(weapon,"Leaf-shaped lance point",new Vector3(0,length+.105f,0),
                new Vector2(.124f,.072f),new Vector2(.007f,.009f),.29f,HausaIron121);
        }
    }
}
