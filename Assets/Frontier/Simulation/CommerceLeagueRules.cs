using System;
using System.Collections.Generic;
using System.Linq;

namespace Frontier
{
    public readonly struct CommerceLeagueRule
    {
        public readonly string Id;
        public readonly int Minutes,ScoreTarget;
        internal CommerceLeagueRule(string id,int minutes,int scoreTarget)
        {
            Id=id;
            Minutes=minutes;
            ScoreTarget=scoreTarget;
        }

        internal float Deadline=>ScoreTarget>0?float.PositiveInfinity:Minutes*60;
    }

    public partial class World
    {
        public static IReadOnlyList<CommerceLeagueRule> CommerceLeagueRules {get;}=Array.AsReadOnly(new[]
        {
            new CommerceLeagueRule("commerce_time_10",10,0),
            new CommerceLeagueRule(CommerceLeagueMode,CommerceLeagueSeconds/60,0),
            new CommerceLeagueRule("commerce_time_30",30,0),
            new CommerceLeagueRule("commerce_time_40",40,0),
            new CommerceLeagueRule("commerce_time_60",60,0),
            new CommerceLeagueRule("commerce_score_10000",0,10000),
            new CommerceLeagueRule("commerce_score_30000",0,30000),
            new CommerceLeagueRule("commerce_score_100000",0,100000),
            new CommerceLeagueRule("commerce_score_250000",0,250000),
            new CommerceLeagueRule("commerce_score_500000",0,500000),
            new CommerceLeagueRule("commerce_score_750000",0,750000)
        });
        private static readonly Dictionary<string,CommerceLeagueRule> commerceRulesById=
            CommerceLeagueRules.ToDictionary(rule=>rule.Id,StringComparer.Ordinal);

        public static bool TryCommerceLeagueRule(string id,out CommerceLeagueRule rule)
            =>commerceRulesById.TryGetValue(id??"",out rule);
    }
}
