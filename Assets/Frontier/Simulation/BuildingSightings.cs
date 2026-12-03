using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [Serializable]
    public struct BuildingSighting
    {
        public int id,owner,age;
        public string definition,civilization;
        public Vector2 position,facing;
        public float construction;
        public bool palisadeGateOpen,palisadeMasonry;
    }

    public partial class World
    {
        private readonly List<int> expiredBuildingSightings=new List<int>();

        public IEnumerable<BuildingSighting> BuildingsLastSeenBy(int observer)
        {
            if(observer<0||observer>=Players.Length)yield break;
            foreach(var sighting in Players[observer].buildingSightings.Values)
                if(Fog.At(observer,sighting.position)==VisibilityState.Explored)yield return sighting;
        }

        private void RefreshBuildingSightings()
        {
            foreach(var observer in Players)
            {
                var sightings=observer.buildingSightings;
                expiredBuildingSightings.Clear();
                foreach(var sighting in sightings.Values)
                    if(Fog.At(observer.id,sighting.position)==VisibilityState.Visible)
                        expiredBuildingSightings.Add(sighting.id);
                foreach(int id in expiredBuildingSightings)sightings.Remove(id);
            }
            // A rechecked location is empty unless an enemy structure is actually
            // visible there. Structures elsewhere retain their old appearance.
            foreach(var entity in Entities)
            {
                if(entity.def.kind!=EntityKind.Building||!entity.Alive)continue;
                var owner=P(entity.owner);
                if(owner==null)continue;
                var sighting=new BuildingSighting
                {
                    id=entity.id,owner=entity.owner,age=owner.age,definition=entity.def.id,civilization=owner.civilization,
                    position=entity.position,facing=entity.facing,construction=entity.construction,palisadeGateOpen=entity.palisadeGateOpen,
                    palisadeMasonry=IsPalisade(entity.def.id)&&HasPalisadeMasonry(owner.id)
                };
                foreach(var observer in Players)
                    if(!AreAllies(observer.id,owner.id)&&IsVisible(observer.id,entity))
                        observer.buildingSightings[entity.id]=sighting;
            }
        }

        private static BuildingSighting[] CaptureBuildingSightings(PlayerState player)
        {
            if(player.buildingSightings.Count==0)return Array.Empty<BuildingSighting>();
            var result=new BuildingSighting[player.buildingSightings.Count];
            player.buildingSightings.Values.CopyTo(result,0);
            Array.Sort(result,(a,b)=>a.id.CompareTo(b.id));
            return result;
        }

        private static void RestoreBuildingSightings(PlayerState player,BuildingSighting[] saved)
        {
            player.buildingSightings.Clear();
            if(saved==null)return;
            foreach(var sighting in saved)player.buildingSightings.Add(sighting.id,sighting);
        }

        private static bool ValidBuildingSightings(RuleCatalog rules,WorldSnapshot snapshot,int observer,int[] teams)
        {
            var sightings=snapshot.players[observer].buildingSightings;
            if(sightings==null||sightings.Length==0)return true;
            var ids=new HashSet<int>();
            foreach(var sighting in sightings)
                if(sighting.id<=0||sighting.id>=snapshot.nextId||!ids.Add(sighting.id)||
                    sighting.owner<0||sighting.owner>=teams.Length||teams[sighting.owner]==teams[observer]||
                    rules.Entity(sighting.definition)?.kind!=EntityKind.Building||rules.Civ(sighting.civilization)==null||
                    sighting.palisadeMasonry&&!IsPalisade(sighting.definition)||
                    sighting.palisadeGateOpen&&(!IsPalisadeGate(sighting.definition)||sighting.construction<1)||
                    sighting.age<1||sighting.age>snapshot.maxAge||
                    !SnapshotCodec.Finite(sighting.position)||!SnapshotCodec.Finite(sighting.facing)||
                    sighting.position.x<0||sighting.position.x>=128||sighting.position.y<0||sighting.position.y>=128||
                    !SnapshotCodec.Finite(sighting.construction)||sighting.construction<0||sighting.construction>1)
                    return false;
            return true;
        }
    }
}
