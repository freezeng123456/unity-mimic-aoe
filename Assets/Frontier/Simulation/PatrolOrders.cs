using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const int MaxPatrolWaypoints=8;
        private const float PatrolWaypointSeparationSquared=2.25f;

        public static bool IsPatrolOrder(OrderKind kind)=>kind is OrderKind.Patrol or OrderKind.PatrolOrigin;
        private static bool IsWaypointOrder(OrderKind kind)=>kind is OrderKind.Move or OrderKind.AttackMove||IsPatrolOrder(kind);

        private static bool PatrolUnitDefinition(EntityDef definition)=>definition.kind==EntityKind.Unit&&
            !definition.civilian&&!definition.scout&&!definition.healer&&(definition.tags&Tags.Villager)==0&&definition.damage>0;

        public bool CanPatrol(EntityState unit)=>unit?.Alive==true&&unit.Complete&&unit.owner>=0&&unit.garrisonedIn==0&&
            IsPlayerActive(unit.owner)&&PatrolUnitDefinition(unit.def)&&!IsTrainingTransportRecruiting(unit);

        private static string PatrolWaypointReason(EntityState unit,Vector2 point,bool extend)
        {
            if(!extend)
                return (unit.position-point).sqrMagnitude<PatrolWaypointSeparationSquared?"Choose a waypoint away from the starting point":"";
            if(unit.orders.Count>=MaxPatrolWaypoints)return "Patrol already has "+MaxPatrolWaypoints+" waypoints";
            foreach(var order in unit.orders)
            {
                if(!IsPatrolOrder(order.kind))return "Finish or replace this patrol before adding a waypoint";
                if((order.point-point).sqrMagnitude<PatrolWaypointSeparationSquared)return "Choose a distinct patrol waypoint";
            }
            return "";
        }

        private static void AppendPatrolWaypoint(EntityState unit,Vector2 point)
        {
            // Keep the current leg intact. New points go immediately before
            // the original return point, even after the queue has rotated.
            var route=unit.orders.ToArray();
            unit.orders.Clear();
            for(int i=0;i<route.Length;i++)
            {
                if(i>0&&route[i].kind==OrderKind.PatrolOrigin)unit.orders.Enqueue(new UnitOrder(OrderKind.Patrol,point));
                unit.orders.Enqueue(route[i]);
            }
            if(route[0].kind==OrderKind.PatrolOrigin)unit.orders.Enqueue(new UnitOrder(OrderKind.Patrol,point));
        }

        private void AdvancePatrol(EntityState unit,UnitOrder completed)
        {
            unit.orders.Dequeue();
            bool hasFollowingOrder=false;
            foreach(var order in unit.orders)
                if(!IsPatrolOrder(order.kind)){hasFollowingOrder=true;break;}
            if(hasFollowingOrder)
            {
                // A queued ordinary order takes over after the current leg.
                while(unit.orders.Count>0&&IsPatrolOrder(unit.orders.Peek().kind))unit.orders.Dequeue();
            }
            else unit.orders.Enqueue(new UnitOrder(completed.kind,completed.point));
            unit.attackTarget=0;
            InvalidateCommandPath(unit);
        }

        private bool PatrolTargetInReach(EntityState unit,EntityState target)
        {
            if(unit.orders.Count==0||!IsPatrolOrder(unit.orders.Peek().kind))return true;
            Vector2 first=unit.orders.Peek().point;
            Vector2 previous=first;
            float corridor=Mathf.Max(7,Mathf.Max(RangedRange(unit),SiegeRange(unit))+2)+target.def.radius;
            float limit=corridor*corridor;
            foreach(var order in unit.orders)
            {
                if(!IsPatrolOrder(order.kind))break;
                if(PatrolSegmentDistanceSquared(previous,order.point,target.position)<=limit)return true;
                previous=order.point;
            }
            return PatrolSegmentDistanceSquared(previous,first,target.position)<=limit;
        }

        private static float PatrolSegmentDistanceSquared(Vector2 start,Vector2 end,Vector2 point)
        {
            Vector2 segment=end-start;
            float fraction=Mathf.Clamp01(Vector2.Dot(point-start,segment)/Mathf.Max(.001f,segment.sqrMagnitude));
            return (point-(start+segment*fraction)).sqrMagnitude;
        }
    }
}
