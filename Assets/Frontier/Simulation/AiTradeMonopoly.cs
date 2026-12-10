using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class AiArmyPlan072
    {
        const int TradeReliefEscortCount = 4;
        const int TradeReliefRouteBudget = 8;

        bool TryDispatchTradeRelief(List<EntityState> staged, List<EntityState> visibleEnemies)
        {
            if (!world.EnemyTradeMonopolyActive(player) || staged.Count <= TradeReliefEscortCount) return false;

            var post = TradeReliefPost(staged, visibleEnemies, out var gun);
            if (post == null) return false;
            var escorts = staged.FindAll(unit => !AiArmySiege105.IsSiegeGun(unit) && CanPursueTarget(unit, post));
            if (escorts.Count < TradeReliefEscortCount) return false;
            escorts.Sort((a, b) =>
            {
                int closer = (a.position - gun.position).sqrMagnitude.CompareTo((b.position - gun.position).sqrMagnitude);
                return closer == 0 ? a.id.CompareTo(b.id) : closer;
            });

            var actors = new int[TradeReliefEscortCount + 1];
            actors[0] = gun.id;
            for (int i = 0; i < TradeReliefEscortCount; i++) actors[i + 1] = escorts[i].id;
            if (!Send(new GameCommand { kind = CommandKind.Order, order = OrderKind.Attack, actors = actors, target = post.id }).accepted)
                return false;

            wave.Clear();
            wave.AddRange(actors);
            wave.Sort();
            guards.Clear();
            initialWaveSize = wave.Count;
            destination = post.position;
            tradeRelief = true;
            ChangePhase(AiArmyPhase072.March, "Assembled siege detachment responds to Trade Monopoly");
            world.Emit("AITradeMonopolyResponse", player, gun.id, "Attack a reachable claimant trade post", wave.Count, post.id, post.position);
            return true;
        }

        EntityState TradeReliefPost(List<EntityState> force, List<EntityState> visibleEnemies, out EntityState lead)
        {
            lead = null;
            var guns = force.FindAll(unit => AiArmySiege105.IsSiegeGun(unit) && unit.hp >= world.MaxHp(unit) * .4f);
            if (guns.Count == 0) return null;

            var choices = new List<(EntityState post, float cost)>();
            foreach (var post in world.VisibleTradeMonopolyPosts(player))
            {
                float distance = float.MaxValue;
                bool committed = false;
                foreach (var gun in guns)
                {
                    distance = Mathf.Min(distance, world.EdgeDistance(gun, post));
                    if (gun.orders.Count > 0 && gun.orders.Peek().kind == OrderKind.Attack && gun.orders.Peek().target == post.id)
                        committed = true;
                }
                float cost = distance + .024f * post.hp - (committed ? 10f : 0f);
                foreach (var enemy in visibleEnemies)
                {
                    if (IsArmedBuilding(enemy) && world.BuildingFootprintDistance(enemy.def, enemy.position, post.position) <= world.RangedRange(enemy) + 4)
                        cost += 24f;
                    else if (IsThreat(enemy) && (enemy.position - post.position).sqrMagnitude <= 14f * 14f)
                        cost += 4f;
                }
                choices.Add((post, cost));
            }

            choices.Sort((a, b) => a.cost != b.cost ? a.cost.CompareTo(b.cost) : a.post.id.CompareTo(b.post.id));
            int routes = TradeReliefRouteBudget;
            foreach (var (post, _) in choices)
            foreach (var gun in guns)
            {
                if (!CanPursueTarget(gun, post) || !AiArmySiege105.TryFiringPoint(world, gun, post, ref routes, out _)) continue;
                lead = gun;
                return post;
            }
            return null;
        }
    }
}
