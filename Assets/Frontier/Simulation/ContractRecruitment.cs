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
            "coast" or "river" or "france" or "ottoman" or Portuguese or Spanish or German or Swedish or Russian or
                "malta" or Denmark or Poland => BritishTavern,
            _ => null
        };

        public static bool IsContractHouse(string id) =>
            id is BritishTavern or Saloon or AsianMonastery or NativeEmbassy or ItalianLoggia;

        public static bool HasTribalEmbassy(string civilization) => ContractHouseFor(civilization) == NativeEmbassy;

        static int ContractBuildingLimit(string id) => id == NativeEmbassy ? 3 : id is
            BritishTavern or Saloon or AsianMonastery ? 1 : 0;

        public static bool IsContractTroop(string id) => id is RoadCarbineer or BorderRider or WharfPistolier or
            TidewayScout or SwissHalberdier or ForestRifleman or CarpathianDragoon or SavoyardLancer or RhineFieldGun ||
            IsRegionalRecruitmentUnit(id);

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
            MapTopology.GeneratedDelta or MapTopology.GeneratedStrait;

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
            var (foot, mounted) = LocalRecruits(producer,map);
            if (producer == NativeEmbassy) return embassyArms && (id == foot || id == mounted || id == CapturedSiegeMortar);
            return id == foot || id == mounted || Array.IndexOf(draw,id) >= 0;
        }

        bool ContractEntityAvailable(int player, EntityDef definition)
        {
            string house = ContractHouseFor(Players[player].civilization);
            if (definition.id == NativeEmbassy) return true;
            if (IsContractHouse(definition.id))
                return house == definition.id && (definition.id != BritishTavern ||
                    string.IsNullOrEmpty(definition.civilization) || HasBlackWatch(player));
            if (!IsContractTroop(definition.id)) return true;
            if (house == ItalianLoggia && Rules.Entity(AsianMonastery) == null) return false;
            return IsListedContract(definition.id,house,MapId,publicContracts,
                Players[player].technologies.Contains(EmbassyArmsTrade));
        }

        public IEnumerable<EntityDef> ContractRoster(int player)
        {
            var state = P(player);
            string house = ContractHouseFor(state?.civilization);
            if (house == null || Rules.Entity(house) is not EntityDef building || !EntityAvailable(player, building)) yield break;
            var (foot, mounted) = LocalRecruits(house,MapId);
            if (Rules.Entity(foot) is EntityDef localFoot && EntityAvailable(player,localFoot)) yield return localFoot;
            if (Rules.Entity(mounted) is EntityDef localMounted && EntityAvailable(player,localMounted)) yield return localMounted;
            if (house == NativeEmbassy)
            {
                if (Rules.Entity(CapturedSiegeMortar) is EntityDef mortar && EntityAvailable(player,mortar)) yield return mortar;
                yield break;
            }
            foreach (string id in publicContracts)
                if (Rules.Entity(id) is EntityDef contract && EntityAvailable(player,contract)) yield return contract;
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
