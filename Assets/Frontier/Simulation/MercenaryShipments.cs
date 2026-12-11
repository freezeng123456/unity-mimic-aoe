using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        const string MercenaryShipmentPrefix="mercenary_shipment_";
        public const string ShipHarquebusiers=MercenaryShipmentPrefix+"harquebusiers";
        public const string ShipSwissPikemen=MercenaryShipmentPrefix+"swiss_pikes";
        public const string ShipForestRifles=MercenaryShipmentPrefix+"forest_rifles";
        public const string ShipCarpathianDragoons=MercenaryShipmentPrefix+"carpathian_dragoons";
        public const string ShipHighlandArmy=MercenaryShipmentPrefix+"highland_army";
        public const string ShipFusilierCorps=MercenaryShipmentPrefix+"fusilier_corps";
        public const string ShipMamelukes=MercenaryShipmentPrefix+"mamelukes";
        public const string ShipCorsairForce=MercenaryShipmentPrefix+"corsair_force";
        public const string ShipOttomanCompany=MercenaryShipmentPrefix+"ottoman_company";
        public const string ShipRoyalHorsemen=MercenaryShipmentPrefix+"royal_horsemen";
        public const string ShipLandsknechts=MercenaryShipmentPrefix+"landsknechts";
        public const string ShipRonin=MercenaryShipmentPrefix+"ronin";
        public const string ShipRoninArmy=MercenaryShipmentPrefix+"ronin_army";
        public const string ShipMediterraneanArmy=MercenaryShipmentPrefix+"mediterranean_army";
        public const string ShipElmetti=MercenaryShipmentPrefix+"elmetti";
        public const string ShipMandarinArmy=MercenaryShipmentPrefix+"mandarin_army";
        public const string ShipManchu=MercenaryShipmentPrefix+"manchu";
        public const string ShipMercenaryLoyalty=MercenaryShipmentPrefix+"loyalty";
        public const string MercenaryLoyalty="mercenary_loyalty";
        public const string HighlandCompanyFoot="shipment_highland_foot";
        public const string CompanyStradiot="shipment_stradiot";
        public const string CompanyLandsknecht="shipment_landsknecht";

        public const string CompanyZouave="shipment_zouave";
        public const string CompanyIronTroop="shipment_iron_troop";
        public const string CompanyManchu="shipment_manchu";

        static readonly (string unit,int count)[] MediterraneanReinforcements={ (Elmetto,3),(CompanyZouave,4) };
        static readonly (string unit,int count)[] MandarinReinforcements={ (CompanyManchu,10) };
        static readonly (string unit,int count)[] HighlandReinforcements={ (SwissHalberdier,8),(Harquebusier,4) };
        static readonly (string unit,int count)[] OttomanReinforcements={ (BarbaryCorsair,6),(CompanyStradiot,4) };

        public static bool IsMercenaryShipmentCard(string id)=>id?.StartsWith(MercenaryShipmentPrefix,StringComparison.Ordinal)==true;
        public static bool IsPaidMercenaryShipment(CardDef card)=>card!=null&&
            (card.coinCost>0&&IsMercenaryShipmentCard(card.id)||BaseShipmentInfluence(card.id)>0);

        public static IReadOnlyList<(string unit,int count)> AdditionalMercenaryCargo(string id)=>id switch
        {
            ShipHighlandArmy=>HighlandReinforcements,
            ShipOttomanCompany=>OttomanReinforcements,
            ShipMediterraneanArmy=>MediterraneanReinforcements,
            ShipMandarinArmy=>MandarinReinforcements,
            _=>Array.Empty<(string,int)>()
        };

        public static int MercenaryShipmentCount(CardDef card)
        {
            int count=card.count;
            foreach(var (_,extra) in AdditionalMercenaryCargo(card.id))count+=extra;
            return count;
        }

        public static bool ShipmentOnlyMercenary(string id)=>id is HighlandCompanyFoot or CompanyStradiot or CompanyLandsknecht or
            CompanyZouave or CompanyIronTroop or CompanyManchu;

        internal static bool MercenaryShipmentAllowed(string civilization,string card)=>card switch
        {
            ShipHarquebusiers=>civilization is "coast" or "river" or Portuguese or Russian or Denmark or Poland,
            ShipSwissPikemen=>civilization is "river" or "france" or Spanish or Denmark,
            ShipForestRifles=>civilization is "coast" or "france" or Denmark or Poland,
            ShipCarpathianDragoons=>civilization is "river" or "france" or Denmark or Poland,
            ShipHighlandArmy=>civilization is "coast" or "river" or Russian or Spanish or Swedish or Denmark or Poland,
            ShipRoyalHorsemen=>civilization is "france" or "malta" or Denmark,
            ShipMediterraneanArmy=>civilization is "coast" or "france" or "ottoman" or Portuguese or Spanish or Italian or "malta",
            ShipElmetti=>civilization is Spanish or Italian,
            ShipManchu=>civilization is "ottoman" or Russian or Chinese,
            ShipMercenaryLoyalty=>civilization is "coast" or "river" or "france" or "ottoman" or Portuguese or
                Russian or Spanish or Swedish or Italian or "malta" or Denmark or Poland or Chinese or Japanese,
            _=>true
        };

        public bool HasMercenaryLoyalty(int player)=>P(player)?.technologies.Contains(MercenaryLoyalty)==true;

        internal Cost ShipmentPrice(int player,CardDef card)
        {
            var price=ShipmentPrice(card);
            if(card.coinCost<=0||!IsPaidMercenaryShipment(card)||!HasMercenaryLoyalty(player))return price;
            if(card.id==ShipRoninArmy)return new Cost(0,0,card.coinCost*2/3);
            return new Cost(0,0,card.coinCost*(card.repeatable?90:75)/100);
        }

        private int AdditionalMercenaryPopulation(int player,CardDef card)
        {
            int population=0;
            foreach(var (unit,count) in AdditionalMercenaryCargo(card.id))population+=PopulationCost(player,Rules.Entity(unit))*count;
            return population;
        }

        internal static bool RemoveMercenaryShipmentRules(RuleCatalog rules)
        {
            if(rules.Card(ShipMercenaryLoyalty)==null)return false;
            rules.cards=Array.FindAll(rules.cards,card=>!IsMercenaryShipmentCard(card.id));
            rules.techs=Array.FindAll(rules.techs,technology=>technology.id!=MercenaryLoyalty);
            rules.entities=Array.FindAll(rules.entities,unit=>!ShipmentOnlyMercenary(unit.id));
            return true;
        }
    }
}
