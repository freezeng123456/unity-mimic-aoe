using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static void TillerCrossbow(UnitRig rig,bool portuguese)
        {
            var walnut = portuguese ? new Color(.36f,.23f,.13f) : new Color(.31f,.18f,.10f);
            var steel = new Color(.37f,.40f,.42f);
            var wire = new Color(.78f,.67f,.43f);
            var weapon = rig.Weapon = Pivot(rig.WeaponPivot,portuguese?"Portuguese tiller crossbow":"Spanish tiller crossbow",Vector3.zero);
            var stock = Pivot(weapon,"Stock axis",Vector3.zero);
            stock.localRotation = Quaternion.Euler(90,0,0);
            ChinaShape113(stock,"Carved walnut tiller",walnut,
                Ring113(-.37f,.047f,.08f,.045f),Ring113(-.29f,.064f,.098f,.04f),
                Ring113(-.08f,.056f,.062f,.01f),Ring113(.12f,.058f,.063f),
                Ring113(.42f,.061f,.057f),Ring113(.59f,.046f,.050f));

            var bowCenter = new Vector3(0,.064f,.51f);
            for(int side=-1;side<=1;side+=2)
            {
                var limb = Pivot(weapon,side<0?"Left limb axis":"Right limb axis",bowCenter);
                limb.localRotation = Quaternion.Euler(0,0,-side*90);
                ChinaShape113(limb,"Tapered steel prod",steel,
                    Ring113(0,.053f,.041f),Ring113(.14f,.048f,.036f,-.012f),
                    Ring113(.32f,.034f,.027f,-.075f),Ring113(.51f,.025f,.019f,-.128f),
                    Ring113(.58f,.016f,.016f,-.146f));
            }

            Beam(weapon,"Bolt rail",new Vector3(0,.074f,-.13f),new Vector3(0,.074f,.60f),.040f,.019f,steel);
            Beam(weapon,"Stirrup left",new Vector3(-.045f,.016f,.55f),new Vector3(-.091f,.016f,.73f),.024f,.024f,steel);
            Beam(weapon,"Stirrup right",new Vector3(.045f,.016f,.55f),new Vector3(.091f,.016f,.73f),.024f,.024f,steel);
            Beam(weapon,"Stirrup toe",new Vector3(-.091f,.016f,.73f),new Vector3(.091f,.016f,.73f),.026f,.026f,steel);
            rig.CrossbowGuide = Pivot(weapon,"Crossbow bolt release",new Vector3(0,.09f,.62f));
            rig.BowUpperTip = new Vector3(-.58f,.064f,.364f);
            rig.BowLowerTip = new Vector3(.58f,.064f,.364f);
            var nock = new Vector3(0,.084f,-.10f);
            rig.BowStringUpper = Beam(weapon,"Left crossbow string",rig.BowUpperTip,nock,.014f,.014f,wire);
            rig.BowStringLower = Beam(weapon,"Right crossbow string",rig.BowLowerTip,nock,.014f,.014f,wire);

            var sidearm = rig.MeleeWeapon = Pivot(rig.WeaponPivot,"Short sword",Vector3.zero);
            Beam(sidearm,"Wrapped handle",new Vector3(0,0,-.13f),new Vector3(0,0,.055f),.055f,.055f,walnut);
            Beam(sidearm,"Steel guard",new Vector3(-.15f,0,.055f),new Vector3(.15f,0,.055f),.035f,.033f,steel);
            var blade = Pivot(sidearm,"Blade axis",Vector3.zero);
            blade.localRotation = Quaternion.Euler(90,0,0);
            ChinaShape113(blade,"Tapered sword blade",steel,
                Ring113(.055f,.046f,.018f),Ring113(.32f,.04f,.016f),
                Ring113(.56f,.025f,.012f),Ring113(.65f,.004f,.004f));
            sidearm.gameObject.SetActive(false);
        }
    }
}
