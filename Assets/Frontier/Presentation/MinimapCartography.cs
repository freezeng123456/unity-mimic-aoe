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
            var pixels=new Color32[MapResolution*MapResolution];
            var layout=world.Layout;
            for(int y=0;y<MapResolution;y++)for(int x=0;x<MapResolution;x++)
            {
                int index=y*MapResolution+x;
                var point=new Vector2(x/(float)SamplesPerTile,y/(float)SamplesPerTile);
                float bank=layout.SignedBankDistance(point);
                bool river=layout.HasWater&&bank<=0;
                if(water!=null)water[index]=river;
                Color32 land=LandColor(layout,point);
                if(layout.HasWater&&bank<2)
                {
                    Color32 deep=new Color32(36,70,94,255),shallows=new Color32(72,124,135,255);
                    if(river)land=Color32.Lerp(deep,shallows,Mathf.Clamp01(1+bank*.30f));
                    else land=Color32.Lerp(new Color32(132,130,91,255),land,bank*.5f);
                }
                pixels[index]=layout.IsBridge(point)?new Color32(191,157,96,255):land;
            }
            for(int i=1;i<world.TradeRoute.Length;i++)
            {
                RouteSegment(pixels,world.TradeRoute[i-1],world.TradeRoute[i]);
                if(world.MapId==MapTopology.TwinTrails)
                    RouteSegment(pixels,MapGeneration.Flip(world.TradeRoute[i-1]),MapGeneration.Flip(world.TradeRoute[i]));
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
            var low=new Color32(77,97,72,255);
            var high=layout.Id==MapTopology.Tropical?new Color32(124,154,92,255):new Color32(142,151,99,255);
            return Color32.Lerp(low,high,pasture*.76f+grain*.24f);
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
                    pixels[index]=Color32.Lerp(pixels[index],ink,.47f*(1-distance/width));
                }
            }
        }

        internal static void Dot(Color32[] pixels,Vector2 point,Color32 color,int radius)
        {
            int x=Pixel(point.x),y=Pixel(point.y);
            for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius;dx<=radius;dx++)
                if(dx*dx+dy*dy<=radius*radius)Plot(pixels,x+dx,y+dy,color);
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
            var roof=Color32.Lerp(color,new Color32(255,242,194,255),.43f);
            for(int dy=-5;dy<=5;dy++)
            {
                int width=dy>1?6-dy:5;
                for(int dx=-width;dx<=width;dx++)
                    Plot(pixels,x+dx,y+dy,dy==-5||Mathf.Abs(dx)==width?MarkerOutline:dy>0?roof:color);
            }
            Plot(pixels,x,y-3,MarkerOutline);
            Plot(pixels,x,y-2,MarkerOutline);
        }

        internal static int Pixel(float coordinate)=>Mathf.FloorToInt(coordinate*SamplesPerTile+.5f);
        internal static void Plot(Color32[] pixels,int x,int y,Color32 color)
        {
            if((uint)x<MapResolution&&(uint)y<MapResolution)pixels[y*MapResolution+x]=color;
        }
    }
}
