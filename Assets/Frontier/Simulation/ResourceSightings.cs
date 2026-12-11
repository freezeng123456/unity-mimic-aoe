using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [Serializable]
    public struct ResourceSighting
    {
        public int id;
        public string definition;
        public Vector2 position;
    }

    public partial class World
    {
        private readonly List<int> expiredResourceSightings=new List<int>();

        internal static bool ChartedResource(string definition)
            =>definition is "mine" or "fish" or HumpbackWhale or "trade_socket" ||
              !string.IsNullOrEmpty(definition)&&definition.StartsWith("treasure_",StringComparison.Ordinal);

        public IEnumerable<ResourceSighting> ResourcesLastSeenBy(int observer)
        {
            var player=P(observer);
            if(player==null)yield break;
            foreach(var sighting in player.resourceSightings.Values)
                if(Fog.At(observer,sighting.position)==VisibilityState.Explored)yield return sighting;
        }

        private void RefreshResourceSightings()
        {
            foreach(var observer in Players)
            {
                var sightings=observer.resourceSightings;
                expiredResourceSightings.Clear();
                foreach(var site in sightings.Values)
                    if(Fog.At(observer.id,site.position)==VisibilityState.Visible)
                        expiredResourceSightings.Add(site.id);
                foreach(int id in expiredResourceSightings)sightings.Remove(id);
            }
            foreach(var entity in Entities)
            {
                if(entity.owner!=-1||entity.def.kind!=EntityKind.Resource||!entity.Alive||!ChartedResource(entity.def.id))continue;
                if(entity.def.resource!=ResourceKind.None&&entity.remaining<=0&&!Sustainable(entity))continue;
                var sighting=new ResourceSighting{id=entity.id,definition=entity.def.id,position=entity.position};
                foreach(var observer in Players)
                    if(IsVisible(observer.id,entity))observer.resourceSightings[entity.id]=sighting;
            }
        }

        public bool TryGatherSiteNear(int observer,Vector2 point,out ResourceSighting site)
        {
            site=default;
            var player=P(observer);
            if(player==null)return false;
            float distance=2.2f*2.2f;
            foreach(var candidate in player.resourceSightings.Values)
            {
                if(candidate.definition is not ("mine" or "fish" or HumpbackWhale))continue;
                float delta=(candidate.position-point).sqrMagnitude;
                if(delta>distance||delta==distance&&site.id!=0&&candidate.id>site.id)continue;
                var visibility=Fog.At(observer,candidate.position);
                if(visibility==VisibilityState.Unexplored||
                    visibility==VisibilityState.Visible&&!GatherableResource(observer,Get(candidate.id)))continue;
                site=candidate;
                distance=delta;
            }
            return site.id!=0;
        }

        public static bool CanSurveyResource(EntityState actor,ResourceSighting site)
            =>actor!=null&&actor.Alive&&actor.garrisonedIn==0&&
                (site.definition=="mine"&&actor.Worker&&!actor.def.waterborne||
                    site.definition is "fish" or HumpbackWhale&&actor.def.fishingBoat&&actor.def.waterborne);

        private void TickResourceSurvey(EntityState actor,UnitOrder order,float dt)
        {
            if(Fog.At(actor.owner,order.point)!=VisibilityState.Visible)
            {
                MoveTowardsTarget(actor,order.point,dt);
                return;
            }
            var resource=Get(order.target);
            InvalidateCommandPath(actor);
            if(resource!=null&&resource.position==order.point&&
                CanSurveyResource(actor,new ResourceSighting{definition=resource.def.id})&&
                GatherableResource(actor.owner,resource)&&CanGather(actor,resource))
            {
                order.kind=OrderKind.Gather;
                actor.status="Gather";
                return;
            }
            actor.orders.Dequeue();
            actor.status="Resource site unavailable";
        }

        private static ResourceSighting[] CaptureResourceSightings(PlayerState player)
        {
            if(player.resourceSightings.Count==0)return Array.Empty<ResourceSighting>();
            var result=new ResourceSighting[player.resourceSightings.Count];
            player.resourceSightings.Values.CopyTo(result,0);
            Array.Sort(result,(a,b)=>a.id.CompareTo(b.id));
            return result;
        }

        private static void RestoreResourceSightings(PlayerState player,ResourceSighting[] saved)
        {
            player.resourceSightings.Clear();
            if(saved==null)return;
            foreach(var sighting in saved)player.resourceSightings.Add(sighting.id,sighting);
        }

        private static bool ValidResourceSightings(RuleCatalog rules,WorldSnapshot snapshot,PlayerSnapshot player)
        {
            var sightings=player.resourceSightings;
            if(sightings==null||sightings.Length==0)return true;
            var ids=new HashSet<int>();
            foreach(var site in sightings)
                if(site.id<=0||site.id>=snapshot.nextId||!ids.Add(site.id)||!ChartedResource(site.definition)||
                    rules.Entity(site.definition)?.kind!=EntityKind.Resource||!SpyglassMapPoint(site.position))
                    return false;
            return true;
        }
    }
}
