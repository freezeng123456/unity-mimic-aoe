using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Galleass = "italian_galleass";
        public const string GalleassSopracomito = "italian_galleass_sopracomito";
        public const string GalleassRoundelDrill = "italian_galleass_roundel_drill";
        internal const float GalleassRechargeSeconds = 60;
        private const float RamContact = 1.35f, RamDamage = 220, RamTimeout = 18;
        private const int RoundelGuns = 16;
        private const float RoundelRadius = 1.35f, RoundelDamage = 44, RoundelSpeed = 31;
        private const float RoundelRange = 22, RoundelRangeUpgrade = 3;
        private const float RoundelSector = 360f / RoundelGuns;

        public float GalleassAbilityRecharge(int player) =>
            GalleassRechargeSeconds * (P(player)?.technologies.Contains(GalleassSopracomito) == true ? .5f : 1f);

        public float GalleassRoundelRange(int player) =>
            RoundelRange + (P(player)?.technologies.Contains(GalleassRoundelDrill) == true ? RoundelRangeUpgrade : 0);

        internal static bool IsGalleassRamming(EntityState ship) =>
            ship?.orders.Count > 0 && ship.orders.Peek().kind == OrderKind.GalleassRam;

        public string GalleassAbilityReason(int player, EntityState ship, bool roundel)
        {
            if (ship == null || ship.def.id != Galleass || ship.owner != player || !ship.Alive || !ship.Complete ||
                ship.garrisonedIn != 0 || P(player)?.civilization != Italian || !Layout.HasWater || !IsWater(ship.position))
                return "Select your completed Galleass in navigable water";
            if (Players[player].age < 2) return "Galleass abilities require Age II";
            if (TreatyActive || CeasefireActive) return "Naval abilities are unavailable during a truce";
            if (IsTrainingTransportRecruiting(ship)) return TrainingTransportAnchored(ship);
            if (IsGalleassRamming(ship)) return "Galleass is approaching for a ram";
            float readyAt = roundel ? ship.galleassRoundelReadyAt : ship.galleassRamReadyAt;
            if (readyAt > Time) return roundel ? "Roundel is recharging" : "Ram is recharging";
            if (ship.orders.Count > 0 && ship.orders.Peek().kind is OrderKind.Disembark or OrderKind.DockRepair ||
                TransportReservations(ship) > 0) return "Finish the harbor or troop transfer order first";
            return "";
        }

        public string GalleassRamTargetReason(int player, EntityState ship, EntityState target)
        {
            string reason = GalleassAbilityReason(player, ship, false);
            if (reason != "") return reason;
            return ValidGalleassRamTarget(ship, target) ? "" : "Choose a visible hostile ship";
        }

        private bool ValidGalleassRamTarget(EntityState ship, EntityState target) =>
            target != null && target.Alive && target.Complete && target.garrisonedIn == 0 &&
            target.def.waterborne && target.def.kind == EntityKind.Unit && target.owner >= 0 &&
            IsWater(target.position) && IsHostileTarget(ship.owner, target) && Observes075(ship, target);

        private CommandResult BeginGalleassRam(GameCommand command)
        {
            var ship = command.actors.Length == 1 ? Get(command.actors[0]) : null;
            var target = Get(command.target);
            string reason = GalleassRamTargetReason(command.player, ship, target);
            if (reason != "") return CommandResult.Fail(reason);
            SetNavalOrder(ship, new UnitOrder(OrderKind.GalleassRam, target.position, target.id));
            Emit("GalleassRamOrdered", ship.owner, ship.id, "Galleass closing for a ram", 0, target.id);
            return CommandResult.Ok("Galleass closing for a ram");
        }

        private void TickGalleassRam(EntityState ship, UnitOrder order, float dt)
        {
            var target = Get(order.target);
            order.elapsed = Mathf.Min(RamTimeout, order.elapsed + dt);
            if (order.elapsed >= RamTimeout || !ValidGalleassRamTarget(ship, target))
            {
                FinishGalleassRam(ship, "Ram cancelled");
                return;
            }

            var delta = target.position - ship.position;
            bool clear = WaterNavigation.ClearLine(ship.position, target.position, 0);
            if (EdgeDistance(ship, target) > RamContact || !clear)
            {
                float distance = ship.def.radius + target.def.radius + RamContact * .7f;
                var approach = clear ? target.position - delta.normalized * distance : target.position;
                MoveTowardsTarget(ship, approach, dt, .16f);
                ship.status = "Closing for ram";
                return;
            }

            ship.facing = delta.sqrMagnitude > .001f ? delta.normalized : ship.facing;
            ship.galleassRamReadyAt = Time + GalleassAbilityRecharge(ship.owner);
            ship.attackReadyAt = Mathf.Max(ship.attackReadyAt, Time + .65f);
            var impact = target.position;
            var nearbyShips = new List<EntityState>();
            foreach (var other in Nearby(impact, 2))
                if (other.id != target.id && other.def.waterborne && other.def.kind == EntityKind.Unit &&
                    other.owner >= 0 && (impact - other.position).sqrMagnitude <= 4)
                    nearbyShips.Add(other);
            ApplyDamage(target, RamDamage, DamageKind.Siege, ship.owner, ship.id);
            foreach (var other in nearbyShips)
                ApplyDamage(other, RamDamage * .4f, DamageKind.Siege, ship.owner, ship.id);
            Emit("GalleassRamImpact", ship.owner, ship.id, "Galleass ram struck", RamDamage, target.id, impact);
            FinishGalleassRam(ship, "Recovering from ram");
        }

        private void FinishGalleassRam(EntityState ship, string status)
        {
            ship.orders.Dequeue();
            InvalidateCommandPath(ship);
            ship.status = status;
        }

        private CommandResult LaunchGalleassRoundel(GameCommand command)
        {
            var ship = command.actors.Length == 1 ? Get(command.actors[0]) : null;
            string reason = GalleassAbilityReason(command.player, ship, true);
            if (reason != "") return CommandResult.Fail(reason);

            float range = GalleassRoundelRange(ship.owner);
            var targets = new EntityState[RoundelGuns];
            foreach (var other in Nearby(ship.position, range))
            {
                if (!other.Alive || other.garrisonedIn != 0 || other.owner < 0 || other.def.kind == EntityKind.Resource ||
                    !IsHostileTarget(ship.owner, other) || !Observes075(ship, other)) continue;
                var delta = other.position - ship.position;
                float distance = delta.sqrMagnitude;
                if (distance > range * range || distance < .04f) continue;
                float angle = Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
                int slot = Mathf.RoundToInt(angle / RoundelSector + RoundelGuns) % RoundelGuns;
                if (targets[slot] == null || distance < (targets[slot].position - ship.position).sqrMagnitude)
                    targets[slot] = other;
            }

            ship.galleassRoundelReadyAt = Time + GalleassAbilityRecharge(ship.owner);
            ship.attackReadyAt = Mathf.Max(ship.attackReadyAt, Time + .65f);
            ship.fireAt = -1;
            float damage = RoundelDamage * (range > RoundelRange ? 1.25f : 1);
            for (int slot = 0; slot < RoundelGuns; slot++)
            {
                float angle = slot * RoundelSector * Mathf.Deg2Rad;
                var aim = targets[slot]?.position ?? ship.position + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * range;
                aim = new Vector2(Mathf.Clamp(aim.x, 0, 128), Mathf.Clamp(aim.y, 0, 128));
                Projectiles.Add(new ProjectileState
                {
                    galleassRoundel = true, source = ship.id, owner = ship.owner,
                    start = ship.position, end = aim, firedAt = Time,
                    hitAt = Time + RoundelFlightSeconds(ship.position, aim), kind = DamageKind.Siege,
                    baseKind = DamageKind.Siege, damage = damage, baseDamage = damage, splash = RoundelRadius
                });
            }
            Emit("GalleassRoundel", ship.owner, ship.id, "Galleass fired around the hull", RoundelGuns);
            return CommandResult.Ok("Roundel fired");
        }

        private static float RoundelFlightSeconds(Vector2 start, Vector2 end) =>
            Mathf.Max(.15f, Vector2.Distance(start, end) / RoundelSpeed);

        private void ResolveGalleassRoundel(ProjectileState shot)
        {
            if (!IsPlayerActive(shot.owner)) return;
            var victims = new List<EntityState>();
            foreach (var other in Nearby(shot.end, RoundelRadius))
                if (other.owner >= 0 && other.Alive && other.garrisonedIn == 0 && other.def.kind != EntityKind.Resource &&
                    IsHostileTarget(shot.owner, other) && (other.position - shot.end).sqrMagnitude <= RoundelRadius * RoundelRadius)
                    victims.Add(other);
            foreach (var other in victims)
                ApplyDamage(other, shot.damage, shot.kind, shot.owner, shot.source);
            Emit("Impact", shot.owner, shot.source, "Roundel impact", victims.Count, 0, shot.end);
        }

        private void ApplyGalleassSopracomito(int player)
        {
            foreach (var ship in Entities)
            {
                if (!ship.Alive || ship.owner != player || ship.def.id != Galleass) continue;
                if (ship.galleassRamReadyAt > Time) ship.galleassRamReadyAt = Time + (ship.galleassRamReadyAt - Time) * .5f;
                if (ship.galleassRoundelReadyAt > Time) ship.galleassRoundelReadyAt = Time + (ship.galleassRoundelReadyAt - Time) * .5f;
            }
        }

        private static bool ValidGalleassCooldown(float value, float time) =>
            SnapshotCodec.Finite(value) && value >= 0 && value <= time + GalleassRechargeSeconds + .001f;

        private static void ValidateGalleassRam(WorldSnapshot snapshot, RuleCatalog rules, EntitySnapshot source,
            UnitOrder order, Action<bool,string> require)
        {
            var target = Array.Find(snapshot.entities, entity => entity?.state?.id == order.target);
            var state = source.state;
            require(source.definition == Galleass && state.Alive && state.Complete && state.owner >= 0 &&
                snapshot.players[state.owner].state.civilization == Italian && state.garrisonedIn == 0 &&
                state.galleassRamReadyAt <= snapshot.time && source.orders[0] == order &&
                source.queue?.Length == 0 && order.elapsed >= 0 && order.elapsed < RamTimeout &&
                target != null && target.state.owner >= 0 && target.state.owner != state.owner &&
                rules.Entity(target.definition)?.waterborne == true, "Galleass ram order");
        }

        private static void ValidateGalleassRoundel(WorldSnapshot snapshot, ProjectileState shot, Action<bool,string> require)
        {
            var source = Array.Find(snapshot.entities, entity => entity?.state?.id == shot.source);
            bool upgraded = shot.damage == RoundelDamage * 1.25f;
            float range = RoundelRange + (upgraded ? RoundelRangeUpgrade : 0);
            require(source?.definition == Galleass && source.state.owner == shot.owner && shot.owner >= 0 &&
                snapshot.players[shot.owner].state.civilization == Italian && shot.target == 0 &&
                (!upgraded || Array.IndexOf(snapshot.players[shot.owner].technologies, GalleassRoundelDrill) >= 0) &&
                (upgraded || shot.damage == RoundelDamage) && shot.baseDamage == shot.damage &&
                shot.kind == DamageKind.Siege && shot.baseKind == DamageKind.Siege && shot.splash == RoundelRadius &&
                !shot.ridgeJavelin && !shot.incendiary && !shot.launchedGrenade && shot.siegeDamage == 0 &&
                SnapshotCodec.Finite(shot.start) && SnapshotCodec.Finite(shot.end) &&
                SnapshotCodec.Finite(shot.firedAt) && shot.firedAt >= 0 && shot.firedAt <= snapshot.time && shot.hitAt > snapshot.time &&
                (shot.end-shot.start).sqrMagnitude <= range*range+.01f &&
                Mathf.Abs(shot.hitAt-(shot.firedAt+RoundelFlightSeconds(shot.start,shot.end))) < .002f,
                "Galleass roundel projectile");
        }

        internal static bool RemoveGalleassRules(RuleCatalog rules)
        {
            if (rules.Entity(Galleass) == null) return false;
            rules.entities = Array.FindAll(rules.entities, unit => unit.id != Galleass);
            rules.cards = Array.FindAll(rules.cards, card => card.unit != Galleass && card.tech is not (GalleassSopracomito or GalleassRoundelDrill));
            rules.techs = Array.FindAll(rules.techs, tech => tech.id is not (GalleassSopracomito or GalleassRoundelDrill));
            return true;
        }
    }
}
