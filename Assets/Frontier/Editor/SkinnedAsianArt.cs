using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Editor
{
    public static partial class SkinnedTroopBodyImport
    {
        static void PrepareAsianTroops(SkinnedUnitCatalog sources,SkinnedUnitAsset settler,SkinnedUnitAsset merchant,
            SkinnedUnitAsset wrapped,List<SkinnedTroopBodies.Entry> bodies)
        {
            const string tunic="OttomanCloth156",shortCoat="BritishCloth161",dutchCloth="DutchCloth160";
            var french=sources.Resolve("musketeer","france",2);
            string coat=french!=null?"Clothing148":dutchCloth;
            var western=french??merchant;
            Color lacquer=new Color(.14f,.095f,.077f),dark=new Color(.13f,.166f,.202f);
            Color straw=new Color(.62f,.44f,.24f),linen=new Color(.81f,.72f,.58f);
            Color brass=new Color(.60f,.39f,.17f),saffron=new Color(.84f,.50f,.23f);
            Color burgundy=new Color(.54f,.19f,.15f),green=new Color(.29f,.39f,.28f);
            Color warmSkin=new Color(.84f,.73f,.66f);

            void Add(string id,SkinnedUnitAsset source,string cloth,Color tint,HeadwearStyle style,Color headwear,
                float scale=1,GarmentCut cut=GarmentCut.Source,Color? skin=null)
            {
                bodies.Add(PrepareBody(id,source,cloth,tint,scale,capColor:headwear,headwear:style,skinTint:skin,cut:cut));
            }
            void Japanese(string id,Color tint,HeadwearStyle hat,Color finish,GarmentCut cut,float scale=1)
                =>Add(id,wrapped,tunic,tint,hat,finish,scale,cut);
            void Chinese(string id,Color tint,HeadwearStyle hat,Color finish,GarmentCut cut,float scale=1)
                =>Add(id,wrapped,tunic,tint,hat,finish,scale,cut);
            void Indian(string id,Color tint,HeadwearStyle hat,Color finish,GarmentCut cut,float scale=1)
                =>Add(id,wrapped,tunic,tint,hat,finish,scale,cut,warmSkin);

            Japanese("ashigaru",new Color(.58f,.69f,.78f),HeadwearStyle.Jingasa,lacquer,GarmentCut.Apron,.98f);
            Japanese("yumi",new Color(.75f,.76f,.58f),HeadwearStyle.WovenBrim,straw,GarmentCut.NarrowWaist,.97f);
            Japanese("samurai",new Color(.66f,.40f,.36f),HeadwearStyle.Kabuto,lacquer,GarmentCut.NarrowWaist,1.025f);
            Japanese("naginata",new Color(.44f,.54f,.73f),HeadwearStyle.Kabuto,dark,GarmentCut.ShortTunic);
            Japanese("yabusame",new Color(.74f,.53f,.35f),HeadwearStyle.Jingasa,straw,GarmentCut.ShortTunic,.97f);
            Japanese(World.Daimyo,new Color(.70f,.43f,.30f),HeadwearStyle.Kabuto,new Color(.32f,.135f,.099f),GarmentCut.ShortTunic,1.04f);
            Japanese("consulate_yamabushi",new Color(.86f,.76f,.47f),HeadwearStyle.Jingasa,dark,GarmentCut.LongTunic);
            Japanese("consulate_hatamoto",new Color(.42f,.50f,.60f),HeadwearStyle.Kabuto,new Color(.31f,.15f,.095f),GarmentCut.NarrowWaist,1.04f);
            Add("consulate_besteiro",western,coat,new Color(.55f,.65f,.48f),HeadwearStyle.CockedHat,lacquer,.98f);
            Add("consulate_tercio",merchant,dutchCloth,new Color(.79f,.52f,.41f),HeadwearStyle.Morion,new Color(.46f,.48f,.49f));
            Add("consulate_garrochista",settler,shortCoat,new Color(.72f,.46f,.33f),HeadwearStyle.RidingHat,lacquer);
            Add("consulate_blue_guard",western,coat,new Color(.36f,.52f,.82f),HeadwearStyle.CockedHat,dark,1.015f);
            Add("consulate_ruyter",merchant,dutchCloth,new Color(.86f,.75f,.57f),HeadwearStyle.SunHat,lacquer);
            Add("meiji_musketeer",western,coat,new Color(.32f,.45f,.63f),HeadwearStyle.Shako,dark);
            Add("meiji_rifleman",western,coat,new Color(.39f,.60f,.49f),HeadwearStyle.PatrolCap,green);
            Add("meiji_grenadier",western,coat,new Color(.49f,.42f,.57f),HeadwearStyle.Shako,burgundy);
            Add("meiji_uhlan",settler,shortCoat,new Color(.45f,.47f,.75f),HeadwearStyle.Czapka,dark);
            Add("meiji_dragoon",merchant,dutchCloth,new Color(.66f,.60f,.45f),HeadwearStyle.PatrolCap,green);

            Chinese("chu_ko_nu",new Color(.53f,.67f,.63f),HeadwearStyle.BannerCap,dark,GarmentCut.Apron,.97f);
            Chinese("qiang_pikeman",new Color(.76f,.51f,.42f),HeadwearStyle.BannerHelmet,lacquer,GarmentCut.NarrowWaist);
            Chinese("steppe_rider",new Color(.80f,.61f,.36f),HeadwearStyle.FurCap,straw,GarmentCut.ShortTunic);
            Chinese("keshik",new Color(.49f,.66f,.51f),HeadwearStyle.BannerCap,straw,GarmentCut.ShortTunic,.98f);
            Chinese("changdao_swordsman",new Color(.54f,.65f,.50f),HeadwearStyle.BannerHelmet,green,GarmentCut.LongTunic,1.04f);
            Chinese("arquebusier",new Color(.84f,.72f,.48f),HeadwearStyle.BannerCap,lacquer,GarmentCut.LongTunic);
            Chinese("iron_flail",new Color(.45f,.55f,.69f),HeadwearStyle.BannerHelmet,dark,GarmentCut.ShortTunic,1.025f);
            Chinese("meteor_hammer",new Color(.76f,.47f,.34f),HeadwearStyle.BannerHelmet,brass,GarmentCut.ShortTunic);

            Indian("sepoy",new Color(.89f,.52f,.40f),HeadwearStyle.FoldedTurban,saffron,GarmentCut.LongTunic);
            Indian("gurkha",new Color(.55f,.67f,.46f),HeadwearStyle.PatrolCap,green,GarmentCut.Apron,.97f);
            Indian("rajput",new Color(.84f,.65f,.39f),HeadwearStyle.FoldedTurban,burgundy,GarmentCut.LongTunic,1.025f);
            Indian("sowar",new Color(.75f,.46f,.36f),HeadwearStyle.FoldedTurban,burgundy,GarmentCut.ShortTunic);
            Indian("zamburak",new Color(.48f,.68f,.67f),HeadwearStyle.ClothWrap,linen,GarmentCut.ShortTunic,.97f);
            Indian("sepoy_mansabdar",new Color(.70f,.42f,.54f),HeadwearStyle.FoldedTurban,saffron,GarmentCut.LongTunic,1.035f);
            Indian("brahmin",new Color(.90f,.64f,.37f),HeadwearStyle.ClothWrap,linen,GarmentCut.ShortTunic,.94f);
            Indian("mahout_lancer",new Color(.79f,.49f,.38f),HeadwearStyle.FoldedTurban,saffron,GarmentCut.ShortTunic);
            Indian("flail_elephant",new Color(.66f,.52f,.40f),HeadwearStyle.FoldedTurban,linen,GarmentCut.ShortTunic);
            Indian("howdah",new Color(.72f,.46f,.53f),HeadwearStyle.ClothWrap,linen,GarmentCut.ShortTunic);
            Indian("siege_elephant",new Color(.52f,.65f,.67f),HeadwearStyle.ClothWrap,straw,GarmentCut.ShortTunic);
        }
    }
}
