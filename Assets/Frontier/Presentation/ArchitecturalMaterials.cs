using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // Original repeatable material studies. Surface scale is in model metres;
    // shared albedo/normal maps are independent of team and civilization tint.
    public static class ArchitecturalMaterials
    {
        public enum Surface { Plaster,Brick,Stone,Slate,Tile,Wood,Metal,Glass,Cloth,Earth,GlazedTile,Porcelain }
        static readonly Dictionary<Surface,Texture2D[]> Textures=new Dictionary<Surface,Texture2D[]>();
        static readonly Dictionary<string,Material> Materials=new Dictionary<string,Material>();
        static readonly Dictionary<Material,Material> Finishes=new Dictionary<Material,Material>();
        static Shader settlement;
        static Texture2D weathering;

        // Building finishes are separate from boats, resources and equipment
        // that also use the unmodified base swatches.
        internal static Material Building(Surface surface,Color tint,bool scanned)
        {
            var source=scanned?ScannedBuildingMaterials.Get(surface,tint):Get(surface,tint);
            if(surface is Surface.Cloth or Surface.Earth or Surface.Metal)return source;
            if(Finishes.TryGetValue(source,out var result)&&result!=null)return result;
            if(settlement==null)settlement=Resources.Load<Shader>("SettlementLit");
            if(settlement==null||!settlement.isSupported)return source;
            if(weathering==null)
            {
                // One packed texture for the entire settlement, independent
                // of tint, team, footprint and number of copies on the map.
                const int size=128;
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                {
                    float u=x/(float)size,v=y/(float)size;
                    pixels[x+y*size]=new Color(Cloud(u,v,4,11),Cloud(u,v,13,41),Cloud(u,v,47,53),1);
                }
                weathering=new Texture2D(size,size,TextureFormat.RGBA32,true,true){
                    name="Settlement patina",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
                weathering.SetPixels32(pixels);
                weathering.Apply(true,true);
            }
            result=new Material(source){shader=settlement,name=source.name};
            result.SetTexture("_DetailAlbedoMap",weathering);
            if(source.IsKeywordEnabled("_METALLICSPECGLOSSMAP"))result.EnableKeyword("_SCANNED_SURFACE");
            if(surface is Surface.Plaster or Surface.Stone or Surface.Brick)result.EnableKeyword("_STONEWORK");
            else if(surface is Surface.Slate or Surface.Tile or Surface.GlazedTile)result.EnableKeyword("_ROOFING");
            else if(surface==Surface.Glass)result.EnableKeyword("_PANES");
            Finishes[source]=result;
            return result;
        }

        public static Material Get(Surface surface,Color tint)
        {
            string key=surface+"_"+ColorUtility.ToHtmlStringRGBA(tint);
            if(Materials.TryGetValue(key,out var material)&&material!=null)return material;
            if(!Textures.TryGetValue(surface,out var maps))Textures[surface]=maps=MakeMaps(surface);
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Frontier / "+surface+" / "+key,color=tint,enableInstancing=true};
            material.SetTexture("_BaseMap",maps[0]);material.SetTexture("_BumpMap",maps[1]);material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_BumpScale",surface switch
            {
                Surface.Glass or Surface.Porcelain => .15f,
                Surface.Plaster => .40f,
                Surface.Brick or Surface.Stone or Surface.Slate or Surface.Tile or Surface.GlazedTile => .85f,
                _ => .55f
            });
            material.SetFloat("_Smoothness",surface switch
            {
                Surface.Glass => .68f, Surface.Metal => .56f, Surface.GlazedTile => .54f,
                Surface.Porcelain => .48f, Surface.Tile => .24f, Surface.Wood => .23f,
                Surface.Slate or Surface.Stone => .17f, _ => .10f
            });
            material.SetFloat("_Metallic",surface==Surface.Metal?.72f:0);
            Materials[key]=material;return material;
        }
        static Texture2D[] MakeMaps(Surface surface)
        {
            const int size=256;var pixels=new Color[size*size];var heights=new float[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=x/(float)size,v=y/(float)size;
                pixels[x+y*size]=Sample(surface,u,v,x,y,out heights[x+y*size]);
            }
            var normals=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=heights[(x+1)%size+y*size]-heights[(x+size-1)%size+y*size];
                float dy=heights[x+(y+1)%size*size]-heights[x+(y+size-1)%size*size];
                Vector3 n=new Vector3(-dx*1.2f,-dy*1.2f,1).normalized;
                normals[x+y*size]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
            }
            var albedo=new Texture2D(size,size,TextureFormat.RGBA32,true,false){name="Authored "+surface+" albedo",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            var normal=new Texture2D(size,size,TextureFormat.RGBA32,true,true){name="Authored "+surface+" normal",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            albedo.SetPixels(pixels);albedo.Apply(true,true);normal.SetPixels(normals);normal.Apply(true,true);return new[]{albedo,normal};
        }

        static Color Sample(Surface surface,float u,float v,int x,int y,out float height)
        {
            const float tau=Mathf.PI*2;
            int seed=(int)surface;
            float grain=Mathf.Sin(u*tau*24+Mathf.Sin(v*tau*5)*2)*Mathf.Sin(v*tau*16+u*tau);
            float fine=Hash(x,y,seed)-.5f;
            float value=.91f+grain*.026f+fine*.038f, warmth=0;
            height=.5f+grain*.08f;

            if(surface is Surface.Brick or Surface.Stone or Surface.Slate)
            {
                bool stone=surface==Surface.Stone, slate=surface==Surface.Slate;
                int rows=stone?4:slate?10:8, columns=stone?2:slate?5:3;
                float patina=Cloud(u,v,7,seed)-.5f;
                float rowCoord=v*rows+patina*(stone?.09f:.04f);
                int row=Mathf.FloorToInt(rowCoord);
                float blockCoord=u*columns+(row&1)*.5f+patina*(stone?.17f:.035f);
                float course=Fract(rowCoord), block=Fract(blockCoord);
                float joint=Mathf.Min(Edge(block)*(stone?1.7f:1),Edge(course));
                float face=Ramp(slate?.025f:.043f,slate?.115f:.139f,joint);
                float variation=Hash(Wrap(Mathf.FloorToInt(blockCoord),columns),Wrap(row,rows),seed)-.5f;
                float litLip=slate?.13f*Ramp(.07f,.13f,course)*(1-Ramp(.19f,.37f,course)):0;
                value=Mathf.Lerp(stone?.63f:.57f,.87f+variation*.16f+patina*.16f+grain*.018f+litLip,face);
                height=.23f+face*.45f+(slate?course*.11f:patina*.08f)+grain*.022f;
                warmth=face*(variation*.05f+patina*.04f);
            }
            else if(surface is Surface.Tile or Surface.GlazedTile)
            {
                // Continuous raised channels and staggered lips in the cover tiles.
                bool glaze=surface==Surface.GlazedTile;
                float lane=u*5, channel=Fract(lane);
                int column=Mathf.FloorToInt(lane);
                float rowCoord=v*8+(column%2==0?.08f:-.08f);
                int row=Mathf.FloorToInt(rowCoord);
                float course=Fract(rowCoord), patina=Cloud(u,v,6,seed)-.5f;
                float crest=Mathf.Sqrt(Mathf.Max(0,Mathf.Sin(Mathf.PI*channel)));
                float lip=Ramp(.028f,.13f,course)*(1-Ramp(.20f,.46f,course));
                float joint=Ramp(.015f,.095f,course);
                float variation=Hash(Wrap(column,5),Wrap(row,8),seed)-.5f;
                value=.62f+crest*.24f+joint*.055f+lip*.105f+variation*.12f+patina*.13f+fine*.018f;
                height=.20f+crest*.53f+joint*.075f+lip*.105f+patina*.06f;
                warmth=variation*(glaze?.025f:.055f)+patina*.045f;
            }
            else if(surface==Surface.Wood)
            {
                float patina=Cloud(u,v,6,seed)-.5f;
                float drift=Mathf.Sin(v*tau*2)*.009f+patina*.028f;
                float fibres=Mathf.Sin((u+drift)*tau*23)+Mathf.Sin((u+drift*.8f)*tau*41)*.4f;
                float plank=u*4+drift;
                float face=Ramp(.012f,.075f,Edge(Fract(plank)));
                float board=Hash(Wrap(Mathf.FloorToInt(plank),4),0,seed)-.5f;
                value=.64f+face*(.23f+board*.15f+patina*.19f)+fibres*.032f+fine*.024f;
                height=.27f+face*.27f+fibres*.04f+patina*.08f;
                warmth=.03f+board*.045f;
            }
            else if(surface is Surface.Plaster or Surface.Porcelain)
            {
                bool porcelain=surface==Surface.Porcelain;
                float wash=Cloud(u,v,4,seed)-.5f, pores=Cloud(u,v,17,seed)-.5f;
                value=(porcelain?.94f:.91f)+wash*(porcelain?.10f:.21f)+pores*.06f+fine*.018f;
                height=.5f+wash*.17f+pores*.12f+fine*.012f;
                warmth=porcelain?-.019f+wash*.03f:wash*.08f;
            }
            else if(surface==Surface.Cloth)
            {
                float weave=Mathf.Sin(x*Mathf.PI*.5f)*Mathf.Sin(y*Mathf.PI*.5f);
                float fold=Mathf.Cos(tau*u*7+Mathf.Sin(v*tau*2)*.9f);
                float nap=Cloud(u,v,13,seed)-.5f;
                value=.92f+weave*.048f+fold*.046f+nap*.13f;
                height=.50f+weave*.09f+fold*.17f+nap*.22f;
            }
            else if(surface==Surface.Earth){value=.82f+grain*.09f+fine*.10f;height=.5f+grain*.12f+fine*.13f;}
            else if(surface==Surface.Glass){value=.82f+v*.12f+Mathf.Sin((u+v)*tau*4)*.025f;height=.5f;}

            return new Color(Mathf.Clamp01(value+warmth),Mathf.Clamp01(value+warmth*.25f),Mathf.Clamp01(value-warmth),1);
        }

        static float Fract(float value)=>value-Mathf.Floor(value);
        static float Edge(float fraction)=>Mathf.Min(fraction,1-fraction);
        static int Wrap(int value,int period)=>(value%period+period)%period;
        static float Ramp(float start,float end,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,value));

        static float Cloud(float u,float v,int period,int seed)
        {
            float x=u*period,y=v*period;
            int column=Mathf.FloorToInt(x),row=Mathf.FloorToInt(y);
            float blendX=Mathf.SmoothStep(0,1,Fract(x)),blendY=Mathf.SmoothStep(0,1,Fract(y));
            int a=Wrap(column,period),b=Wrap(row,period),nextA=Wrap(column+1,period),nextB=Wrap(row+1,period);
            return Mathf.Lerp(Mathf.Lerp(Hash(a,b,seed),Hash(nextA,b,seed),blendX),
                Mathf.Lerp(Hash(a,nextB,seed),Hash(nextA,nextB,seed),blendX),blendY);
        }

        static float Hash(int x,int y,int seed)
        {
            unchecked
            {
                uint hash=(uint)x*0x9e3779b9u^(uint)y*0x85ebca6bu^(uint)seed*0xc2b2ae35u;
                hash=(hash^(hash>>16))*0x7feb352du;
                hash=(hash^(hash>>15))*0x846ca68bu;
                return ((hash^(hash>>16))&0xffffffu)/16777215f;
            }
        }
    }
}
