using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string BeaconHoldMode="beacon_hold";
        public const float BeaconRadius=10,BeaconHoldSeconds=300;
        private const int BeaconGridStep=4,BeaconSearchExtent=24;
        private static readonly Vector2 MapCenter=new Vector2(64,64);

        public static string BeaconHoldName=>"Hold the Signal Beacon";

        public bool TryBeaconSite(out Vector2 center)
        {
            center=default;
            if(HasScenario||Layout.RequiresTransport)return false;
            var starts=new Vector2[Players.Length];
            for(int slot=0;slot<starts.Length;slot++)
            {
                var town=ObjectiveTown(slot);
                if(town==null||!FindSpawnPositions(town,1,.65f,out var exits))return false;
                starts[slot]=exits[0];
            }

            // Rank only clear sites in the central part of the map. Check real
            // routes for the strongest candidates, including on curved rivers.
            var candidates=new List<(Vector2 point,float score)>();
            for(int y=-BeaconSearchExtent;y<=BeaconSearchExtent;y+=BeaconGridStep)
                for(int x=-BeaconSearchExtent;x<=BeaconSearchExtent;x+=BeaconGridStep)
                {
                    var point=MapCenter+new Vector2(x,y);
                    if(!BeaconTerrain(Layout,point)||!Navigation.IsWalkable(point,2.5f))continue;
                    float near=float.MaxValue,far=0;
                    bool obstructed=false;
                    foreach(var entity in Entities)
                    {
                        if(!entity.Alive||entity.def.kind==EntityKind.Unit)continue;
                        if(BeaconBlocksFoundation(entity.def,entity.position,point))
                        {obstructed=true;break;}
                    }
                    if(obstructed)continue;
                    foreach(var start in starts)
                    {
                        float distance=Vector2.Distance(start,point);
                        near=Mathf.Min(near,distance);
                        far=Mathf.Max(far,distance);
                    }
                    candidates.Add((point,far-near+(point-MapCenter).magnitude*.4f));
                }
            candidates.Sort((a,b)=>{
                int rank=a.score.CompareTo(b.score);
                if(rank==0)rank=a.point.y.CompareTo(b.point.y);
                return rank!=0?rank:a.point.x.CompareTo(b.point.x);
            });
            float best=float.MaxValue;
            int legal=0;
            foreach(var candidate in candidates)
            {
                float shortest=float.MaxValue,longest=0;
                bool reachable=true;
                foreach(var start in starts)
                {
                    var path=Navigation.FindPath(start,candidate.point,.65f);
                    if(path.Count==0||(path[path.Count-1]-candidate.point).sqrMagnitude>.01f)
                    {reachable=false;break;}
                    float length=0;
                    Vector2 previous=start;
                    foreach(var step in path){length+=Vector2.Distance(previous,step);previous=step;}
                    shortest=Mathf.Min(shortest,length);
                    longest=Mathf.Max(longest,length);
                }
                if(!reachable)continue;
                float score=longest-shortest+(candidate.point-MapCenter).magnitude*.4f;
                if(score<best){best=score;center=candidate.point;}
                if(++legal==8)break;
            }
            return legal>0;
        }

        private static bool BeaconTerrain(MapLayout layout,Vector2 point)
        {
            var offset=point-MapCenter;
            if(!SnapshotCodec.Finite(point)||Mathf.Abs(offset.x)>BeaconSearchExtent||Mathf.Abs(offset.y)>BeaconSearchExtent||
                offset.x%BeaconGridStep!=0||offset.y%BeaconGridStep!=0||layout.HasScenario||layout.RequiresTransport||
                layout.SignedBankDistance(point)<BeaconRadius+1||layout.IsTerrainBlocked(point)||
                layout.BridgeFootprintOverlaps(point,BeaconRadius*2,BeaconRadius*2))return false;
            for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.PI/8;
                var rim=point+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*BeaconRadius;
                if(layout.IsWater(rim)||layout.IsTerrainBlocked(rim))return false;
            }
            return true;
        }

        private bool BeaconBlocksFoundation(EntityDef definition,Vector2 point)=>
            MapObjective.mode==BeaconHoldMode&&BeaconBlocksFoundation(definition,point,MapObjective.center);

        private static bool BeaconBlocksFoundation(EntityDef definition,Vector2 point,Vector2 center)
        {
            var offset=center-point;
            float x=Mathf.Max(0,Mathf.Abs(offset.x)-Mathf.Max(definition.width*.5f,definition.radius));
            float y=Mathf.Max(0,Mathf.Abs(offset.y)-Mathf.Max(definition.depth*.5f,definition.radius));
            return x*x+y*y<=BeaconRadius*BeaconRadius;
        }

        private void TickBeaconHold(float dt)
        {
            var state=MapObjective;
            int present=0,first=-1;
            bool contested=false;
            foreach(var unit in Nearby(state.center,BeaconRadius))
            {
                if(!CanContestBeacon(unit))continue;
                present|=1<<unit.owner;
                if(first<0)first=unit.owner;
                else if(!AreAllies(first,unit.owner))contested=true;
            }

            int previous=state.player,holder=-1;
            if(previous>=0)
                for(int slot=0;slot<Players.Length;slot++)
                    if((present&(1<<slot))!=0&&AreAllies(slot,previous)){holder=slot;break;}

            // A contested beacon pauses the occupying team's clock. If it
            // withdraws, its time is lost, even while other teams oppose each other.
            if(holder<0)
            {
                state.progress=0;
                if(!contested)holder=first;
            }
            state.player=holder;
            if(previous!=holder&&(previous<0||holder<0||!AreAllies(previous,holder)))
                PublicObjectiveEvent("MapBeaconControl",holder,holder<0?"Signal beacon is unclaimed":"Signal beacon secured");
            if(state.contested!=contested)
            {
                state.contested=contested;
                PublicObjectiveEvent("MapObjectiveContest",holder,contested?"Signal beacon contested":"Signal beacon uncontested");
            }
            if(holder<0||contested)return;
            state.progress=Mathf.Min(BeaconHoldSeconds,state.progress+dt);
            if(state.progress+.0001f>=BeaconHoldSeconds)
            {
                state.progress=BeaconHoldSeconds;
                FinishMapObjective(holder,"Signal beacon held");
            }
        }

        internal bool CanContestBeacon(EntityState unit) => unit.Alive&&unit.Complete&&unit.garrisonedIn==0&&
            unit.Military&&!unit.def.waterborne&&unit.def.damage>0&&IsPlayerActive(unit.owner);

        private static bool ValidBeaconSnapshot(MapObjectiveState state,MapLayout layout,int winner,int[] teams)
        {
            if(!BeaconTerrain(layout,state.center)||state.target!=0||state.escort!=0||state.waypoint!=0||
                state.route.Length!=0||state.player< -1||state.player>=teams.Length||state.enemyPlayer!= -1||
                state.enemyProgress!=0||state.nextProgressAt!=0||state.moving||
                !SnapshotCodec.Finite(state.elapsed)||state.elapsed<0||
                !SnapshotCodec.Finite(state.progress)||state.progress<0||state.progress>BeaconHoldSeconds||
                state.progress>state.elapsed+.001f||state.player<0&&state.progress!=0)return false;
            if(state.status=="active")return winner==-1&&state.progress<BeaconHoldSeconds;
            if(state.status=="won")return winner>=0&&state.player>=0&&teams[winner]==teams[state.player]&&
                state.progress==BeaconHoldSeconds&&!state.contested;
            return state.status=="ended"&&winner!=-1&&state.progress<BeaconHoldSeconds;
        }
    }
}
