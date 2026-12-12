using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Indian = "indian", IndianVillager = "indian_villager";
        public const string SacredField = "sacred_field", SacredCow = "sacred_cow";
        public const float SacredFieldRadius = 9, SacredCowXpPerSecond = .12f;

        private void InitializeIndianForestry(PlayerState player)
        {
            if (player.civilization != Indian) return;
            ApplyTechnology(player.id, "indian_forestry_tools");
            ApplyTechnology(player.id, "indian_timber_contracts");
        }

        private EntityDef DelhiShipmentSettler(int player, CardDef card)
        {
            if (P(player)?.civilization != Indian || card == null || IndependenceActive || WorkerSourcesClosed(player))
                return null;
            var cargo = Rules.Entity(card.unit);
            if (cargo != null && (cargo.waterborne || (cargo.tags & Tags.Villager) != 0)) return null;
            var worker = Rules.Entity(IndianVillager);
            return worker != null && UnitLimitReason(player, worker, 1) == "" ? worker : null;
        }

        public float SacredCowXpRate(EntityState cow)
        {
            if (cow == null || !cow.Alive || !cow.Complete || cow.garrisonedIn != 0 || cow.def.id != SacredCow ||
                !IsPlayerActive(cow.owner) || Players[cow.owner].civilization != Indian || IndependenceActive)
                return 0;

            if(CowAtCaravanserai(cow,TraditionSite(cow.owner)))return 0;
            foreach (var field in Entities)
                if (field.owner == cow.owner && field.def.id == SacredField && field.Alive && field.Complete &&
                    (field.position - cow.position).sqrMagnitude <= SacredFieldRadius * SacredFieldRadius &&
                    DryResourceConnection(field.position, cow.position))
                    return SacredCowXpPerSecond;

            return 0;
        }

        private void TickSacredCow(EntityState cow, float dt)
        {
            if (dt <= 0 || SacredCowXpRate(cow) == 0) return;

            // Keep fractions of eligible seconds across saves and emit XP in whole-second
            // batches. Time spent outside an active field never accrues credit.
            float eligibleSeconds = cow.nextEconomyLog + dt;
            float paidSeconds = Mathf.Floor(eligibleSeconds + .0001f);
            cow.nextEconomyLog = Mathf.Max(0, eligibleSeconds - paidSeconds);
            if (paidSeconds > 0)
                AwardXp(cow.owner, paidSeconds * SacredCowXpPerSecond, cow.id, "Sacred Cow grazing");
        }
    }
}
