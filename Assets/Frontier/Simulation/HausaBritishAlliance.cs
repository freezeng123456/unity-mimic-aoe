using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        const string HausaBritishPrefix="hausa_british_";
        public const string HausaBritishCharter=HausaBritishPrefix+"charter";
        public const string HausaArsenal=HausaBritishPrefix+"arsenal";
        public const string HausaArsenalWagon=HausaBritishPrefix+"arsenal_wagon";
        public const string HausaHeavyCannon=HausaBritishPrefix+"heavy_cannon";
        public const string HausaBritishFrigate=HausaBritishPrefix+"frigate";
        public const string HausaRedcoat=HausaBritishPrefix+"redcoat";
        public const string HausaImperialRocket=HausaBritishPrefix+"imperial_rocket";
        public const string BritishArtilleryEngineers=HausaBritishPrefix+"engineers";
        public const string BritishArmyResearch=HausaBritishPrefix+"army";
        public const string HausaCounterRifling=HausaBritishPrefix+"counter_rifling";
        public const string HausaInfantryBreastplate=HausaBritishPrefix+"breastplate";
        public const string HausaSocketBayonet=HausaBritishPrefix+"bayonet";
        public const string HausaCavalryCuirass=HausaBritishPrefix+"cuirass";
        public const string HausaRangedCaracole=HausaBritishPrefix+"caracole";
        public const string HausaGunnersQuadrant=HausaBritishPrefix+"quadrant";
        public const string HausaHeatedShot=HausaBritishPrefix+"heated_shot";
        private const int BritishArmyInfantry=17,BritishArmyRockets=3;

        public bool HasHausaBritishAlliance(int player)=>P(player) is PlayerState owner&&owner.civilization==Hausa&&
            owner.age>=5&&owner.technologies.Contains(HausaBritishCharter);

        static bool BritishHausaAsset(string id)=>id is HausaArsenal or HausaArsenalWagon or HausaHeavyCannon or
            HausaBritishFrigate or HausaRedcoat or HausaImperialRocket;
        static bool BritishHausaResearch(string id)=>id is BritishArtilleryEngineers or BritishArmyResearch or
            HausaCounterRifling or HausaInfantryBreastplate or HausaSocketBayonet or HausaCavalryCuirass or
            HausaRangedCaracole or HausaGunnersQuadrant or HausaHeatedShot;
        static bool ValidHausaBritishOwner(PlayerSnapshot owner)=>owner.state.civilization==Hausa&&
            owner.state.age>=5&&Array.IndexOf(owner.technologies,HausaBritishCharter)>=0;

        private bool TryDeliverBritishArmy(PlayerState player,RewardJob reward)
        {
            if(reward.technology!=BritishArmyResearch)return false;
            var redcoat=Rules.Entity(HausaRedcoat);
            var rocket=Rules.Entity(HausaImperialRocket);
            var receiver=FindReceiver(player.id);
            if(receiver==null)
            {
                reward.waiting="British Army needs a completed land receiver";
                return true;
            }
            int room=Mathf.Min(player.populationCap,Rules.populationLimit)-player.usedPopulation-player.reservedPopulation;
            if(room<BritishArmyInfantry*PopulationCost(player.id,redcoat)+BritishArmyRockets*PopulationCost(player.id,rocket))
            {
                reward.waiting="British Army needs housing";
                return true;
            }
            if(!FindSpawnPositions(receiver,BritishArmyRockets,rocket.radius,out var guns,null,0,sameDryLand:true)||
                !FindSpawnPositions(receiver,BritishArmyInfantry,redcoat.radius,out var soldiers,guns,rocket.radius,sameDryLand:true))
            {
                reward.waiting="British Army needs a clear land landing area";
                return true;
            }
            foreach(var point in guns)Spawn(rocket.id,player.id,point);
            foreach(var point in soldiers)Spawn(redcoat.id,player.id,point);
            player.rewards.Remove(reward);
            Emit("BritishArmyArrived",player.id,receiver.id,"British Army delivered Redcoats and Imperial Rockets",
                BritishArmyInfantry+BritishArmyRockets);
            return true;
        }

        float HausaArsenalVision(EntityState entity)
        {
            var owner=P(entity.owner);
            if(owner==null)return 0;
            return (entity.def.tags&Tags.Artillery)!=0&&owner.technologies.Contains(HausaGunnersQuadrant)?6:
                (entity.def.tags&Tags.LightCavalry)!=0&&entity.def.range>2&&owner.technologies.Contains(HausaRangedCaracole)?2:0;
        }

        internal static bool RemoveHausaBritishRules(RuleCatalog rules)
        {
            if(rules.Tech(HausaBritishCharter)==null)return false;
            bool Added(string id)=>id.StartsWith(HausaBritishPrefix,StringComparison.Ordinal);
            rules.entities=Array.FindAll(rules.entities,entity=>!Added(entity.id));
            rules.techs=Array.FindAll(rules.techs,tech=>!Added(tech.id));
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>!Added(choice.id));
            return true;
        }
    }
}
