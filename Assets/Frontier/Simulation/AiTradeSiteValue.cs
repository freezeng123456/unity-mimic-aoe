using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        private float AlliedCounterDemand(NeutralAllyDef ally,List<EntityState> visibleEnemies,out EntityDef recruit)
        {
            recruit=null;
            if(ally==null||visibleEnemies.Count==0||world.TreatyActive)return 0;
            int best=0;
            foreach(string id in World.NeutralOptions(ally,CommandKind.NeutralRecruit))
            {
                var unit=world.Rules.Entity(id);
                if(unit==null||unit.waterborne||unit.damage<=0||!world.EntityAvailable(player,unit)||
                    world.Players[player].age<world.UnitAge(player,unit))continue;
                int pressure=0;
                foreach(var enemy in visibleEnemies)
                {
                    if(!world.IsVisible(player,enemy)||!world.AreEnemies(player,enemy.owner)||!enemy.Military||
                        enemy.def.waterborne||(enemy.def.tags&Tags.Explorer)!=0)continue;
                    float bonus=MatchingBonus(unit.bonuses,enemy.def.tags);
                    if(unit.damageKind==DamageKind.Melee)bonus=Mathf.Max(bonus,MatchingBonus(unit.meleeBonuses,enemy.def.tags));
                    // Cap each contribution so one target never justifies a new post.
                    pressure+=Mathf.RoundToInt(Mathf.Min(.75f,bonus-1)*100);
                    if(pressure>=600){pressure=600;break;}
                }
                if(pressure<=best)continue;
                best=pressure;
                recruit=unit;
            }
            return best/100f;
        }

        private static float MatchingBonus(TargetBonus[] bonuses,Tags tags)
        {
            float strongest=1;
            if(bonuses!=null)
                foreach(var bonus in bonuses)
                    if(bonus!=null&&(bonus.tags&tags)!=0)strongest=Mathf.Max(strongest,bonus.multiplier);
            return strongest;
        }
    }
}
