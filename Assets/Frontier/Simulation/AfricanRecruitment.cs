using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string AfricanWatchTower = "tower";
        public const string DesertBowman = "contract_desert_bowman";
        public const string DuneGuard = "contract_dune_guard";
        public const string DesertRider = "contract_desert_rider";
        public const string SennarHorseman = "contract_sennar_horseman";
        public const string LeviedGunner = "african_levied_gunner";
        public const string RotaryCamel = "ethiopian_rotary_camel";
        public const string ArabAlliance = "ethiopian_arab_alliance";
        public const string ArabAllianceAge = "ethiopian_arab_alliance_5";
        static readonly string[] AfricanIrregulars = { DesertBowman, DuneGuard, DesertRider };
        readonly bool africanRecruitment;

        static bool AfricanRecruitmentEnabled(RuleCatalog rules) => rules.Entity(DesertBowman)!=null;
        static bool IsAfricanPalace(string id) => id is HausaPalace or EthiopianPalace;
        static bool IsAfricanIrregular(string id) => id is DesertBowman or DuneGuard or DesertRider;
        static bool IsPublicMercenary(string id) =>
            id is SwissHalberdier or ForestRifleman or CarpathianDragoon or SavoyardLancer or RhineFieldGun or SennarHorseman;

        static bool IsPalaceMercenary(string id,string map,string[] draw) =>
            id==SennarHorseman?MapTopology.IsCaravanRegion(map):Array.IndexOf(draw,id)>=0;

        internal IEnumerable<string> PalaceRoster(int player)
        {
            var leader=Players[player];
            bool hausa=leader.civilization==Hausa;
            if(hausa)
            {
                yield return Maigadi;
                if(HasMoroccanAlliance(player))yield return MoroccanZouave;
                if(HasAlliance(leader.technologies,HausaAkanAlliance))yield return HausaAkanMusketeer;
                if(HasAlliance(leader.technologies,HausaBerberAlliance))yield return HausaBerberCamel;
                if(HasYorubaAlliance(player))
                {
                    yield return YorubaLegionary;
                    yield return YorubaEsoRider;
                }
                yield return HausaCannon;
                if(leader.technologies.Contains(BritishArtilleryEngineers))yield return HausaHeavyCannon;
            }
            else if(leader.civilization==Ethiopian)
            {
                if(HasAlliance(leader.technologies,EthiopianJesuitAlliance))yield return EthiopianPortugueseMusketeer;
                if(HasAlliance(leader.technologies,EthiopianSomaliAlliance))yield return EthiopianSomaliJavelin;
                yield return SebastopolMortar;
                if(leader.technologies.Contains(ArabAlliance))yield return RotaryCamel;
            }
            else yield break;
            if(!africanRecruitment)yield break;
            yield return LeviedGunner;
            foreach(string hire in publicContracts)yield return hire;
            if(MapTopology.IsCaravanRegion(MapId))yield return SennarHorseman;
        }

        static string ContractProducer(string civilization,string id) =>
            UsesInfluence(civilization)&&IsAfricanIrregular(id)?AfricanWatchTower:ContractHouseFor(civilization);

        public int SettlementInfluenceCost(int player,Cost ordinary,bool recruitment=false)
        {
            if(!africanRecruitment||!UsesInfluence(P(player)?.civilization))return 0;
            int price=SettlementInfluenceQuote(ordinary);
            return recruitment&&HasLoyalWarriors(player)?LoyalWarriorPrice(price):price;
        }

        // Local recruitment prices are deliberately rounded so different small
        // combinations of resources have one stable, visible Influence quote.
        static int SettlementInfluenceQuote(Cost ordinary) =>
            Mathf.RoundToInt((.75f*ordinary.food+.75f*ordinary.wood+ordinary.coin)/5)*5;

        internal static bool RemoveAfricanRecruitmentRules(RuleCatalog rules)
        {
            if(!AfricanRecruitmentEnabled(rules))return false;
            rules.entities=Array.FindAll(rules.entities,unit=>!IsAfricanIrregular(unit.id)&&
                unit.id is not (SennarHorseman or LeviedGunner or RotaryCamel));
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=ArabAlliance);
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>choice.id!=ArabAllianceAge);
            rules.Entity(HausaPalace).age=3;
            rules.Entity(EthiopianPalace).age=3;
            return true;
        }
    }
}
