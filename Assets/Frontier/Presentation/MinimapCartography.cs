using UnityEngine;

namespace Frontier
{
    internal static class MinimapCartography
    {
        internal const int WorldSize=128,SamplesPerTile=2,MapResolution=WorldSize*SamplesPerTile;
        internal static readonly Color32 Hidden=new Color32(12,23,30,255);
        internal static readonly Color32 MarkerOutline=new Color32(18,29,31,255);

        internal static Texture2D CreateTexture(string name)
        {
            return new Texture2D(MapResolution,MapResolution,TextureFormat.RGBA32,false)
            {name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        }

        // Sample the authoritative map once. Live refreshes only mask this plate
        // with the existing vision grid and draw actors actually visible to the observer.
        internal static Color32[] RenderTerrain(World world,bool[] water=null)
        {
            var pixels=TerrainPlate(world.Layout,MapResolution,water);
            for(int i=1;i<world.TradeRoute.Length;i++)
            {
                RouteSegment(pixels,world.TradeRoute[i-1],world.TradeRoute[i]);
                if(world.MapId==MapTopology.TwinTrails)
                    RouteSegment(pixels,MapGeneration.Flip(world.TradeRoute[i-1]),MapGeneration.Flip(world.TradeRoute[i]));
            }
            return pixels;
        }

        internal static Color32[] TerrainPlate(MapLayout layout,int resolution,bool[] water=null)
        {
            var pixels=new Color32[resolution*resolution];
            float spacing=WorldSize/(float)resolution;
            // One scanline is enough for a directional light across the actual
            // height field. Authored scenario swatches keep their exact colours.
            var heights=layout.HasLandRelief&&!layout.HasScenario?new float[resolution]:null;
            bool tropical=layout.Id==MapTopology.Tropical;
            var deep=tropical?new Color32(23,80,99,255):new Color32(24,61,85,255);
            var shallows=tropical?new Color32(77,170,159,255):new Color32(72,145,158,255);
            var wetSand=new Color32(227,199,137,255);
            var surf=new Color32(183,216,193,255);
            for(int y=0;y<resolution;y++)for(int x=0;x<resolution;x++)
            {
                int index=y*resolution+x;
                var point=new Vector2(x*spacing,y*spacing);
                float bank=layout.SignedBankDistance(point);
                bool river=layout.HasWater&&bank<=0;

                Color32 land;
                if(river)
                {
                    // A narrow glint follows the signed shoreline, with a
                    // second, much quieter shelf separating deep navigable water.
                    float shelf=Mathf.Clamp01(1+bank*.18f);
                    land=Color32.Lerp(deep,shallows,Mathf.SmoothStep(0,1,shelf));
                    float edge=Mathf.Clamp01(1+bank/.87f);
                    float shoal=Mathf.Clamp01(1-Mathf.Abs(bank+1.75f)*1.6f);
                    land=Color32.Lerp(land,surf,.87f*edge+.16f*shoal);
                }
                else
                {
                    land=LandColor(layout,point);
                    if(layout.HasWater&&bank<3.6f)
                    {
                        land=Color32.Lerp(land,new Color32(142,119,72,255),.55f*(1-bank/3.6f));
                        land=Color32.Lerp(land,wetSand,1-Mathf.SmoothStep(0,1,bank/1.7f));
                    }
                }
                if(heights!=null)
                {
                    float height=layout.BankHeight(point);
                    if(x>0&&y>0&&!river)
                    {
                        float slope=(heights[x]-heights[x-1])/spacing;
                        var light=slope>0?new Color32(252,226,163,255):new Color32(36,44,48,255);
                        land=Color32.Lerp(land,light,Mathf.Min(.36f,Mathf.Abs(slope)*.33f));
                    }
                    heights[x]=height;
                }
                bool bridge=layout.IsBridge(point);
                if(water!=null)water[index]=river&&!bridge;
                if(bridge)
                {
                    bool rim=!layout.IsBridge(point+Vector2.right*.62f)||!layout.IsBridge(point-Vector2.right*.62f)||
                        !layout.IsBridge(point+Vector2.up*.62f)||!layout.IsBridge(point-Vector2.up*.62f);
                    land=rim?new Color32(62,45,32,255):new Color32(222,176,105,255);
                }
                pixels[index]=land;
            }
            return pixels;
        }

        private static Color32 LandColor(MapLayout layout,Vector2 point)
        {
            if(layout.HasLandRelief)return LandReliefPresentation.MinimapColor(layout,point);
            int painted=layout.HasScenario?RiverLandscapePresentation.PaintedSurface(layout,point):0;
            if(layout.HasScenario&&(!layout.HasWater||painted!=0))
                return painted switch
                {
                    1=>new Color32(166,148,98,255),
                    2=>new Color32(99,82,59,255),
                    3=>new Color32(108,115,116,255),
                    _=>new Color32(87,103,57,255)
                };
            float pasture=Mathf.PerlinNoise(point.x*.044f+17,point.y*.044f+30);
            float grain=Mathf.PerlinNoise(point.x*.107f+8,point.y*.107f+6);
            bool tropical=layout.Id==MapTopology.Tropical;
            var low=tropical?new Color32(43,94,68,255):new Color32(64,91,62,255);
            var high=tropical?new Color32(159,175,101,255):new Color32(187,165,104,255);
            return Color32.Lerp(low,high,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.82f,pasture*.72f+grain*.28f)));
        }

        // Menu-only intelligence. This map key is never used under fog of war.
        internal static Color32[] Overview(MapLayout layout,RuleCatalog rules,int side)
        {
            var pixels=TerrainPlate(layout,side);
            var track=World.TradeRouteFor(rules,layout);
            for(int i=1;i<track.Length;i++)
            {
                RouteSegment(pixels,track[i-1],track[i],side);
                if(layout.Id==MapTopology.TwinTrails)
                    RouteSegment(pixels,MapGeneration.Flip(track[i-1]),MapGeneration.Flip(track[i]),side);
            }
            void Stamp(Vector2 point,Color32 ink,int radius)
            {
                int x=Mathf.RoundToInt(point.x*side/WorldSize),y=Mathf.RoundToInt(point.y*side/WorldSize);
                for(int dx=-radius;dx<=radius;dx++)
                    for(int dy=-radius;dy<=radius;dy++)
                    {
                        if((uint)(x+dx)>=side||(uint)(y+dy)>=side)continue;
                        int distance=Mathf.Abs(dx)+Mathf.Abs(dy);
                        if(distance<=radius)pixels[(y+dy)*side+x+dx]=distance==radius?MarkerOutline:ink;
                    }
            }
            foreach(var item in layout.SharedResources)
            {
                if(item.Definition=="mine")Stamp(item.Position,new Color32(255,198,90,255),3);
                if(item.Definition=="tree")Stamp(item.Position,new Color32(42,86,49,255),1);
            }
            foreach(var slot in layout.Starts)
            {
                Stamp(slot.Town,new Color32(255,243,197,255),6);
                Stamp(slot.Town,ProceduralArt.OwnerColor(slot.Player),4);
            }
            return pixels;
        }

        private static void RouteSegment(Color32[] pixels,Vector2 from,Vector2 to,int resolution=MapResolution)
        {
            Vector2 delta=to-from;
            float length=delta.sqrMagnitude;
            if(length<.0001f)return;
            float scale=resolution/(float)WorldSize;
            float width=resolution==MapResolution?.95f:1.85f;
            int minX=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(from.x,to.x)-width)*scale));
            int maxX=Mathf.Min(resolution-1,Mathf.CeilToInt((Mathf.Max(from.x,to.x)+width)*scale));
            int minY=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(from.y,to.y)-width)*scale));
            int maxY=Mathf.Min(resolution-1,Mathf.CeilToInt((Mathf.Max(from.y,to.y)+width)*scale));
            var ink=new Color32(237,203,131,255);
            var verge=new Color32(84,63,42,255);
            for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++)
            {
                var point=new Vector2(x/(float)scale,y/(float)scale);
                float along=Mathf.Clamp01(Vector2.Dot(point-from,delta)/length);
                float distance=Vector2.Distance(point,from+delta*along);
                if(distance<width)
                {
                    int index=y*resolution+x;
                    var edged=Color32.Lerp(pixels[index],verge,.53f*(1-distance/width));
                    pixels[index]=Color32.Lerp(edged,ink,.89f*(1-Mathf.SmoothStep(0,1,distance/(resolution==MapResolution?.70f:1.5f))));
                }
            }
        }

        internal static void Dot(Color32[] pixels,Vector2 point,Color32 color,int radius)
        {
            int x=Pixel(point.x),y=Pixel(point.y);
            for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius;dx<=radius;dx++)
            {
                int px=x+dx,py=y+dy;
                if((uint)px>=MapResolution||(uint)py>=MapResolution)continue;
                int distance=dx*dx+dy*dy;
                int at=py*MapResolution+px;
                if(distance<radius*radius)pixels[at]=color;
                else if(distance<=radius*radius+radius)
                    pixels[at]=Color32.Lerp(pixels[at],color,distance==radius*radius?.77f:.32f);
            }
        }

        internal static void Diamond(Color32[] pixels,Vector2 point,Color32 color,int radius)
        {
            int x=Pixel(point.x),y=Pixel(point.y);
            for(int dy=-radius;dy<=radius;dy++)
            {
                int width=radius-Mathf.Abs(dy);
                for(int dx=-width;dx<=width;dx++)
                    Plot(pixels,x+dx,y+dy,Mathf.Abs(dx)==width?MarkerOutline:color);
            }
        }

        internal static void Town(Color32[] pixels,Vector2 point,Color32 color)
        {
            int x=Pixel(point.x),y=Pixel(point.y);
            var roof=Color32.Lerp(color,new Color32(255,242,194,255),.26f);
            var stone=new Color32(248,222,154,255);
            // A small pennant and split roof catch the light even when the
            // chart is scaled down to the corner of the battle screen.
            for(int dy=6;dy<=11;dy++)
                Plot(pixels,x,y+dy,stone);
            for(int dy=8;dy<=11;dy++)for(int dx=1;dx<=6-Mathf.Abs(10-dy);dx++)
                Plot(pixels,x+dx,y+dy,dy==8?MarkerOutline:dy==11?roof:color);
            for(int dy=-6;dy<=7;dy++)
            {
                int width=dy>1?8-dy:dy==1?7:6;
                for(int dx=-width;dx<=width;dx++)
                {
                    int edge=width-Mathf.Abs(dx);
                    bool gate=dy<0&&Mathf.Abs(dx)<=1;
                    var ink=dy==-6||edge==0||gate?MarkerOutline:
                        edge==1||dy==1||dy==-5?stone:dy>1&&dx<=0?roof:color;
                    Plot(pixels,x+dx,y+dy,ink);
                }
            }
        }

        internal static int Pixel(float coordinate)=>Mathf.FloorToInt(coordinate*SamplesPerTile+.5f);
        internal static void Plot(Color32[] pixels,int x,int y,Color32 color)
        {
            if((uint)x<MapResolution&&(uint)y<MapResolution)pixels[y*MapResolution+x]=color;
        }
    }
}
