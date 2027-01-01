using System;
using System.Collections.Generic;
namespace Frontier
{
    public static class DeckLibrary
    {
        public static bool EntityAllowed(RuleCatalog rules,string civilization,string id)
        {
            var entity=rules.Entity(id);if(entity==null)return false;
            if(id==World.Consulate)return World.UsesExport(civilization);
            if(World.MissionUnit(id))return World.PermitsContingent(civilization,id);
            if(!string.IsNullOrEmpty(entity.civilization)&&entity.civilization!=civilization)return false;
            if(id==World.Galleon&&World.TrainingTransportFor(civilization)!=World.Galleon)return false;
            if(id==World.FederalSloop&&!World.HasFederalSloops(civilization))return false;
            return entity.excludedCivilizations==null||Array.IndexOf(entity.excludedCivilizations,civilization)<0;
        }
        public static bool CardAllowed(RuleCatalog rules,string civilization,CardDef card)
        {
            if(card==null||card.revolutionOnly||!string.IsNullOrEmpty(card.statehood)||!string.IsNullOrEmpty(card.regionalRevolt)||(!string.IsNullOrEmpty(card.civilization)&&card.civilization!=civilization))return false;
            if(!World.MercenaryShipmentAllowed(civilization,card.id)||World.IsAfricanShipmentCard(card.id)&&!World.UsesInfluence(civilization))return false;
            foreach(var (unit,_) in World.AdditionalMercenaryCargo(card.id))
                if(!EntityAllowed(rules,civilization,unit))return false;
            if(card.id==World.TownMilitiaCard&&(!World.HasEuropeanTownLevy(civilization)||civilization=="ottoman"))return false;
            if(!string.IsNullOrEmpty(card.unit)&&!EntityAllowed(rules,civilization,card.unit))return false;
            if(card.paddockWagon&&!EntityAllowed(rules,civilization,World.PastureWagon))return false;
            if(!string.IsNullOrEmpty(card.tech))
            {
                var tech=rules.Tech(card.tech);if(tech==null||(!string.IsNullOrEmpty(tech.civilization)&&tech.civilization!=civilization))return false;
                // Shared multi-unit technology remains useful if at least one target is available.
                if(tech.units!=null&&tech.units.Length>0&&!Array.Exists(tech.units,id=>EntityAllowed(rules,civilization,id)))return false;
            }
            return true;
        }
        public static List<CardDef> Available(RuleCatalog rules,string civilization)
        {
            var cards=new List<CardDef>();foreach(var card in rules.cards)
                if(CardAllowed(rules,civilization,card))cards.Add(card);
            cards.Sort((a,b)=>a.age!=b.age?a.age.CompareTo(b.age):string.CompareOrdinal(a.id,b.id));return cards;
        }
        public static string OpponentPreset(string civilization,int seed,int slot)
        {
            if(civilization is not (World.Aztec or World.Haudenosaunee or World.Inca))return "military";
            // Vary the opening without consuming simulation randomness.
            return (((uint)seed+(uint)slot)%3) switch
            {
                0=>"military",
                1=>"economy",
                _=>"technology"
            };
        }

        internal static string RegionalOpening(PlayerState player)
        {
            if(player.civilization is not (World.Aztec or World.Haudenosaunee or World.Inca))return "";
            int economy=0,military=0,technology=0;
            foreach(string id in player.deck)
            {
                if(id.StartsWith("routes_economy_",StringComparison.Ordinal))economy++;
                else if(id.StartsWith("routes_military_",StringComparison.Ordinal))military++;
                else if(id.StartsWith("routes_technology_",StringComparison.Ordinal))technology++;
            }
            if(economy>=3&&economy>military&&economy>technology)return "economy";
            if(military>=3&&military>economy&&military>technology)return "military";
            if(technology>=3&&technology>economy&&technology>military)return "technology";
            return "";
        }

        public static List<string> Preset(RuleCatalog rules,string civilization,string preset)
        {
            var cards=Available(rules,civilization);cards.Sort((a,b)=>{
                int scoreA=Priority(rules,a,civilization,preset),scoreB=Priority(rules,b,civilization,preset);
                return scoreA!=scoreB?scoreA.CompareTo(scoreB):a.age!=b.age?a.age.CompareTo(b.age):string.CompareOrdinal(a.id,b.id);
            });
            var result=new List<string>();for(int i=0;i<Math.Min(rules.deckCapacity,cards.Count);i++)result.Add(cards[i].id);
            // New specialist reinforcements must not crowd every opening option
            // out of a finite military or technology preset.
            if(result.Count>0&&!result.Exists(id=>rules.Card(id).age==1))
            {
                var opening=cards.Find(card=>card.age==1);if(opening!=null)result[result.Count-1]=opening.id;
            }
            // Keep a late-game option even in economy and technology decks with many early upgrades.
            if(result.Count>0&&!result.Exists(id=>rules.Card(id).age==5))
            {
                var late=cards.Find(card=>card.age==5);
                int replace=result.FindLastIndex(id=>rules.Card(id).age!=1);
                if(replace<0&&result.Count>1)replace=result.Count-1;
                if(late!=null&&replace>=0)result[replace]=late.id;
            }
            return result;
        }
        private static int Priority(RuleCatalog rules,CardDef card,string civilization,string preset)
        {
            // Every preset includes the defining economic mechanism and one specialist force.
            if(CoreCard(card.id,civilization))return -100;
            if(card.musterCap>0)return preset=="military"?-74:45;
            if(card.teamTech)return -73;
            // Industrial play needs the real, once-only wagon shipment in a
            // finite deck. Never mistake its civilian wagon for military aid.
            if(card.unit=="factory_wagon")return -75;
            // Keep four distinct route cards in each preset. Custom decks can combine all three routes.
            if(card.id.StartsWith("routes_",StringComparison.Ordinal))
            {
                string prefix=preset switch
                {
                    "technology"=>"routes_technology_",
                    "military"=>"routes_military_",
                    _=>"routes_economy_"
                };
                return card.id.StartsWith(prefix,StringComparison.Ordinal)?-72:80;
            }
            if(StrategyAnchor(card.id,preset))return -65;
            if((preset is "technology" or "economy")&&
                (card.id is World.GobarauMinaretCard or World.MassinaMadrasahsCard or World.TimbuktuUniversityCard))return -64;
            if(preset=="military"&&(World.IsPaidMercenaryShipment(card)||card.id is World.ShipMercenaryLoyalty or World.ShipLoyalWarriors))return -60;
            if(card.id is World.ShipInfluence700 or World.ShipInfluence1000)return -59;
            var unit=string.IsNullOrEmpty(card.unit)?null:rules.Entity(card.unit);
            var tech=string.IsNullOrEmpty(card.tech)?null:rules.Tech(card.tech);
            bool military=unit!=null&&(unit.tags&Tags.Villager)==0&&!unit.civilian;
            bool militaryTech=tech!=null&&(tech.attack>0||tech.speed>0||(tech.health>0&&
                (tech.tags&(Tags.Infantry|Tags.Cavalry|Tags.Artillery))!=0));
            if(tech!=null&&tech.units!=null)foreach(var id in tech.units)
            {
                var target=rules.Entity(id);
                if(target!=null&&target.kind==EntityKind.Unit&&(target.tags&Tags.Villager)==0&&!target.civilian)militaryTech=true;
            }
            int category;
            if(preset=="technology")category=tech!=null?0:military?30:20;
            else if(preset=="military")category=military?0:militaryTech?10:20;
            else category=military?30:militaryTech?20:0;
            // Faction identity wins ties over shared reinforcements. Card age still orders each group.
            return category+(card.civilization==civilization?0:4);
        }
        private static bool StrategyAnchor(string id,string preset)
        {
            switch(preset)
            {
                case "economy": return id=="card_coast_provincial_mints"||id=="river_port_flotilla_2"||id==World.DutchBranchCharterCard||
                    id==World.PortugueseRoadCharterCard||id==World.GulfOfMexico||
                    id=="card_river_imperial_exchange"||id=="france_royal_watch_2"||
                    id=="spanish_road_provisions_1"||id=="card_spanish_marvelous_year"||
                    id=="german_frontier_timbers_1"||id=="german_guild_settler_wagons_2"||
                    id=="card_swedish_blueberries"||id=="swedish_frontier_timber_1"||id=="japanese_fune_2"||
                    id==World.DroversPassage||id==World.DownlandFlocks||id==World.CattleDrive||id==World.IncaTerraceHerd||
                    id==World.IncaGranariesCard||id==World.IncaTimberWorkshopsCard;
                case "military": return id==World.GloriousRevolutionCard||id==World.BritishRangersCard||id==World.SiegeArcheryCard||id=="card_coast_yeomen"||id=="coast_royal_rocket_5"||id=="card_river_stadswacht_charter"||
                    id=="france_royal_watch_2"||id=="france_lancer_patrol_2"||id=="ottoman_imperial_foundry_4"||
                    id==World.PalaceIntrigueCard||id==World.MosqueConstructionCard||id=="ottoman_nizam_six_3"||
                    id=="ottoman_azap_2"||id=="ottoman_deli_2"||id=="ottoman_humbaraci_2"||id==World.OttomanCityDefenseCard||id==World.TownMilitiaCard||
                    id=="card_ottoman_enderun_school"||id=="card_ottoman_grenade_launchers"||
                    id=="ottoman_cavalry_archers_3"||id=="russia_cavalry_archers_3"||
                    id==World.SovnyaCard||id==World.ServiceRetinuesCard||
                    id=="card_ottoman_flight_archery"||id=="card_ottoman_akincis"||
                    id=="spanish_battery_3"||id=="card_spanish_caballeros"||id==World.SpanishCrossbowCompany||id==World.PortugueseCrossbowShipment||
                    id=="german_doppelsoldner_company_2"||id=="german_heavy_battery_4"||
                    id=="swedish_leather_battery_3"||id=="swedish_royal_caroleans_5"||
                    id==World.FederalSloopsCard||id==World.AmericanDualFleetCard||id=="japanese_flaming_arrow_battery_3"||id=="japanese_yabusame_patrol_3"||id=="japanese_genbukan_dojo_3";
                case "technology": return id==World.GloriousRevolutionCard||id==World.BritishRangersCard||id==World.SiegeArcheryCard||id=="card_coast_yeomen"||id=="card_coast_foundry_sawmills"||id=="card_river_stadswacht_charter"||
                    id=="card_france_remount_depots"||id=="ottoman_field_imams_4"||id=="card_ottoman_siege_establishment"||
                    id==World.PalaceIntrigueCard||id==World.MosqueConstructionCard||
                    id=="card_ottoman_cebeci"||id=="card_ottoman_acemi_oglan"||id=="card_ottoman_matrakci_school"||
                    id=="card_ottoman_derbentler"||id=="card_ottoman_topcular"||
                    id==World.SovnyaCard||id==World.ServiceRetinuesCard||
                    id=="card_ottoman_flight_archery"||id=="card_ottoman_akincis"||
                    id=="card_spanish_kennel_care"||id=="card_spanish_tercio_drill"||
                    id=="card_german_czapka_tactics"||id=="card_german_wagon_fittings"||
                    id==World.MississippiSteamersCard||id=="card_swedish_northern_forests"||id=="card_swedish_light_gun_carriages";
                default: return false;
            }
        }
        private static bool CoreCard(string id,string civilization)
        {
            switch(civilization)
            {
                case "coast":return id=="settlers"||id=="card_coast_manor_frames"||id=="coast_bow_patrol";
                case "river":return id=="bankers"||id=="river_coin"||id=="reserve_carabineer"||id==World.BankWagonCard;
                case World.Portuguese:return id==World.PortugueseFeitoriasCard||id==World.PortugueseTordesillasCard||id=="portuguese_settlers_1"||id=="portuguese_cassador_company_3";
                case "france":return id=="france_coureurs_1"||id=="card_france_hunting_parties"||id=="france_cuirassiers_3";
                case "ottoman":return id=="ottoman_settlers_1"||id=="card_ottoman_millet_support"||id=="ottoman_janissaries_2"||id=="ottoman_abus_2";
                case World.Spanish:return id=="spanish_settlers_1"||id=="spanish_rodelero_company_2"||id==World.SpanishUnctionCard||
                    id=="spanish_lancer_company_3"||id=="card_spanish_gold"||id==World.SpanishTrastamaraCard||id==World.SpanishReconquistaCard;
                case World.German:return id=="german_settler_wagons_1"||id=="german_uhlan_patrol_2"||
                    id=="german_war_wagon_column_3"||id=="card_german_germantown_farmers";
                case World.Swedish:return id=="swedish_settlers_1"||id=="swedish_carolean_company_2"||
                    id=="swedish_julita_cannon_2"||id=="card_swedish_engelsberg";
                case World.Japanese:return id=="japanese_orchard_food_1"||id=="japanese_ashigaru_company_2"||
                    id=="japanese_yumi_detachment_2"||id=="card_japanese_heavenly_kami"||id=="japanese_renpeikan_dojo_3";
                case World.Chinese:return id=="chinese_beijing_timber_1"||id=="chinese_frontier_settlers_1"||
                    id=="chinese_chu_ko_nu_2"||id=="chinese_standard_army_endurance_2";
                case World.Indian:return id=="indian_delhi_timber_1"||id=="indian_settlers_1"||
                    id=="indian_sepoy_company_2"||id=="indian_gurkha_rifles_2"||id=="indian_sacred_herd_2";
                case World.Russian:return id=="russian_neva_timber_1"||id=="russian_settler_family_1"||
                    id=="russian_strelet_company_2"||id=="russian_cossack_patrol_2";
                case World.Hausa:return id=="hausa_kano_timber_1"||id=="hausa_herd_1"||
                    id=="hausa_fulani_bows_2"||id=="hausa_raider_patrol_2";
                case World.Ethiopian:return id=="ethiopian_gondar_timber_1"||id=="ethiopian_highland_settlers_1"||
                    id=="ethiopian_gascenya_2"||id=="ethiopian_shotel_company_2";
                case World.Lakota:return id=="lakota_lodge_timber_1"||id=="lakota_camp_settlers_1"||
                    id=="lakota_bison_herd_4"||id=="lakota_bow_riders_2";
                case "malta":return id is "malta_birgu_timber_1" or "malta_warden_detachment_2" or
                    "malta_dockwrights_2" or "malta_medical_detail_3";
                case World.Italian:return id is "italian_genoa_timbers_1" or "italian_loggia_grant_2" or
                    "italian_billmen_2" or "italian_condotta_3";
                case World.Aztec:return id is "aztec_lake_timber_1" or "aztec_lodge_guard_2" or
                    "aztec_shore_bows_2" or "aztec_shieldwork_2" or "aztec_sappers_3";
                case World.Haudenosaunee:return id is "haud_elm_timbers_1" or "haud_trade_goods_2" or
                    "haud_stockade_guard_2" or "haud_forest_bows_2" or "haud_woodland_drill_3";
                case World.Poland:return id is "pl_sown_fields" or "pl_winged_banner" or "pl_commons_tally" or "pl_yard_families" or "pl_county_standards" or "pl_frontier_muster";
                case World.Denmark:return id is "dk_coastal_timber_1" or "dk_strait_watch_2" or "dk_fjord_patrol_2" or "dk_market_ledgers_3";
                case World.Mexico:return id is "mx_ranch_timbers_1" or "mx_valley_settlers_1" or "mx_garrison_2" or "mx_rifle_company_3";
                case World.UnitedStates:return id is "usa_river_lumber_1" or "usa_farm_families_1" or
                    "usa_federal_regulars_2" or "usa_border_patrol_3";
                case World.Inca:return id is "inca_valley_timber_1" or "inca_tambo_supply_2" or
                    "inca_pass_guard_2" or "inca_pass_drill_2" or "inca_masonry_crew_3" or
                    World.IncaReedPatrol or World.IncaRidgeworksCard or World.IncaRavineCompany;
                case "wayfarer":return id=="wayfarer_cargo_wagons"||id=="card_wayfarer_cargo_bonds"||id=="wayfarer_escort_patrol";
                case "highland":return id=="card_highland_standard_jigs"||id=="highland_engineer_team"||id=="highland_culverin_battery";
                default:return false;
            }
        }
        public static string Validate(RuleCatalog rules,string civilization,IList<string> deck)
        {
            if(deck==null||deck.Count==0||deck.Count>rules.deckCapacity)return "Choose 1–"+rules.deckCapacity+" cards";
            var unique=new HashSet<string>();foreach(var id in deck)
            {
                var c=rules.Card(id);if(c==null)return "Unknown card";if(!unique.Add(id))return "Duplicate card";
                if(!CardAllowed(rules,civilization,c))return "Card or reward unavailable to this civilization";
            }
            return "";
        }
    }
}
