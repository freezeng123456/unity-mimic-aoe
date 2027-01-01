using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        public const string Saloon = "frontier_saloon";
        public const string AsianMonastery = "asian_recruitment_monastery";
        public const string NativeEmbassy = "native_embassy";
        public const string EmbassyArmsTrade = "embassy_arms_trade";
        public const string PassSpearman = "contract_pass_spearman";
        public const string PassHorseArcher = "contract_pass_horse_archer";
        public const string SeafarerFirelock = "contract_seafarer_firelock";
        public const string CapturedSiegeMortar = "contract_captured_mortar";
        public const string RoadCarbineer = "contract_road_carbineer";
        public const string BorderRider = "contract_border_rider";
        public const string WharfPistolier = "contract_wharf_pistolier";
        public const string TidewayScout = "contract_tideway_scout";
        public const string SwissHalberdier = "contract_swiss_halberdier";
        public const string ForestRifleman = "contract_forest_rifleman";
        public const string CarpathianDragoon = "contract_carpathian_dragoon";
        public const string SavoyardLancer = "contract_savoyard_lancer";
        public const string RhineFieldGun = "contract_rhine_gun";

        const string LegacyTavernDescription =
            "Recruit Black Watch Highlanders for coin after researching The Black Watch. One Tavern per player.";

        static readonly string[] FortressContracts = { SwissHalberdier, ForestRifleman, CarpathianDragoon };
        static readonly string[] IndustrialContracts = { SavoyardLancer, RhineFieldGun };
        readonly string[] publicContracts;

        public static string ContractHouseFor(string civilization) => civilization switch
        {
            "usa" or Mexico => Saloon,
            Japanese or Chinese or Indian => AsianMonastery,
            Lakota or Haudenosaunee or Aztec or Inca => NativeEmbassy,
            Italian => ItalianLoggia,
            Hausa => HausaPalace,
            Ethiopian => EthiopianPalace,
            "coast" or "river" or "france" or "ottoman" or Portuguese or Spanish or German or Swedish or Russian or
                "malta" or Denmark or Poland => BritishTavern,
            _ => null
        };

        public static bool IsContractHouse(string id) =>
            id is BritishTavern or Saloon or AsianMonastery or NativeEmbassy or ItalianLoggia or HausaPalace or EthiopianPalace;

        public static bool HasTribalEmbassy(string civilization) => ContractHouseFor(civilization) == NativeEmbassy;

        static int ContractBuildingLimit(string id) => id == NativeEmbassy ? 3 : id is
            BritishTavern or Saloon or AsianMonastery ? 1 : 0;

        public static bool IsContractTroop(string id) => id is RoadCarbineer or BorderRider or WharfPistolier or
            TidewayScout or SwissHalberdier or ForestRifleman or CarpathianDragoon or SavoyardLancer or RhineFieldGun ||
            IsRegionalRecruitmentUnit(id) || IsAfricanIrregular(id) || id==SennarHorseman || IsCharteredCompany(id);

        static bool IsRegionalRecruitmentUnit(string id) =>
            id is PassSpearman or PassHorseArcher or SeafarerFirelock or CapturedSiegeMortar;

        // The public mercenary draws are shared by every eligible player and never
        // consume match RNG. Restore and LAN read the same seed and map identity.
        static string[] DrawPublicContracts(int seed, string map)
        {
            unchecked
            {
                uint key = 2166136261;
                foreach(char character in map) key = (key ^ character) * 16777619;
                key ^= (uint)seed;
                key = (key ^ (key >> 16)) * 0x7feb352du;
                key = (key ^ (key >> 15)) * 0x846ca68bu;
                key ^= key >> 16;
                int first = (int)(key % 3);
                int second = (first + 1 + (int)((key >> 8) % 2)) % 3;
                return new[] { FortressContracts[first], FortressContracts[second], IndustrialContracts[(key >> 16) % 2] };
            }
        }

        static bool IsTidewayMap(string map) => map is MapTopology.Tropical or MapTopology.Estuary or
            MapTopology.GeneratedDelta or MapTopology.GeneratedStrait or MapTopology.CoralIsles or MapTopology.PearlSound;

        static (string foot, string mounted) LocalRecruits(string producer, string map)
        {
            bool tideway = IsTidewayMap(map);
            if (producer == AsianMonastery) return (tideway ? SeafarerFirelock : PassSpearman, PassHorseArcher);
            if (tideway && producer is BritishTavern or ItalianLoggia) return (WharfPistolier, TidewayScout);
            return (RoadCarbineer, BorderRider);
        }

        static bool IsListedContract(string id, string producer, string map, string[] draw, bool embassyArms)
        {
            if (producer == null) return false;
            if (IsAfricanPalace(producer)) return IsPalaceMercenary(id,map,draw);
            if (producer == AfricanWatchTower) return IsAfricanIrregular(id);
            if (MapTopology.IsCaravanRegion(map) && producer is BritishTavern or AsianMonastery or ItalianLoggia)
                if(id is DesertBowman or DuneGuard or SennarHorseman)return true;
            var (foot, mounted) = LocalRecruits(producer,map);
            if (producer == NativeEmbassy) return embassyArms && (id == foot || id == mounted || id == CapturedSiegeMortar);
            return id == foot || id == mounted || Array.IndexOf(draw,id) >= 0;
        }

        static bool IsSavedContractOffer(RuleCatalog rules,string id,string producer,string map,string[] draw,bool embassyArms)
        {
            if(!AfricanRecruitmentEnabled(rules))
            {
                if(IsAfricanPalace(producer)||producer==AfricanWatchTower)return false;
                if(MapTopology.IsCaravanRegion(map)&&producer is BritishTavern or AsianMonastery or ItalianLoggia)
                {
                    var (foot,mounted)=LocalRecruits(producer,map);
                    return id==foot||id==mounted||Array.IndexOf(draw,id)>=0;
                }
            }
            return IsListedContract(id,producer,map,draw,embassyArms);
        }

        bool ContractEntityAvailable(int player, EntityDef definition)
        {
            var state = Players[player];
            string house = ContractHouseFor(state.civilization);
            if (definition.id == NativeEmbassy) return true;
            if (IsContractHouse(definition.id))
                return house == definition.id && (definition.id != BritishTavern ||
                    string.IsNullOrEmpty(definition.civilization) || HasBlackWatch(player));
            if (!IsContractTroop(definition.id)) return true;
            if (house == ItalianLoggia && Rules.Entity(AsianMonastery) == null) return false;
            if (IsAfricanPalace(house))
                return africanRecruitment && (IsAfricanIrregular(definition.id) ||
                    IsPalaceMercenary(definition.id,MapId,publicContracts));
            return IsSavedContractOffer(Rules,definition.id,house,MapId,publicContracts,state.technologies.Contains(EmbassyArmsTrade))||
                HasMercenaryLicense(Rules,state.civilization,state.technologies,definition.id);
        }

        public IEnumerable<EntityDef> ContractRoster(int player,string producer=null)
        {
            var state = P(player);
            if(state==null)yield break;
            string house = ContractHouseFor(state.civilization);
            if(producer==AfricanWatchTower&&africanRecruitment&&UsesInfluence(state.civilization))
            {
                foreach(string id in AfricanIrregulars)if(Rules.Entity(id) is EntityDef unit)yield return unit;
                yield break;
            }
            producer??=house;
            string license=FortressMercenaryContract(state.civilization);
            if(state.technologies.Contains(license))
                foreach(var charter in Rules.productionCharters)
                    if(charter!=null&&charter.technology==license&&charter.producer==producer&&
                        !IsSavedContractOffer(Rules,charter.unit,producer==house?house:null,MapId,publicContracts,false)&&
                        Rules.Entity(charter.unit) is EntityDef hire)yield return hire;
            if (producer!=house || house == null || Rules.Entity(house) is not EntityDef building || !EntityAvailable(player, building)) yield break;
            if(IsAfricanPalace(house))
            {
                foreach(string id in PalaceRoster(player))if(Rules.Entity(id) is EntityDef hire)yield return hire;
                yield break;
            }
            bool desert=africanRecruitment&&MapTopology.IsCaravanRegion(MapId)&&house is BritishTavern or AsianMonastery or ItalianLoggia;
            var (foot, mounted) = LocalRecruits(house,MapId);
            if(desert)
            {
                yield return Rules.Entity(DesertBowman);
                yield return Rules.Entity(DuneGuard);
            }
            if (Rules.Entity(foot) is EntityDef localFoot && EntityAvailable(player,localFoot)) yield return localFoot;
            if (Rules.Entity(mounted) is EntityDef localMounted && EntityAvailable(player,localMounted)) yield return localMounted;
            if (house == NativeEmbassy)
            {
                if (Rules.Entity(CapturedSiegeMortar) is EntityDef mortar && EntityAvailable(player,mortar)) yield return mortar;
                yield break;
            }
            foreach (string id in publicContracts)
                if (Rules.Entity(id) is EntityDef contract && EntityAvailable(player,contract)) yield return contract;
            if(desert&&Rules.Entity(SennarHorseman) is EntityDef horseman)yield return horseman;
            if (HasBlackWatch(player) && Rules.Entity(BlackWatchHighlander) is EntityDef highlander) yield return highlander;
        }

        public string ContractHouseLimitReason(int player, string id)
        {
            int limit = ContractBuildingLimit(id);
            return limit > 0 && Entities.FindAll(site => site.owner == player && site.Alive && site.def.id == id).Count >= limit
                ? Rules.Entity(id).name + " limit reached (" + limit + ")" : "";
        }

        internal static bool RemoveRegionalContractRules(RuleCatalog rules)
        {
            if (rules.Entity(AsianMonastery) == null) return false;
            rules.entities = Array.FindAll(rules.entities, unit => unit.id is not (AsianMonastery or NativeEmbassy) &&
                !IsRegionalRecruitmentUnit(unit.id));
            rules.techs = Array.FindAll(rules.techs, tech => tech.id != EmbassyArmsTrade);
            return true;
        }

        internal static bool RemoveContractRecruitmentRules(RuleCatalog rules)
        {
            if (rules.Entity(Saloon) == null) return false;
            rules.entities = Array.FindAll(rules.entities, unit => unit.id != Saloon && !IsContractTroop(unit.id));
            if (rules.Entity(BritishTavern) is EntityDef tavern)
            {
                tavern.description = LegacyTavernDescription;
                tavern.civilization = "coast";
            }
            return true;
        }
    }
}
