using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        public const string HausaHomeCharter="hausa_home_charter";
        public const string KanoChronicle="hausa_kano_chronicle";
        public const string Arewa="hausa_arewa";
        public const string BayajiddaEpic="hausa_bayajidda_epic";

        private static readonly string[] HausaBuilderProjects=
            {HausaUniversity,"house",HausaMarket,"barracks","stable","dock","trade_post","tower"};

        public bool HasHausaHomeAlliance(int player)=>P(player) is PlayerState owner&&owner.civilization==Hausa&&
            owner.age>=2&&HasAlliance(owner.technologies,HausaHomeCharter);

        public bool HausaShipmentBuilder(int player)=>HasHausaHomeAlliance(player)&&P(player).technologies.Contains(KanoChronicle);

        private static bool HausaBuilderMayPlace(ICollection<string> technologies,string building)
            =>building==HausaUniversity||HasAlliance(technologies,HausaHomeCharter)&&
                (building!="tower"||technologies.Contains(Arewa));

        private static bool HausaHomeResearch(string tech)=>tech is KanoChronicle or Arewa or BayajiddaEpic;

        private static bool ValidHausaHomeResearch(RuleCatalog rules,PlayerSnapshot owner,string tech)
            =>rules.Tech(tech)!=null&&owner.state.civilization==Hausa&&owner.state.age>=2&&
                HasAlliance(owner.technologies,HausaHomeCharter)&&
                (tech!=Arewa||Array.IndexOf(owner.technologies,KanoChronicle)>=0);

        private static bool ValidHausaHomeReward(RuleCatalog rules,PlayerSnapshot owner,RewardJob reward)
            =>ValidHausaHomeResearch(rules,owner,reward.technology)&&Array.IndexOf(owner.technologies,reward.technology)>=0&&
                reward.crates.Equals(default(Cost))&&string.IsNullOrEmpty(reward.shipmentSource)&&reward.shipmentSender==0;

        private void QueueKanoBuilder(PlayerState owner)
        {
            var pending=owner.rewards.Find(reward=>reward.technology==KanoChronicle);
            if(pending==null)owner.rewards.Add(new RewardJob{unit=HausaBuilder,technology=KanoChronicle,count=1});
            else pending.count++;
        }

        private bool TryDeliverKanoBuilders(PlayerState owner,RewardJob reward)
        {
            if(reward.technology!=KanoChronicle)return false;
            var builder=Rules.Entity(HausaBuilder);
            var receiver=FindReceiver(owner.id);
            if(receiver==null)
            {reward.waiting="Kano Builders need a completed land receiver";return true;}
            // A full queue can outgrow the active wagon limit. Unload one at a
            // time so each new free slot can release the next shipment bonus.
            string limit=UnitLimitReason(owner.id,builder,1);
            if(limit!=""){reward.waiting=limit;return true;}
            if(!FindSpawnPositions(receiver,1,builder.radius,out var points,null,0,sameDryLand:true))
            {reward.waiting="Clear room for the Hausa Builder";return true;}
            var wagon=Spawn(HausaBuilder,owner.id,points[0]);
            reward.count--;
            if(reward.count==0)owner.rewards.Remove(reward);
            Emit("KanoBuilderArrived",owner.id,receiver.id,"Kano Chronicle delivered a Hausa Builder",1,wagon.id);
            return true;
        }

        private void AwardBuildingBounty(EntityState building)
        {
            if(building.def.buildXp>0&&P(building.owner)?.technologies.Contains(BayajiddaEpic)==true)
            {
                ChangeInfluence(building.owner,building.def.buildXp);
                Emit("BayajiddaBuildingInfluence",building.owner,building.id,building.def.name,building.def.buildXp);
            }
            else AwardXp(building.owner,building.def.buildXp,building.id,"Building completed");
        }

        internal static bool RemoveHausaHomeRules(RuleCatalog rules)
        {
            if(rules.Tech(HausaHomeCharter)==null)return false;
            var builder=rules.Entity(HausaBuilder);
            builder.description="Carries materials for one free University. Deploy on a clear visible site.";
            builder.time=20;
            builder.trainingLimit=0;
            builder.constructs=new[]{HausaUniversity};
            rules.Tech(HausaCharter).description="Open Kano Scholarships at the University.";
            rules.Tech(KanoScholarships).building=HausaUniversity;
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=HausaHomeCharter&&!HausaHomeResearch(tech.id));
            var opening=Array.Find(rules.ageChoices,choice=>choice.id=="african_colonial_hausa_alliance_2");
            opening.description="Establish a University and build up regional influence.";
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>choice.tech!=HausaHomeCharter);
            rules.productionCharters=Array.FindAll(rules.productionCharters,charter=>charter.unit!=HausaBuilder);
            return true;
        }
    }
}
