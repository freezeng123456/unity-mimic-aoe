using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string AgraFort = "agra_fort", KarniMata = "karni_mata",
            CharminarGate = "charminar_gate", TowerOfVictory = "tower_of_victory",
            Caravanserai = "caravanserai", SepoyMansabdar = "sepoy_mansabdar";
        public const float KarniGatherRadius = 12, KarniGatherBonus = .10f,
            MansabdarRadius = 10, MansabdarAttackBonus = .12f,
            InspirationDuration = 20, InspirationCooldown = 150, InspirationAttackBonus = .15f;

        private static int IndianWonderBit(string id) => id switch
        {
            AgraFort => 1, KarniMata => 2, CharminarGate => 4, TowerOfVictory => 8, TajMahal => 16, _ => 0
        };

        private bool UsedIndianWonder(int player, string id) => IndianWonderBit(id) != 0 &&
            Entities.Exists(e => e.owner == player && e.def.id == id && e.ageWonderAge > 0 && e.Complete);

        private bool ActiveIndianWonder(EntityState wonder, string id) =>
            wonder != null && wonder.Alive && wonder.Complete && wonder.def.id == id &&
            IsPlayerActive(wonder.owner) && Players[wonder.owner].civilization == Indian;

        private float KarniGatherFactor(EntityState worker, EntityState resource)
        {
            if (!worker.Worker || worker.def.waterborne || resource.def.id.StartsWith("crate_", System.StringComparison.Ordinal)) return 1;
            var candidates = resolvingTick ? Nearby(worker.position, KarniGatherRadius) : Entities;
            foreach (var shrine in candidates)
                if (shrine.owner == worker.owner && ActiveIndianWonder(shrine, KarniMata) &&
                    (shrine.position - worker.position).sqrMagnitude <= KarniGatherRadius * KarniGatherRadius &&
                    DryResourceConnection(shrine.position, worker.position))
                    return 1 + KarniGatherBonus;
            return 1;
        }

        public float InspirationCooldownRemaining(EntityState tower) =>
            ActiveIndianWonder(tower, TowerOfVictory) ? Mathf.Max(0, tower.nextEconomyLog - Time) : 0;

        public float InspirationRemaining(EntityState tower) =>
            Mathf.Max(0, InspirationCooldownRemaining(tower) - (InspirationCooldown - InspirationDuration));

        private static bool CanReceiveInspiration(EntityState unit, int owner) =>
            unit.owner == owner && unit.Alive && unit.Military && unit.def.kind == EntityKind.Unit &&
            !unit.def.waterborne && unit.garrisonedIn == 0;

        public string InspirationReason(int player, EntityState tower)
        {
            if (!ActiveIndianWonder(tower, TowerOfVictory) || tower.owner != player)
                return "Select your completed Tower of Victory";
            if (InspirationCooldownRemaining(tower) > 0) return "Inspiration is recharging";
            return Entities.Exists(unit => CanReceiveInspiration(unit, player)) ? "" : "No active land troops";
        }

        private CommandResult UseInspiration(GameCommand command)
        {
            var tower = command.actors.Length == 1 ? Get(command.actors[0]) : null;
            string reason = InspirationReason(command.player, tower);
            if (reason != "") return CommandResult.Fail(reason);
            tower.nextEconomyLog = Time + InspirationCooldown;
            Emit("IndianInspiration", command.player, tower.id, "Land army inspired", InspirationDuration);
            return CommandResult.Ok("Land army inspired for 20 seconds");
        }

        private float IndianAttackBonus(EntityState unit)
        {
            if (P(unit.owner)?.civilization != Indian || !CanReceiveInspiration(unit, unit.owner)) return 0;

            float bonus = 0;
            if (unit.def.id == "sepoy")
            {
                var candidates = resolvingTick ? Nearby(unit.position, MansabdarRadius) : Entities;
                foreach (var officer in candidates)
                {
                    if (officer.def.id != SepoyMansabdar || !CanReceiveInspiration(officer, unit.owner) ||
                        (unit.position - officer.position).sqrMagnitude > MansabdarRadius * MansabdarRadius ||
                        !DryResourceConnection(officer.position, unit.position)) continue;
                    bonus = MansabdarAttackBonus;
                    break;
                }
            }
            foreach (var tower in Entities)
                if (tower.owner == unit.owner && tower.def.id == TowerOfVictory && InspirationRemaining(tower) > 0)
                    return bonus + InspirationAttackBonus;
            return bonus;
        }
    }
}
