using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        internal static bool IsOttomanRosterUnit(string id)=>id is "azap" or "deli" or "humbaraci" or World.Bashibozuk;

        private static void OttomanRosterKit(Transform root,string id,Color team,float riderY)
        {
            Color cream=new Color(.79f,.73f,.58f), bronze=new Color(.57f,.42f,.24f);
            Color leather=new Color(.25f,.15f,.09f);
            var shoulder=new Vector3(-.31f,1.38f+riderY,.19f);
            var hip=new Vector3(.28f,.77f+riderY,.23f);
            Beam(root,"Woven shoulder sash",shoulder,hip,.13f,.045f,team);
            if(id=="azap")
            {
                Section(root,"Azap quilted cap",new Vector3(0,1.81f,0),new Vector2(.48f,.46f),new Vector2(.31f,.34f),.29f,cream);
                Tube(root,"Azap cap binding",new Vector3(0,1.71f,0),.49f,.075f,.03f,leather);
                Beam(root,"Leather arrow case",new Vector3(.28f,.81f,-.28f),new Vector3(.39f,1.52f,-.31f),.17f,.16f,leather);
                for(int i=0;i<3;i++)
                    Beam(root,"Quiver arrow",new Vector3(.33f+i*.045f,1.36f,-.31f),new Vector3(.37f+i*.045f,1.64f,-.31f),.022f,.022f,cream);
            }
            else if(id=="deli")
            {
                Section(root,"Deli tall fur cap",new Vector3(0,1.93f+riderY,0),new Vector2(.53f,.47f),new Vector2(.38f,.37f),.48f,leather);
                Tube(root,"Deli cap band",new Vector3(0,1.75f+riderY,0),.54f,.10f,.035f,team);
                var plume=new[]{new Vector3(0,2.06f+riderY,-.12f),new Vector3(-.25f,2.45f+riderY,-.32f),
                    new Vector3(.04f,2.31f+riderY,-.37f),new Vector3(.14f,2.54f+riderY,-.53f),
                    new Vector3(.21f,2.26f+riderY,-.42f),new Vector3(.13f,2.09f+riderY,-.17f)};
                MeshPart(root,"Deli swept feather crest",plume,new[]{0,1,2,0,2,5,2,3,4,2,4,5,2,1,0,5,2,0,4,3,2,5,4,2},cream);
                Section(root,"Deli saddle cloth",new Vector3(0,.93f,-.36f),new Vector2(.97f,1.19f),new Vector2(.85f,1.08f),.13f,team);
            }
            else if(id=="humbaraci")
            {
                Section(root,"Humbaracı felt cap",new Vector3(0,1.87f,0),new Vector2(.55f,.49f),new Vector2(.31f,.32f),.37f,team);
                Tube(root,"Humbaracı turban folds",new Vector3(0,1.73f,0),.58f,.16f,.085f,cream);
                Section(root,"Leather grenade satchel",new Vector3(.38f,.81f,-.12f),new Vector2(.28f,.35f),new Vector2(.26f,.33f),.28f,leather);
                for(int i=0;i<3;i++)
                    Part(root,"Bronze grenade in carrier",PrimitiveType.Sphere,new Vector3(-.23f+i*.19f,.8f,.25f),new Vector3(.15f,.16f,.14f),bronze);
            }
            else
            {
                Section(root,"Levy felt cap",new Vector3(0,1.79f,0),new Vector2(.49f,.46f),new Vector2(.30f,.31f),.19f,leather);
                Tube(root,"Levy linen head wrap",new Vector3(0,1.73f,0),.51f,.11f,.06f,cream);
            }
        }

        private static void EquipHumbaraciMortar(UnitRig rig)
        {
            Color wood=new Color(.32f,.19f,.09f),bronze=new Color(.61f,.42f,.23f),iron=new Color(.19f,.21f,.20f);
            var mortar=Pivot(rig.WeaponPivot,"Humbaracı hand mortar",Vector3.zero);
            var stock=Section(mortar,"Hand mortar walnut stock",new Vector3(0,-.025f,-.09f),
                new Vector2(.19f,.17f),new Vector2(.12f,.15f),.83f,wood);
            stock.localRotation=Quaternion.Euler(90,0,0);
            var chamber=Section(mortar,"Bronze chamber",new Vector3(0,.108f,.23f),
                new Vector2(.19f,.19f),new Vector2(.31f,.31f),.36f,bronze);
            chamber.localRotation=Quaternion.Euler(90,0,0);
            var muzzle=Tube(mortar,"Hollow hand mortar muzzle",new Vector3(0,.108f,.47f),.31f,.24f,.048f,bronze);
            muzzle.localRotation=Quaternion.Euler(90,0,0);
            var bore=Section(mortar,"Recessed iron bore",new Vector3(0,.108f,.37f),new Vector2(.22f,.22f),new Vector2(.22f,.22f),.022f,iron);
            bore.localRotation=Quaternion.Euler(90,0,0);
            Part(mortar,"Hand mortar lockplate",PrimitiveType.Cube,new Vector3(.087f,.048f,-.04f),new Vector3(.029f,.09f,.22f),iron);
            rig.GrenadeLauncher=mortar;
            mortar.gameObject.SetActive(false);
        }

        private static void EquipAzapHalberd(UnitRig rig,Color wood,Color iron)
        {
            var halberd=Pivot(rig.WeaponPivot,"Azap halberd",Vector3.zero);
            Beam(halberd,"Ash shaft",new Vector3(0,-.34f,0),new Vector3(0,1.97f,0),.062f,.062f,wood);
            Section(halberd,"Steel spear point",new Vector3(0,2.06f,0),new Vector2(.12f,.08f),new Vector2(.01f,.01f),.32f,iron);
            var blade=new[]{new Vector3(0,1.67f,0),new Vector3(.24f,1.59f,0),new Vector3(.43f,1.8f,0),
                new Vector3(.35f,2.02f,0),new Vector3(0,1.92f,0),new Vector3(.17f,1.81f,.051f),new Vector3(.17f,1.81f,-.051f)};
            MeshPart(halberd,"Curved steel halberd blade",blade,new[]{0,1,5,1,2,5,2,3,5,3,4,5,4,0,5,1,0,6,2,1,6,3,2,6,4,3,6,0,4,6},
                new Color(.62f,.65f,.64f));
            rig.MeleeWeapon=halberd;
            halberd.gameObject.SetActive(false);
        }
    }
}
