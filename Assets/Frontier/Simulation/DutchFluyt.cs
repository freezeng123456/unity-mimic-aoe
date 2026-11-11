using System;

namespace Frontier
{
    public partial class World
    {
        public const string Fluyt = "fluyt";
        internal const string FluytAnchored = "Fluyt anchored for recruitment";

        internal static bool IsFluytRecruiting(EntityState ship) =>
            ship != null && ship.def.id == Fluyt && ship.queue.Count > 0;

        private static bool FluytCanTrain(EntityDef unit) =>
            unit != null && unit.kind == EntityKind.Unit && !unit.waterborne && !unit.revolutionary &&
            (string.IsNullOrEmpty(unit.civilization) || unit.civilization == "river") &&
            (unit.excludedCivilizations == null || Array.IndexOf(unit.excludedCivilizations, "river") < 0) &&
            (unit.producer == "barracks" && (unit.tags & Tags.Infantry) != 0 ||
             unit.producer == "stable" && (unit.tags & Tags.Cavalry) != 0);

        private string FluytRecruitmentReason(EntityState ship, EntityDef recruit, int count)
        {
            if (ship.orders.Count > 0 || TransportReservations(ship) > 0)
                return "Stop the Fluyt and finish boarding before recruiting";
            return FindShoreRecruitPositions(ship, count, recruit, out _) ?
                "" : "Moor beside a visible clear shore to recruit";
        }
    }
}
