using System;

namespace Frontier
{
    public partial class World
    {
        public const string BerberaSeaport="ethiopian_berbera_seaport";
        public const string SomaliCoinage="ethiopian_somali_coinage";

        public bool HasSomaliAlliance(int player)=>P(player) is PlayerState p&&p.civilization==Ethiopian&&
            HasAlliance(p.technologies,EthiopianSomaliAlliance);

        public bool BerberaFishingBonus(int player)=>!IndependenceActive&&Layout.HasWater&&HasSomaliAlliance(player)&&
            Players[player].technologies.Contains(BerberaSeaport);

        public bool CanSelectTradeInfluence(int player)=>AllowsTradeInfluence(Rules,P(player)?.civilization,TradeRouteTier,IndependenceActive);

        static bool AllowsTradeInfluence(RuleCatalog rules,string civilization,int stage,bool independence)=>
            !independence&&stage>=1&&UsesInfluence(civilization)&&rules.Tech(SomaliCoinage)!=null;

        static bool SomaliEconomyResearch(string technology)=>technology is BerberaSeaport or SomaliCoinage;

        static bool ValidSomaliResearchOwner(RuleCatalog rules,PlayerSnapshot owner,string technology,bool water)=>
            rules.Tech(technology)!=null&&owner.state.civilization==Ethiopian&&owner.state.age>=2&&
            HasAlliance(owner.technologies,EthiopianSomaliAlliance)&&(technology!=BerberaSeaport||water);

        private void QueueBerberaFishingBoat(PlayerState owner)
        {
            // Keep one launch queue when a port is absent or full for several deliveries.
            var waiting=owner.rewards.Find(job=>job.technology==BerberaSeaport&&job.unit=="fishing_boat");
            if(waiting!=null)waiting.count++;
            else owner.rewards.Add(new RewardJob{technology=BerberaSeaport,unit="fishing_boat",count=1});
        }

        internal static bool RemoveSomaliEconomyRules(RuleCatalog rules)
        {
            if(rules.Tech(SomaliCoinage)==null)return false;
            rules.techs=Array.FindAll(rules.techs,technology=>!SomaliEconomyResearch(technology.id));
            return true;
        }
    }
}
