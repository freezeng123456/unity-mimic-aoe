using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const float MeleeSnareSeconds=2.75f;
        public const float MeleeSnaredSpeed=.7f;

        public float MeleeSnareRemaining(EntityState unit)=>
            unit?.Alive==true&&unit.garrisonedIn==0?Mathf.Max(0,unit.meleeSnareUntil-Time):0;

        private static bool CanBeMeleeSnared(EntityDef definition)=>
            definition.kind==EntityKind.Unit&&!definition.waterborne&&definition.speed>0&&!IsEdibleLivestock(definition.id);

        private void ApplyMeleeSnare(EntityState attacker,EntityState target,bool ranged=false)
        {
            if(attacker==null||attacker.owner<0||target.owner<0||!target.Alive||
                attacker.def.kind!=EntityKind.Unit||attacker.def.waterborne||
                attacker.Worker||attacker.Healer||attacker.def.civilian||
                !CanBeMeleeSnared(target.def)||!AreEnemies(attacker.owner,target.owner)||
                RavineSprintActive(attacker,Time)||RavineSprintActive(target,Time))return;

            bool newlySlowed=MeleeSnareRemaining(target)<=0;
            target.meleeSnareUntil=Time+MeleeSnareSeconds;
            if(newlySlowed)
                Emit("MeleeSnare",attacker.owner,attacker.id,(ranged?"Californio volley slowed ":"Melee hit slowed ")+target.def.name,MeleeSnareSeconds,target.id,target.position);
        }

        private float CombatMovementFactor(EntityState unit)
        {
            float cord=Time<unit.cordBindUntil?CordBoundSpeed:1;
            return MeleeSnareRemaining(unit)>0?Mathf.Min(cord,MeleeSnaredSpeed):cord;
        }
    }
}
