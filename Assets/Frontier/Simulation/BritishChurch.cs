using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string GloriousRevolutionCard = "card_coast_glorious_revolution";
        public const string GloriousRevolutionTechnology = "coast_glorious_revolution";
        public const string RogersRangersTechnology = "coast_rogers_rangers";
        public const string QueensRangersTechnology = "coast_queens_rangers";
        public const string ThinRedLineTechnology = "coast_thin_red_line";
        public const string BlackWatchTechnology = "coast_black_watch";
        public const string BlackWatchHighlander = "black_watch_highlander";
        public const string BritishTavern = "tavern";
        const int RogersRangerCount = 5, QueensRangerCount = 30, BlackWatchCount = 8;
        const float BlackWatchRegeneration = .0015f;

        public static bool IsBritishChurchResearch(string id) =>
            id is RogersRangersTechnology or QueensRangersTechnology or ThinRedLineTechnology or BlackWatchTechnology;

        public bool HasBritishChurchCharter(int player) =>
            P(player)?.technologies.Contains(GloriousRevolutionTechnology) == true;

        bool HasBlackWatch(int player) => P(player)?.technologies.Contains(BlackWatchTechnology) == true;

        static bool CanHaveBritishRangers(string[] technologies) =>
            Array.IndexOf(technologies, BritishRangersTechnology) >= 0 ||
            Array.IndexOf(technologies, RogersRangersTechnology) >= 0;

        void CompleteBritishChurchReform(PlayerState player, string technology)
        {
            string unit = BritishRanger;
            int count;
            switch (technology)
            {
                case RogersRangersTechnology:
                    ConvertBritishLongbowmen(player, "Roger's Rangers converted the current Longbowmen");
                    count = RogersRangerCount;
                    break;
                case QueensRangersTechnology:
                    ApplyTechnology(player.id, VeteranLongbow);
                    RefundSupersededBritishResearch(player, VeteranLongbow);
                    count = QueensRangerCount;
                    break;
                case BlackWatchTechnology:
                    unit = BlackWatchHighlander;
                    count = BlackWatchCount;
                    break;
                default:
                    return;
            }
            player.rewards.Add(new RewardJob { unit = unit, count = count });
            Emit("BritishChurchMuster", player.id, 0, Rules.Tech(technology).name, count);
        }

        static string ChurchRewardTechnology(RewardJob reward)
        {
            if (reward?.unit == BlackWatchHighlander) return BlackWatchTechnology;
            if (reward?.unit != BritishRanger) return null;
            return reward.count switch
            {
                RogersRangerCount => RogersRangersTechnology,
                QueensRangerCount => QueensRangersTechnology,
                _ => null
            };
        }

        public string RewardSourceName(RewardJob reward) =>
            Rules.Card(reward.shipmentSource)?.name ?? Rules.Tech(ChurchRewardTechnology(reward) ?? reward.technology)?.name ?? "Governor";

        void RegenerateBlackWatch(EntityState unit, float dt)
        {
            if (!HasBlackWatch(unit.owner) || unit.orders.Count != 0 || unit.position != unit.previousPosition ||
                unit.fireAt >= 0 || Time < unit.healingBlockedUntil) return;
            float maximum = MaxHp(unit);
            if (unit.hp < maximum)
                unit.hp = Mathf.Min(maximum, unit.hp + maximum * BlackWatchRegeneration * dt);
        }
    }
}
