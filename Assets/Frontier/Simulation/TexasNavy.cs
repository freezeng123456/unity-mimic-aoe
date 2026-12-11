using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string TexasNavyCard="mx_texas_navy";
        public const string TexasNavyPermit="mx_texas_navy_permit";
        public const string TexasIroncladCard="mx_texas_ironclad_shipment";
        public const string TexasIronclad="mx_texas_ironclad";
        public const string TexasSteamer="mx_texas_steamer";
        public const string TexasDualFleetCard="mx_texas_dual_fleet";

        internal static bool RemoveTexasSteamerRules(RuleCatalog rules)
        {
            if(rules.Entity(TexasSteamer)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id!=TexasSteamer);
            rules.cards=Array.FindAll(rules.cards,card=>card.id!=TexasDualFleetCard);
            var texas=Array.Find(rules.revolutions,route=>route.id==TexasRevolt);
            texas.cards=Array.FindAll(texas.cards,id=>id!=TexasDualFleetCard);
            return true;
        }

        private EntityDef AdditionalNavalCargo(CardDef card)=>
            PairedFleetSteamer(card.id) is string definition?Rules.Entity(definition):null;

        private bool CanReachSteamerDockSite(EntityState ship,EntityDef dock,Vector2 point)
        {
            var berth=SteamerDockBerth(ship,point);
            if(berth==point||!IsWater(ship.position))return false;
            if(!WaterNavigation.IsWalkable(berth,ship.def.radius)||
                BuildingFootprintDistance(dock,point,berth)>ship.def.radius+1.35f)return false;
            if((ship.position-berth).sqrMagnitude<.01f)return true;
            bool ClearOfQuay(Vector2 location)=>!BuildingFootprintContains(dock,point,location,ship.def.radius+.35f);
            var route=WaterNavigation.FindPath(ship.position,berth,ship.def.radius,ClearOfQuay);
            return route.Count>0&&(route[route.Count-1]-berth).sqrMagnitude<.01f;
        }
        private Vector2 SteamerDockBerth(EntityState ship,Vector2 dock)=>
            dock+DockWaterDirection(dock)*(DockQuayLength+ship.def.radius+.7f);

        public const string TexasImperialFrigates="mx_texas_imperial_frigates";
        public const string TexasImperialIronclads="mx_texas_imperial_ironclads";
        public const float IroncladBombardRange=38,IroncladBombardRadius=3,IroncladBombardCooldown=60;
        private const float IroncladBombardBaseDamage=160,IroncladShellSpeed=24;

        public bool HasTexasNavy(int player)=>
            HasTexasRevolt(player)&&P(player).technologies.Contains(TexasNavyPermit);

        private static bool TexasNavyResearch(string id)=>id is TexasImperialFrigates or TexasImperialIronclads;

        private int NavalHullsInTransit(int player,string definition,ShipmentJob arriving)
        {
            int count=0;
            foreach(var shipment in P(player).shipments)
            {
                if(shipment==arriving)continue;
                var card=Rules.Card(shipment.card);
                if(card?.unit==definition)count+=card.count;
            }
            return count;
        }

        public float IroncladBombardCooldownRemaining(EntityState ship)=>
            IsIronclad(ship?.def.id)?Mathf.Max(0,ship.ironcladBombardReadyAt-Time):0;

        public string IroncladBombardReason(int player,EntityState ship)
        {
            if(!IsIronclad(ship?.def.id)||ship.owner!=player||!ship.Alive||!ship.Complete||!IsWater(ship.position))
                return "Select your Ironclad in navigable water";
            if(ship.orders.Count>0&&ship.orders.Peek().kind is OrderKind.Disembark or OrderKind.TransportBerth or OrderKind.DockRepair)
                return "Finish the current harbor maneuver";
            float wait=IroncladBombardCooldownRemaining(ship);
            return wait>0?$"Bombardment recharging · {Mathf.CeilToInt(wait)}s":"";
        }

        public string IroncladBombardTargetReason(int player,EntityState ship,EntityState target)
        {
            string reason=IroncladBombardReason(player,ship);
            if(reason!="")return reason;
            if(target?.def.kind!=EntityKind.Building||!AreEnemies(player,target.owner)||!IsVisible(player,target)||!CanAttackTarget(ship,target))
                return "Choose a visible hostile building";
            return (target.position-ship.position).sqrMagnitude>IroncladBombardRange*IroncladBombardRange?
                "Building is beyond bombardment range":"";
        }

        private CommandResult LaunchIroncladBombardment(GameCommand command)
        {
            var ship=command.actors.Length==1?Get(command.actors[0]):null;
            var target=Get(command.target);
            string reason=IroncladBombardTargetReason(command.player,ship,target);
            if(reason!="")return CommandResult.Fail(reason);
            var delta=target.position-ship.position;
            ship.facing=delta.normalized;
            ship.fireAt=-1;
            ship.attackReadyAt=Mathf.Max(ship.attackReadyAt,Time+.8f);
            ship.ironcladBombardReadyAt=Time+IroncladBombardCooldown;
            float damage=IroncladBombardBaseDamage*AttackFactor(ship,target);
            Projectiles.Add(new ProjectileState{
                source=ship.id,target=target.id,owner=ship.owner,start=ship.position,end=target.position,
                firedAt=Time,hitAt=Time+Mathf.Max(.4f,delta.magnitude/IroncladShellSpeed),
                damage=damage,baseDamage=damage,kind=DamageKind.Siege,baseKind=DamageKind.Siege,
                splash=IroncladBombardRadius,ironcladBombard=true
            });
            var fire=Emit("Fire",ship.owner,ship.id,DamageKind.Siege.ToString(),damage,target.id);
            fire.hasFireMode=true;
            Emit("IroncladBombardment",ship.owner,ship.id,"Bombardment launched",damage,target.id,target.position);
            return CommandResult.Ok();
        }

        private void ResolveIroncladBombardment(ProjectileState shell)
        {
            if(!IsPlayerActive(shell.owner))return;
            var victims=new List<EntityState>();
            foreach(var candidate in Nearby(shell.end,IroncladBombardRadius))
                if(!candidate.def.waterborne&&candidate.garrisonedIn==0&&candidate.def.kind!=EntityKind.Resource&&
                    AreEnemies(shell.owner,candidate.owner)&&IsHostileTarget(shell.owner,candidate))victims.Add(candidate);
            float total=0;
            foreach(var victim in victims)
            {
                float factor=victim.def.id=="dock"?.6f:victim.def.kind==EntityKind.Building?2.5f:
                    victim.Worker?.2f:(victim.def.tags&Tags.Artillery)!=0?.5f:1;
                float damage=shell.baseDamage*factor*(victim.id==shell.target?1:.5f);
                ApplyDamage(victim,damage,DamageKind.Siege,shell.owner,shell.source);
                total+=damage;
            }
            Emit("Impact",shell.owner,shell.source,"Ironclad bombardment",total,shell.target,shell.end);
        }

        private static bool ValidTexasNavyResearch(PlayerSnapshot player,TechDef tech,string producer,ProductionJob job)=>
            player.state.revolutionId==TexasRevolt&&player.state.age>=tech.age&&producer=="dock"&&
            Array.IndexOf(player.technologies,TexasNavyPermit)>=0&&Array.IndexOf(player.technologies,job.item)<0&&
            job.count==1&&job.paid.Equals(default(Cost))&&job.population==0&&job.paidInfluence==0&&
            job.duration==tech.time&&job.elapsed<job.duration;

        private static void ValidateIroncladBombardment(WorldSnapshot snapshot,ProjectileState shell,Action<bool,string> require)
        {
            var source=Array.Find(snapshot.entities,entry=>entry.state.id==shell.source);
            var target=Array.Find(snapshot.entities,entry=>entry.state.id==shell.target);
            require(IsIronclad(source?.definition)&&target?.state!=null&&shell.owner>=0&&
                shell.kind==DamageKind.Siege&&shell.baseKind==DamageKind.Siege&&shell.baseDamage==shell.damage&&
                shell.damage>0&&shell.siegeDamage==0&&shell.splash==IroncladBombardRadius&&
                !shell.ridgeJavelin&&!shell.galleassRoundel&&!shell.napoleonCaseShot&&!shell.incendiary&&!shell.launchedGrenade&&
                SnapshotCodec.Finite(shell.start)&&SnapshotCodec.Finite(shell.end)&&SnapshotCodec.Finite(shell.firedAt)&&
                shell.firedAt<=snapshot.time&&
                (shell.end-shell.start).sqrMagnitude<=IroncladBombardRange*IroncladBombardRange+.001f&&
                Mathf.Abs(shell.hitAt-(shell.firedAt+Mathf.Max(.4f,Vector2.Distance(shell.start,shell.end)/IroncladShellSpeed)))<.002f,
                "Ironclad bombardment shell");
        }

        internal static bool RemoveTexasNavyRules(RuleCatalog rules)
        {
            if(rules.Card(TexasNavyCard)==null)return false;
            rules.cards=Array.FindAll(rules.cards,card=>card.id is not (TexasNavyCard or TexasIroncladCard));
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=TexasNavyPermit&&!TexasNavyResearch(tech.id));
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id!=TexasIronclad);
            var route=Array.Find(rules.revolutions,revolt=>revolt.id==TexasRevolt);
            route.cards=Array.FindAll(route.cards,id=>id is not (TexasNavyCard or TexasIroncladCard));
            return true;
        }
    }
}
