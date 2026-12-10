using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [Serializable] public struct AllyNavalShipSnapshot
    {
        public int id;
        public Vector2 station;
    }

    [Serializable] public sealed class AllyNavalAttackSnapshot
    {
        public int requester;
        public Vector2 position;
        public float endsAt;
        public AllyNavalShipSnapshot[] ships;
    }

    public partial class World
    {
        internal bool IsAllyNavalSite(Vector2 point)=>IsOnTacticMap(point)&&IsWater(point)&&!IsBridge(point);

        internal string AllyNavalAttackReason(GameCommand command)
        {
            string reason=AllyTacticAvailability(command);
            if(reason!="")return reason;
            if(!IsAllyNavalSite(command.point)||!FormationOrderValid(command)||command.actors?.Length>0)
                return "Choose a location on open water";
            if(Fog.At(command.player,command.point)==VisibilityState.Unexplored)return "Chart the water before requesting a naval attack";
            return "";
        }

        internal bool NavalStationReachable(EntityState ship,Vector2 station)
            =>IsWater(station)&&NavalPathExists(WaterNavigation,ship.position,station,ship.def.radius);
    }

    public sealed partial class AiWaterEconomy
    {
        const int MaximumAlliedWarships=4;
        const float AlliedNavalAttackSeconds=90;
        const float NavalSectorRadius=18;
        AllyNavalAttackSnapshot allyNavalAttack;

        bool AvailableForNavalAttack(EntityState ship)
        {
            if(ship==null||!ship.Alive||!ship.Complete||ship.owner!=player||!ship.def.waterborne||!ship.Military||ship.def.damage<=0||
                ship.garrisonedIn!=0||ship.hp<world.MaxHp(ship)*.45f||ship.occupants.Count>0||ship.queue.Count>0||
                navalOperations.UsesTransportHull(ship.id))return false;
            if(ship.orders.Count>0&&ship.orders.Peek().kind is OrderKind.DockRepair or OrderKind.TransportBerth or OrderKind.Disembark)
                return false;
            return !ship.def.transportShip||!world.Entities.Exists(unit=>unit.Alive&&unit.orders.Count>0&&
                unit.orders.Peek().kind==OrderKind.Embark&&unit.orders.Peek().target==ship.id);
        }

        internal bool IsAssignedToAllyNavalAttack(int id)
            =>allyNavalAttack!=null&&Array.Exists(allyNavalAttack.ships,ship=>ship.id==id);

        internal CommandResult AcceptAllyNavalAttack(int requester,Vector2 position)
        {
            if(allyNavalAttack!=null)return CommandResult.Fail("Ally already has a naval attack in progress");
            if(world.Players[player].age<2)return CommandResult.Fail("Ally is still in the first era");
            var candidates=world.Entities.FindAll(AvailableForNavalAttack);
            if(candidates.Count==0)return CommandResult.Fail("Ally has no available armed ships");
            candidates.Sort((first,second)=>
            {
                int distance=(first.position-position).sqrMagnitude.CompareTo((second.position-position).sqrMagnitude);
                return distance!=0?distance:first.id.CompareTo(second.id);
            });
            // Preserve a patrol or escort hull when the ally has a larger fleet.
            int limit=Math.Min(MaximumAlliedWarships,candidates.Count>=3?candidates.Count-1:candidates.Count);
            var stations=new List<Vector2>{position};
            for(int ring=1;ring<=2;ring++)
                for(int direction=0;direction<8;direction++)
                {
                    float angle=direction*Mathf.PI/4;
                    stations.Add(position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*ring*3.8f);
                }
            var ships=new List<AllyNavalShipSnapshot>();
            foreach(var boat in candidates)
            {
                int berth=stations.FindIndex(station=>world.NavalStationReachable(boat,station));
                if(berth<0)continue;
                ships.Add(new AllyNavalShipSnapshot{id=boat.id,station=stations[berth]});
                stations.RemoveAt(berth);
                if(ships.Count==limit)break;
            }
            if(ships.Count==0)return CommandResult.Fail("Ally warships cannot reach the marked water");
            allyNavalAttack=new AllyNavalAttackSnapshot{requester=requester,position=position,
                endsAt=world.Time+AlliedNavalAttackSeconds,ships=ships.ToArray()};
            string message=$"Player {player+1} is sending {ships.Count} "+(ships.Count==1?"warship":"warships");
            NavalAttackEvent("AllyNavalAttackAccepted",message);
            return CommandResult.Ok(message);
        }

        void NavalAttackEvent(string kind,string message)
        {
            var mission=allyNavalAttack;
            var ev=world.Emit(kind,mission.requester,0,message,mission.ships.Length,0,mission.position);
            ev.visibilityMask=(1<<player)|(1<<mission.requester);
        }

        void ReleaseNavalAttacker(EntityState ship)
        {
            if(ship?.Alive==true&&ship.owner==player&&ship.orders.Count>0&&
                ship.orders.Peek().kind is OrderKind.Attack or OrderKind.AttackMove)
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{ship.id},order=OrderKind.Stop});
        }

        void FinishAllyNavalAttack(string message)
        {
            foreach(var assignment in allyNavalAttack.ships)ReleaseNavalAttacker(world.Get(assignment.id));
            NavalAttackEvent("AllyNavalAttackEnded",message);
            allyNavalAttack=null;
        }

        void ReviewAllyNavalAttack(List<EntityState> enemies)
        {
            var mission=allyNavalAttack;
            if(mission==null)return;
            if(world.TreatyActive||world.CeasefireActive)
            {FinishAllyNavalAttack("Ally naval attack ended with the ceasefire");return;}
            if(world.Time>=mission.endsAt||!world.IsPlayerActive(mission.requester)||!world.AreAllies(player,mission.requester))
            {FinishAllyNavalAttack("Ally naval support ended. Warships are returning to patrol");return;}

            var remaining=new List<AllyNavalShipSnapshot>(mission.ships.Length);
            foreach(var assignment in mission.ships)
            {
                var boat=world.Get(assignment.id);
                if(!AvailableForNavalAttack(boat)||!world.WaterNavigation.IsWalkable(assignment.station,boat.def.radius))
                {ReleaseNavalAttacker(boat);continue;}
                remaining.Add(assignment);
                CommandNavalAttacker(boat,assignment.station,mission.position,enemies);
            }
            if(remaining.Count==0)FinishAllyNavalAttack("No ally warships remain available for this attack");
            else if(remaining.Count!=mission.ships.Length)mission.ships=remaining.ToArray();
        }

        void CommandNavalAttacker(EntityState boat,Vector2 station,Vector2 sector,List<EntityState> enemies)
        {
            var order=boat.orders.Count==0?null:boat.orders.Peek();
            float distance=(boat.position-station).sqrMagnitude;
            EntityState target=null;
            float nearest=float.MaxValue;
            if(distance<=10*10)
                foreach(var enemy in enemies)
                {
                    if((!enemy.def.waterborne&&enemy.def.kind!=EntityKind.Building)||
                        (enemy.position-sector).sqrMagnitude>NavalSectorRadius*NavalSectorRadius||
                        !world.IsVisible(player,enemy)||!world.CanAttackTarget(boat,enemy))continue;
                    float range=world.EdgeDistance(boat,enemy);
                    if(range>=nearest||range<boat.def.minRange)continue;
                    if(range>world.RangedRange(boat,enemy)&&!ReachableWithinNavalSector(boat,enemy,sector))continue;
                    target=enemy;
                    nearest=range;
                }
            if(target!=null)
            {
                if(order?.kind!=OrderKind.Attack||order.target!=target.id)
                    Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},order=OrderKind.Attack,target=target.id});
            }
            else if(distance>2.5f*2.5f)
            {
                if(order?.kind!=OrderKind.AttackMove||(order.point-station).sqrMagnitude>1)
                    Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},order=OrderKind.AttackMove,point=station});
            }
            else if(!boat.hold)
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},order=OrderKind.Hold});
        }

        bool ReachableWithinNavalSector(EntityState boat,EntityState enemy,Vector2 sector)
        {
            Vector2 firingPoint=world.WaterNavigation.NearestWalkable(enemy.position,boat.def.radius);
            if((firingPoint-sector).sqrMagnitude>NavalSectorRadius*NavalSectorRadius)return false;
            float edge=enemy.def.kind==EntityKind.Building?world.BuildingFootprintDistance(enemy.def,enemy.position,firingPoint):
                Vector2.Distance(enemy.position,firingPoint)-enemy.def.radius;
            return edge-boat.def.radius<=world.RangedRange(boat,enemy)&&world.NavalStationReachable(boat,firingPoint);
        }

        AllyNavalAttackSnapshot[] CaptureAllyNavalAttack()
            =>allyNavalAttack==null?Array.Empty<AllyNavalAttackSnapshot>():new[]{SnapshotCodec.Clone(allyNavalAttack)};

        void RestoreAllyNavalAttack(AllyNavalAttackSnapshot[] saved)
        {
            allyNavalAttack=null;
            if(saved==null||saved.Length==0)return;
            var mission=saved[0];
            AiSaveValidation.Require(saved.Length==1&&mission!=null&&world.SupportsAiDiplomacy&&
                mission.requester!=player&&world.AreAllies(player,mission.requester)&&world.IsAllyNavalSite(mission.position)&&
                AiSaveValidation.Clock(mission.endsAt)&&mission.endsAt<=world.Time+AlliedNavalAttackSeconds+.01f&&
                mission.ships!=null&&mission.ships.Length>0&&mission.ships.Length<=MaximumAlliedWarships,"ally naval attack");
            var ids=new HashSet<int>();
            foreach(var assignment in mission.ships)
                AiSaveValidation.Require(assignment.id>0&&ids.Add(assignment.id)&&world.IsOnTacticMap(assignment.station)&&
                    world.IsWater(assignment.station)&&(assignment.station-mission.position).sqrMagnitude<8*8,"ally naval ship");
            allyNavalAttack=SnapshotCodec.Clone(mission);
        }
    }
}
