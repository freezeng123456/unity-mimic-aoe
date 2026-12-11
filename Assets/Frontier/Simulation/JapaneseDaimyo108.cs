using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Daimyo="daimyo";
        public const float DaimyoAuraRadius=12;
        public const float DaimyoAuraBonus=.10f;

        public bool IsDaimyo(EntityState unit)=>unit!=null&&unit.Alive&&unit.Complete&&unit.garrisonedIn==0&&
            unit.def.id==Daimyo&&IsPlayerActive(unit.owner)&&Players[unit.owner].civilization==Japanese;

        public float DaimyoAttackBonus(EntityState unit)
        {
            if(unit==null||P(unit.owner)?.civilization!=Japanese||!unit.Alive||unit.garrisonedIn!=0||
                !unit.Military||unit.def.waterborne||unit.def.id==Daimyo)return 0;
            IEnumerable<EntityState> candidates=resolvingTick?Nearby(unit.position,DaimyoAuraRadius):Entities;
            foreach(var candidate in candidates)
                if(candidate.owner==unit.owner&&IsDaimyo(candidate)&&
                    (candidate.position-unit.position).sqrMagnitude<=DaimyoAuraRadius*DaimyoAuraRadius)return DaimyoAuraBonus;
            return 0;
        }

        private static bool DaimyoCanTrain(EntityDef recruit)=>recruit?.kind==EntityKind.Unit&&recruit.civilization==Japanese&&
            (recruit.producer=="barracks"||recruit.producer=="stable");

        private static bool CanTrainFromMobileProducer(EntityDef producer,EntityDef recruit,string civilization)=>
            CanTrainFromPathfinder(producer,recruit)||producer.id==Daimyo&&DaimyoCanTrain(recruit)||
            producer.id==Atakebune&&AtakebuneCanTrain(recruit)||
            producer.id==TexasSteamer&&civilization==Mexico&&TexasInfantry(recruit?.id)||
            IsTrainingTransport(producer.id)&&(TrainingTransportCanTrain(civilization,recruit)||
                producer.id==Galleon&&civilization==Mexico&&recruit?.id==Californio);

        private static bool DaimyoRewardPending(PlayerState player)=>player.rewards.Exists(reward=>reward.unit==Daimyo);
    }
}
