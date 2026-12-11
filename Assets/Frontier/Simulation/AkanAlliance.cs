using System;

namespace Frontier
{
    public partial class World
    {
        public const string AkanProspector="hausa_akan_prospector";
        public const string AkanGoldEconomy="hausa_akan_gold_economy";
        public const string AkanPalmOil="hausa_akan_palm_oil";

        public bool HasAkanAlliance(int player)=>P(player) is PlayerState owner&&owner.civilization==Hausa&&
            owner.age>=2&&HasAlliance(owner.technologies,HausaAkanAlliance);

        public bool AkanEmbassyReward(AgeChoiceDef choice)=>choice?.tech==HausaAkanAlliance&&
            choice.unit==HausaAkanMusketeer&&Rules.Tech(AkanGoldEconomy)!=null;

        private static bool AllianceEmbassyRecruit(string unit)=>unit==HausaAkanMusketeer||YorubaUnit(unit);
        private static bool AkanResearch(string tech)=>tech is AkanGoldEconomy or AkanPalmOil;

        private static bool CanProspectAkanGold(PlayerState owner)=>owner.age>=2&&
            CanReceiveAllianceBuilder(AkanProspector,owner.civilization,owner.technologies);

        private static bool ValidAkanOwner(PlayerSnapshot owner)=>owner.state.civilization==Hausa&&
            owner.state.age>=2&&HasAlliance(owner.technologies,HausaAkanAlliance);

        private static bool ValidAkanBuilderReward(RuleCatalog rules,PlayerSnapshot owner,RewardJob reward)
        {
            if(rules.Tech(AkanGoldEconomy)==null||!ValidAkanOwner(owner)||reward.count!=1||
                !reward.crates.Equals(default(Cost))||!string.IsNullOrEmpty(reward.shipmentSource)||reward.shipmentSender!=0)
                return false;
            return reward.technology switch
            {
                HausaAkanAlliance=>owner.state.age>=3&&reward.unit==EmbassyBuilder&&
                    Array.IndexOf(owner.technologies,HausaAkanAlliance)>=0,
                AkanGoldEconomy=>reward.unit==AkanProspector&&Array.IndexOf(owner.technologies,AkanGoldEconomy)>=0,
                _=>false
            };
        }

        private bool TryCompleteAkanPalmOil(EntityState university)
        {
            var owner=Players[university.owner];
            var before=owner.resources;
            float payment=before.food*.5f;
            var delta=new Cost(-before.food,payment,payment);
            var after=new Cost(0,before.wood+payment,before.coin+payment);
            if(!SnapshotCodec.Finite(after)||!ExactMarketDelta(Sub(after,before),delta))
            {
                university.status="Palm oil exports waiting for space in the stockpile";
                return false;
            }
            owner.resources=after;
            RecordTransaction("AkanPalmOilExports",owner,university.id,0,"Food exchanged for wood and coin",delta,before);
            return true;
        }

        internal static bool RemoveAkanRules(RuleCatalog rules)
        {
            if(rules.Tech(AkanGoldEconomy)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id!=AkanProspector);
            var infantry=rules.Entity(HausaAkanMusketeer);
            infantry.name="Akan Musketeer";
            infantry.description="Alliance infantry with effective bayonets against cavalry. Requires the Akan Alliance and 125 Influence.";
            infantry.period=2.65f;
            infantry.splash=0;
            rules.Tech(HausaAkanAlliance).description="Unlocks Akan Musketeers at the Palace.";
            rules.Tech(AkanCharter).description="Open Akan Mining Partnership at the University.";
            rules.Tech(AkanMining).building=HausaUniversity;
            rules.techs=Array.FindAll(rules.techs,tech=>!AkanResearch(tech.id));
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>choice.tech!=HausaAkanAlliance||choice.age==3);
            var route=Array.Find(rules.ageChoices,choice=>choice.id=="hausa_akan_alliance_3");
            route.description="Unlock Akan Musketeers at the Palace and receive 110 coin.";
            route.unit="";
            route.count=0;
            route.crates=new Cost(0,0,110);
            rules.productionCharters=Array.FindAll(rules.productionCharters,
                charter=>charter.unit!=HausaAkanMusketeer||charter.producer!=NativeEmbassy);
            return true;
        }
    }
}
