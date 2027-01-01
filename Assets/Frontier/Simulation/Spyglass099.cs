using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const int SpyglassRadius=11;
        public const float SpyglassDuration=12,SpyglassCooldown=90,SpyglassRange=48;
        private static float SpyglassExpiry(PlayerState player)=>player.spyglassReadyAt-SpyglassCooldown+SpyglassDuration;

        public float SpyglassCooldownRemaining(int player)
            =>Mathf.Max(0,(P(player)?.spyglassReadyAt??0)-Time);

        public string SpyglassReason(int player,EntityState explorer)
        {
            if(P(player)?.civilization!=Portuguese||explorer==null||explorer.owner!=player||
                explorer.def.id!="explorer"||!CanScout(explorer))
                return "Select your active Portuguese Pathfinder";
            if(SpyglassCooldownRemaining(player)>0)return "Spyglass is recharging";
            return "";
        }

        private static bool SpyglassMapPoint(Vector2 point)=>SnapshotCodec.Finite(point)&&
            point.x>=0&&point.x<128&&point.y>=0&&point.y<128;

        public string SpyglassTargetReason(int player,EntityState explorer,Vector2 point)
        {
            string reason=SpyglassReason(player,explorer);
            if(reason!="")return reason;
            if(!SpyglassMapPoint(point))return "Choose a point inside the map";
            return (point-explorer.position).sqrMagnitude<=SpyglassRange*SpyglassRange?"":"Target is outside spyglass range";
        }

        public bool TryGetSpyglass(int viewer,int source,out Vector2 point)
        {
            point=Vector2.zero;
            if(!AreAllies(viewer,source)||!IsPlayerActive(source))return false;
            var player=Players[source];
            if(Time>=SpyglassExpiry(player))return false;
            point=player.spyglassPoint;
            return true;
        }

        private CommandResult UseSpyglass(GameCommand command)
        {
            var explorer=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=SpyglassTargetReason(command.player,explorer,command.point);
            if(reason!="")return CommandResult.Fail(reason);
            var player=Players[command.player];
            player.spyglassPoint=command.point;
            player.spyglassReadyAt=Time+SpyglassCooldown;
            Fog.Reveal(command.player,command.point,SpyglassRadius);
            var sight=Emit("SpyglassUsed",command.player,explorer.id,"Spyglass survey",SpyglassDuration,position:command.point);
            sight.visibilityMask=0;
            for(int viewer=0;viewer<Players.Length;viewer++)if(AreAllies(viewer,command.player))sight.visibilityMask|=1<<viewer;
            RecordLandmarkDiscoveries();
            RefreshBuildingSightings();
            RefreshResourceSightings();
            return CommandResult.Ok("Spyglass survey active");
        }

        private void RefreshWorldVisibility()
        {
            Fog.Tick(Entities);
            for(int source=0;source<Players.Length;source++)
            {
                if(TryGetSpyglass(source,source,out var point))Fog.Reveal(source,point,SpyglassRadius);
                if(InformersActiveRemaining(source)>0||HasCapitolSpies(source))RevealEnemyVision(source);
                if(IsPlayerActive(source))RevealMexicanSurveys(source);
                if(Time<Players[source].routeWatchUntil&&IsPlayerActive(source))
                    foreach(var stop in TradeSockets)Fog.Reveal(source,Get(stop.entity).position,13);
                if(Time<Players[source].bridgeWatchUntil&&IsPlayerActive(source))Fog.Reveal(source,Layout.Bridges[2].Center,19);
                var customs=Players[source].tradition;
                if(Time<customs.inspectionUntil&&IsPlayerActive(source))Fog.Reveal(source,customs.inspection,12);
            }
            RecordLandmarkDiscoveries();
            RefreshBuildingSightings();
            RefreshResourceSightings();
        }

        private void ExpireTemporaryVision(float previousTime)
        {
            for(int source=0;source<Players.Length;source++)
            {
                if(!IsPlayerActive(source))continue;
                float spyglass=SpyglassExpiry(Players[source]),informers=InformersExpiry(Players[source]);
                var player=Players[source];
                if(previousTime<player.routeWatchUntil&&Time>=player.routeWatchUntil||
                    previousTime<player.bridgeWatchUntil&&Time>=player.bridgeWatchUntil||
                    previousTime<player.tradition.inspectionUntil&&Time>=player.tradition.inspectionUntil||
                    previousTime<spyglass&&Time>=spyglass||previousTime<informers&&Time>=informers||
                    previousTime<player.gulfSurveyUntil&&Time>=player.gulfSurveyUntil||
                    previousTime<player.michoacanSurveyUntil&&Time>=player.michoacanSurveyUntil)
                {RefreshWorldVisibility();return;}
            }
        }
    }
}
