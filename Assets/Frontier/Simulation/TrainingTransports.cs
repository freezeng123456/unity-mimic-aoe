using System;

namespace Frontier
{
    public partial class World
    {
        public const string Fluyt = "fluyt";
        public const string PortugueseGalleon = "portuguese_galleon";

        internal static string TrainingTransportFor(string civilization) => civilization switch
        {
            "river" => Fluyt,
            Portuguese => PortugueseGalleon,
            _ => ""
        };

        internal static bool IsTrainingTransport(string definition) => definition is Fluyt or PortugueseGalleon;

        internal static bool IsTrainingTransportRecruiting(EntityState ship) =>
            ship != null && IsTrainingTransport(ship.def.id) && ship.queue.Count > 0;

        private static string TrainingTransportAnchored(EntityState ship) => ship.def.name + " anchored for recruitment";

        private static bool TrainingTransportCanTrain(string civilization, EntityDef unit) =>
            unit != null && unit.kind == EntityKind.Unit && !unit.waterborne && !unit.revolutionary &&
            (string.IsNullOrEmpty(unit.civilization) || unit.civilization == civilization) &&
            (unit.excludedCivilizations == null || Array.IndexOf(unit.excludedCivilizations, civilization) < 0) &&
            (unit.producer == "barracks" && (unit.tags & Tags.Infantry) != 0 ||
             unit.producer == "stable" && (unit.tags & Tags.Cavalry) != 0);

        private string TrainingTransportRecruitmentReason(EntityState ship, EntityDef recruit, int count)
        {
            if (ship.orders.Count > 0 || TransportReservations(ship) > 0)
                return "Stop the " + ship.def.name + " and finish boarding before recruiting";
            return FindShoreRecruitPositions(ship, count, recruit, out _) ?
                "" : "Moor beside a visible clear shore to recruit";
        }

        internal static bool RemovePortugueseGalleonRules(RuleCatalog rules)
        {
            if (rules.Entity(PortugueseGalleon) == null) return false;
            rules.entities = Array.FindAll(rules.entities, unit => unit.id != PortugueseGalleon);
            return true;
        }
    }
}
