using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class WorldView
    {
        // Half-metre cover cells are view data. A single map follows the same
        // visible roots as the renderer, including depletion and demolition.
        const int CoverSide = 256;
        readonly List<(int id, Vector2 point, Vector2 size, bool tree)> coverSites = new();
        readonly List<(int id, Vector2 point, Vector2 size, bool tree)> lastCoverSites = new();
        Texture2D groundCover;
        Color32[] coverPixels;

        void ResetCover()
        {
            lastCoverSites.Clear();
            if(game.World==null)return;
            var ground=riverTerrain?.Find("Continuous sculpted land and river bed");
            if(ground==null)ground=terrain.Find("Ground");
            var renderer=ground.GetComponent<MeshRenderer>();
            if(!renderer.sharedMaterial.HasProperty("_GroundCover"))return;
            if(groundCover==null)
            {
                coverPixels=new Color32[CoverSide*CoverSide];
                groundCover=new Texture2D(CoverSide,CoverSide,TextureFormat.RGBA32,false,true)
                {
                    name="Woodland and inhabited ground",wrapMode=TextureWrapMode.Clamp,
                    filterMode=FilterMode.Bilinear
                };
            }
            System.Array.Clear(coverPixels,0,coverPixels.Length);
            groundCover.SetPixels32(coverPixels);
            groundCover.Apply(false);
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetTexture("_GroundCover",groundCover);
            renderer.SetPropertyBlock(block);
        }

        void RefreshCover(World world)
        {
            if(groundCover==null)return;
            coverSites.Clear();
            foreach(var e in world.Entities)
            {
                bool tree=e.def.id=="tree" || e.def.id=="cherry_orchard";
                if(!tree && (e.def.kind!=EntityKind.Building || e.def.id=="dock" || World.IsPalisade(e.def.id)))continue;
                if(!e.Alive || !visuals.TryGetValue(e.id,out var view) || !view.root.gameObject.activeInHierarchy)continue;
                Vector2 size=tree?Vector2.zero:new Vector2(e.def.width,e.def.depth)*.48f;
                coverSites.Add((e.id,e.position,size,tree));
            }
            if(coverSites.Count==lastCoverSites.Count)
            {
                int i=0;
                while(i<coverSites.Count && coverSites[i].Equals(lastCoverSites[i]))i++;
                if(i==coverSites.Count)return;
            }
            lastCoverSites.Clear();lastCoverSites.AddRange(coverSites);
            System.Array.Clear(coverPixels,0,coverPixels.Length);
            foreach(var site in coverSites)
            {
                const float spacing=128f/CoverSide;
                float reach=site.tree?3.25f:3.75f;
                var a=(site.point-site.size-Vector2.one*reach)/spacing;
                var b=(site.point+site.size+Vector2.one*reach)/spacing;
                int x0=Mathf.Max(0,Mathf.FloorToInt(a.x)),x1=Mathf.Min(CoverSide,Mathf.CeilToInt(b.x));
                int z0=Mathf.Max(0,Mathf.FloorToInt(a.y)),z1=Mathf.Min(CoverSide,Mathf.CeilToInt(b.y));
                for(int z=z0;z<z1;z++)
                for(int x=x0;x<x1;x++)
                {
                    float dx=Mathf.Max(0,Mathf.Abs((x+.5f)*spacing-site.point.x)-site.size.x);
                    float dz=Mathf.Max(0,Mathf.Abs((z+.5f)*spacing-site.point.y)-site.size.y);
                    float dist=Mathf.Sqrt(dx*dx+dz*dz);
                    if(dist>=reach)continue;
                    float falloff=1-dist/reach;
                    int index=z*CoverSide+x;
                    Color32 pixel=coverPixels[index];
                    byte value=(byte)(falloff*falloff*255);
                    if(site.tree)pixel.r=(byte)Mathf.Min(255,pixel.r+value);
                    else
                    {
                        pixel.g=(byte)Mathf.Min(255,pixel.g+value);
                        pixel.b=(byte)Mathf.Max(pixel.b,Mathf.RoundToInt(255*Mathf.Clamp01(1-dist/.79f)));
                    }
                    coverPixels[index]=pixel;
                }
            }
            groundCover.SetPixels32(coverPixels);
            groundCover.Apply(false);
        }
    }
}
