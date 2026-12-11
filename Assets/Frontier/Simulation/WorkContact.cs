using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        private const float WorkContactTolerance = .06f;

        private static bool UsesWorkContact(EntityState worker, EntityState target, OrderKind order)
        {
            if (worker.def.waterborne || (!worker.Worker&&worker.def.id!=FulaniArcher)) return false;
            if (order == OrderKind.Gather)
                return target.def.id is "tree" or "mine" or "berry";
            return worker.Worker&&(order == OrderKind.Build || order == OrderKind.Repair) &&
                (target.def.id is "house" or "town" || IsPalisade(target.def.id));
        }

        private static Vector2 WorkContactSurface(EntityState target, Vector2 position)
        {
            if (target.def.kind != EntityKind.Building) return target.position;
            Vector2 delta = position - target.position;
            return target.position + new Vector2(
                Mathf.Clamp(delta.x, -target.def.width * .5f, target.def.width * .5f),
                Mathf.Clamp(delta.y, -target.def.depth * .5f, target.def.depth * .5f));
        }

        internal bool TryPreferredWorkContact(EntityState worker, EntityState target, OrderKind order,
            Vector2 from, out Vector2 point)
        {
            point = from;
            if (!UsesWorkContact(worker, target, order)) return false;
            Vector2 surface = WorkContactSurface(target, from);
            Vector2 outward = from - surface;
            // Resource models have different visible surfaces. Mine rocks extend
            // farther from their origin than a tree trunk or a berry branch.
            float distance = target.def.id switch
            {
                "tree" => .96f,
                "mine" => 1.44f,
                "berry" => 1.24f,
                _ => .56f
            };
            distance = Mathf.Max(distance, worker.def.radius + .16f);
            if (outward.sqrMagnitude <= (distance + WorkContactTolerance) * (distance + WorkContactTolerance))
                return false;
            point = surface + outward.normalized * distance;
            return true;
        }

        private bool TryStepToWorkContact(EntityState worker, EntityState target, OrderKind order, float dt)
        {
            if (worker.shielded || Time < worker.shieldReadyAt) return false;
            if (order == OrderKind.Build && target.Complete) return false;
            if (order == OrderKind.Repair && (!target.Complete || target.hp >= MaxHp(target) - .01f))
                return false;
            if (!TryPreferredWorkContact(worker, target, order, worker.position, out var contact) ||
                InBridgeSteeringArea084(worker)) return false;

            Vector2 start = worker.position;
            Vector2 offset = contact - start;
            // Work remains available when a wall or another worker occupies
            // the preferred spot. Use the closest reachable point on this side.
            for (int division = 1; division <= 4; division *= 2)
            {
                Vector2 candidate = start + offset / division;
                if ((candidate - start).sqrMagnitude < WorkContactTolerance * WorkContactTolerance)
                    break;
                if (!MovementLineFree(worker, start, candidate) ||
                    !AllyMovementSegmentFree(worker, start, candidate)) continue;

                Vector2 next = Vector2.MoveTowards(start, candidate, Speed(worker) * dt);
                if (next == start) return false;
                CommitMovementPosition(worker, next);
                worker.path.Clear();
                worker.pathIndex = 0;
                worker.facing = (WorkContactSurface(target, next) - next).normalized;
                worker.status = "Approaching work position";
                return true;
            }
            return false;
        }

        private bool RepositioningForWork(EntityState worker, EntityState target, OrderKind order)
            => resolvingTick && UsesWorkContact(worker, target, order) &&
                (worker.position - worker.previousPosition).sqrMagnitude > .000001f;
    }
}
