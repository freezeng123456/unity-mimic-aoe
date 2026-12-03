using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const float RidgeJavelinRange=19,RidgeJavelinRadius=2.6f,RidgeJavelinDamage=34,RidgeJavelinCooldown=48;
        public const float IncaAllianceCommandRadius=13,IncaAllianceCommandAttack=.15f;
        public const string RidgeJavelinFire="Ridge javelin";
        const float RidgeJavelinSpeed=23;

        public string RidgeJavelinReason(int player,EntityState warden)
        {
            if(warden==null||warden.def.id!=IncaRunner||warden.owner!=player||!CanScout(warden)||P(player)?.civilization!=Inca)
                return "Choose your active Trail Warden";
            if(Players[player].age<2)return "Requires age 2";
            if(warden.ridgeJavelinReadyAt>Time)return "Ridge javelin is recharging";
            return "";
        }

        public string RidgeJavelinTargetReason(int player,EntityState warden,EntityState target)
        {
            string reason=RidgeJavelinReason(player,warden);
            if(reason!="")return reason;
            if(!RidgeJavelinVictim(player,target)||!IsVisible(player,target))return "Choose a visible hostile land combatant";
            if((warden.position-target.position).sqrMagnitude>RidgeJavelinRange*RidgeJavelinRange)
                return "Target is outside javelin range";
            return "";
        }

        private bool RidgeJavelinVictim(int owner,EntityState unit)=>unit!=null&&unit.Alive&&unit.Complete&&
            unit.garrisonedIn==0&&unit.def.kind==EntityKind.Unit&&!unit.def.waterborne&&
            ((unit.Military&&(unit.def.tags&Tags.Explorer)==0)||Guardian(unit))&&IsHostileTarget(owner,unit);

        private CommandResult LaunchRidgeJavelin(GameCommand command)
        {
            var warden=command.actors.Length==1?Get(command.actors[0]):null;
            var target=Get(command.target);
            string reason=RidgeJavelinTargetReason(command.player,warden,target);
            if(reason!="")return CommandResult.Fail(reason);
            Vector2 aim=target.position;
            Vector2 delta=aim-warden.position;
            warden.facing=delta.normalized;
            warden.fireAt=-1;
            warden.attackReadyAt=Mathf.Max(warden.attackReadyAt,Time+.7f);
            warden.ridgeJavelinReadyAt=Time+RidgeJavelinCooldown;
            BlockHealing076(warden);
            Projectiles.Add(new ProjectileState
            {
                source=warden.id,target=target.id,owner=warden.owner,kind=DamageKind.Ranged,baseKind=DamageKind.Ranged,
                start=warden.position,end=aim,firedAt=Time,hitAt=Time+Mathf.Max(.32f,delta.magnitude/RidgeJavelinSpeed),
                damage=RidgeJavelinDamage,baseDamage=RidgeJavelinDamage,splash=RidgeJavelinRadius,ridgeJavelin=true
            });
            var fired=Emit("Fire",warden.owner,warden.id,RidgeJavelinFire,RidgeJavelinDamage,target.id);
            fired.hasFireMode=true;
            return CommandResult.Ok();
        }

        private void ResolveRidgeJavelin(ProjectileState flight)
        {
            if(!IsPlayerActive(flight.owner))return;
            var victims=new List<EntityState>();
            foreach(var candidate in Nearby(flight.end,RidgeJavelinRadius))
                if(RidgeJavelinVictim(flight.owner,candidate))victims.Add(candidate);
            foreach(var victim in victims)
            {
                float falloff=Vector2.Distance(flight.end,victim.position)/RidgeJavelinRadius;
                ApplyDamage(victim,Mathf.Lerp(RidgeJavelinDamage,RidgeJavelinDamage*.55f,falloff),
                    DamageKind.Ranged,flight.owner,flight.source);
            }
            Emit("RidgeJavelinImpact",flight.owner,flight.source,"Ridge javelin struck",victims.Count,flight.target,flight.end);
        }

        public float IncaAllianceAttackBonus(EntityState unit)
        {
            if(P(unit.owner)?.civilization!=Inca||!IsPlayerActive(unit.owner)||!unit.Military||unit.def.waterborne||
                !unit.Alive||!unit.Complete||unit.garrisonedIn!=0)return 0;
            bool recruit=false;
            foreach(var definition in Rules.neutralAllies??Array.Empty<NeutralAllyDef>())
                if(definition.unit==unit.def.id||Array.IndexOf(definition.additionalUnits??Array.Empty<string>(),unit.def.id)>=0)
                {recruit=true;break;}
            if(!recruit)return 0;
            IEnumerable<EntityState> candidates=resolvingTick?Nearby(unit.position,IncaAllianceCommandRadius):Entities;
            foreach(var warden in candidates)
                if(warden.owner==unit.owner&&warden.def.id==IncaRunner&&warden.Alive&&warden.Complete&&
                    warden.garrisonedIn==0&&(warden.position-unit.position).sqrMagnitude<=IncaAllianceCommandRadius*IncaAllianceCommandRadius)
                    return IncaAllianceCommandAttack;
            return 0;
        }

        static void ValidateRidgeJavelin(WorldSnapshot snapshot,ProjectileState flight,Action<bool,string> require)
        {
            var source=Array.Find(snapshot.entities,entry=>entry.state.id==flight.source);
            require(source?.definition==IncaRunner&&flight.owner>=0&&snapshot.players[flight.owner].state.civilization==Inca&&
                flight.kind==DamageKind.Ranged&&flight.baseKind==DamageKind.Ranged&&flight.damage==RidgeJavelinDamage&&
                flight.baseDamage==RidgeJavelinDamage&&flight.splash==RidgeJavelinRadius&&flight.siegeDamage==0&&!flight.incendiary&&!flight.launchedGrenade&&
                SnapshotCodec.Finite(flight.start)&&SnapshotCodec.Finite(flight.end)&&SnapshotCodec.Finite(flight.firedAt)&&
                flight.firedAt>=0&&flight.firedAt<=snapshot.time&&flight.hitAt>snapshot.time&&
                (flight.end-flight.start).sqrMagnitude<=RidgeJavelinRange*RidgeJavelinRange+.001f&&
                Mathf.Abs(flight.hitAt-(flight.firedAt+Mathf.Max(.32f,Vector2.Distance(flight.start,flight.end)/RidgeJavelinSpeed)))<.002f,
                "ridge javelin projectile");
        }
    }
}
