using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        public const string HausaBakwai="hausa_bakwai";
        public const string BanzaBakwai="hausa_banza_bakwai";
        public const string KingdomBuilder="hausa_kingdom_builder";
        private const int BanzaBuilderCount=3;
        private static readonly string[] KingdomProjects={"town",HausaPalace,HausaUniversity};

        private static bool IsHausaExpansionResearch(string id)=>id is HausaBakwai or BanzaBakwai;

        public int HausaTownLimit(int player)
        {
            var state=P(player);
            if(state?.civilization!=Hausa||Rules.Tech(HausaBakwai)==null)return int.MaxValue;
            int ordinary=state.age>=3?3:1;
            return ordinary+(state.technologies.Contains(HausaBakwai)?3:0);
        }

        public string HausaCivicBuildingLimitReason(int player,string definition)
        {
            int limit=definition switch
            {
                HausaUniversity when UniversityDistrictsEnabled=>UniversityLimit(player),
                "town"=>HausaTownLimit(player),
                _=>int.MaxValue
            };
            return limit!=int.MaxValue&&UnitCountIncludingProduction(player,definition)>=limit?
                Rules.Entity(definition).name+" limit reached ("+limit+")":"";
        }

        private static bool CanReceiveKingdomBuilder(string civilization,ICollection<string> technologies)
            =>civilization==Hausa&&(HasAlliance(technologies,HausaHomeCharter)||technologies.Contains(BanzaBakwai));

        private bool TryDeliverKingdomBuilders(PlayerState player,RewardJob reward)
        {
            if(reward.technology!=BanzaBakwai)return false;
            var builder=Rules.Entity(KingdomBuilder);
            int limit=UnitLimit(player.id,builder);
            if(UnitCountIncludingProduction(player.id,KingdomBuilder)+reward.count>limit)
            {reward.waiting=builder.name+" limit reached ("+limit+")";return true;}
            var receiver=FindReceiver(player.id);
            if(receiver==null){reward.waiting="Kingdom Builders need a completed land receiver";return true;}
            if(!FindSpawnPositions(receiver,reward.count,builder.radius,out var points,null,0,sameDryLand:true))
            {reward.waiting="Clear room for the Kingdom Builders";return true;}
            foreach(var point in points)Spawn(KingdomBuilder,player.id,point);
            player.rewards.Remove(reward);
            Emit("BanzaBuildersArrived",player.id,receiver.id,"Kingdom Builders arrived",reward.count);
            return true;
        }

        internal static bool RemoveHausaExpansionRules(RuleCatalog rules)
        {
            if(rules.Tech(HausaBakwai)==null)return false;
            rules.entities=Array.FindAll(rules.entities,definition=>definition.id!=KingdomBuilder);
            rules.techs=Array.FindAll(rules.techs,technology=>technology.id is not (HausaBakwai or BanzaBakwai));
            return true;
        }
    }
}
