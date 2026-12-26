using System.Collections.Generic;
using UnityEngine;
using static Frontier.MinimapCartography;

namespace Frontier
{
    public sealed partial class WorldView
    {
        private readonly Color32[] mapPixels=new Color32[MapResolution*MapResolution];
        private readonly Color32[] exploredMapTerrain=new Color32[MapResolution*MapResolution];
        private readonly bool[] mapWater=new bool[MapResolution*MapResolution];
        private Color32[] mapTerrain;
        private readonly List<EntityState> mapFormations=new List<EntityState>(128);
        private static readonly Color32 ContrastVisibleWater=new Color32(30,91,122,255);
        private static readonly Color32 ContrastVisibleLand=new Color32(83,105,65,255);
        private static readonly Color32 ContrastExploredWater=new Color32(19,51,77,255);
        private static readonly Color32 ContrastExploredLand=new Color32(47,60,38,255);
        private static readonly Color32 CameraOutline=new Color32(225,225,192,255);

        private void ResetMinimap(World world)
        {
            mapTerrain=world==null?null:RenderTerrain(world,mapWater);
            if(mapTerrain==null)return;
            for(int i=0;i<mapTerrain.Length;i++)
            {
                var color=mapTerrain[i];
                // Leave a muted chart behind scouts. All actor data continues
                // to come from sight or an explicit remembered sighting.
                var muted=Color32.Lerp(color,new Color32(126,115,94,255),.19f);
                exploredMapTerrain[i]=Color32.Lerp(Hidden,muted,.54f);
            }
        }

        private void ClearMinimap()
        {
            if(Minimap==null)return;
            System.Array.Fill(mapPixels,Hidden);
            Minimap.SetPixels32(mapPixels);
            Minimap.Apply(false);
        }

        private void UpdateMinimap(World world,int observer)
        {
            if(mapTerrain==null)ResetMinimap(world);
            bool contrast=game.Options.highContrastMinimap;
            for(int y=0;y<WorldSize;y++)for(int x=0;x<WorldSize;x++)
            {
                byte opacity=fogPixels[y*WorldSize+x].a;
                int index=y*SamplesPerTile*MapResolution+x*SamplesPerTile;
                if(opacity==255)
                {
                    mapPixels[index]=mapPixels[index+1]=mapPixels[index+MapResolution]=mapPixels[index+MapResolution+1]=Hidden;
                    continue;
                }
                bool visible=opacity==0;
                var terrain=visible?mapTerrain:exploredMapTerrain;
                var land=visible?ContrastVisibleLand:ContrastExploredLand;
                var water=visible?ContrastVisibleWater:ContrastExploredWater;
                mapPixels[index]=TerrainPixel(terrain,index,contrast,land,water);
                mapPixels[index+1]=TerrainPixel(terrain,index+1,contrast,land,water);
                mapPixels[index+MapResolution]=TerrainPixel(terrain,index+MapResolution,contrast,land,water);
                mapPixels[index+MapResolution+1]=TerrainPixel(terrain,index+MapResolution+1,contrast,land,water);
            }

            if(world.TreatyActive)DrawTreatyBorder(world,observer);
            // Only current sight can contribute trees. Never bake resources
            // into the terrain plate, even for the starting forest.
            foreach(var entity in world.Entities)
                if(entity.def.kind==EntityKind.Resource&&entity.def.id=="tree"&&world.IsVisible(observer,entity))
                    DrawMapCanopy(entity.position,contrast);
            foreach(var sighting in world.ResourcesLastSeenBy(observer))
                DrawChartedResource(sighting.definition,sighting.position,true);
            foreach(var sighting in world.BuildingsLastSeenBy(observer))DrawRememberedBuilding(sighting);
            foreach(var entity in world.Entities)
                if(entity.def.kind==EntityKind.Resource&&entity.def.id!="tree"&&world.IsVisible(observer,entity))DrawMapResource(entity);
            foreach(var entity in world.Entities)
            {
                if(entity.def.kind!=EntityKind.Resource&&world.IsVisible(observer,entity))DrawMapActor(entity);
                else if(entity.ExplorerDowned&&entity.owner==observer)
                    Diamond(mapPixels,entity.position,new Color32(235,183,101,255),4);
            }
            DrawFormations(world,observer);
            for(int source=0;source<world.Players.Length;source++)
                if(world.TryGetSpyglass(observer,source,out var point))
                    for(int i=0;i<96;i++)
                    {
                        float angle=i*Mathf.PI/48;
                        var edge=point+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*World.SpyglassRadius;
                        Plot(mapPixels,Pixel(edge.x),Pixel(edge.y),new Color32(98,233,239,255));
                    }

            if(world.MapObjective.mode==World.BeaconHoldMode)
                Diamond(mapPixels,world.MapObjective.center,BeaconMarkerColor(world),6);
            DrawCameraWindow();
            DrawSelectedScoutDestinations(world,observer);
            if(world.MapObjective?.mode==World.RegicideMode)
                for(int player=0;player<world.Players.Length;player++)
                {
                    var anchor=RegentMarkerAnchor(world,player,out bool allied);
                    if(anchor!=null&&anchor.Alive)DrawRegentCrown(anchor.position,allied?AlliedRegentColor:RivalRegentColor);
                }
            Minimap.SetPixels32(mapPixels);
            Minimap.Apply(false);
        }

        private void DrawSelectedScoutDestinations(World world,int observer)
        {
            foreach(int id in game.Controls.Selected)
            {
                var scout=world.Get(id);
                if(scout?.owner!=observer||!world.CanScout(scout)||scout.orders.Count==0)continue;
                var leg=scout.orders.Peek();
                if(leg.kind==OrderKind.Scout&&leg.hasResolvedPoint)
                    Diamond(mapPixels,leg.resolvedPoint,leg.scoutRetreat?new Color32(241,156,84,255):new Color32(111,233,220,255),4);
            }
        }

        private Color32 TerrainPixel(Color32[] terrain,int index,bool contrast,Color32 land,Color32 water)
            =>contrast?(mapWater[index]?water:land):terrain[index];

        private void DrawMapCanopy(Vector2 point,bool contrast)
        {
            int x=Pixel(point.x),y=Pixel(point.y);
            var shade=new Color32(22,52,42,255);
            var foliage=contrast?new Color32(33,72,45,255):
                ((x+y)&2)==0?new Color32(47,93,53,255):new Color32(42,80,48,255);
            Dot(mapPixels,point,shade,3);
            for(int row=-1;row<=2;row++)
            {
                int width=row==2?1:2;
                for(int dx=-width;dx<=width;dx++)
                    Plot(mapPixels,x+dx,y+row,dx<0&&row>0?new Color32(106,141,76,255):foliage);
            }
        }

        private void DrawMapResource(EntityState entity)
        {
            if(World.ChartedResource(entity.def.id))
            {
                // Preserve the traditional diamond and its remembered version.
                // A gilt facet indicates a mine currently in sight.
                if(entity.def.id=="mine")
                {
                    Diamond(mapPixels,entity.position,new Color32(255,226,142,255),5);
                    DrawChartedResource(entity.def.id,entity.position,false);
                    Plot(mapPixels,Pixel(entity.position.x)-1,Pixel(entity.position.y)+1,new Color32(255,248,208,255));
                }
                else DrawChartedResource(entity.def.id,entity.position,false);
                return;
            }
            Color32 color=entity.def.resource switch
            {
                ResourceKind.Food=>new Color32(237,201,143,255),
                ResourceKind.Influence=>new Color32(151,121,197,255),
                ResourceKind.Experience=>new Color32(216,179,116,255),
                _=>new Color32(82,112,77,255)
            };
            Dot(mapPixels,entity.position,new Color32(78,63,40,255),2);
            Dot(mapPixels,entity.position,color,1);
        }

        private void DrawMapActor(EntityState entity)
        {
            Color32 color=ProceduralArt.OwnerColor(entity.owner);
            if(entity.def.id=="town")
                Town(mapPixels,entity.position,color);
            else if(entity.def.id==World.FishTrap)
                Diamond(mapPixels,entity.position,Color32.Lerp(color,new Color32(230,236,183,255),.45f),3);
            else if(entity.def.kind==EntityKind.Building)
            {
                int x=Pixel(entity.position.x),y=Pixel(entity.position.y);
                var rim=Color32.Lerp(color,new Color32(255,238,185,255),.44f);
                for(int dy=-3;dy<=3;dy++)for(int dx=-3;dx<=3;dx++)
                {
                    if(Mathf.Abs(dx)+Mathf.Abs(dy)==6)continue;
                    Plot(mapPixels,x+dx,y+dy,Mathf.Abs(dx)==3||Mathf.Abs(dy)==3?MarkerOutline:dy==2?rim:color);
                }
            }
            else if(entity.Military||entity.def.waterborne)
            {
                mapFormations.Add(entity);
                return;
            }
            else Dot(mapPixels,entity.position,color,2);
            if(game.Options.friendEnemyPatterns&&entity.owner>=0)MarkPlayerPattern(entity);
        }

        private void DrawFormations(World world,int observer)
        {
            // Stroke the outside of a formation once. Repeated dark per-unit
            // outlines would otherwise break up its owner colour at HUD scale.
            foreach(var entity in mapFormations)Dot(mapPixels,entity.position,MarkerOutline,3);
            foreach(int id in game.Controls.Selected)
            {
                var selected=world.Get(id);
                if(selected==null||selected.owner!=observer||selected.def.kind!=EntityKind.Unit||
                    !(selected.Military||selected.def.waterborne)||!world.IsVisible(observer,selected))continue;
                Dot(mapPixels,selected.position,new Color32(250,228,156,255),3);
            }
            foreach(var entity in mapFormations)
            {
                Color32 color=ProceduralArt.OwnerColor(entity.owner);
                var lit=Color32.Lerp(color,new Color32(236,243,255,255),.23f);
                Dot(mapPixels,entity.position,lit,2);
                Plot(mapPixels,Pixel(entity.position.x),Pixel(entity.position.y)-1,color);
            }
            if(game.Options.friendEnemyPatterns)
                foreach(var entity in mapFormations)
                    if(entity.owner>=0)MarkPlayerPattern(entity);
            mapFormations.Clear();
        }

        private void DrawCameraWindow()
        {
            var camera=game.GameCamera;
            if(camera==null)return;
            // Trace the unobstructed portion of the camera on the horizontal
            // battle plane. Brackets leave the terrain and entity symbols readable.
            var plane=new Plane(Vector3.up,new Vector3(0,game.World.Layout.HasScenario?game.World.SurfaceHeight(game.Controls.CameraFocus):0,0));
            bool Ground(float x,float y,out Vector2 point)
            {
                var ray=camera.ViewportPointToRay(new Vector3(x,y,0));
                if(!plane.Raycast(ray,out float distance)){point=default;return false;}
                var hit=ray.GetPoint(distance);
                point=new Vector2(hit.x,hit.z);
                return true;
            }
            if(!Ground(.03f,.25f,out var sw)||!Ground(.97f,.25f,out var se)||
                !Ground(.97f,.92f,out var ne)||!Ground(.03f,.92f,out var nw))return;
            Corner(sw,nw,se);Corner(se,sw,ne);Corner(ne,se,nw);Corner(nw,ne,sw);
        }

        private void Corner(Vector2 corner,Vector2 adjacentA,Vector2 adjacentB)
        {
            Edge(corner,Vector2.Lerp(corner,adjacentA,.26f));
            Edge(corner,Vector2.Lerp(corner,adjacentB,.26f));
        }

        private void Edge(Vector2 from,Vector2 to)
        {
            int x0=Pixel(from.x),y0=Pixel(from.y),x1=Pixel(to.x),y1=Pixel(to.y);
            int steps=Mathf.Max(Mathf.Abs(x1-x0),Mathf.Abs(y1-y0));
            for(int i=0;i<=steps;i++)
            {
                float progress=steps==0?0:i/(float)steps;
                Plot(mapPixels,Mathf.RoundToInt(Mathf.Lerp(x0,x1,progress)),Mathf.RoundToInt(Mathf.Lerp(y0,y1,progress)),CameraOutline);
            }
        }

        private void DrawRegentCrown(Vector2 point,Color32 color)
        {
            int x=Pixel(point.x),y=Pixel(point.y);
            for(int row=0;row<RegentCrownPixels.Length;row++)for(int column=0;column<RegentCrownPixels[row].Length;column++)
            {
                char pixel=RegentCrownPixels[row][column];
                if(pixel=='.')continue;
                var ink=pixel=='x'?color:MarkerOutline;
                for(int dy=0;dy<SamplesPerTile;dy++)for(int dx=0;dx<SamplesPerTile;dx++)
                    Plot(mapPixels,x+(column-3)*SamplesPerTile+dx,y+(3-row)*SamplesPerTile+dy,ink);
            }
        }

        private void DrawTreatyBorder(World world,int observer)
        {
            if(treatyBorderPixels==null||treatyBorderObserver!=observer)
            {
                var inside=new bool[WorldSize*WorldSize];
                for(int y=0;y<WorldSize;y++)for(int x=0;x<WorldSize;x++)
                    inside[y*WorldSize+x]=world.TreatyBuildZoneContains(observer,new Vector2(x+.5f,y+.5f));
                var border=new List<int>();
                for(int y=1;y<WorldSize-1;y++)for(int x=1;x<WorldSize-1;x++)
                {
                    int cell=y*WorldSize+x;
                    if(inside[cell]&&(!inside[cell-1]||!inside[cell+1]||!inside[cell-WorldSize]||!inside[cell+WorldSize]))
                        border.Add(cell);
                }
                treatyBorderPixels=border.ToArray();
                treatyBorderObserver=observer;
            }
            var ink=new Color32(104,204,183,255);
            foreach(int cell in treatyBorderPixels)
            {
                int x=(cell%WorldSize)*SamplesPerTile,y=(cell/WorldSize)*SamplesPerTile;
                Plot(mapPixels,x,y,ink);Plot(mapPixels,x+1,y,ink);Plot(mapPixels,x,y+1,ink);
            }
        }
    }
}
