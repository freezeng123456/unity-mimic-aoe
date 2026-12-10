using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static void CaroleanHat106(Transform root,Color team)
        {
            Color felt=new Color(.11f,.104f,.095f),lace=new Color(.81f,.72f,.48f);
            var brim=new[]{
                new Vector3(0,1.77f,.32f),new Vector3(-.34f,1.75f,-.13f),new Vector3(-.15f,1.69f,-.26f),
                new Vector3(.15f,1.69f,-.26f),new Vector3(.34f,1.75f,-.13f),new Vector3(0,1.72f,0)
            };
            MeshPart(root,"Carolean cocked felt hat",brim,new[]{0,1,5,1,2,5,2,3,5,3,4,5,4,0,5,5,1,0,5,2,1,5,3,2,5,4,3,5,0,4},felt);
            Section(root,"Carolean hat crown",new Vector3(0,1.78f,-.026f),new Vector2(.39f,.36f),new Vector2(.31f,.29f),.22f,felt);
            for(int i=0;i<5;i++)Beam(root,"Carolean hat lace",brim[i],brim[(i+1)%5],.023f,.026f,lace);
            Part(root,"Carolean team cockade",PrimitiveType.Sphere,new Vector3(.245f,1.785f,.044f),new Vector3(.11f,.096f,.055f),team);
        }

        private static void CaroleanKit106(Transform root,UnitRig rig,Color team,Transform skinnedTorso=null)
        {
            var torso=skinnedTorso??root;
            Color buff=new Color(.79f,.62f,.29f),leather=new Color(.23f,.15f,.092f),steel=new Color(.64f,.68f,.65f);
            if(skinnedTorso==null)
            {
                foreach(var wrist in new[]{rig.LeftElbow,rig.RightElbow})
                    Section(wrist,"Carolean buff cuff",new Vector3(0,-.273f,0),new Vector2(.183f,.192f),new Vector2(.165f,.178f),.116f,buff);
                foreach(float side in new[]{-1f,1f})
                    Part(root,"Carolean yellow turnback",PrimitiveType.Cube,new Vector3(side*.17f,.76f,.179f),new Vector3(.13f,.34f,.042f),buff)
                        .transform.localRotation=Quaternion.Euler(0,side*21,side*-9);
            }
            float depth=skinnedTorso!=null?.158f:.215f;
            Beam(torso,"Carolean cartridge crossbelt",new Vector3(-.24f,1.34f,depth),new Vector3(.235f,.85f,depth+.001f),.072f,.044f,buff);
            Part(torso,"Carolean cartridge box",PrimitiveType.Cube,new Vector3(.27f,.85f,.082f),new Vector3(.20f,.20f,.23f),leather);
            Part(torso,"Carolean team shoulder flash",PrimitiveType.Cube,new Vector3(.245f,1.30f,depth-.016f),new Vector3(.12f,.11f,.06f),team);
            var bayonet=Section(rig.Weapon,"Carolean socket bayonet",new Vector3(.048f,.069f,1.12f),new Vector2(.055f,.046f),new Vector2(.008f,.008f),.34f,steel);
            bayonet.localRotation=Quaternion.Euler(90,0,0);

            rig.MeleeWeapon=Pivot(rig.WeaponPivot,"Carolean infantry sword",Vector3.zero);
            Part(rig.MeleeWeapon,"Leather sword grip",PrimitiveType.Cube,new Vector3(0,-.06f,0),new Vector3(.079f,.19f,.073f),leather);
            Part(rig.MeleeWeapon,"Brass sword guard",PrimitiveType.Cube,new Vector3(0,.045f,0),new Vector3(.27f,.055f,.09f),buff);
            Section(rig.MeleeWeapon,"Straight Swedish sword blade",new Vector3(0,.47f,0),new Vector2(.13f,.050f),new Vector2(.090f,.035f),.80f,steel);
            Section(rig.MeleeWeapon,"Swedish sword point",new Vector3(0,.94f,0),new Vector2(.090f,.035f),new Vector2(.003f,.003f),.14f,steel);
            rig.MeleeWeapon.gameObject.SetActive(false);
        }

        private static void LeatherCannon106(Transform root,UnitRig rig,Color team,bool bronze)
        {
            Color oak=new Color(.42f,.28f,.15f),leather=new Color(.28f,.177f,.102f);
            Color iron=new Color(.25f,.28f,.26f),copper=new Color(.63f,.44f,.25f),rope=new Color(.68f,.55f,.34f);
            rig.Carriage=Part(root,"Leather Cannon light oak carriage",PrimitiveType.Cube,new Vector3(0,.40f,-.22f),new Vector3(.78f,.19f,1.26f),oak).transform;
            foreach(float side in new[]{-1f,1f})
            {
                var wheel=Pivot(root,"Leather Cannon spoked wheel",new Vector3(side*.47f,.39f,.01f));
                wheel.localRotation=Quaternion.Euler(0,0,90);
                Tube(wheel,"Light gun wheel tire",Vector3.zero,.78f,.105f,.044f,iron);
                for(int spoke=0;spoke<4;spoke++)
                    Part(wheel,"Light gun oak spoke",PrimitiveType.Cube,Vector3.zero,new Vector3(.70f,.067f,.065f),oak).transform.localRotation=Quaternion.Euler(0,spoke*45,0);
                Section(wheel,"Light gun axle hub",Vector3.zero,new Vector2(.17f,.17f),new Vector2(.16f,.16f),.13f,iron);
                if(side<0)rig.LeftWheel=wheel;else rig.RightWheel=wheel;
                Beam(root,"Leather Cannon tapered trail",new Vector3(side*.285f,.58f,.19f),new Vector3(side*.165f,.18f,-1.02f),.126f,.15f,oak);
                Part(root,"Leather Cannon team cheek",PrimitiveType.Cube,new Vector3(side*.355f,.46f,-.20f),new Vector3(.051f,.17f,.47f),team);
            }
            string barrelName=bronze?"Bronze field gun tube":"Leather Cannon leather-wrapped tube";
            rig.Barrel=Tube(root,barrelName,new Vector3(0,.665f,.18f),.39f,1.35f,.065f,bronze?copper:leather);
            rig.Barrel.localRotation=Quaternion.Euler(80,0,0);
            rig.ArtilleryTravelTilt=10;rig.ArtilleryRecoil=.22f;
            if(bronze)
                Tube(rig.Barrel,"Bronze reinforce ring",new Vector3(0,-.25f,0),.43f,.10f,.070f,copper);
            else
                for(int i=0;i<7;i++)Tube(rig.Barrel,"Leather Cannon rope binding",new Vector3(0,-.51f+i*.16f,0),.417f,.049f,.069f,rope);
            Tube(rig.Barrel,"Leather Cannon copper muzzle",new Vector3(0,.650f,0),.405f,.132f,.073f,copper);
            Section(rig.Barrel,"Leather Cannon copper breech",new Vector3(0,-.655f,0),new Vector2(.38f,.38f),new Vector2(.34f,.34f),.105f,copper);
        }
    }
}
