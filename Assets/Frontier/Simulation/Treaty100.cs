using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const float TreatyBuildRadius=34;

        public static bool IsTreatyMode(string mode)=>TreatyDuration(mode)>0;

        private static int TreatyDuration(string mode)
        {
            switch(mode)
            {
                case "treaty_10":return 600;
                case "treaty_20":return 1200;
                case "treaty_40":return 2400;
                default:return 0;
            }
        }

        public bool TreatyActive=>CommerceLeagueActive||TreatyRemainingSeconds>0;
        public float TreatyRemainingSeconds=>MapObjective.status=="active"
            ?Mathf.Max(0,(TryCommerceLeagueRule(MapObjective.mode,out var league)?league.Deadline:TreatyDuration(MapObjective.mode))-Time):0;

        public bool TreatyBuildZoneContains(int player,Vector2 point)
        {
            if(player<0||player>=Players.Length||!SnapshotCodec.Finite(point))return false;
            float allied=float.PositiveInfinity,rival=float.PositiveInfinity;
            for(int other=0;other<Players.Length;other++)
            {
                float distance=(point-OpeningTownPosition(other)).sqrMagnitude;
                if(AreAllies(player,other))allied=Mathf.Min(allied,distance);
                else rival=Mathf.Min(rival,distance);
            }
            return allied<=TreatyBuildRadius*TreatyBuildRadius&&allied<rival;
        }

        private bool TreatyAllowsFoundation(int player,EntityDef definition,Vector2 point)
        {
            if(!TreatyBuildZoneContains(player,point))return false;
            foreach(var corner in BuildingFootprintCorners(definition,point))
                if(!TreatyBuildZoneContains(player,corner))return false;
            return true;
        }

        private void TickTreaty()
        {
            if(MapObjective.status!="active")return;
            int duration=TreatyDuration(MapObjective.mode);
            if(duration==0)return;
            MapObjective.elapsed=Mathf.Min(Time,duration);
            if(Time<duration)return;
            MapObjective.status="open";
            MapObjective.reason="Treaty expired. Combat and expansion are open.";
            PublicObjectiveEvent("MapTreatyExpired",-1,MapObjective.reason);
        }

        private static bool ValidTreatySnapshot(RuleCatalog rules,MapObjectiveState state,int winner)
        {
            int duration=TreatyDuration(state.mode);
            var definition=System.Array.Find(rules.mapObjectives??System.Array.Empty<MapObjectiveDef>(),d=>d?.id==state.mode);
            return definition?.deadline==duration&&state.player==-1&&state.enemyPlayer==-1&&
                state.target==0&&state.escort==0&&state.waypoint==0&&state.route.Length==0&&state.center==Vector2.zero&&
                state.progress==0&&state.enemyProgress==0&&state.nextProgressAt==0&&!state.contested&&!state.moving&&
                SnapshotCodec.Finite(state.elapsed)&&state.elapsed>=0&&state.elapsed<=duration&&
                (state.status=="active"&&winner==-1&&state.elapsed<duration&&state.reason==""||
                 state.status=="open"&&winner==-1&&state.elapsed==duration&&state.reason=="Treaty expired. Combat and expansion are open."||
                 state.status=="ended"&&winner!=-1&&state.reason=="Elimination or resignation");
        }
    }
}
