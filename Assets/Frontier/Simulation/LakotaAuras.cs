using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        public const float LakotaChiefAuraRadius=16;
        public const float LakotaTeepeeAuraRadius=14;
        public const float LakotaAuraBonus=.10f;

        private float LakotaChiefMovementFactor(EntityState unit)
        {
            if(P(unit.owner)?.civilization!=Lakota||!unit.Alive||!unit.Complete||
                unit.garrisonedIn!=0||!unit.Military||unit.def.waterborne||unit.def.id==LakotaWarChief||
                (unit.def.tags&Tags.Explorer)!=0||!IsPlayerActive(unit.owner))return 1;

            IEnumerable<EntityState> candidates=resolvingTick?Nearby(unit.position,LakotaChiefAuraRadius):Entities;
            foreach(var chief in candidates)
            {
                if(chief.owner!=unit.owner||chief.def.id!=LakotaWarChief||!chief.Alive||!chief.Complete||chief.garrisonedIn!=0||
                    (chief.position-unit.position).sqrMagnitude>LakotaChiefAuraRadius*LakotaChiefAuraRadius)continue;
                return 1+LakotaAuraBonus;
            }
            return 1;
        }

        private float LakotaTeepeeGatherFactor(EntityState hunter,EntityState herd)
        {
            if(!hunter.Worker||hunter.def.waterborne||!hunter.Alive||hunter.garrisonedIn!=0||
                (herd.def.id is not ("deer" or Sheep or LakotaBison)))return 1;

            IEnumerable<EntityState> candidates=resolvingTick?Nearby(hunter.position,LakotaTeepeeAuraRadius):Entities;
            const float radiusSquared=LakotaTeepeeAuraRadius*LakotaTeepeeAuraRadius;
            foreach(var teepee in candidates)
            {
                if(teepee.owner!=hunter.owner||teepee.def.id!=LakotaTeepee||!teepee.Alive||!teepee.Complete||
                    (teepee.position-hunter.position).sqrMagnitude>radiusSquared||
                    (teepee.position-herd.position).sqrMagnitude>radiusSquared||
                    !DryResourceConnection(teepee.position,hunter.position)||
                    !DryResourceConnection(teepee.position,herd.position))continue;
                return 1+LakotaAuraBonus;
            }
            return 1;
        }
    }
}
