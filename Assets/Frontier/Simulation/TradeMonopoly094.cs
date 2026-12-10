using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string TradeMonopolyMode = "trade_monopoly";
        private const int TradeMonopolyAge = 4;
        public static Cost TradeMonopolyCost => new Cost(300, 300, 300);
        public int TradeMonopolyRequiredPosts => TradeSockets.Count >= 2 ? TradeSockets.Count / 2 + 1 : 0;

        public int TradeMonopolyPosts(int player)
        {
            if (player < 0 || player >= Players.Length) return 0;
            int count = 0;
            foreach (var socket in TradeSockets)
            {
                var post = TradingPostAt(socket.entity);
                if (post != null && post.Complete && IsPlayerActive(post.owner) && AreAllies(player, post.owner)) count++;
            }
            return count;
        }

        private string TradeMonopolyAvailability()
        {
            if (HasScenario) return "Trade Monopoly is a standard skirmish objective";
            if (MaxAge < TradeMonopolyAge) return "Trade Monopoly requires an Age IV or V limit";
            if (TradeRoute.Length < 2 || TradeMonopolyRequiredPosts == 0) return "Requires at least two trade route sites";
            if (Layout.RequiresTransport) return "Trade Monopoly requires land access between the trade route sites";
            return "";
        }

        public string TradeMonopolyReason(int player, bool checkCost = true)
        {
            var state = MapObjective;
            if (state.mode != TradeMonopolyMode || state.status != "active" || IsMatchEnded) return "Trade Monopoly is unavailable";
            if (!IsPlayerActive(player)) return "Player is eliminated or resigned";
            if (state.player >= 0) return "A Trade Monopoly countdown is already running";
            if (Players[player].age < TradeMonopolyAge) return "Requires Age IV";
            int required = TradeMonopolyRequiredPosts;
            if (required == 0 || TradeMonopolyPosts(player) < required) return "Control " + required + " completed trade route posts";
            foreach (var socket in TradeSockets)
            {
                var post = TradingPostAt(socket.entity);
                if (post != null && !post.Complete && IsPlayerActive(post.owner) && AreAllies(player, post.owner))
                    return "Complete or cancel your team's trade post foundations first";
            }
            if (checkCost)
            {
                var balance = Players[player].resources;
                var cost = TradeMonopolyCost;
                if (balance.food < cost.food || balance.wood < cost.wood || balance.coin < cost.coin) return "Need " + cost;
            }
            return "";
        }

        private bool IsTradeMonopolyClaimant(int player)
        {
            var state = MapObjective;
            return state.mode == TradeMonopolyMode && state.status == "active" && state.player >= 0 && AreAllies(player, state.player);
        }

        private CommandResult StartTradeMonopoly(int player)
        {
            string reason = TradeMonopolyReason(player);
            if (reason != "") return CommandResult.Fail(reason);

            Pay(player, TradeMonopolyCost, 0, "Trade Monopoly");
            var state = MapObjective;
            state.player = player;
            state.progress = 0;
            state.nextProgressAt = 5;
            state.reason = "";
            PublicObjectiveEvent("MapTradeMonopolyStarted", player, "Trade Monopoly countdown started", ObjectiveDefinition(TradeMonopolyMode).holdSeconds);
            return CommandResult.Ok("Trade Monopoly countdown started");
        }

        private void TickTradeMonopoly(MapObjectiveDef definition, float dt)
        {
            var state = MapObjective;
            if (state.player < 0) return;

            int claimant = state.player;
            if (TradeMonopolyPosts(claimant) < TradeMonopolyRequiredPosts)
            {
                state.player = -1;
                state.progress = 0;
                state.nextProgressAt = 5;
                state.reason = "Trade majority lost";
                PublicObjectiveEvent("MapTradeMonopolyBroken", claimant, state.reason);
                return;
            }
            state.progress = Mathf.Min(definition.holdSeconds, state.progress + dt);
            if (state.progress + .0001f >= definition.holdSeconds)
            {
                state.progress = definition.holdSeconds;
                FinishMapObjective(claimant, "Trade Monopoly secured");
            }
            else if (state.progress >= state.nextProgressAt)
            {
                state.nextProgressAt = state.progress + 5;
                PublicObjectiveEvent("MapObjectiveProgress", claimant, "Trade Monopoly countdown", state.progress);
            }
        }

        internal bool EnemyTradeMonopolyActive(int player)
        {
            var state = MapObjective;
            return IsPlayerActive(player) && state.mode == TradeMonopolyMode && state.status == "active" &&
                state.player >= 0 && AreEnemies(player, state.player);
        }

        internal IEnumerable<EntityState> VisibleTradeMonopolyPosts(int player)
        {
            if (!EnemyTradeMonopolyActive(player)) yield break;
            foreach (var socket in TradeSockets)
            {
                var post = TradingPostAt(socket.entity);
                if (post != null && post.Complete && IsPlayerActive(post.owner) && AreAllies(MapObjective.player, post.owner) &&
                    IsVisible(player, post)) yield return post;
            }
        }

        public EntityState AiTradeMonopolyTarget(int player)
        {
            if (!EnemyTradeMonopolyActive(player)) return null;
            var origin = OpeningTownPosition(player);
            EntityState target = null;
            float distance = float.MaxValue;
            foreach (var post in VisibleTradeMonopolyPosts(player))
            {
                float candidate = (post.position - origin).sqrMagnitude;
                if (candidate >= distance) continue;
                target = post;
                distance = candidate;
            }
            return target;
        }

        private bool TryAiTradeMonopolyDestination(int player, out Vector2 destination)
        {
            destination = Vector2.zero;
            var state = MapObjective;
            if (state.player < 0) return false;
            var target = AiTradeMonopolyTarget(player);
            if (target != null)
            {
                destination = target.position;
                return true;
            }

            // The selected objective makes route locations public. Enemy
            // ownership is considered only after the post is actually visible.
            bool defending = AreAllies(player, state.player);
            Vector2 origin = OpeningTownPosition(player);
            float best = float.MaxValue;
            foreach (var socket in TradeSockets)
            {
                var site = Get(socket.entity);
                if (site == null) continue;
                var post = TradingPostAt(socket.entity);
                if (defending)
                {
                    if (post == null || !post.Complete || !IsPlayerActive(post.owner) || !AreAllies(player, post.owner)) continue;
                }
                else if (Fog.At(player, site.position) == VisibilityState.Visible) continue;

                float distance = (site.position - origin).sqrMagnitude;
                float score = defending ? -distance : distance;
                if (score >= best) continue;
                best = score;
                destination = site.position;
            }
            return best < float.MaxValue;
        }

        private static bool ValidTradeMonopolySnapshot(RuleCatalog rules, MapObjectiveState state, int winner, int[] teams)
        {
            var definition = Array.Find(rules.mapObjectives ?? Array.Empty<MapObjectiveDef>(), d => d?.id == TradeMonopolyMode);
            if (definition == null || !SnapshotCodec.Finite(definition.holdSeconds) || definition.holdSeconds <= 0 ||
                state.player < -1 || state.player >= teams.Length || state.target != 0 || state.escort != 0 || state.waypoint != 0 ||
                state.route.Length != 0 || state.center != Vector2.zero || state.contested || state.moving || state.enemyPlayer != -1 ||
                state.enemyProgress != 0 || !SnapshotCodec.Finite(state.elapsed) || state.elapsed < 0 ||
                !SnapshotCodec.Finite(state.progress) || state.progress < 0 || state.progress > definition.holdSeconds ||
                state.progress > state.elapsed + .001f || !SnapshotCodec.Finite(state.nextProgressAt) || state.nextProgressAt < 0)
                return false;
            if (state.player < 0 && state.progress != 0) return false;
            switch (state.status)
            {
                case "active": return winner == -1 && state.progress < definition.holdSeconds;
                case "won": return winner >= 0 && state.player >= 0 && teams[winner] == teams[state.player] &&
                    state.progress == definition.holdSeconds;
                case "ended": return winner != -1 && state.progress < definition.holdSeconds;
                default: return false;
            }
        }
    }
}
