using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        private static readonly int[,] commerceMilestoneDeadlines=
        {
            {180,285,390},
            {255,360,495},
            {420,510,600}
        };
        private const int CommerceThirdAward=125;

        public bool RankedCommerceMilestones=>CommerceLeagueActive&&MapObjective.commerceMilestoneTimes?.Length>0;

        public static int CommerceMilestoneDeadline(ResourceKind resource,int tier)
            =>ValidMilestoneResource(resource)&&tier>=1&&tier<=3?commerceMilestoneDeadlines[(int)resource-1,tier-1]:0;

        public static int CommerceMilestonePrize(int tier)=>tier switch
        {
            1=>CommerceFirstAward,2=>CommerceFinishAward,3=>CommerceThirdAward,_=>0
        };

        private static bool ValidMilestoneResource(ResourceKind resource)
            =>resource is ResourceKind.Food or ResourceKind.Wood or ResourceKind.Coin;

        private static int CommerceMilestoneIndex(int player,ResourceKind resource)
            =>player*CommerceResources.Length+(int)resource-1;

        private static int CommerceMilestoneRank(float[] times,ResourceKind resource,float before)
        {
            int place=1;
            for(int i=(int)resource-1;i<times.Length;i+=CommerceResources.Length)
                if(times[i]>0&&times[i]<before)place++;
            return place;
        }

        private static int CommerceMilestoneTier(ResourceKind resource,int rank,float time)
        {
            for(int tier=rank;tier<=3;tier++)
                if(time<=CommerceMilestoneDeadline(resource,tier))return tier;
            return 0;
        }

        public float CommerceMilestoneTime(int player,ResourceKind resource)
            =>RankedCommerceMilestones&&P(player)!=null&&ValidMilestoneResource(resource)
                ?MapObjective.commerceMilestoneTimes[CommerceMilestoneIndex(player,resource)]:0;

        public int CommerceMilestonePlace(int player,ResourceKind resource)
        {
            float time=CommerceMilestoneTime(player,resource);
            return time>0?CommerceMilestoneRank(MapObjective.commerceMilestoneTimes,resource,time):0;
        }

        internal int OpenCommerceMilestoneTier(ResourceKind resource)
        {
            if(!RankedCommerceMilestones||IsMatchEnded||!ValidMilestoneResource(resource))return 0;
            var times=MapObjective.commerceMilestoneTimes;
            int place=CommerceMilestoneRank(times,resource,float.PositiveInfinity);
            return CommerceMilestoneTier(resource,place,MapObjective.elapsed);
        }

        private void SettleRankedCommerceMilestones()
        {
            var times=MapObjective.commerceMilestoneTimes;
            float now=MapObjective.elapsed;
            foreach(var resource in CommerceResources)
            {
                // Count only earlier finishes so simultaneous qualifiers share a place.
                int place=CommerceMilestoneRank(times,resource,now);
                int award=CommerceMilestonePrize(CommerceMilestoneTier(resource,place,now));
                if(award==0)continue;
                foreach(var player in Players)
                {
                    int index=CommerceMilestoneIndex(player.id,resource);
                    if(!IsPlayerActive(player.id)||times[index]>0||
                        CommerceMilestoneProgress(player.id,resource)<CommerceMilestoneTarget(resource))continue;
                    times[index]=now;
                    AwardCommerceMilestone(player.id,resource,award);
                }
            }
        }

        private static bool ValidRankedCommerceMilestone(MapObjectiveState state,int player,ResourceKind resource,float award)
        {
            var times=state.commerceMilestoneTimes;
            float time=times[CommerceMilestoneIndex(player,resource)];
            if(!SnapshotCodec.Finite(time)||time<0||time>state.elapsed)return false;
            if(time==0)return award==0;
            int place=CommerceMilestoneRank(times,resource,time);
            return award>0&&award==CommerceMilestonePrize(CommerceMilestoneTier(resource,place,time));
        }

        private static bool CommerceMilestonesMatchProduction(WorldSnapshot snapshot)
        {
            var times=snapshot.mapObjective.commerceMilestoneTimes;
            if(times==null||times.Length==0)return true;
            for(int player=0;player<snapshot.players.Length;player++)
            {
                var production=CommerceProduction(snapshot.players[player].state);
                foreach(var resource in CommerceResources)
                    if(times[CommerceMilestoneIndex(player,resource)]>0&&
                        Mathf.FloorToInt(CommerceResource(production,resource))<CommerceMilestoneTarget(resource))return false;
            }
            return true;
        }
    }
}
