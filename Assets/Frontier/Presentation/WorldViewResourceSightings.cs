using System.Collections.Generic;
using UnityEngine;
using static Frontier.MinimapCartography;

namespace Frontier
{
    public sealed partial class WorldView
    {
        private readonly Dictionary<int,Transform> rememberedResources=new Dictionary<int,Transform>();
        private readonly HashSet<int> shownResourceSightings=new HashSet<int>();
        private readonly List<int> staleResourceViews=new List<int>();

        private void UpdateRememberedResources(World world,int observer)
        {
            shownResourceSightings.Clear();
            foreach(var site in world.ResourcesLastSeenBy(observer))
            {
                if(site.definition=="trade_socket"&&RememberedTradePostAt(site.position))continue;
                shownResourceSightings.Add(site.id);
                if(!rememberedResources.TryGetValue(site.id,out var root))
                {
                    root=new GameObject("Remembered resource "+site.id).transform;
                    root.SetParent(rememberedBuildingsRoot,false);
                    var entity=new EntityState
                    {
                        id=site.id,owner=-1,def=world.Rules.Entity(site.definition),position=site.position
                    };
                    TintRememberedGeometry(ProceduralArt.BuildEntity(entity,root,mapId:world.MapId));
                    rememberedResources.Add(site.id,root);
                }
                var position=new Vector3(site.position.x,world.SurfaceHeight(site.position,site.definition is "fish" or World.HumpbackWhale),site.position.y);
                if(root.position!=position)root.position=position;
            }
            staleResourceViews.Clear();
            foreach(int id in rememberedResources.Keys)
                if(!shownResourceSightings.Contains(id))staleResourceViews.Add(id);
            foreach(int id in staleResourceViews)
            {
                DiscardRememberedResource(rememberedResources[id]);
                rememberedResources.Remove(id);
            }
        }

        private bool RememberedTradePostAt(Vector2 position)
        {
            foreach(var view in rememberedBuildings.Values)
                if(view.sighting.definition=="trade_post"&&
                    (view.sighting.position-position).sqrMagnitude<.16f)return true;
            return false;
        }

        private void DiscardRememberedResource(Transform root)
        {
            root.gameObject.SetActive(false);
            Destroy(root.gameObject);
        }

        private void DrawChartedResource(string definition,Vector2 position,bool remembered)
        {
            var color=definition switch
            {
                "mine"=>new Color32(224,193,112,255),
                "trade_socket"=>new Color32(224,163,97,255),
                "fish"=>new Color32(117,199,218,255),
                World.HumpbackWhale=>new Color32(231,208,126,255),
                _=>new Color32(204,148,109,255)
            };
            if(remembered)color=Color32.Lerp(Hidden,color,.65f);
            Diamond(mapPixels,position,color,definition is "mine" or "trade_socket" or World.HumpbackWhale?3:2);
        }
    }
}
