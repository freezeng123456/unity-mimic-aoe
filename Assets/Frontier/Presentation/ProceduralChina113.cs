using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static readonly Color ChinaSilk113=new Color(.67f,.18f,.12f);
        private static readonly Color ChinaBrass113=new Color(.82f,.63f,.26f);
        private static readonly Color ChinaSteel113=new Color(.33f,.36f,.38f);

        private static bool ChineseFighter113(string id)=>id=="chu_ko_nu"||id=="qiang_pikeman"||id=="steppe_rider"||
            id=="keshik"||id=="changdao_swordsman"||id=="arquebusier"||id=="iron_flail"||id=="meteor_hammer";

        private static bool ChineseArtillery113(string id)=>id=="flying_crow"||id=="hand_mortar"||id=="flamethrower";

        private static Color ChineseCoat113(string id,bool worker)
        {
            if(worker)return new Color(.48f,.55f,.49f);
            return id switch
            {
                "chu_ko_nu"=>new Color(.24f,.36f,.44f),
                "qiang_pikeman"=>new Color(.52f,.30f,.19f),
                "steppe_rider"=>new Color(.50f,.40f,.24f),
                "keshik"=>new Color(.26f,.39f,.29f),
                "changdao_swordsman"=>new Color(.50f,.22f,.17f),
                "arquebusier"=>new Color(.26f,.28f,.36f),
                "iron_flail"=>new Color(.25f,.29f,.32f),
                "meteor_hammer"=>new Color(.49f,.29f,.19f),
                _=>new Color(.50f,.36f,.22f)
            };
        }

        private static void ChineseHeadwear113(Transform root,string id,float riderY,Color team)
        {
            var head=new Vector3(0,1.71f+riderY,0);
            if(id=="villager")
            {
                var reed=new Color(.65f,.54f,.34f);
                Section(root,"Woven field hat",head+Vector3.up*.06f,new Vector2(.57f,.54f),new Vector2(.13f,.14f),.24f,reed);
                Part(root,"Field hat band",PrimitiveType.Cylinder,head+Vector3.up*.165f,new Vector3(.25f,.033f,.25f),team);
                return;
            }
            if(id=="steppe_rider"||id=="keshik")
            {
                var felt=new Color(.53f,.39f,.24f);
                Section(root,"Steppe felt cap",head+Vector3.up*.07f,new Vector2(.43f,.43f),new Vector2(.25f,.25f),.22f,felt);
                Part(root,"Rolled fur cap brim",PrimitiveType.Cylinder,head,new Vector3(.48f,.045f,.47f),ChinaSteel113);
                Part(root,"Mounted cap plume",PrimitiveType.Sphere,head+Vector3.up*.205f,new Vector3(.11f,.14f,.12f),team);
                return;
            }
            bool armored=id=="changdao_swordsman"||id=="iron_flail"||id=="meteor_hammer";
            var cap=armored?ChinaSteel113:ChineseCoat113(id,false);
            Section(root,armored?"Lamellar helmet dome":"Cupped soldier cap",head+Vector3.up*.068f,
                new Vector2(.45f,.44f),new Vector2(.20f,.20f),.235f,cap);
            Part(root,"Circular hat rim",PrimitiveType.Cylinder,head,new Vector3(.56f,.039f,.54f),armored?ChinaBrass113:cap);
            if(armored)
                foreach(float x in new[]{-.19f,.19f})
                    Part(root,"Helmet cheek plate",PrimitiveType.Cube,head+new Vector3(x,-.12f,-.04f),
                        new Vector3(.075f,.26f,.16f),cap).transform.localRotation=Quaternion.Euler(0,0,x<0?12:-12);
            Part(root,"Silk helmet knot",PrimitiveType.Sphere,head+Vector3.up*.215f,new Vector3(.15f,.16f,.15f),ChinaSilk113);
        }

        private static void ChineseKit113(Transform root,UnitRig rig,string id,float y,Color team)
        {
            if(id=="villager"||id=="explorer")return;
            bool heavy=id=="changdao_swordsman"||id=="iron_flail"||id=="meteor_hammer";
            var armor=heavy?ChinaSteel113:ChineseCoat113(id,false);
            for(int row=0;row<(heavy?4:2);row++)
            for(int col=-1;col<=1;col++)
            {
                float x=col*.14f;
                Part(root,"Stitched lamella",PrimitiveType.Cube,new Vector3(x,1.21f+y-row*.102f,.232f-Mathf.Abs(x)*.16f),
                    new Vector3(.145f,.114f,.055f),armor);
                Part(root,"Lamella tie",PrimitiveType.Cube,new Vector3(x,1.23f+y-row*.102f,.267f-Mathf.Abs(x)*.16f),
                    new Vector3(.052f,.018f,.022f),ChinaBrass113);
            }
            foreach(float side in new[]{-.30f,.30f})
            {
                var shoulder=side<0?rig.LeftShoulder:rig.RightShoulder;
                Section(shoulder,"Padded shoulder cap",new Vector3(0,-.085f,.008f),new Vector2(.30f,.27f),new Vector2(.19f,.23f),.19f,armor);
            }
            Part(root,"Team sash badge",PrimitiveType.Cube,new Vector3(.18f,.91f+y,.24f),new Vector3(.16f,.18f,.032f),team);
            if(id=="keshik"||id=="chu_ko_nu")
                Tube(root,id=="keshik"?"Slung arrow quiver":"Bolt case",new Vector3(-.24f,1.12f+y,-.25f),.16f,.62f,.04f,ChinaBrass113)
                    .localRotation=Quaternion.Euler(5,0,-19);
            if(id=="arquebusier")
                for(int charge=0;charge<3;charge++)
                    Part(root,"Powder charge",PrimitiveType.Cylinder,new Vector3(.23f,.90f+charge*.096f,.12f),new Vector3(.09f,.041f,.09f),ChinaBrass113);
        }

        private static void ChineseCrossbow113(UnitRig rig,Color wood,Color iron)
        {
            Crossbow109(rig,wood,iron);
            rig.Weapon.name="Chu Ko Nu repeating crossbow";
            Part(rig.Weapon,"Bolt magazine",PrimitiveType.Cube,new Vector3(0,.155f,.19f),new Vector3(.20f,.14f,.52f),wood);
            Beam(rig.Weapon,"Cock and feed lever",new Vector3(0,.16f,-.12f),new Vector3(0,.30f,.18f),.065f,.06f,iron);
            Beam(rig.Weapon,"Lever wood grip",new Vector3(-.095f,.30f,.18f),new Vector3(.095f,.30f,.18f),.068f,.068f,wood);
        }

        private static bool ChineseMelee113(string id,UnitRig rig,Color wood,Color iron)
        {
            if(id=="changdao_swordsman"||id=="steppe_rider")
            {
                bool changdao=id=="changdao_swordsman";
                rig.Weapon=Pivot(rig.WeaponPivot,changdao?"Two-handed Changdao":"Steppe cavalry saber",Vector3.zero);
                JapaneseBlade107(rig.Weapon,changdao?1.65f:1.03f);
                rig.TwoHandedBlade=changdao;
                Part(rig.Weapon,"Wrapped grip",PrimitiveType.Cylinder,new Vector3(0,-.14f,0),new Vector3(.075f,.16f,.075f),ChinaSilk113);
                return true;
            }
            if(id!="iron_flail"&&id!="meteor_hammer")return false;
            bool hammer=id=="meteor_hammer";
            rig.Weapon=Pivot(rig.WeaponPivot,hammer?"Meteor hammer":"Iron flail",Vector3.zero);
            if(!hammer)Beam(rig.Weapon,"Reinforced haft",new Vector3(0,-.26f,0),new Vector3(0,.75f,0),.10f,.10f,wood);
            var start=new Vector3(0,hammer?.15f:.75f,0);
            for(int link=0;link<5;link++)
            {
                var center=start+new Vector3(link*.035f,link*.113f,link*.026f);
                Tube(rig.Weapon,"Forged chain link",center,.105f,.037f,.024f,iron)
                    .localRotation=Quaternion.Euler(0,0,link%2==0?65:22);
            }
            var end=start+new Vector3(.18f,.55f,.15f);
            if(hammer)Part(rig.Weapon,"Bronze meteor weight",PrimitiveType.Sphere,end,new Vector3(.30f,.30f,.30f),ChinaBrass113);
            else
            {
                Section(rig.Weapon,"Forged flail head",end,new Vector2(.29f,.29f),new Vector2(.24f,.24f),.27f,iron);
                foreach(float side in new[]{-.16f,.16f})
                    Part(rig.Weapon,"Flail rib",PrimitiveType.Cube,end+Vector3.right*side,new Vector3(.11f,.21f,.12f),iron);
            }
            return true;
        }

        private static void ChinaArtillery113(Transform root,UnitRig rig,string id,Color team)
        {
            bool crow=id=="flying_crow",mortar=id=="hand_mortar";
            Color wood=new Color(.37f,.24f,.13f);
            float scale=mortar?.72f:crow?1.17f:.94f;
            rig.Carriage=Part(root,"Lacquered artillery bed",PrimitiveType.Cube,new Vector3(0,.47f*scale,-.23f*scale),
                new Vector3(1.13f,.27f,1.66f)*scale,ChinaSilk113).transform;
            rig.Barrel=Pivot(root,crow?"Flying Crow launcher":mortar?"Hand mortar tube":"Flamethrower nozzle",
                new Vector3(0,.79f*scale,.18f*scale));
            rig.Barrel.localRotation=Quaternion.Euler(crow?69:mortar?31:81,0,0);
            rig.ArtilleryTravelTilt=crow?11:0;rig.ArtilleryRecoil=mortar?.16f:.21f;
            if(crow)
            {
                Part(rig.Barrel,"Gilt rocket guide",PrimitiveType.Cube,Vector3.up*.07f,new Vector3(.24f,1.95f,.20f),ChinaBrass113);
                foreach(float side in new[]{-.41f,.41f})
                {
                    Beam(rig.Barrel,"Crow wing brace",new Vector3(0,-.45f,0),new Vector3(side,.45f,0),.22f,.095f,ChinaSilk113);
                    Tube(rig.Barrel,"Fire arrow casing",new Vector3(side*.7f,.37f,0),.24f,1.24f,.051f,ChinaSteel113);
                }
                Section(rig.Barrel,"Gilt bird beak",new Vector3(0,1.07f,0),new Vector2(.41f,.28f),new Vector2(.065f,.09f),.31f,ChinaBrass113);
            }
            else
            {
                Tube(rig.Barrel,"Cast bronze bore",Vector3.zero,mortar?.50f:.35f,mortar?.67f:1.39f,.077f,ChinaBrass113);
                Tube(rig.Barrel,"Iron muzzle collar",Vector3.up*(mortar?.31f:.67f),mortar?.58f:.47f,.13f,.082f,ChinaSteel113);
                if(!mortar)
                    foreach(float x in new[]{-.31f,.31f})
                        Tube(root,"Pressure cylinder",new Vector3(x,.72f,-.55f),.36f,.86f,.09f,ChinaBrass113)
                            .localRotation=Quaternion.Euler(90,0,0);
            }
            foreach(int side in new[]{-1,1})
            {
                var wheel=Pivot(root,"Cart wheel",new Vector3(side*.61f,.43f,-.17f)*scale);
                wheel.localRotation=Quaternion.Euler(0,0,90);
                Tube(wheel,"Iron tyre",Vector3.zero,.85f*scale,.14f,.063f,ChinaSteel113);
                for(int i=0;i<4;i++)
                    Part(wheel,"Carriage spoke",PrimitiveType.Cube,Vector3.zero,new Vector3(.77f*scale,.085f,.045f),wood)
                        .transform.localRotation=Quaternion.Euler(0,45*i,0);
                if(side<0)rig.LeftWheel=wheel;else rig.RightWheel=wheel;
            }
            Part(root,"Team artillery panel",PrimitiveType.Cube,new Vector3(0,.66f,-1.02f)*scale,
                new Vector3(.58f,.19f,.065f)*scale,team);
        }
    }
}
