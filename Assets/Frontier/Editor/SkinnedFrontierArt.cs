using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Editor
{
    public static partial class SkinnedTroopBodyImport
    {
        static void PrepareFrontierTroops(SkinnedUnitAsset settler,SkinnedUnitAsset merchant,SkinnedUnitAsset wrapped,
            List<SkinnedTroopBodies.Entry> bodies)
        {
            const string cotton="OttomanCloth156",canvas="BritishCloth161",broadcloth="DutchCloth160";
            var linen=new Color(.80f,.73f,.58f);
            var indigo=new Color(.23f,.33f,.47f);
            var hide=new Color(.59f,.43f,.29f);
            var iron=new Color(.30f,.33f,.32f);
            var leather=new Color(.36f,.24f,.15f);
            var umber=new Color(.28f,.18f,.14f);
            var brass=new Color(.83f,.59f,.23f);
            var africanSkin=new Color(.55f,.38f,.30f);
            var plainsSkin=new Color(.79f,.63f,.53f);

            void Cotton(string id,Color tint,HeadwearStyle headwear,Color cap,GarmentCut cut,float size=1,Color? skin=null)
            {
                bodies.Add(PrepareBody(id,wrapped,cotton,tint,size,capColor:cap,headwear:headwear,
                    skinTint:skin??africanSkin,cut:cut));
            }

            void Coat(string id,Color tint,HeadwearStyle headwear,Color cap,bool workwear=false,
                float size=1,GarmentCut cut=GarmentCut.Source,Color? skin=null)
            {
                bodies.Add(PrepareBody(id,workwear?settler:merchant,workwear?canvas:broadcloth,tint,size,
                    capColor:cap,headwear:headwear,skinTint:skin,cut:cut));
            }

            bodies.Add(PrepareBody(World.CavalryArcher,wrapped,cotton,new Color(.61f,.66f,.77f),.99f,
                capColor:umber,headwear:HeadwearStyle.FurCap,cut:GarmentCut.ShortTunic));
            bodies.Add(PrepareBody(World.CavalryArcher,wrapped,cotton,new Color(.67f,.59f,.43f),.99f,
                capColor:indigo,civilization:"ottoman",headwear:HeadwearStyle.FoldedTurban,cut:GarmentCut.ShortTunic));

            Cotton("fulani_archer",new Color(.79f,.55f,.35f),HeadwearStyle.WovenCone,hide,GarmentCut.ShortTunic,.96f);
            Cotton("hausa_raider",new Color(.48f,.69f,.63f),HeadwearStyle.ClothWrap,indigo,GarmentCut.ShortTunic);
            Cotton("lifidi_knight",new Color(.65f,.51f,.36f),HeadwearStyle.QuiltedCap,iron,GarmentCut.ShortTunic,1.025f);
            Cotton("maigadi",new Color(.85f,.74f,.54f),HeadwearStyle.QuiltedCap,hide,GarmentCut.FieldRobe,1.02f);
            Cotton("hausa_akan_musketeer",new Color(.86f,.59f,.37f),HeadwearStyle.TallWrap,linen,GarmentCut.LongTunic);
            Cotton("hausa_berber_camel",new Color(.92f,.86f,.73f),HeadwearStyle.FoldedTurban,indigo,GarmentCut.ShortTunic);
            Cotton("ally_berber_camel",new Color(.72f,.56f,.40f),HeadwearStyle.FoldedTurban,linen,GarmentCut.ShortTunic);

            Cotton("gascenya",new Color(.84f,.72f,.50f),HeadwearStyle.ClothWrap,linen,GarmentCut.ShortTunic);
            Cotton("shotel_warrior",new Color(.82f,.51f,.37f),HeadwearStyle.Headband,umber,GarmentCut.ShortTunic,.99f);
            Cotton("neftenya",new Color(.53f,.64f,.79f),HeadwearStyle.TallWrap,indigo,GarmentCut.LongTunic);
            Cotton("oromo_warrior",new Color(.69f,.72f,.49f),HeadwearStyle.ClothWrap,linen,GarmentCut.ShortTunic);
            Coat("ethiopian_portuguese_musketeer",new Color(.80f,.49f,.43f),HeadwearStyle.Morion,iron,
                skin:new Color(.88f,.77f,.67f));
            Cotton("ethiopian_somali_javelin",new Color(.70f,.59f,.80f),HeadwearStyle.ClothWrap,linen,GarmentCut.ShortTunic,.96f);
            Cotton("ally_somali_javelineer",new Color(.57f,.76f,.75f),HeadwearStyle.ClothWrap,indigo,GarmentCut.ShortTunic,.96f);

            void Plains(string id,Color tint,Color band,float size=1)
            {
                Cotton(id,tint,HeadwearStyle.BraidedHeadband,band,GarmentCut.ShortTunic,size,plainsSkin);
            }

            Plains("lakota_war_chief",new Color(.85f,.63f,.42f),indigo,1.025f);
            Plains("lakota_cetan_bow",new Color(.91f,.74f,.49f),hide,.95f);
            Plains("lakota_club_warrior",new Color(.75f,.55f,.37f),leather,1.02f);
            Plains("lakota_bow_rider",new Color(.86f,.69f,.48f),linen,.97f);
            Plains("lakota_axe_rider",new Color(.81f,.60f,.42f),leather);
            Plains("lakota_rifle_rider",new Color(.59f,.68f,.66f),indigo);
            Plains("lakota_tokala",new Color(.76f,.55f,.45f),umber,1.03f);

            Coat("guardian",new Color(.70f,.58f,.42f),HeadwearStyle.FurCap,leather,true,1.01f);
            Coat("escort",new Color(.52f,.54f,.76f),HeadwearStyle.Morion,brass);
            Coat("outrider",new Color(.54f,.58f,.75f),HeadwearStyle.RidingHat,leather,true);
            Coat("convoy_gunner",new Color(.57f,.60f,.81f),HeadwearStyle.RifleCap,indigo);
            Coat("field_engineer",new Color(.72f,.69f,.54f),HeadwearStyle.WorkCap,leather,true,cut:GarmentCut.Apron);
            Coat("shield_guard",new Color(.57f,.64f,.57f),HeadwearStyle.CavalryHelmet,iron,false,1.035f);
            Coat("ally_river_guard",new Color(.50f,.74f,.66f),HeadwearStyle.WovenBrim,hide,true);
            Coat("ally_river_pike",new Color(.52f,.74f,.61f),HeadwearStyle.WovenBrim,leather,true);
            Coat("ally_highland_guard",new Color(.77f,.66f,.49f),HeadwearStyle.FurCap,leather,true);
            Coat("ally_highland_rifle",new Color(.72f,.61f,.46f),HeadwearStyle.FurCap,umber,true);
            Coat("ally_coastal_guard",new Color(.52f,.66f,.83f),HeadwearStyle.RifleCap,indigo);
            Coat("ally_coastal_marine",new Color(.55f,.65f,.83f),HeadwearStyle.CockedHat,indigo);
            Coat(World.RegentDefinition,new Color(.53f,.41f,.59f),HeadwearStyle.Crown,brass,false,1.03f);
            Coat("settler_wagon",new Color(.78f,.66f,.46f),HeadwearStyle.RidingHat,leather,true,.94f);
            Coat("war_wagon",new Color(.58f,.66f,.59f),HeadwearStyle.CavalryHelmet,iron,false,.97f);
            // The authored animation catalog takes priority in normal play.
            // These entries cover scenarios that assign a unit to a different civilization.
            Cotton(World.Yoruk,new Color(.76f,.69f,.48f),HeadwearStyle.ClothWrap,linen,GarmentCut.Apron,
                skin:new Color(.89f,.74f,.64f));
            Cotton(World.Bashibozuk,new Color(.76f,.48f,.33f),HeadwearStyle.TallWrap,hide,GarmentCut.LongTunic,
                skin:new Color(.89f,.74f,.64f));
            Cotton("indian_villager",new Color(.84f,.72f,.53f),HeadwearStyle.ClothWrap,linen,GarmentCut.ShortTunic,
                skin:new Color(.84f,.73f,.66f));
            Coat("villager",new Color(.74f,.64f,.46f),HeadwearStyle.WorkCap,leather,true,cut:GarmentCut.Apron);
            Coat("musketeer",new Color(.55f,.66f,.77f),HeadwearStyle.CockedHat,iron);
            Coat("longbow",new Color(.61f,.69f,.48f),HeadwearStyle.RifleCap,hide,true);
            Coat("ranger",new Color(.49f,.67f,.46f),HeadwearStyle.RidingHat,leather,true);
            Coat("coureur",new Color(.76f,.65f,.46f),HeadwearStyle.FurCap,hide,true,cut:GarmentCut.Apron);
            Cotton("janissary",new Color(.89f,.79f,.61f),HeadwearStyle.TallWrap,linen,GarmentCut.LongTunic,
                skin:new Color(.89f,.74f,.64f));
            Cotton(World.NizamFusilier,new Color(.51f,.57f,.72f),HeadwearStyle.PatrolCap,indigo,GarmentCut.LongTunic,
                skin:new Color(.89f,.74f,.64f));

            Coat("deck_sailor",new Color(.66f,.72f,.78f),HeadwearStyle.WorkCap,indigo,true);
            Cotton("deck_japanese",new Color(.63f,.72f,.81f),HeadwearStyle.Headband,linen,GarmentCut.ShortTunic,
                skin:new Color(.84f,.73f,.66f));
        }
    }
}
