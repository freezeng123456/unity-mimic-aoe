using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        internal static bool FormationOrderValid(GameCommand command)
        {
            if(command.formation==MovementFormation.Automatic)return true;
            return ((command.formation is MovementFormation.Line or MovementFormation.Loose or MovementFormation.Column)||IsNavalFormation(command.formation))&&
                command.kind==CommandKind.Order&&(command.order is OrderKind.Move or OrderKind.AttackMove or OrderKind.Patrol);
        }

        private bool TryShapedFormation(GameCommand command,MovementFormation formation,List<EntityState> actors,List<int> indices,
            GridNavigation navigation,float baseSpacing,Vector2[] destinations)
        {
            // Resolve an entire layout in one channel before the caller changes
            // any queues. The automatic allocator handles ground too tight for it.
            float radius=baseSpacing*.38f;
            Vector2 center=navigation.NearestWalkable(command.point,radius);
            if(!navigation.IsWalkable(center,radius))return false;
            var origins=new Vector2[indices.Count];
            Vector2 average=Vector2.zero;
            for(int i=0;i<indices.Count;i++)
            {
                var actor=actors[indices[i]];
                origins[i]=FormationOrigin(actor,command.append);
                average+=origins[i];
            }
            Vector2 forward=center-average/indices.Count;
            forward=forward.sqrMagnitude>.04f?forward.normalized:Vector2.up;
            Vector2 side=new Vector2(forward.y,-forward.x);
            if(IsNavalFormation(formation))
                return TryNavalFormation(formation,actors,indices,navigation,center,forward,side,baseSpacing,radius,origins,destinations);

            int columns=FormationColumns(formation,indices.Count);
            int rows=(indices.Count+columns-1)/columns;
            float spacing=formation==MovementFormation.Loose?baseSpacing*1.85f:baseSpacing;
            var layout=new Vector2[indices.Count];
            // A slight shift can preserve a complete formation at a wall or
            // map edge. Every slot stays connected to the destination's ground.
            var shifts=new[]{Vector2.zero,-forward*spacing,forward*spacing,side*spacing,-side*spacing};
            bool fits=false;
            foreach(var shift in shifts)
            {
                if(!FillFormation(formation,navigation,center,center+shift,forward,side,
                    columns,rows,spacing,radius,layout))continue;
                fits=true;
                break;
            }
            // At a narrow crossing keep ranks facing along the deck. Only shrink a
            // formation that failed at its requested width; retain automatic slots
            // for obstructions, oversized groups and non-bridge destinations.
            if(!fits&&navigation==Navigation&&formation is MovementFormation.Line or MovementFormation.Loose)
            {
                foreach(var span in Layout.Bridges)
                {
                    if(!span.Approach(center))continue;
                    forward=Vector2.Dot(forward,span.Direction)<0?-span.Direction:span.Direction;
                    side=new Vector2(forward.y,-forward.x);
                    var anchor=span.Point(span.Local(center).x,0);
                    int maxColumns=Mathf.FloorToInt(2*(span.HalfWidth-radius)/spacing)+1;
                    for(columns=Mathf.Min(columns,maxColumns);columns>=1;columns--)
                    {
                        rows=(indices.Count+columns-1)/columns;
                        if(!FillFormation(formation,navigation,center,anchor,forward,side,
                            columns,rows,spacing,radius,layout))continue;
                        fits=true;
                        break;
                    }
                    break;
                }
            }
            if(!fits)return false;

            var ordering=new List<int>(indices.Count);
            for(int i=0;i<indices.Count;i++)ordering.Add(i);
            ordering.Sort((left,right)=>{
                var a=actors[indices[left]];
                var b=actors[indices[right]];
                int rank=FormationRank(a).CompareTo(FormationRank(b));
                if(rank!=0)return rank;
                int depth=Vector2.Dot(origins[right],forward).CompareTo(Vector2.Dot(origins[left],forward));
                return depth!=0?depth:a.id.CompareTo(b.id);
            });
            var byLane=Comparer<int>.Create((left,right)=>{
                int lane=Vector2.Dot(origins[left],side).CompareTo(Vector2.Dot(origins[right],side));
                return lane!=0?lane:actors[indices[left]].id.CompareTo(actors[indices[right]].id);
            });
            if(columns>1)
                for(int first=0;first<ordering.Count;first+=columns)
                    ordering.Sort(first,Mathf.Min(columns,ordering.Count-first),byLane);
            for(int i=0;i<ordering.Count;i++)destinations[indices[ordering[i]]]=layout[i];
            return true;
        }

        private static bool FillFormation(MovementFormation type,GridNavigation navigation,
            Vector2 center,Vector2 anchor,Vector2 forward,Vector2 side,int columns,int rows,
            float spacing,float radius,Vector2[] layout)
        {
            if(!navigation.IsWalkable(anchor,radius))return false;
            for(int row=0;row<rows;row++)
            {
                int count=Mathf.Min(columns,layout.Length-row*columns);
                float depth=type==MovementFormation.Column?-row:(rows-1)*.5f-row;
                float stagger=type==MovementFormation.Loose&&rows>1?(row%2==0?-.25f:.25f):0;
                for(int column=0;column<count;column++)
                {
                    float width=column-(count-1)*.5f+stagger;
                    Vector2 point=anchor+side*(width*spacing)+forward*(depth*spacing);
                    if(!navigation.ClearLine(center,point,radius))return false;
                    layout[row*columns+column]=point;
                }
            }
            return true;
        }

        private static int FormationColumns(MovementFormation type,int size)
        {
            return type switch
            {
                MovementFormation.Line=>Mathf.Min(size,8),
                MovementFormation.Loose=>Mathf.Min(size,Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(size)*1.25f),3,8)),
                _=>Mathf.CeilToInt(size/12f)
            };
        }

        private static Vector2 FormationOrigin(EntityState unit,bool append)
        {
            var point=unit.position;
            if(append)foreach(var order in unit.orders)
                if(IsWaypointOrder(order.kind)&&order.kind!=OrderKind.PatrolOrigin)point=order.point;
            return point;
        }

        private int FormationRank(EntityState unit)
        {
            if(unit.Worker||unit.Healer||unit.def.civilian||unit.def.transportShip&&unit.occupants.Count>0)return 3;
            if((unit.def.tags&Tags.Artillery)!=0)return 2;
            return IsMeleeMode(unit)||(unit.def.tags&Tags.HeavyInfantry)!=0?0:1;
        }
    }
}
