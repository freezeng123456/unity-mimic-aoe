using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Spanish="spanish";
        public const string German="german";
        public const string SettlerWagon="settler_wagon";
        public const string Uhlan="uhlan";
        public const string WarDog="war_dog";
        public const string SpanishGold="spanish_gold";
        public const float SpanishGoldCoin=330;
        public float ShipmentXpThreshold(int player)
        {
            var state=Players[player];
            float factor=state.civilization==Spanish?.74f:state.civilization==German?1.1f:1;
            if(ExpeditionRushActive)factor*=.75f;
            return (Rules.initialXp+Rules.xpIncrease*state.xpLevels)*factor;
        }
        public int ShipmentEscortCount(int player,CardDef card)
        {
            if(IndependenceActive||P(player)?.civilization!=German||card==null||card.age<2||card.id==ShipLandsknechts)return 0;
            return Mathf.Min(4,card.age);
        }
        public int ShipmentPopulation(int player,CardDef card,ShipmentJob shipment=null)
        {
            if(card==null)return 0;
            var cargo=ShipmentUnit(player,card);
            return PopulationCost(player,cargo)*ShipmentCargoCount(player,card,shipment)+(Rules.Entity(Uhlan)?.population??0)*ShipmentEscortCount(player,card)+
                (DelhiShipmentSettler(player,card)?.population??0)+PopulationCost(player,AdditionalNavalCargo(card))+
                AdditionalMercenaryPopulation(player,card)+
                (card.id==MichoacanFishermen?MichoacanBoatCount(player,shipment)*PopulationCost(player,Rules.Entity("fishing_boat")):0);
        }
        private EntityDef OpeningWorkerDefinition(int player)=>Players[player].civilization==German?Rules.Entity(SettlerWagon):WorkerDefinition(player);
        public float AutoRecruitSeconds(int player)
        {
            var state=P(player);
            if(state==null)return 0;
            if(state.revolutionId==CaliforniaRevolt&&state.politicalPhase==PoliticalPhase.CivilianRebuilt)return CaliforniaSettlerSeconds;
            var seconds=Rules.Civ(Players[player].civilization).autoVillagerSeconds;
            if(seconds<=0)return 0;
            foreach(var technology in Players[player].technologies)
                seconds-=Rules.Tech(technology)?.autoVillagerSecondsSaved??0;
            return Mathf.Max(1,seconds/CivilizationFactor(player,t=>t.autoVillagerSpeed));
        }

        public EntityDef AutoRecruitUnit(int player)
            =>HasBrazilRevolution(player)?Rules.Entity(BrazilVolunteer):SchoolRecruiting(player)?SchoolRecruit(Players[player]):AutoRecruitSeconds(player)>0?WorkerDefinition(player):null;

        public float AutoRecruitInterval(int player)=>HasBrazilRevolution(player)?BrazilVolunteerSeconds:AutoRecruitSeconds(player)*(SchoolRecruiting(player)?1.35f:1);

        public int AutoRecruitBatch(int player)=>HasBrazilRevolution(player)?BrazilVolunteerBatch:1;

        public string AutoRecruitReason(EntityState town)
        {
            if(town==null||!town.Alive||town.def.id!="town"||P(town.owner)==null)return "Requires a living town center";
            var recruit=AutoRecruitUnit(town.owner);
            if(recruit==null)return "This civilization trains settlers manually";
            if(!town.Complete)return "Town center under construction";
            if(IsMatchEnded)return "Match has ended";
            if(!recruit.revolutionary&&!CivilianWorkersEnabled(town.owner))return "Revolution: rebuild civilian government to resume settlers";
            if(town.autoRecruitPaused)return "Paused by player";
            if(town.queue.Count>0&&!(recruit.id==Yoruk&&town.queue[0].kind=="Age"))
                return "Town center queue busy";
            int count=AutoRecruitBatch(town.owner);
            string limit=UnitLimitReason(town.owner,recruit,count);if(limit!="")return limit;
            var p=Players[town.owner];
            if(p.usedPopulation+p.reservedPopulation+recruit.population*count>Mathf.Min(p.populationCap,Rules.populationLimit))return "Need more housing";
            if(town.autoRecruitElapsed>=AutoRecruitInterval(town.owner)&&!FindSpawnPositions(town,count,recruit,out _))return "Town center exit blocked";
            return "";
        }

        private void TickAutoRecruitment(EntityState town,float dt)
        {
            if(dt<=0||Paused||IsMatchEnded||town.def.id!="town"||!IsPlayerActive(town.owner)||P(town.owner)==null)return;
            float seconds=AutoRecruitInterval(town.owner);
            if(seconds<=0||AutoRecruitReason(town)!="")return;
            // A blocked exit, cap or queue never accumulates several batches.
            town.autoRecruitElapsed=Mathf.Min(seconds,town.autoRecruitElapsed+dt);
            if(town.autoRecruitElapsed<seconds)return;
            var recruit=AutoRecruitUnit(town.owner);
            int count=AutoRecruitBatch(town.owner);
            if(!FindSpawnPositions(town,count,recruit,out var points)){town.status="Town center exit blocked";return;}
            var produced=new List<EntityState>(count);
            foreach(var point in points)produced.Add(Spawn(recruit.id,town.owner,point));
            AssignProducerRally(town,produced);
            town.autoRecruitElapsed=0;
            town.status=recruit.revolutionary?"Brazilian volunteers mustered":"Automatic "+recruit.name+" recruited";
            Emit(recruit.revolutionary?"BrazilVolunteersMustered":SchoolRecruiting(town.owner)?"SchoolRecruit":"AutomaticWorkerProduced",town.owner,town.id,recruit.id,count,produced[0].id);
        }
    }
}
