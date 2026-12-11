using System;

namespace Frontier
{
    public partial class World
    {
        public const string ReservoirGardens="routes_dry_beds";
        public const string RelayCouriers="routes_relay_express";
        public const string RoadStations="routes_road_stations";

        internal static bool RemoveRegionalShipmentRules(RuleCatalog rules)
        {
            if(rules.Tech(ReservoirGardens)==null)return false;
            rules.cards=Array.FindAll(rules.cards,card=>!card.id.StartsWith("routes_",StringComparison.Ordinal));
            rules.techs=Array.FindAll(rules.techs,tech=>!tech.id.StartsWith("routes_",StringComparison.Ordinal));
            return true;
        }
    }
}
