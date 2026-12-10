using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string TajMahal = "taj_mahal";
        public const string CeasefireAttackMessage = "Ceasefire is active. Rival attacks will resume when it ends.";
        public const float CeasefireDuration = 20, CeasefireCooldown = 180, CeasefireSpeedPenalty = .15f;

        // The Taj's saved cooldown receipt determines its active window even
        // after the building is destroyed. Cache the active cast for hot combat paths.
        private int ceasefireCaster = -1;
        private float ceasefireUntil;

        public bool CeasefireActive => Time < ceasefireUntil;
        public float CeasefireRemainingSeconds => Mathf.Max(0, ceasefireUntil - Time);
        public bool CeasefireBlocksAttack(int player, EntityState target) =>
            CeasefireActive && IsRivalCeasefirePair(player, target);

        private static float CeasefireExpiry(float cooldownReadyAt) =>
            cooldownReadyAt - (CeasefireCooldown - CeasefireDuration);

        public float CeasefireCooldownRemaining(int player)
        {
            float readyAt = 0;
            foreach (var taj in Entities)
                if (taj.owner == player && taj.def.id == TajMahal)
                    readyAt = Mathf.Max(readyAt, taj.nextEconomyLog);
            return Mathf.Max(0, readyAt - Time);
        }

        public string CeasefireReason(int player, EntityState taj)
        {
            if (!ActiveIndianWonder(taj, TajMahal) || taj.owner != player)
                return "Select your completed Taj Mahal";
            if (TreatyActive) return "The opening treaty is still active";
            if (CeasefireActive) return "A ceasefire is already active";
            if (CeasefireCooldownRemaining(player) > 0) return "Ceasefire is recharging";
            return "";
        }

        private CommandResult UseCeasefire(GameCommand command)
        {
            var taj = command.actors.Length == 1 ? Get(command.actors[0]) : null;
            string reason = CeasefireReason(command.player, taj);
            if (reason != "") return CommandResult.Fail(reason);

            taj.nextEconomyLog = Time + CeasefireCooldown;
            ceasefireCaster = taj.owner;
            ceasefireUntil = CeasefireExpiry(taj.nextEconomyLog);
            Projectiles.RemoveAll(projectile => projectile.galleassRoundel || IsRivalCeasefirePair(projectile.owner, Get(projectile.target)));
            burningArrows.RemoveAll(fire => IsRivalCeasefirePair(fire.owner, Get(fire.target)));
            foreach (var actor in Entities)
            {
                if(actor.hillsideWound.pulses>0&&IsRivalCeasefirePair(actor.hillsideWound.owner,actor))actor.hillsideWound=default;
                if (IsGalleassRamming(actor)) FinishGalleassRam(actor,"Ram cancelled");
                if (!actor.Alive || !IsRivalCeasefirePair(actor.owner, Get(actor.attackTarget))) continue;
                actor.fireAt = -1;
                actor.attackTarget = 0;
            }

            PublicCeasefireEvent("IndianCeasefire", command.player, "Ceasefire began", CeasefireDuration);
            return CommandResult.Ok("Rival attacks suspended for 20 seconds");
        }

        private bool IsRivalCeasefirePair(int player, EntityState target) =>
            target != null && AreEnemies(player, target.owner);

        private float CeasefireSpeedFactor(EntityState actor) =>
            CeasefireActive && actor.owner == ceasefireCaster && actor.Military ? 1 - CeasefireSpeedPenalty : 1;

        private void RestoreCeasefire()
        {
            ceasefireCaster = -1;
            ceasefireUntil = 0;
            foreach (var taj in Entities)
            {
                if (taj.def.id != TajMahal || CeasefireExpiry(taj.nextEconomyLog) <= Time) continue;
                ceasefireCaster = taj.owner;
                ceasefireUntil = CeasefireExpiry(taj.nextEconomyLog);
                return;
            }
        }

        private void ExpireCeasefire(float previousTime)
        {
            if (previousTime >= ceasefireUntil || Time < ceasefireUntil) return;
            PublicCeasefireEvent("IndianCeasefireEnded", ceasefireCaster, "Ceasefire ended", 0);
        }

        private void PublicCeasefireEvent(string kind, int player, string message, float duration)
        {
            // Announce the rule without publishing the location of a hidden Taj.
            var announcement = Emit(kind, player, 0, message, duration);
            announcement.visibilityMask = (1 << Players.Length) - 1;
        }
    }
}
