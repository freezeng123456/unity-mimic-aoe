using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Frontier.MinimapCartography;

namespace Frontier
{
    public sealed partial class WorldView
    {
        private sealed class RememberedBuildingView
        {
            public Transform root;
            public ArchitectureModel architecture;
            public BuildingSighting sighting;
        }
        private Transform rememberedBuildingsRoot;
        private readonly Dictionary<int,RememberedBuildingView> rememberedBuildings=new Dictionary<int,RememberedBuildingView>();
        private readonly HashSet<int> displayedBuildingSightings=new HashSet<int>();
        private readonly List<int> staleBuildingViews=new List<int>();

        private void UpdateRememberedBuildings(World world,int observer)
        {
            displayedBuildingSightings.Clear();
            foreach(var sighting in world.BuildingsLastSeenBy(observer))
            {
                displayedBuildingSightings.Add(sighting.id);
                if(rememberedBuildings.TryGetValue(sighting.id,out var view))
                {
                    var prior=view.sighting;
                    if(prior.definition!=sighting.definition||prior.civilization!=sighting.civilization||
                        prior.owner!=sighting.owner||prior.age!=sighting.age||prior.palisadeMasonry!=sighting.palisadeMasonry)
                    {
                        DiscardRememberedBuilding(view);
                        view=null;
                    }
                }
                if(view==null)
                {
                    view=CreateRememberedBuilding(world,sighting);
                    rememberedBuildings[sighting.id]=view;
                }
                if(view.sighting.position!=sighting.position||view.sighting.facing!=sighting.facing)
                    PositionRememberedBuilding(world,view.root,sighting);
                if(view.sighting.construction!=sighting.construction)
                    view.architecture?.SetConstruction(sighting.construction);
                view.architecture?.SetPalisadeGate(sighting.palisadeGateOpen);
                view.sighting=sighting;
            }
            staleBuildingViews.Clear();
            foreach(int id in rememberedBuildings.Keys)
                if(!displayedBuildingSightings.Contains(id))staleBuildingViews.Add(id);
            foreach(int id in staleBuildingViews)
            {
                DiscardRememberedBuilding(rememberedBuildings[id]);
                rememberedBuildings.Remove(id);
            }
        }

        private RememberedBuildingView CreateRememberedBuilding(World world,BuildingSighting sighting)
        {
            var root=new GameObject("Remembered building "+sighting.id).transform;
            root.SetParent(rememberedBuildingsRoot,false);
            PositionRememberedBuilding(world,root,sighting);
            var entity=new EntityState
            {
                id=sighting.id,owner=sighting.owner,def=world.Rules.Entity(sighting.definition),
                position=sighting.position,facing=sighting.facing,construction=sighting.construction,palisadeGateOpen=sighting.palisadeGateOpen
            };
            bool irrigated=entity.def.id==World.AztecChinampa&&world.ChinampaIrrigated(entity.position);
            var model=ProceduralArt.BuildEntity(entity,root,sighting.civilization,sighting.age,world.MapId,irrigated?"irrigated":sighting.palisadeMasonry?"masonry":null);
            var architecture=model.GetComponent<ArchitectureModel>();
            architecture?.SetConstruction(sighting.construction);
            TintRememberedGeometry(model);
            return new RememberedBuildingView{root=root,architecture=architecture,sighting=sighting};
        }

        private static void TintRememberedGeometry(Transform model)
        {
            foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            var block=new MaterialPropertyBlock();
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var material=materials[i];
                    if(material==null)continue;
                    string tint=material.HasProperty("_BaseColor")?"_BaseColor":"_Color";
                    if(!material.HasProperty(tint))continue;
                    var original=material.GetColor(tint);
                    float gray=original.grayscale;
                    var muted=Color.Lerp(original,new Color(gray*.78f,gray*.88f,gray),.72f)*.64f;
                    muted.a=original.a;
                    renderer.GetPropertyBlock(block,i);
                    block.SetColor(tint,muted);
                    renderer.SetPropertyBlock(block,i);
                }
            }
        }

        private static void PositionRememberedBuilding(World world,Transform root,BuildingSighting sighting)
        {
            var point=sighting.position;
            Quaternion facing=Quaternion.identity;
            if(sighting.definition=="dock")
            {
                var water=world.DockWaterDirection(point);
                facing=Quaternion.Euler(0,-Mathf.Atan2(water.y,water.x)*Mathf.Rad2Deg,0);
            }
            else if(sighting.facing.sqrMagnitude>.001f)
                facing=Quaternion.LookRotation(new Vector3(sighting.facing.x,0,sighting.facing.y));
            root.SetPositionAndRotation(new Vector3(point.x,world.SurfaceHeight(point),point.y),facing);
        }

        private void ClearRememberedBuildings()
        {
            foreach(var view in rememberedBuildings.Values)DiscardRememberedBuilding(view);
            rememberedBuildings.Clear();
            foreach(var root in rememberedResources.Values)DiscardRememberedResource(root);
            rememberedResources.Clear();
        }

        private void DiscardRememberedBuilding(RememberedBuildingView view)
        {
            view.root.gameObject.SetActive(false);
            Destroy(view.root.gameObject);
        }

        private void DrawRememberedBuilding(BuildingSighting sighting)
        {
            int x=Pixel(sighting.position.x),y=Pixel(sighting.position.y);
            int radius=sighting.definition=="town"?4:2;
            Color32 ink=Color32.Lerp(ProceduralArt.OwnerColor(sighting.owner),new Color32(137,143,132,255),.68f);
            for(int offset=-radius;offset<=radius;offset++)
            {
                Plot(mapPixels,x+offset,y-radius,ink);
                Plot(mapPixels,x+offset,y+radius,ink);
                Plot(mapPixels,x-radius,y+offset,ink);
                Plot(mapPixels,x+radius,y+offset,ink);
            }
        }
    }
}
