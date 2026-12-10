using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        internal static float AuthoredMuzzleHeight(string id,float fallback)=>id switch
        {
            "yabusame"=>2.2f, "flaming_arrow"=>1.08f, "morutaru"=>1.18f, "japanese_castle"=>2.2f,
            "fune"=>.64f, World.Fluyt=>.49f, World.Galleon or World.PortugueseGalleon=>.66f, World.Galleass=>.72f, "atakebune"=>1.04f, "tekkousen"=>1.28f,
            "meiji_dragoon"=>2.08f, "meiji_grenadier"=>1.67f, "meiji_gatling"=>1.02f,
            "chu_ko_nu"=>1.26f, "keshik"=>2.20f, "hand_mortar"=>.86f, "flamethrower"=>.88f, "flying_crow"=>1.26f,
            "gascenya" or "ethiopian_somali_javelin" or "ally_somali_javelineer"=>1.55f,
            "ally_berber_camel"=>2.50f, "oromo_warrior"=>2.08f, "sebastopol_mortar"=>1.55f,
            "chinese_castle"=>1.74f, _=>fallback
        };

        private static void JapaneseArtillery110(Transform root,UnitRig rig,bool mortar,Color team)
        {
            Color oak=new Color(.36f,.23f,.14f), band=new Color(.29f,.31f,.31f), lacquer=new Color(.54f,.20f,.13f);
            rig.Carriage=Section(root,mortar?"Morutaru timber sled":"Flaming arrow limber",
                new Vector3(0,mortar?.26f:.51f,-.19f),new Vector2(1.14f,1.64f),new Vector2(.98f,1.48f),.29f,oak);
            float inclination=mortar?34:78;
            rig.Barrel=Pivot(root,mortar?"Morutaru recoil cradle":"Flaming arrow recoil cradle",
                new Vector3(0,mortar?.83f:.97f,.21f));
            rig.Barrel.localRotation=Quaternion.Euler(inclination,0,0);
            rig.ArtilleryRecoil=mortar?.19f:.23f;
            rig.ArtilleryTravelTilt=mortar?0:15;
            if(mortar)
            {
                Tube(rig.Barrel,"Short bronze bombard bore",Vector3.zero,.74f,.95f,.085f,new Color(.64f,.45f,.24f));
                Tube(rig.Barrel,"Raised muzzle collar",Vector3.up*.45f,.83f,.17f,.115f,band);
                Section(root,"Mortar bed wedge",new Vector3(0,.51f,-.19f),new Vector2(.77f,.85f),new Vector2(.58f,.52f),.27f,JapanLacquer107);
            }
            else
            {
                Tube(rig.Barrel,"Long incendiary launch tube",Vector3.up*.19f,.34f,2.05f,.046f,JapanLacquer107);
                foreach(float y in new[]{-.57f,.04f,.63f,1.15f})
                    Tube(rig.Barrel,"Bound launcher ring",Vector3.up*y,.44f,.11f,.062f,JapanBrass107);
                foreach(int side in new[]{-1,1})
                    Beam(root,"Lacquered recoil trail",new Vector3(side*.39f,.56f,-.52f),
                        new Vector3(side*.55f,.23f,-1.46f),.16f,.14f,lacquer);
            }
            foreach(int side in new[]{-1,1})
            {
                float diameter=mortar?.57f:1.05f;
                var wheel=Pivot(root,"Bound carriage wheel",new Vector3(side*.66f,diameter*.5f,-.27f));
                wheel.localRotation=Quaternion.Euler(0,0,90);
                Tube(wheel,"Iron tyre",Vector3.zero,diameter,.145f,.07f,band);
                Section(wheel,"Brass axle hub",Vector3.zero,new Vector2(.24f,.24f),new Vector2(.21f,.21f),.19f,JapanBrass107);
                for(int spoke=0;spoke<4;spoke++)
                    Part(wheel,"Carriage spoke",PrimitiveType.Cube,Vector3.zero,new Vector3(diameter*.85f,.11f,.075f),oak)
                        .transform.localRotation=Quaternion.Euler(0,spoke*45,0);
                if(side<0)rig.LeftWheel=wheel;else rig.RightWheel=wheel;
            }
            Part(root,"Lacquered team carriage panel",PrimitiveType.Cube,new Vector3(0,mortar?.43f:.69f,-.91f),
                new Vector3(.70f,.22f,.08f),team);
        }
    }

    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void JapaneseFortress110()
            {
                var ashlar=ArchitecturalMaterials.Get(S.Stone,new Color(.48f,.49f,.45f));
                var basePoint=new Vector3(0,.25f,d*.14f);
                for(int tier=0;tier<3;tier++)
                {
                    float scale=1-tier*.13f;
                    ground.Box(basePoint+Vector3.up*(.22f+.43f*tier),new Vector3(w*1.83f*scale,.46f,d*1.60f*scale),tier==1?stone:ashlar);
                }
                for(int floor=0;floor<3;floor++)
                {
                    float scale=1-floor*.24f;
                    var level=basePoint+Vector3.up*(1.29f+floor*1.25f);
                    JapaneseHall107(level,w*.65f*scale,d*.55f*scale,1.16f,WhitePlaster107,wood);
                    JapaneseRoof107(level+Vector3.up*1.20f,w*.78f*scale,d*.68f*scale,.71f,IndigoTile107,wood);
                    for(int i=-1;i<=1;i++)
                        detail.Box(level+new Vector3(i*w*.30f*scale,.56f,-d*.557f*scale),
                            new Vector3(.16f,.36f,.06f),dark);
                }
                var gate=new Vector3(0,.24f,-d*.75f);
                JapanesePorch107(gate,w*.28f,d*.14f,1.23f,RedLacquer107);
                JapaneseRoof107(gate+Vector3.up*1.27f,w*.34f,d*.23f,.48f,IndigoTile107,wood);
                foreach(int side in new[]{-1,1})
                {
                    var guard=new Vector3(side*w*.69f,.23f,-d*.62f);
                    wall.Box(guard+Vector3.up*.48f,new Vector3(w*.37f,.96f,d*.46f),ashlar);
                    detail.Box(guard+new Vector3(0,.58f,-d*.24f),new Vector3(.28f,.20f,.09f),dark);
                    JapaneseRoof107(guard+Vector3.up*.98f,w*.24f,d*.26f,.28f,IndigoTile107,wood);
                    Flag(guard+Vector3.up*1.29f);
                }
            }
        }
    }
}
