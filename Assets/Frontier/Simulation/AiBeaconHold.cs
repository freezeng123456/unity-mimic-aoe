using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Frontier
{
    public sealed partial class AiArmyPlan072
    {
        const int BeaconGuardCount = 2;
        const float BeaconReliefHealth = .55f;
        const float BeaconGuardRadius = World.BeaconRadius - 1;

        bool OwnsBeacon => world.MapObjective.mode == World.BeaconHoldMode && world.MapObjective.player >= 0 &&
            world.AreAllies(player, world.MapObjective.player);

        bool HealthyBeaconGuard(EntityState unit) => unit.hp >= world.MaxHp(unit) * BeaconReliefHealth;

        bool InBeaconCircle(EntityState unit, float radius) =>
            (unit.position - world.MapObjective.center).sqrMagnitude <= radius * radius;

        void KeepBeaconGarrison(List<EntityState> returning, int needed)
        {
            if (!OwnsBeacon || needed <= 0) return;
            var staying = returning.Where(unit => world.CanContestBeacon(unit) && InBeaconCircle(unit, World.BeaconRadius))
                .OrderByDescending(HealthyBeaconGuard).ThenByDescending(unit => unit.hold).ThenBy(unit => unit.id)
                .Take(needed).ToArray();
            HoldBeaconGarrison(staying);
            returning.RemoveAll(unit => staying.Contains(unit));
        }

        void HoldBeaconGarrison(IEnumerable<EntityState> units)
        {
            var hold = units.Where(unit => !unit.hold).Select(unit => unit.id).ToArray();
            if (hold.Length > 0) Send(new GameCommand { kind = CommandKind.Order, order = OrderKind.Hold, actors = hold });
        }

        void DispatchBeaconArmy(List<EntityState> marching, List<EntityState> visibleEnemies,
            AiWaterEconomy water, Vector2 center, bool firstMarch)
        {
            var eligible = marching.FindAll(world.CanContestBeacon);
            int required = Mathf.Min(BeaconGuardCount, eligible.Count);
            bool Inside(Vector2 point) => (point - center).sqrMagnitude <= BeaconGuardRadius * BeaconGuardRadius;
            bool Approaching(EntityState unit) => unit.orders.Count > 0 && unit.orders.Peek().kind == OrderKind.Move &&
                Inside(unit.orders.Peek().point);

            // Do not release a wounded guard until a replacement has actually
            // reached the circle. Live positions and ordinary orders also make
            // the same assignments reconstructible after a save.
            var guardsInside = eligible.Where(unit => Inside(unit.position)).OrderByDescending(HealthyBeaconGuard)
                .ThenBy(AiArmySiege105.IsSiegeGun).ThenByDescending(unit => unit.hold).ThenBy(unit => unit.id)
                .Take(required).ToList();
            var assigned = new HashSet<int>(guardsInside.Select(unit => unit.id));
            HoldBeaconGarrison(guardsInside);

            int healthyInside = guardsInside.Count(HealthyBeaconGuard);
            int needed = required - healthyInside;
            if (needed > 0)
            {
                Vector2 approach = (center - Home).normalized;
                if (approach == Vector2.zero) approach = Vector2.up;
                var reserved = guardsInside.Select(unit => unit.position).ToList();
                int routes = 8;
                foreach (var unit in eligible.Where(unit => !Inside(unit.position) && (HealthyBeaconGuard(unit) || guardsInside.Count < required))
                    .OrderByDescending(HealthyBeaconGuard).ThenBy(AiArmySiege105.IsSiegeGun).ThenByDescending(Approaching)
                    .ThenBy(unit => (unit.position - center).sqrMagnitude).ThenBy(unit => unit.id))
                {
                    if (needed == 0) break;
                    Vector2 point;
                    if (Approaching(unit)) point = unit.orders.Peek().point;
                    else if (!TryBeaconEntry(unit, center, approach, reserved, ref routes, out point) ||
                        !Send(new GameCommand { kind = CommandKind.Order, order = OrderKind.Move, actors = new[] { unit.id }, point = point }).accepted)
                        continue;
                    assigned.Add(unit.id);
                    reserved.Add(point);
                    needed--;
                }
            }

            var remaining = marching.FindAll(unit => !assigned.Contains(unit.id));
            bool ownsBeacon = OwnsBeacon;
            if (ownsBeacon && healthyInside == required && required > 0)
            {
                var leaving = remaining.FindAll(unit => !HealthyBeaconGuard(unit));
                Dispatch(leaving, OrderKind.Move, hasStage ? stage : Home, water, holdAtStage: hasStage);
                remaining.RemoveAll(unit => !HealthyBeaconGuard(unit));
            }
            if (remaining.Count == 0) return;

            var rival = visibleEnemies.Where(enemy => IsThreat(enemy) && !enemy.def.waterborne &&
                    (enemy.position - center).sqrMagnitude <= (World.BeaconRadius + 7) * (World.BeaconRadius + 7))
                .OrderBy(enemy => (enemy.position - center).sqrMagnitude).ThenBy(enemy => enemy.id).FirstOrDefault();
            if (rival != null)
            {
                DispatchTarget(remaining, rival, water);
                return;
            }
            Vector2 sweep = center;
            if (ownsBeacon)
            {
                var enemySide = (world.OpeningTownPosition(world.FirstEnemyPlayer(player)) - center).normalized;
                sweep = world.Navigation.NearestWalkable(center + enemySide * (World.BeaconRadius + 3), .65f);
            }
            Dispatch(remaining, OrderKind.AttackMove, sweep, water, forceCommand: firstMarch);
        }

        bool TryBeaconEntry(EntityState unit, Vector2 center, Vector2 approach, List<Vector2> reserved,
            ref int routes, out Vector2 point)
        {
            Vector2 sideways = new Vector2(-approach.y, approach.x);
            for (int i = 0; i < 5; i++)
            {
                var candidate = i == 4 ? center : center - approach * (i < 2 ? 5.5f : 2.0f) + sideways * (i % 2 == 0 ? -3.3f : 3.3f);
                float spacing = unit.def.radius + 1.4f;
                if (reserved.Exists(other => (other - candidate).sqrMagnitude < spacing * spacing)) continue;
                if (!Reachable(unit.position, candidate, unit.def.radius, ref routes, out _)) continue;
                point = candidate;
                return true;
            }
            point = default;
            return false;
        }
    }
}
