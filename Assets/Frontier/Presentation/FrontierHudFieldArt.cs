using UnityEngine;
using UnityEngine.UI;
using Glyph=Frontier.BattleCommandIcon.Glyph;

namespace Frontier
{
    // Atlas positions are row-major from the top left. Keep unillustrated units on
    // the owner's live model, including civilization-specific skins and upgrades.
    internal static class FieldArt
    {
        private const int Settlement=16,Workshop=32,Orders=48;
        static Texture2D soldiers,buildings,studies,orders;

        internal static int Subject(string id)=>id switch
        {
            "musketeer"=>0, "janissary"=>1, "coureur"=>2, "villager"=>3,
            "explorer"=>4, "cuirassier"=>5, "hussar"=>6, "dragoon"=>7,
            "pike"=>8, "skirmisher"=>9, "longbow"=>10, "priest"=>11,
            "cannon"=>12, "mortar"=>13, "spahi"=>14, "imam"=>15,
            "town"=>Settlement, "house"=>Settlement+1, "barracks"=>Settlement+2, "stable"=>Settlement+3,
            "foundry"=>Settlement+4, "market"=>Settlement+5, "tower"=>Settlement+6, "farm"=>Settlement+7,
            "bank"=>Settlement+8, "estate"=>Settlement+9, "trade_post"=>Settlement+10, "dock"=>Settlement+11,
            "palisade_wall" or "palisade_wall_north"=>Settlement+12,
            "palisade_gate" or "palisade_gate_north"=>Settlement+13,
            "church"=>Settlement+14, "factory"=>Settlement+15,
            _=>-1
        };

        internal static int Study(TechDef tech)
        {
            if(tech==null)return -1;
            int tile=tech.id switch
            {
                "steel"=>0, "survival"=>5, "masonry" or "palisade_masonry" or "town_militia" or "ottoman_city_defense"=>12,
                "meadow_rotation"=>6, "town_levy" or "ottoman_city_levy" or "drill"=>13,
                "town_conscription"=>14, "river_branch_charter"=>5,
                _ when tech.gather>0 && tech.resource==ResourceKind.Food=>6,
                _ when tech.gather>0 && tech.resource==ResourceKind.Wood=>7,
                _ when tech.gather>0 && tech.resource==ResourceKind.Coin=>8,
                _ when tech.bankLimit>0||tech.bankIncome>0||tech.caravanProfit>0=>10,
                _ when tech.manufactureSpeed>0||tech.factoryIncome>0=>9,
                _ when tech.healing>0||tech.healerTrainSpeed>0=>11,
                _ when tech.navalRepair>0||(tech.tags&Tags.Naval)!=0=>15,
                _ when tech.factoryArtillerySpeed>0||(tech.tags&Tags.Artillery)!=0=>3,
                _ when (tech.tags&Tags.Cavalry)!=0=>4,
                _ when tech.buildSpeed>0=>12,
                _ when tech.levyCount>0||tech.trainSpeed>0=>13,
                _ when tech.rangedRange>0=>5,
                _ when tech.attack>0=>2,
                _ when tech.health>0=>1,
                _ when tech.speed>0=>4,
                _=>14
            };
            return Workshop+tile;
        }

        internal static int Order(Glyph symbol,string title)
        {
            if(title.StartsWith("FORMATION:",System.StringComparison.Ordinal)&&symbol==Glyph.Group)
                return Orders+15;
            int tile=symbol switch
            {
                Glyph.Attack=>0,Glyph.Patrol=>1,Glyph.Stop=>2,Glyph.Shield=>3,
                Glyph.Group=>4,Glyph.Focus=>5,Glyph.Sword=>6,Glyph.Info=>7,
                Glyph.Fort=>8,Glyph.Ship=>9,Glyph.Cancel=>10,Glyph.Hammer=>11,
                Glyph.Book=>12,Glyph.Age=>13,Glyph.Heal=>14,
                _=>-1
            };
            return tile<0?-1:Orders+tile;
        }

        internal static bool Paint(RawImage target,int index)
        {
            if(index<0)return false;
            var atlas=index>=Orders?Load(ref orders,"Orders"):index>=Workshop?Load(ref studies,"Workshop"):
                index>=Settlement?Load(ref buildings,"Settlement"):Load(ref soldiers,"Soldiers");
            return PaintCell(target,atlas,index%16);
        }

        internal static bool PaintCell(RawImage target,Texture2D atlas,int cell)
        {
            if(atlas==null)return false;
            target.texture=atlas;
            // Leave a guard band so mip levels of small icons cannot sample a neighbour.
            target.uvRect=new Rect((cell%4)*.25f+.009f,(3-cell/4)*.25f+.009f,.232f,.232f);
            return true;
        }

        private static Texture2D Load(ref Texture2D sheet,string name)
        {
            if(sheet==null)sheet=Resources.Load<Texture2D>("Interface333/"+name);
            return sheet;
        }
    }

    public sealed partial class FrontierHud
    {
        private RawImage PaintStudy(Transform parent,Rect area,TechDef technology,bool available)
        {
            var image=Rect(parent,"Study illustration",area).gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;
            image.color=available?Color.white:new Color(.55f,.54f,.51f);
            if(technology.id.StartsWith("pact_",System.StringComparison.Ordinal))
            {
                string motif=technology.id switch
                {
                    "pact_coast" or "pact_river" or "pact_indian"=>"yield",
                    "pact_france" or "pact_spanish" or "pact_german" or "pact_hausa" or "pact_lakota" or "pact_mexico"=>"horse",
                    "pact_highland" or "pact_ottoman" or "pact_ethiopia" or "pact_portuguese"=>"gun",
                    "pact_chinese" or "pact_japanese" or "pact_italian" or "pact_usa"=>"fort",
                    "pact_swedish" or "pact_russia" or "pact_haudenosaunee" or "pact_aztec"=>"foot",
                    _=>"mobile"
                };
                if(CivilizationArt.Paint(image,null,"treaty_"+motif))return image;
            }
            if(FieldArt.Paint(image,FieldArt.Study(technology)))return image;
            Destroy(image.gameObject);
            return null;
        }
    }
}
