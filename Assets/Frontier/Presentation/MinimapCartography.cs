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
            for(int y=0;y<resolution;y++)for(int x=0;x<resolution;x++)
            {
                int index=y*resolution+x;
                var point=new Vector2(x*spacing,y*spacing);
                float bank=layout.SignedBankDistance(point);
                bool river=layout.HasWater&&bank<=0;
                if(water!=null)water[index]=river;
                Color32 land=LandColor(layout,point);
                if(layout.HasWater&&bank<2)
                {
                    bool warm=layout.Id==MapTopology.Tropical;
                    var deep=warm?new Color32(28,86,100,255):new Color32(29,65,88,255);
                    var shallows=warm?new Color32(81,165,158,255):new Color32(84,141,148,255);
                    if(river)
                    {
                        land=Color32.Lerp(deep,shallows,Mathf.SmoothStep(0,1,Mathf.Clamp01(1+bank*.22f)));
                        if(bank>-.54f)land=Color32.Lerp(land,new Color32(157,195,179,255),.58f);
                    }
                    else land=Color32.Lerp(new Color32(196,167,112,255),land,Mathf.Sqrt(bank*.5f));
                }
                if(layout.IsBridge(point))
                {
                    bool rim=!layout.IsBridge(point+Vector2.right*.62f)||!layout.IsBridge(point-Vector2.right*.62f)||
                        !layout.IsBridge(point+Vector2.up*.62f)||!layout.IsBridge(point-Vector2.up*.62f);
                    land=rim?new Color32(81,63,45,255):new Color32(211,167,98,255);
                }
                pixels[index]=land;
            }
            return pixels;
        }

        private static Color32 LandColor(MapLayout layout,Vector2 point)
        {
            if(layout.HasLandRelief)return LandReliefPresentation.MinimapColor(layout,point);
            if(layout.HasScenario)
                return layout.SurfaceKind(point) switch
                {
                    1=>new Color32(166,148,98,255),
                    2=>new Color32(99,82,59,255),
                    3=>new Color32(108,115,116,255),
                    _=>new Color32(87,103,57,255)
                };
            float pasture=Mathf.PerlinNoise(point.x*.044f+17,point.y*.044f+30);
            float grain=Mathf.PerlinNoise(point.x*.107f+8,point.y*.107f+6);
            bool tropical=layout.Id==MapTopology.Tropical;
            var low=tropical?new Color32(52,96,73,255):new Color32(64,92,71,255);
            var high=tropical?new Color32(139,164,98,255):new Color32(164,154,99,255);
            return Color32.Lerp(low,high,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.82f,pasture*.72f+grain*.28f)));
        }

        private static void RouteSegment(Color32[] pixels,Vector2 from,Vector2 to)
        {
            Vector2 delta=to-from;
            float length=delta.sqrMagnitude;
            if(length<.0001f)return;
            const float width=.95f;
            int minX=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(from.x,to.x)-width)*SamplesPerTile));
            int maxX=Mathf.Min(MapResolution-1,Mathf.CeilToInt((Mathf.Max(from.x,to.x)+width)*SamplesPerTile));
            int minY=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(from.y,to.y)-width)*SamplesPerTile));
            int maxY=Mathf.Min(MapResolution-1,Mathf.CeilToInt((Mathf.Max(from.y,to.y)+width)*SamplesPerTile));
            var ink=new Color32(209,178,117,255);
            for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++)
            {
                var point=new Vector2(x/(float)SamplesPerTile,y/(float)SamplesPerTile);
                float along=Mathf.Clamp01(Vector2.Dot(point-from,delta)/length);
                float distance=Vector2.Distance(point,from+delta*along);
                if(distance<width)
                {
                    int index=y*MapResolution+x;
                    pixels[index]=Color32.Lerp(pixels[index],ink,.76f*(1-distance/width));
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
            var roof=Color32.Lerp(color,new Color32(255,242,194,255),.38f);
            var stone=new Color32(248,222,154,255);
            for(int dy=-6;dy<=7;dy++)
            {
                int width=dy>1?8-dy:dy==1?7:6;
                for(int dx=-width;dx<=width;dx++)
                {
                    int edge=width-Mathf.Abs(dx);
                    bool gate=dy<0&&Mathf.Abs(dx)<=1;
                    var ink=dy==-6||edge==0||gate?MarkerOutline:
                        edge==1||dy==1||dy==-5?stone:dy>1?roof:color;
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
