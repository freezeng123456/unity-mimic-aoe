using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public readonly struct UniversityLinks
    {
        public readonly int Town,TradingPost,Palace;
        public UniversityLinks(int town,int tradingPost,int palace)
        {Town=town;TradingPost=tradingPost;Palace=palace;}

        public float Income=>.75f+(Town>0?.75f:0)+(TradingPost>0?.35f:0)+(Palace>0?.75f:0);
        public bool HasAnchor=>Town>0||TradingPost>0||Palace>0;
    }

    public partial class World
    {
        public const string GobarauMinaret="hausa_gobarau_minaret";
        public const string GobarauMinaretCard="hausa_gobarau_minaret_card";
        public const string MassinaMadrasahs="hausa_massina_madrasahs";
        public const string MassinaMadrasahsCard="hausa_massina_madrasahs_card";
        public const int HausaUniversityLimit=4;
        public const float MassinaRadius=38;
        private readonly List<EntityState> districtBuildings=new List<EntityState>();
        private readonly Dictionary<int,UniversityLinks> universityLinks=new Dictionary<int,UniversityLinks>();
        private bool universityLinksDirty=true;

        public bool UniversityDistrictsEnabled { get; }

        private static bool UniversityDistrictBuilding(string id)=>id is HausaUniversity or HausaPalace or "town" or "trade_post";

        private void InvalidateUniversityLinks(EntityState building=null)
        {
            if(building==null||UniversityDistrictBuilding(building.def.id))universityLinksDirty=true;
        }

        public bool HausaUniversityScholarship(int player)
            =>Entities.FindLast(site=>site.owner==player&&site.def.id==HausaUniversity&&site.Complete)?.hausaUniversityXp==true;

        private void UniversityDistrictBuildingCompleted(EntityState building)
        {
            if(!UniversityDistrictBuilding(building.def.id))return;
            InvalidateUniversityLinks(building);
            if(building.def.id!=HausaUniversity||!UniversityDistrictsEnabled)return;
            var prior=Entities.FindLast(site=>site!=building&&site.owner==building.owner&&site.def.id==HausaUniversity&&site.Complete);
            building.hausaUniversityXp=prior?.hausaUniversityXp==true;
        }

        public UniversityLinks HausaUniversityLinks(EntityState university)
        {
            EnsureUniversityLinks();
            return university!=null&&universityLinks.TryGetValue(university.id,out var links)?links:default;
        }

        public UniversityLinks PreviewHausaUniversityLinks(int player,Vector2 point)
        {
            if(P(player)?.civilization!=Hausa||!UniversityDistrictsEnabled)return default;
            EnsureUniversityLinks();
            var reserved=new EntityState{id=int.MaxValue,position=point,owner=player,def=Rules.Entity(HausaUniversity)};
            return AssignUniversityLinks(player,reserved)[reserved.id];
        }

        private void EnsureUniversityLinks()
        {
            if(!universityLinksDirty)return;
            universityLinksDirty=false;
            districtBuildings.Clear();universityLinks.Clear();
            if(!UniversityDistrictsEnabled||!Array.Exists(Players,player=>player.civilization==Hausa))return;
            foreach(var site in Entities)
                if(site.Alive&&site.Complete&&site.owner>=0&&Players[site.owner].civilization==Hausa&&UniversityDistrictBuilding(site.def.id))
                    districtBuildings.Add(site);
            foreach(var player in Players)
                if(player.civilization==Hausa)
                    foreach(var links in AssignUniversityLinks(player.id))universityLinks.Add(links.Key,links.Value);
        }

        private Dictionary<int,UniversityLinks> AssignUniversityLinks(int player,EntityState planned=null)
        {
            var universities=districtBuildings.FindAll(site=>site.owner==player&&site.def.id==HausaUniversity);
            if(planned!=null)universities.Add(planned);
            universities.Sort((a,b)=>a.id.CompareTo(b.id));
            var towns=AssignUniversityAnchors(player,"town",universities);
            var posts=AssignUniversityAnchors(player,"trade_post",universities);
            var palaces=AssignUniversityAnchors(player,HausaPalace,universities);
            var links=new Dictionary<int,UniversityLinks>(universities.Count);
            foreach(var university in universities)
            {
                towns.TryGetValue(university.id,out int town);
                posts.TryGetValue(university.id,out int post);
                palaces.TryGetValue(university.id,out int palace);
                links.Add(university.id,new UniversityLinks(town,post,palace));
            }
            return links;
        }

        private Dictionary<int,int> AssignUniversityAnchors(int player,string definition,List<EntityState> universities)
        {
            var anchors=districtBuildings.FindAll(site=>site.owner==player&&site.def.id==definition);
            var eligible=new Dictionary<int,List<(int id,float distance)>>();
            foreach(var university in universities)
            {
                var near=new List<(int id,float distance)>();
                foreach(var anchor in anchors)
                {
                    float distance=(anchor.position-university.position).sqrMagnitude;
                    if(distance<=HausaUniversityRadius*HausaUniversityRadius&&DryResourceConnection(university.position,anchor.position))
                        near.Add((anchor.id,distance));
                }
                near.Sort((a,b)=>a.distance==b.distance?a.id.CompareTo(b.id):a.distance.CompareTo(b.distance));
                eligible.Add(university.id,near);
            }
            var anchorByCampus=new Dictionary<int,int>();
            var campusByAnchor=new Dictionary<int,int>();
            var visited=new HashSet<int>();
            foreach(var university in universities)
            {
                visited.Clear();
                Assign(university.id);
            }
            return anchorByCampus;

            // Preserve any available match. If every eligible building is taken,
            // reassign along an alternate path only when both campuses can be served.
            bool Assign(int campus)
            {
                foreach(var anchor in eligible[campus])
                    if(!visited.Contains(anchor.id)&&!campusByAnchor.ContainsKey(anchor.id))
                    {anchorByCampus[campus]=anchor.id;campusByAnchor[anchor.id]=campus;return true;}
                foreach(var anchor in eligible[campus])
                    if(visited.Add(anchor.id)&&campusByAnchor.TryGetValue(anchor.id,out int previousCampus)&&Assign(previousCampus))
                    {anchorByCampus[campus]=anchor.id;campusByAnchor[anchor.id]=campus;return true;}
                return false;
            }
        }

        private bool InUniversityDistrict(EntityState entity,float radius)
        {
            EnsureUniversityLinks();
            foreach(var university in districtBuildings)
                if(university!=entity&&university.def.id==HausaUniversity&&university.owner==entity.owner&&
                    (entity.position-university.position).sqrMagnitude<=radius*radius&&DryResourceConnection(entity.position,university.position))
                    return true;
            return false;
        }

        public float GobarauRate(EntityState building,bool constructing)
            =>P(building.owner)?.technologies.Contains(GobarauMinaret)==true&&InUniversityDistrict(building,HausaUniversityRadius)?
                building.def.id=="town"&&!constructing?1.1f:1.25f:1;

        public float MassinaGatherRate(EntityState worker,EntityState resource)
            =>worker.Worker&&!worker.def.waterborne&&(resource.def.id is "mine" or "tree")&&
                P(worker.owner)?.technologies.Contains(MassinaMadrasahs)==true&&InUniversityDistrict(worker,MassinaRadius)?1.3f:1;

        private float MassinaVision(EntityState entity)
            =>entity.def.id==HausaUniversity&&entity.Complete&&P(entity.owner)?.technologies.Contains(MassinaMadrasahs)==true?10:0;

        internal static bool RemoveUniversityDistrictRules(RuleCatalog rules)
        {
            if(rules.Card(GobarauMinaretCard)==null)return false;
            rules.cards=Array.FindAll(rules.cards,card=>card.id is not (GobarauMinaretCard or MassinaMadrasahsCard));
            rules.techs=Array.FindAll(rules.techs,technology=>technology.id is not (GobarauMinaret or MassinaMadrasahs));
            rules.Entity(HausaUniversity).description="Generates Influence or experience. Nearby Town Centers, Trading Posts and Palaces on the same bank increase its output.";
            return true;
        }
    }
}
