using System;

namespace Frontier
{
    public partial class World
    {
        const string AfricanShipmentPrefix="african_shipment_";
        public const string ShipCannoneers=AfricanShipmentPrefix+"cannoneers";
        public const string ShipSennarHorsemen=AfricanShipmentPrefix+"sennar";
        public const string ShipKanuriGuards=AfricanShipmentPrefix+"kanuri";
        public const string ShipAskaris=AfricanShipmentPrefix+"askaris";
        public const string ShipDahomeyAmazons=AfricanShipmentPrefix+"dahomey";
        public const string ShipGatlingCamels=AfricanShipmentPrefix+"gatling_camels";
        public const string ShipXebec=AfricanShipmentPrefix+"xebec";
        public const string ShipTwoXebecs=AfricanShipmentPrefix+"two_xebecs";
        public const string ShipInfluence700=AfricanShipmentPrefix+"influence_700";
        public const string ShipInfluence1000=AfricanShipmentPrefix+"influence_1000";
        public const string ShipInfluenceRepeat=AfricanShipmentPrefix+"influence_repeat";
        public const string ShipInfluence1600=AfricanShipmentPrefix+"influence_1600";
        public const string ShipLoyalWarriors=AfricanShipmentPrefix+"loyal_warriors";
        public const string LoyalWarriors="african_loyal_warriors";
        public const string InfluenceCrate="crate_influence";
        public const string KanuriGuard="african_kanuri_guard";
        public const string AskariCompany="african_askari_company";
        public const string DahomeyAmazon="african_dahomey_amazon";
        public const string GatlingCamel="african_gatling_camel";
        public const string Xebec="hausa_xebec";

        static readonly int[] ColonialInfluenceTokens={500,100,100};
        static readonly int[] FortressInfluenceTokens={500,500};
        static readonly int[] IndustrialInfluenceTokens={500,500,500,100};

        public static bool IsAfricanShipmentCard(string id)=>id?.StartsWith(AfricanShipmentPrefix,StringComparison.Ordinal)==true;
        public static bool IsAfricanShipmentAsset(string id)=>id is InfluenceCrate or KanuriGuard or AskariCompany or DahomeyAmazon or GatlingCamel or Xebec;

        internal static int BaseShipmentInfluence(string card)=>card switch
        {
            ShipCannoneers or ShipSennarHorsemen or ShipKanuriGuards or ShipAskaris or ShipDahomeyAmazons=>1000,
            ShipGatlingCamels=>2000,
            ShipXebec=>250,
            ShipTwoXebecs=>500,
            _=>0
        };

        static int[] InfluenceTokenCargo(string card)=>card switch
        {
            ShipInfluence700=>ColonialInfluenceTokens,
            ShipInfluence1000 or ShipInfluenceRepeat=>FortressInfluenceTokens,
            ShipInfluence1600=>IndustrialInfluenceTokens,
            _=>Array.Empty<int>()
        };

        public static int ShipmentInfluenceTokens(string card)=>card switch
        {
            ShipInfluence700=>700,
            ShipInfluence1000 or ShipInfluenceRepeat=>1000,
            ShipInfluence1600=>1600,
            _=>0
        };

        public bool HasLoyalWarriors(int player)=>P(player)?.technologies.Contains(LoyalWarriors)==true;
        public bool HausaShipmentCattle(int player)=>P(player)?.civilization==Hausa&&Rules.Card(ShipLoyalWarriors)!=null;
        static int LoyalWarriorPrice(int influence)=>(influence*85+50)/100;
        static bool MatchesLoyalInfluenceReceipt(float paid,int original,bool loyal)=>
            paid==original||loyal&&paid==LoyalWarriorPrice(original);
        public int ShipmentInfluencePrice(int player,string card)
        {
            int price=BaseShipmentInfluence(card);
            return HasLoyalWarriors(player)?LoyalWarriorPrice(price):price;
        }

        static bool LoyalPalaceUnit(string id)=>IsPublicMercenary(id)||YorubaUnit(id)||id is MoroccanZouave or HausaAkanMusketeer or HausaBerberCamel or
            EthiopianPortugueseMusketeer or EthiopianSomaliJavelin or RotaryCamel;

        static Cost LoyalIrregularCost(Cost cost)=>new Cost(
            UnityEngine.Mathf.RoundToInt(cost.food*.85f),cost.wood,UnityEngine.Mathf.RoundToInt(cost.coin*.85f));

        internal static bool RemoveAfricanShipmentRules(RuleCatalog rules)
        {
            if(rules.Card(ShipLoyalWarriors)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>!IsAfricanShipmentAsset(unit.id));
            rules.cards=Array.FindAll(rules.cards,card=>!IsAfricanShipmentCard(card.id));
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=LoyalWarriors);
            return true;
        }
    }
}
