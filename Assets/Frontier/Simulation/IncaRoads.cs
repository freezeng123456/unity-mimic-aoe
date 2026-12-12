using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public readonly struct IncaRoad
    {
        public readonly int Owner,From,To;
        public readonly Vector2 Start,End;
        public IncaRoad(int owner,int from,int to,Vector2 start,Vector2 end)
        {Owner=owner;From=from;To=to;Start=start;End=end;}

        public bool Contains(Vector2 point)
        {
            var span=End-Start;
            float fraction=Vector2.Dot(point-Start,span)/span.sqrMagnitude;
            return fraction>=0&&fraction<=1&&
                (point-Start-span*fraction).sqrMagnitude<=World.IncaRoadHalfWidth*World.IncaRoadHalfWidth;
        }
    }

    public partial class World
    {
        public const string Inca="inca";
        public const string IncaTambo="inca_tambo";
        public const string IncaHouse="inca_terrace_house";
        public const string IncaLodge="inca_pass_lodge";
        public const string IncaYard="inca_masonry_yard";
        public const string IncaRunner="inca_trail_runner";
        public const string IncaGuard="inca_pass_guard";
        public const string IncaBowman="inca_hillside_bow";
        public const string IncaWallCrew="inca_wall_crew";
        public const float IncaRoadReach=27;
        public const float IncaRoadMinLength=9;
        public const float IncaRoadHalfWidth=1.10f;
        public const float IncaRoadSpeedBonus=.25f;
        public const int IncaTamboLimit=6;
        const float IncaRoadClearance=.55f;

        readonly List<IncaRoad> incaRoads=new List<IncaRoad>();
        readonly HashSet<int> incaRoadHomeLinks=new HashSet<int>();
        int incaRoadNavigationVersion=-1;
        int incaRoadRevision;
        bool? hasIncaRoads;

        public int IncaRoadRevision
        {
            get { RefreshIncaRoads();return incaRoadRevision; }
        }

        public IReadOnlyList<IncaRoad> IncaRoads
        {
            get { RefreshIncaRoads();return incaRoads; }
        }

        void InvalidateIncaRoads()=>incaRoadNavigationVersion=-1;

        bool IsIncaRoadBuilding(EntityState entity)=>entity.owner>=0&&
            Players[entity.owner].civilization==Inca&&entity.def.id is "town" or IncaTambo;

        bool IncaRoadAnchor(EntityState entity)=>IsIncaRoadBuilding(entity)&&entity.Alive&&entity.Complete&&IsPlayerActive(entity.owner);

        void RefreshIncaRoads()
        {
            hasIncaRoads??=Array.Exists(Players,p=>p.civilization==Inca);
            if(!hasIncaRoads.Value||incaRoadNavigationVersion==Navigation.Version)return;
            incaRoadNavigationVersion=Navigation.Version;
            incaRoadRevision++;
            incaRoads.Clear();
            incaRoadHomeLinks.Clear();
            var anchors=Entities.FindAll(IncaRoadAnchor);
            foreach(var anchor in anchors)if(anchor.def.id=="town")incaRoadHomeLinks.Add(anchor.id);
            for(int i=0;i<anchors.Count;i++)for(int j=i+1;j<anchors.Count;j++)
            {
                var a=anchors[i];var b=anchors[j];
                if(a.owner!=b.owner||a.def.id=="town"&&b.def.id=="town")continue;
                if(TryIncaRoad(a.position,a.def,b.position,b.def,out var start,out var end))
                    incaRoads.Add(new IncaRoad(a.owner,a.id,b.id,start,end));
            }
            bool changed;
            do
            {
                changed=false;
                foreach(var road in incaRoads)
                {
                    if(incaRoadHomeLinks.Contains(road.From))changed|=incaRoadHomeLinks.Add(road.To);
                    else if(incaRoadHomeLinks.Contains(road.To))changed|=incaRoadHomeLinks.Add(road.From);
                }
            }while(changed);
        }

        public bool IncaRoadToTown(int entity)
        {
            RefreshIncaRoads();
            return incaRoadHomeLinks.Contains(entity);
        }

        public int PlannedIncaRoadCount(int player,Vector2 point)
        {
            var tambo=Rules.Entity(IncaTambo);
            int count=0;
            foreach(var anchor in Entities)
                if(anchor.owner==player&&IncaRoadAnchor(anchor)&&TryIncaRoad(point,tambo,anchor.position,anchor.def,out _,out _))
                    count++;
            return count;
        }

        public int IncaRoadLinkCount(int entity)
        {
            RefreshIncaRoads();
            int count=0;
            foreach(var road in incaRoads)if(road.From==entity||road.To==entity)count++;
            return count;
        }

        string IncaTamboPlacementReason(int player,Vector2 point)
        {
            int stations=0;
            foreach(var entity in Entities)
                if(entity.owner==player&&entity.Alive&&entity.def.id==IncaTambo&&++stations>=IncaTamboLimit)
                    return "Up to six Tambos per settlement";
            return PlannedIncaRoadCount(player,point)>0?"":"Needs a clear 9–27 m land link to your town or another Tambo";
        }

        bool TryIncaRoad(Vector2 a,EntityDef aDef,Vector2 b,EntityDef bDef,out Vector2 start,out Vector2 end)
        {
            start=end=default;
            Vector2 delta=b-a;
            float length=delta.magnitude;
            if(length<IncaRoadMinLength||length>IncaRoadReach)return false;
            Vector2 axis=delta/length;
            float first=IncaRoadEntranceOffset(aDef,axis),last=IncaRoadEntranceOffset(bDef,axis);
            if(first+last+1>=length)return false;
            start=a+axis*first;
            end=b-axis*last;
            if(!Navigation.ClearLine(start,end,IncaRoadClearance))return false;
            if(!DryResourceConnection(start,end))return false;
            Vector2 shoulder=new Vector2(-axis.y,axis.x)*.68f;
            return DryResourceConnection(start+shoulder,end+shoulder)&&DryResourceConnection(start-shoulder,end-shoulder);
        }

        static float IncaRoadEntranceOffset(EntityDef def,Vector2 direction)
        {
            // A building blocks every grid square it intersects. Allow one
            // full cell beyond its rectangle and enough room for the marcher.
            const float margin=1.01f+IncaRoadClearance;
            float x=(def.width*.5f+margin)/Mathf.Max(.0001f,Mathf.Abs(direction.x));
            float z=(def.depth*.5f+margin)/Mathf.Max(.0001f,Mathf.Abs(direction.y));
            return Mathf.Min(x,z);
        }

        public float IncaRoadBonusFor(int player)=>
            IncaRoadSpeedBonus+(P(player)?.technologies.Contains(RoadStations)==true?.15f:0);

        public float IncaRoadSpeedFactor(EntityState unit)
        {
            if(unit==null||unit.owner<0||unit.def.kind!=EntityKind.Unit||unit.def.waterborne||unit.garrisonedIn!=0||
                (unit.def.tags&(Tags.Villager|Tags.Infantry|Tags.Explorer))==0||
                (unit.def.tags&(Tags.Cavalry|Tags.Artillery))!=0)return 1;
            RefreshIncaRoads();
            foreach(var road in incaRoads)
                if(AreAllies(unit.owner,road.Owner)&&IsPlayerActive(road.Owner)&&road.Contains(unit.position))
                    return 1+IncaRoadBonusFor(unit.owner)+
                        (unit.owner==road.Owner&&Players[unit.owner].tradition.until>Time?.4f:0);
            return 1;
        }
    }
}
