using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static bool MeijiUniform111(string id)=>id=="meiji_musketeer"||id=="meiji_rifleman"||id=="meiji_grenadier"||
            id=="meiji_uhlan"||id=="meiji_dragoon";

        private static readonly Color MeijiInk=new Color(.13f,.17f,.23f);
        private static readonly Color MeijiRed=new Color(.67f,.18f,.14f);
        private static readonly Color MeijiBuff=new Color(.84f,.76f,.58f);
        private static readonly Color MeijiIron=new Color(.31f,.36f,.37f);

        private static Color MeijiCoat111(string id)=>id switch
        {
            "meiji_rifleman"=>new Color(.23f,.38f,.34f),
            "meiji_grenadier"=>new Color(.26f,.20f,.30f),
            "meiji_uhlan"=>new Color(.26f,.29f,.47f),
            "meiji_dragoon"=>new Color(.33f,.31f,.25f),
            _=>MeijiInk
        };

        private static void MeijiHeadwear111(Transform root,string id,float rider,Color team)
        {
            var head=new Vector3(0,1.73f+rider,.043f);
            bool tall=id=="meiji_musketeer"||id=="meiji_grenadier";
            if(id=="meiji_uhlan")
            {
                Section(root,"Lancer czapka",head+Vector3.up*.12f,new Vector2(.37f,.35f),new Vector2(.24f,.24f),.27f,MeijiInk);
                Part(root,"Square lancer cap",PrimitiveType.Cube,head+Vector3.up*.30f,new Vector3(.45f,.09f,.45f),team)
                    .transform.localRotation=Quaternion.Euler(0,45,0);
            }
            else
            {
                float height=tall?.28f:.16f;
                Section(root,"Army cap crown",head+Vector3.up*(height*.55f),
                    new Vector2(.37f,.38f),new Vector2(.36f,.35f),height,MeijiInk);
                Section(root,"Cap facing",head+Vector3.up*(height*.74f),
                    new Vector2(.377f,.39f),new Vector2(.373f,.383f),.055f,tall?MeijiRed:team);
                if(id=="meiji_grenadier")
                    Part(root,"Grenadier pompon",PrimitiveType.Sphere,head+Vector3.up*.39f,new Vector3(.16f,.19f,.16f),MeijiRed);
            }
            Section(root,"Leather cap visor",head+new Vector3(0,-.013f,.16f),
                new Vector2(.34f,.26f),new Vector2(.34f,.28f),.048f,MeijiInk);
            Part(root,"Brass army badge",PrimitiveType.Cube,head+new Vector3(0,.095f,.19f),
                new Vector3(.074f,.088f,.028f),JapanBrass107);
        }

        private static void MeijiKit111(Transform root,string id,float rider,Color team)
        {
            var waist=new Vector3(0,.91f+rider,.244f);
            Beam(root,"Diagonal cartridge belt",waist+new Vector3(-.24f,.39f,-.02f),
                waist+new Vector3(.25f,0,0),.077f,.038f,MeijiBuff);
            if(id=="meiji_grenadier")
            {
                Beam(root,"Second grenade satchel strap",waist+new Vector3(.24f,.39f,-.02f),
                    waist+new Vector3(-.23f,0,0),.079f,.038f,MeijiBuff);
                Part(root,"Grenade satchel",PrimitiveType.Cube,waist+new Vector3(-.27f,-.16f,-.29f),
                    new Vector3(.29f,.34f,.17f),MeijiRed);
            }
            for(int i=0;i<3;i++)
                Part(root,"Brass tunic button",PrimitiveType.Sphere,waist+new Vector3(.067f,.08f+i*.1f,.025f),
                    new Vector3(.06f,.06f,.03f),JapanBrass107);
            if(id=="meiji_uhlan"||id=="meiji_dragoon")
                Part(root,"Mounted blanket",PrimitiveType.Cube,new Vector3(0,.98f,-.46f),new Vector3(.68f,.15f,.52f),team);
        }

        private static void MeijiGrenade111(UnitRig rig)
        {
            rig.Weapon=Pivot(rig.WeaponPivot,"Meiji hand grenade",Vector3.zero);
            Part(rig.Weapon,"Cast iron grenade",PrimitiveType.Sphere,new Vector3(0,.05f,.11f),
                new Vector3(.24f,.24f,.24f),MeijiIron);
            Beam(rig.Weapon,"Grenade fuse",new Vector3(0,.15f,.11f),new Vector3(.085f,.24f,.12f),.04f,.04f,MeijiBuff);
            rig.GrenadeThrow=true;
            rig.MeleeWeapon=Pivot(rig.WeaponPivot,"Grenadier bayonet knife",Vector3.zero);
            JapaneseBlade107(rig.MeleeWeapon,.41f);
            rig.MeleeWeapon.gameObject.SetActive(false);
        }

        private static void MeijiGatling111(Transform root,UnitRig rig,Color team)
        {
            var oak=new Color(.33f,.24f,.17f);
            rig.Carriage=Section(root,"Gatling field carriage",new Vector3(0,.54f,-.18f),
                new Vector2(.88f,1.13f),new Vector2(.81f,1.08f),.27f,oak);
            rig.Barrel=Pivot(root,"Gatling recoil cradle",new Vector3(0,.91f,.08f));
            rig.Barrel.localRotation=Quaternion.Euler(84,0,0);
            rig.ArtilleryRecoil=.09f;rig.ArtilleryTravelTilt=7;
            for(int i=0;i<6;i++)
            {
                float angle=i*Mathf.PI/3;
                Tube(rig.Barrel,"Rotary steel barrel",new Vector3(Mathf.Cos(angle)*.13f,.29f,Mathf.Sin(angle)*.13f),
                    .071f,1.15f,.011f,MeijiIron);
            }
            Tube(rig.Barrel,"Bronze barrel retaining ring",new Vector3(0,.71f,0),.41f,.094f,.045f,JapanBrass107);
            Section(rig.Barrel,"Breech block",new Vector3(0,-.32f,0),
                new Vector2(.43f,.41f),new Vector2(.43f,.41f),.36f,JapanBrass107);
            Part(root,"Top-feed ammunition magazine",PrimitiveType.Cube,new Vector3(0,1.19f,-.24f),
                new Vector3(.22f,.34f,.26f),MeijiIron);
            Beam(root,"Rear carriage trail",new Vector3(0,.54f,-.51f),new Vector3(0,.18f,-1.36f),.17f,.19f,oak);
            Part(root,"Field-gun team pennant",PrimitiveType.Cube,new Vector3(0,.67f,-.71f),
                new Vector3(.52f,.20f,.06f),team);
            foreach(int side in new[]{-1,1})
            {
                var wheel=Pivot(root,"Gatling field wheel",new Vector3(side*.56f,.46f,-.2f));
                wheel.localRotation=Quaternion.Euler(0,0,90);
                Tube(wheel,"Field wheel iron tire",Vector3.zero,.94f,.12f,.055f,MeijiIron);
                for(int i=0;i<4;i++)
                    Part(wheel,"Wheel spoke",PrimitiveType.Cube,Vector3.zero,new Vector3(.81f,.08f,.058f),oak)
                        .transform.localRotation=Quaternion.Euler(0,i*45,0);
                if(side<0)rig.LeftWheel=wheel;else rig.RightWheel=wheel;
            }
        }
    }
}
