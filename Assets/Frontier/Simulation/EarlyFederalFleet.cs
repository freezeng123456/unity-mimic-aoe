using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string FederalSloop="federal_sloop";
        public const string FederalSloopsCard="federal_two_sloops";
        public const string HumpbackWhale="humpback_whale";
        public const float SloopBroadsideRange=14, SloopBroadsideCooldown=60;
        private const float SloopBroadsideDamage=17, SloopBroadsideShellSpeed=29;
        public const int WhaleGatherCapacity=4;

        public static bool HasFederalSloops(string civilization)=>civilization is UnitedStates or Mexico;

        public float SloopBroadsideRemaining(EntityState ship)=>
            ship?.def.id==FederalSloop?Mathf.Max(0,ship.sloopBroadsideReadyAt-Time):0;

        public string SloopBroadsideReason(int player,EntityState ship)
        {
            if(ship?.def.id!=FederalSloop||ship.owner!=player||!ship.Alive||!ship.Complete||!IsWater(ship.position))
                return "Select your Sloop in navigable water";
            if(TreatyActive||CeasefireActive)return "Broadside is unavailable during a truce";
            if(ship.orders.Count>0&&ship.orders.Peek().kind is OrderKind.Disembark or OrderKind.TransportBerth or OrderKind.DockRepair)
                return "Finish the current harbor maneuver";
            return SloopBroadsideRemaining(ship)>0?"Broadside recharging":"";
        }

        public string SloopBroadsideTargetReason(int player,EntityState ship,EntityState target)
        {
            string reason=SloopBroadsideReason(player,ship);
            if(reason!="")return reason;
            if(target?.def.kind!=EntityKind.Unit||(!target.def.waterborne&&(target.def.tags&Tags.Artillery)==0)||
                !AreEnemies(player,target.owner)||!IsVisible(player,target)||!CanAttackTarget(ship,target))
                return "Choose a visible enemy ship or artillery unit";
            return (target.position-ship.position).sqrMagnitude>SloopBroadsideRange*SloopBroadsideRange?
                "Target is beyond broadside range":"";
        }

        private CommandResult FireSloopBroadside(GameCommand command)
        {
            var ship=command.actors.Length==1?Get(command.actors[0]):null;
            var target=Get(command.target);
            string reason=SloopBroadsideTargetReason(command.player,ship,target);
            if(reason!="")return CommandResult.Fail(reason);
            Vector2 bearing=(target.position-ship.position).normalized;
            if(bearing==Vector2.zero)bearing=Vector2.right;
            Vector2 along=new Vector2(-bearing.y,bearing.x);
            ship.facing=bearing;
            ship.fireAt=-1;
            ship.attackReadyAt=Mathf.Max(ship.attackReadyAt,Time+.75f);
            ship.sloopBroadsideReadyAt=Time+SloopBroadsideCooldown;
            float baseDamage=SloopBroadsideDamage*AttackFactor(ship,target);
            float damage=baseDamage*(target.def.waterborne?2:1);
            for(int i=-1;i<=1;i++)
            {
                var origin=ship.position+bearing*.6f+along*(i*.72f);
                Projectiles.Add(new ProjectileState
                {
                    source=ship.id,target=target.id,owner=ship.owner,start=origin,end=target.position,
                    firedAt=Time,hitAt=Time+Mathf.Max(.15f,Vector2.Distance(origin,target.position)/SloopBroadsideShellSpeed)+(i+1)*.06f,
                    kind=DamageKind.Siege,baseKind=DamageKind.Siege,baseDamage=baseDamage,damage=damage
                });
            }
            var fire=Emit("Fire",ship.owner,ship.id,DamageKind.Siege.ToString(),damage,target.id);
            fire.hasFireMode=true;
            Emit("SloopBroadside",ship.owner,ship.id,"Three-shot broadside",damage*3,target.id,target.position);
            return CommandResult.Ok("Broadside fired");
        }

        private void InitializeOffshoreWhales()
        {
            var whale=Rules.Entity(HumpbackWhale);
            if(HasScenario||MapId!=MapTopology.Estuary||whale==null)return;
            var mouth=MapLayout.CenterAt(Layout.Channels[0],122);
            foreach(float offset in new[]{-11f,11f})
            {
                var point=mouth+Vector2.right*offset;
                if(Layout.SignedBankDistance(point)<-7&&WaterNavigation.IsWalkable(point,whale.radius))
                    Spawn(HumpbackWhale,-1,point);
            }
        }

        private static bool AimedAtWhale(EntityState vessel,EntityState whale)=>
            vessel.Alive&&vessel.garrisonedIn==0&&vessel.def.waterborne&&vessel.def.fishingBoat&&
            vessel.orders.Count>0&&vessel.orders.Peek().kind==OrderKind.Gather&&vessel.orders.Peek().target==whale.id;

        internal bool WhaleWorkAvailable(EntityState whale,int observer,EntityState except=null)
        {
            int assigned=0;
            foreach(var vessel in Entities)
                if(vessel!=except&&IsVisible(observer,vessel)&&AimedAtWhale(vessel,whale)&&++assigned>=WhaleGatherCapacity)
                    return false;
            return true;
        }

        private bool HasWhaleWorkSlot(EntityState vessel,EntityState whale)
        {
            int earlier=0;
            foreach(var other in Nearby(whale.position,6))
                if(other.id<vessel.id&&AimedAtWhale(other,whale)&&EdgeDistance(other,whale)<=1.5f&&
                    ++earlier>=WhaleGatherCapacity)return false;
            return true;
        }

        internal static bool RemoveEarlyFederalFleetRules(RuleCatalog rules)
        {
            if(rules.Entity(FederalSloop)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id is not (FederalSloop or HumpbackWhale));
            rules.cards=Array.FindAll(rules.cards,card=>card.id!=FederalSloopsCard);
            return true;
        }
    }
}
