using System;
using System.Collections.Generic;

namespace Frontier
{
    [Serializable]
    public struct HillsideWoundState
    {
        public int source,owner,pulses;
        public float nextPulse;
    }

    public partial class World
    {
        public const float HillsideWoundDamage=2;
        public const int HillsideWoundPulses=4;
        public const string HillsideWoundReason="Hillside arrow wound";

        static bool IsHillsideWoundTarget(EntityDef definition)=>definition.kind==EntityKind.Unit&&!definition.waterborne&&
            !definition.civilian&&!definition.scout&&!definition.healer&&(definition.tags&Tags.Infantry)!=0&&
            (definition.tags&(Tags.Villager|Tags.Explorer|Tags.Artillery|Tags.Cavalry))==0;

        private void ApplyHillsideWound(EntityState target,ProjectileState arrow)
        {
            if(!target.Alive||!target.Complete||!IsPlayerActive(target.owner)||!IsPlayerActive(arrow.owner)||
                !IsHillsideWoundTarget(target.def))return;
            var wound=target.hillsideWound;
            if(wound.pulses==0)
            {
                wound.nextPulse=Time+1;
                Emit("HillsideWound",arrow.owner,arrow.source,HillsideWoundReason,0,target.id,target.position);
            }
            // A fresh hit refreshes the dose, while the running clock keeps its cadence.
            wound.owner=arrow.owner;
            wound.source=arrow.source;
            wound.pulses=HillsideWoundPulses;
            target.hillsideWound=wound;
        }

        private void TickHillsideWound(EntityState target)
        {
            var wound=target.hillsideWound;
            if(target.garrisonedIn!=0||!IsPlayerActive(wound.owner)||!IsHostileTarget(wound.owner,target))
            {
                target.hillsideWound=default;
                return;
            }
            while(target.Alive&&wound.pulses>0&&Time>=wound.nextPulse)
            {
                // The impact starts combat recovery. The wound pulses leave that clock alone.
                ResolveHealthLoss(target,HillsideWoundDamage,HillsideWoundReason,wound.owner,wound.source);
                wound.pulses--;
                wound.nextPulse+=1;
            }
            target.hillsideWound=target.Alive&&wound.pulses>0?wound:default;
        }

        static void ValidateHillsideWounds(WorldSnapshot snapshot,int[] teams,bool ceasefire,bool treaty,Action<bool,string> require)
        {
            HashSet<int> archers=null;
            foreach(var entry in snapshot.entities)
            {
                var target=entry.state;
                var wound=target.hillsideWound;
                if(wound.pulses==0)
                {
                    require(wound.source==0&&wound.owner==0&&wound.nextPulse==0,"empty hillside arrow wound");
                    continue;
                }
                if(archers==null)
                {
                    archers=new HashSet<int>();
                    foreach(var candidate in snapshot.entities)
                        if(candidate.definition==IncaBowman)archers.Add(candidate.state.id);
                }
                require(wound.pulses>=1&&wound.pulses<=HillsideWoundPulses&&wound.nextPulse>snapshot.time&&
                    wound.nextPulse<=snapshot.time+1.001f&&archers.Contains(wound.source)&&wound.owner>=0&&wound.owner<teams.Length,
                    "hillside arrow timing and source");
                require(target.owner>=0&&teams[target.owner]!=teams[wound.owner]&&
                    !snapshot.players[wound.owner].state.resigned&&!snapshot.players[wound.owner].state.eliminated&&
                    !snapshot.players[target.owner].state.resigned&&!snapshot.players[target.owner].state.eliminated&&
                    !ceasefire&&!treaty,"hillside arrow hostility");
            }
        }
    }
}
