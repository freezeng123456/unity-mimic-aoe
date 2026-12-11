using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        public const string HausaMoroccanAlliance="hausa_moroccan_charter";
        public const string HausaMosque="hausa_moroccan_mosque";
        public const string MoroccanMosqueWagon="hausa_moroccan_mosque_wagon";
        public const string MoroccanTowerBuilder="hausa_moroccan_tower_builder";
        public const string MoroccanBooks="hausa_moroccan_books";
        public const string MoroccanImam="hausa_moroccan_imam";
        public const string MoroccanMuhbir="hausa_moroccan_muhbir";
        public const string MoroccanZouave="hausa_moroccan_zouave";
        public const string MoroccanMarksman="hausa_moroccan_marksman";
        public const string ArganTreePlanting="hausa_moroccan_argan";
        public const string ArmaGarrisons="hausa_moroccan_arma";
        public const string MoroccanTownWatch="hausa_moroccan_town_watch";
        public const string MoroccanGasLighting="hausa_moroccan_gas_lighting";
        public const string MoroccanStandingArmy="hausa_moroccan_standing_army";
        public const string MoroccanMassCavalry="hausa_moroccan_mass_cavalry";
        public const string MoroccanMissionFervor="hausa_moroccan_mission_fervor";
        public const string MoroccanMercantilism="hausa_moroccan_mercantilism";
        public const string MoroccanCityWalls="hausa_moroccan_city_walls";

        public bool HasMoroccanAlliance(int player)=>P(player) is PlayerState owner&&owner.civilization==Hausa&&
            owner.age>=2&&HasAlliance(owner.technologies,HausaMoroccanAlliance);
        public bool HausaArganShipments(int player)=>HasMoroccanAlliance(player)&&
            !IndependenceActive&&P(player).technologies.Contains(ArganTreePlanting);

        static bool MoroccanAsset(string id)=>id is HausaMosque or MoroccanMosqueWagon or MoroccanTowerBuilder or
            MoroccanImam or MoroccanMuhbir or MoroccanZouave or MoroccanMarksman;
        static bool MoroccanResearch(string id)=>id is ArganTreePlanting or ArmaGarrisons or MoroccanTownWatch or
            MoroccanGasLighting or MoroccanStandingArmy or MoroccanMassCavalry or MoroccanMissionFervor or
            MoroccanMercantilism or MoroccanCityWalls;

        static readonly int[][] BookLoads={new[]{100,100,100,100},new[]{500,100},
            new[]{500,400},new[]{500,500,500,400}};
        static int[] BooksForAge(int age)=>age>=2&&age<=5?BookLoads[age-2]:null;

        public static int MoroccanBookExperience(AgeChoiceDef choice)
        {
            if(choice?.unit!=MoroccanMosqueWagon||BooksForAge(choice.age) is not int[] books)return 0;
            int total=0;foreach(int book in books)total+=book;
            return total;
        }

        private bool TryDeliverMoroccanBooks(PlayerState owner,RewardJob reward)
        {
            if(reward.unit!=MoroccanBooks)return false;
            int[] books=BooksForAge(reward.count);
            var receiver=FindReceiver(owner.id);
            var cargo=Rules.Entity(MoroccanBooks);
            if(receiver==null||!FindSpawnPositions(receiver,books.Length,cargo.radius,out var locations,null,0,sameDryLand:true))
            {
                reward.waiting="Experience books need a clear land receiver";
                return true;
            }
            for(int i=0;i<books.Length;i++)Spawn(MoroccanBooks,owner.id,locations[i]).remaining=books[i];
            owner.rewards.Remove(reward);
            Emit("MoroccanBooksArrived",owner.id,receiver.id,"Moroccan alliance experience books arrived",books.Length);
            return true;
        }

        private void QueueArganGoat(PlayerState owner)
        {
            var pending=owner.rewards.Find(reward=>reward.technology==ArganTreePlanting);
            if(pending==null)owner.rewards.Add(new RewardJob{unit=FulaniGoat,technology=ArganTreePlanting,count=1});
            else pending.count++;
        }

        private static bool ValidMoroccanOwner(PlayerSnapshot owner)=>owner.state.civilization==Hausa&&
            owner.state.age>=2&&HasAlliance(owner.technologies,HausaMoroccanAlliance);

        private static bool ValidMoroccanResearch(RuleCatalog rules,PlayerSnapshot owner,string id)
            =>rules.Tech(id) is TechDef tech&&owner.state.age>=tech.age&&ValidMoroccanOwner(owner);
        private static bool ValidAllianceLandReward(RewardJob reward)=>reward.crates.Equals(default(Cost))&&
            string.IsNullOrEmpty(reward.shipmentSource)&&reward.shipmentSender==0;

        private float MoroccanVision(EntityState entity)
        {
            var owner=P(entity.owner);
            if(owner==null)return 0;
            if(entity.def.kind==EntityKind.Building)return owner.technologies.Contains(MoroccanGasLighting)?4:0;
            return entity.def.kind==EntityKind.Unit&&(entity.Worker||entity.def.damage>0||entity.def.healer)&&
                owner.technologies.Contains(MoroccanTownWatch)?3:0;
        }

        internal static bool RemoveMoroccanRules(RuleCatalog rules)
        {
            if(rules.Tech(HausaMoroccanAlliance)==null)return false;
            rules.entities=Array.FindAll(rules.entities,entity=>!MoroccanAsset(entity.id)&&entity.id!=MoroccanBooks);
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=HausaMoroccanAlliance&&!MoroccanResearch(tech.id));
            rules.Tech(MoroccanCharter).description="Open Moroccan Garrison Drill at the University.";
            rules.Tech(MoroccanDrill).building=HausaUniversity;
            var opening=Array.Find(rules.ageChoices,choice=>choice.id=="african_colonial_moroccan_alliance_2");
            opening.description="Gain shipment experience and improve desert garrisons.";
            opening.unit="";opening.count=0;
            var industrial=Array.Find(rules.ageChoices,choice=>choice.id=="hausa_moroccan_alliance_4");
            industrial.description="Receive 300 wood and 400 coin.";
            industrial.tech="";industrial.unit="";industrial.count=0;industrial.crates=new Cost(0,300,400);
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>choice.tech!=HausaMoroccanAlliance);
            return true;
        }
    }
}
