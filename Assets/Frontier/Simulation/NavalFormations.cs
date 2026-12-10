using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        internal static bool IsNavalFormation(MovementFormation formation)
            =>formation is MovementFormation.Flank or MovementFormation.Square or MovementFormation.Ring;

        private static bool IsFleetSupport(EntityState ship)
            =>ship.def.civilian||ship.def.fishingBoat||ship.def.transportShip&&ship.occupants.Count>0;

        internal static bool KeepsEscortCourse(MovementFormation formation,EntityState ship)
            =>formation==MovementFormation.Ring&&ship.def.waterborne&&IsFleetSupport(ship);

        private static bool TryNavalFormation(MovementFormation shape,List<EntityState> actors,List<int> indices,
            GridNavigation navigation,Vector2 center,Vector2 forward,Vector2 side,float spacing,float radius,
            Vector2[] origins,Vector2[] destinations)
        {
            var escorts=new List<int>();
            var support=new List<int>();
            for(int i=0;i<indices.Count;i++)
            {
                if(IsFleetSupport(actors[indices[i]]))support.Add(i);
                else escorts.Add(i);
            }
            if(escorts.Count==0||shape==MovementFormation.Flank&&escorts.Count<2)
            {
                escorts.AddRange(support);
                support.Clear();
            }

            var local=new Vector2[indices.Count];
            float interiorRadius=ArrangeFleetInterior(local,support.Count,spacing);
            if(shape==MovementFormation.Flank)
                ArrangeFleetWings(local,support.Count,escorts.Count,spacing,interiorRadius);
            else ArrangeFleetPerimeter(local,support.Count,escorts.Count,spacing,interiorRadius,shape==MovementFormation.Square);

            var shifts=new[]{Vector2.zero,-forward*spacing,forward*spacing,side*spacing,-side*spacing};
            var points=new Vector2[indices.Count];
            foreach(var shift in shifts)
            {
                var anchor=center+shift;
                if(!navigation.IsWalkable(anchor,radius))continue;
                bool fits=true;
                for(int i=0;i<points.Length;i++)
                {
                    points[i]=anchor+side*local[i].x+forward*local[i].y;
                    if(navigation.ClearLine(center,points[i],radius))continue;
                    fits=false;
                    break;
                }
                if(!fits)continue;
                int interiorCount=support.Count;
                AssignFleetSlots(support,0,actors,indices,origins,points,destinations);
                AssignFleetSlots(escorts,interiorCount,actors,indices,origins,points,destinations);
                return true;
            }
            return false;
        }

        private static float ArrangeFleetInterior(Vector2[] slots,int count,float spacing)
        {
            if(count==0)return 0;
            int columns=Mathf.CeilToInt(Mathf.Sqrt(count));
            int rows=(count+columns-1)/columns;
            float radius=0;
            for(int i=0;i<count;i++)
            {
                int row=i/columns;
                int width=Mathf.Min(columns,count-row*columns);
                slots[i]=new Vector2(i%columns-(width-1)*.5f,(rows-1)*.5f-row)*spacing;
                radius=Mathf.Max(radius,slots[i].magnitude);
            }
            return radius;
        }

        private static void ArrangeFleetWings(Vector2[] slots,int inside,int count,float spacing,float interiorRadius)
        {
            int wingWidth=(count+7)/8;
            int rowWidth=wingWidth*2;
            int rows=(count+rowWidth-1)/rowWidth;
            for(int i=0;i<count;i++)
            {
                int row=i/rowWidth;
                float wing=i%2==0?-1:1;
                int lane=i%rowWidth/2;
                slots[inside+i]=new Vector2(wing*(1.05f+lane+row*.16f),(rows-1)*.5f-row)*spacing;
            }
            for(int i=0;i<inside;i++)slots[i].y-=(rows+1)*.5f*spacing+interiorRadius;
        }

        private static void ArrangeFleetPerimeter(Vector2[] slots,int inside,int count,float spacing,float interiorRadius,bool square)
        {
            float spacingRadius=count>1?spacing/(2*Mathf.Sin(Mathf.PI/count)):spacing;
            float radius=Mathf.Max(spacingRadius,interiorRadius+spacing);
            for(int i=0;i<count;i++)
            {
                float angle=2*Mathf.PI*i/count+(square?Mathf.PI*.25f:0);
                var spoke=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                if(square)spoke/=Mathf.Max(Mathf.Abs(spoke.x),Mathf.Abs(spoke.y));
                slots[inside+i]=spoke*radius;
            }
        }

        private static void AssignFleetSlots(List<int> ships,int first,List<EntityState> actors,List<int> indices,
            Vector2[] origins,Vector2[] points,Vector2[] destinations)
        {
            int count=ships.Count;
            for(int slot=first;slot<first+count;slot++)
            {
                int nearest=0;
                float distance=float.PositiveInfinity;
                for(int i=0;i<ships.Count;i++)
                {
                    int ship=ships[i];
                    float candidate=(origins[ship]-points[slot]).sqrMagnitude;
                    if(candidate<distance||candidate==distance&&actors[indices[ship]].id<actors[indices[ships[nearest]]].id)
                    {
                        nearest=i;
                        distance=candidate;
                    }
                }
                destinations[indices[ships[nearest]]]=points[slot];
                ships.RemoveAt(nearest);
            }
        }
    }
}
