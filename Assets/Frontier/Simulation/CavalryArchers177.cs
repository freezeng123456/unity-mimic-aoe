namespace Frontier
{
    public partial class World
    {
        public const string CavalryArcher = "cavalry_archer";
        public const string FlightArcheryTechnology = "ottoman_flight_archery";
        public const string AkincisTechnology = "ottoman_akincis";

        bool HasFlightArchery(EntityState unit) =>
            (unit.def.id is "azap" or CavalryArcher) &&
            P(unit.owner)?.technologies.Contains(FlightArcheryTechnology) == true;

        public float WeaponWindup(EntityState unit, bool melee) =>
            !melee && HasFlightArchery(unit) ? .20f : unit.def.windup;

        public float WeaponPeriod(EntityState unit, bool melee, EntityState target = null)
        {
            if (unit.def.id == CavalryArcher && target?.def.kind == EntityKind.Building)
                return 3;
            float period = AttackInterval(unit.def, melee);
            return !melee && unit.def.id == "azap" && HasFlightArchery(unit) ? period - .25f : period;
        }
    }
}
