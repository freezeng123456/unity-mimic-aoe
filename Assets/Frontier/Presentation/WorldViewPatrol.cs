using UnityEngine;

namespace Frontier
{
    public sealed partial class WorldView
    {
        private readonly LineRenderer[] patrolSegments=new LineRenderer[World.MaxPatrolWaypoints];
        private readonly LineRenderer[] patrolMarkers=new LineRenderer[World.MaxPatrolWaypoints];
        private readonly Vector2[] patrolPoints=new Vector2[World.MaxPatrolWaypoints];

        private void HidePatrolRoute()
        {
            for(int i=0;i<patrolSegments.Length;i++)
            {
                if(patrolSegments[i]!=null)SetActive(patrolSegments[i].gameObject,false);
                if(patrolMarkers[i]!=null)SetActive(patrolMarkers[i].gameObject,false);
            }
        }

        private void UpdatePatrolRoute()
        {
            var world=game.World;
            var unit=game.Controls.FirstSelected;
            if(world==null||game.IsWatching||game.Autoplay||unit?.Alive!=true||unit.owner!=game.LocalPlayerSlot||
                unit.orders.Count==0||!World.IsPatrolOrder(unit.orders.Peek().kind))
            {
                HidePatrolRoute();
                return;
            }

            int count=0;
            foreach(var waypoint in unit.orders)
            {
                if(count==patrolPoints.Length||!World.IsPatrolOrder(waypoint.kind))break;
                patrolPoints[count++]=waypoint.hasResolvedPoint?waypoint.resolvedPoint:waypoint.point;
            }

            Color routeColor=new Color(.89f,.79f,.49f,.6f);
            Vector3 Surface(Vector2 point)=>new Vector3(point.x,world.SurfaceHeight(point,unit.def.waterborne)+.24f,point.y);
            bool Seen(Vector2 point)=>world.Fog.At(unit.owner,point)!=VisibilityState.Unexplored;
            for(int i=0;i<patrolSegments.Length;i++)
            {
                int next=i+1<count?i+1:0;
                bool drawSegment=i<count&&(count>2||i==0)&&Seen(patrolPoints[i])&&Seen(patrolPoints[next]);
                if(drawSegment)
                {
                    var line=patrolSegments[i]??=NewLine("Patrol leg",.09f);
                    line.positionCount=2;
                    line.SetPosition(0,Surface(patrolPoints[i]));
                    line.SetPosition(1,Surface(patrolPoints[next]));
                    TintLine(line,routeColor);
                }
                if(patrolSegments[i]!=null)SetActive(patrolSegments[i].gameObject,drawSegment);

                bool drawMarker=i<count&&Seen(patrolPoints[i]);
                if(drawMarker)
                {
                    var marker=patrolMarkers[i]??=NewLine("Patrol waypoint",.14f);
                    marker.loop=true;
                    marker.positionCount=4;
                    Vector3 point=Surface(patrolPoints[i]);
                    float radius=i==0?.7f:.44f;
                    marker.SetPosition(0,point+Vector3.right*radius);
                    marker.SetPosition(1,point+Vector3.forward*radius);
                    marker.SetPosition(2,point-Vector3.right*radius);
                    marker.SetPosition(3,point-Vector3.forward*radius);
                    TintLine(marker,i==0?new Color(1,.87f,.52f):routeColor);
                }
                if(patrolMarkers[i]!=null)SetActive(patrolMarkers[i].gameObject,drawMarker);
            }
        }
    }
}
