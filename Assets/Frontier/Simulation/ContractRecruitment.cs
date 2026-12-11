using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        public const string Saloon = "frontier_saloon";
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
            "coast" or "river" or "france" or "ottoman" or Portuguese or Spanish or German or Swedish or Russian or
                "malta" or Denmark or Poland => BritishTavern,
            _ => null
        };

        public static bool IsContractHouse(string id) => id is BritishTavern or Saloon;

        public static bool IsContractTroop(string id) => id is RoadCarbineer or BorderRider or WharfPistolier or
            TidewayScout or SwissHalberdier or ForestRifleman or CarpathianDragoon or SavoyardLancer or RhineFieldGun;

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

        static bool IsListedContract(string id, string producer, string map, string[] draw)
        {
            bool tideway = producer == BritishTavern && IsTidewayMap(map);
            return id switch
            {
                RoadCarbineer or BorderRider => !tideway,
                WharfPistolier or TidewayScout => tideway,
                _ => Array.IndexOf(draw, id) >= 0
            };
        }

        bool ContractEntityAvailable(int player, EntityDef definition)
        {
            string house = ContractHouseFor(Players[player].civilization);
            if (IsContractHouse(definition.id))
                return house == definition.id && (definition.id != BritishTavern ||
                    string.IsNullOrEmpty(definition.civilization) || HasBlackWatch(player));
            if (!IsContractTroop(definition.id)) return true;
            return house != null && IsListedContract(definition.id, house, MapId, publicContracts);
        }

        public IEnumerable<EntityDef> ContractRoster(int player)
        {
            var state = P(player);
            string house = ContractHouseFor(state?.civilization);
            if (house == null || Rules.Entity(house) is not EntityDef building || !EntityAvailable(player, building)) yield break;
            bool tideway = house == BritishTavern && IsTidewayMap(MapId);
            var foot = Rules.Entity(tideway ? WharfPistolier : RoadCarbineer);
            var mounted = Rules.Entity(tideway ? TidewayScout : BorderRider);
            if (foot != null) yield return foot;
            if (mounted != null) yield return mounted;
            foreach (string id in publicContracts)
                if (Rules.Entity(id) is EntityDef contract) yield return contract;
            if (HasBlackWatch(player) && Rules.Entity(BlackWatchHighlander) is EntityDef highlander) yield return highlander;
        }

        public string ContractHouseLimitReason(int player, string id) =>
            IsContractHouse(id) && Entities.Exists(site => site.owner == player && site.Alive && site.def.id == id)
                ? (id == Saloon ? "Saloon" : "Tavern") + " limit reached" : "";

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
