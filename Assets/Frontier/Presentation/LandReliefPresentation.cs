using System.Collections.Generic;
using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    internal static class LandReliefPresentation
    {
        private static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();

        internal static string Description(string map)=>map==MapTopology.Highlands
            ?"Three passes link the valleys. Take the ramps for summit ore or meet the Somali caravan settlement."
            :"Open flanks and seasonal washes. The central Berber caravan settlement offers camel riders.";

        internal static Material Material(string map)
        {
            if(materials.TryGetValue(map,out var material)&&material!=null)return material;
            var shader=Resources.Load<Shader>("RiverGround");
            if(shader==null)return LandscapePresentation.GroundMaterial();
            material=new Material(shader){name="Frontier / "+MapTopology.Name(map)+" terrain"};
            var meadow=LandscapePresentation.GroundMaterial();
            var soil=ArchitecturalMaterials.Get(Surface.Earth,Color.white);
            material.SetTexture("_GrassMap",meadow.GetTexture("_BaseMap"));
            material.SetTexture("_GrassNormals",meadow.GetTexture("_BumpMap"));
            material.SetTexture("_SoilMap",soil.GetTexture("_BaseMap"));
            material.SetTexture("_SoilNormals",soil.GetTexture("_BumpMap"));
            bool highlands=map is MapTopology.Highlands or MapTopology.TwinTrails or MapTopology.CedarPass;
            material.SetColor("_TurfTint",highlands?new Color(.94f,.95f,.77f):new Color(1.23f,1.01f,.66f));
            material.SetColor("_MudColor",highlands?new Color(.36f,.34f,.31f):new Color(.40f,.29f,.18f));
            material.SetColor("_SandColor",highlands?new Color(.57f,.49f,.39f):new Color(.78f,.60f,.35f));
            if(map==MapTopology.CedarPass)material.SetColor("_TurfTint",new Color(.73f,.92f,.86f));
            if(map==MapTopology.BisonRange)material.SetColor("_TurfTint",new Color(1.2f,1.07f,.65f));
            if(map==MapTopology.SaltBasin)material.SetColor("_SandColor",new Color(.91f,.85f,.69f));
            LandscapeArt085.ApplyRiver(material);
            materials[map]=material;
            return material;
        }

        internal static Color Layers(MapLayout layout,Vector2 point)
        {
            float noise=Mathf.PerlinNoise(point.x*.07f+22,point.y*.07f+40);
            if(layout.Id is MapTopology.Highlands or MapTopology.CedarPass)
            {
                float slope=Slope(layout,point);
                float height=layout.BankHeight(point);
                float rock=Mathf.SmoothStep(0,1,(slope-.32f)/.9f);
                float bands=.5f+.5f*Mathf.Sin(height*5f+noise*4);
                float turf=Mathf.Clamp01(1-rock*(.82f+bands*.2f));
                return new Color(rock*(.8f+bands*.2f),1-turf,turf);
            }
            if(layout.Id==MapTopology.BisonRange)return new Color(.05f,.11f+noise*.32f,.91f-.47f*noise);
            if(layout.Id==MapTopology.TwinTrails)return new Color(.06f,.18f+noise*.19f,.82f-noise*.19f);
            if(layout.Id==MapTopology.SaltBasin)
            {
                float flat=CaravanPlains.SaltFlat(point);
                return new Color(.08f,flat+(1-flat)*noise,.55f*(1-flat)*(1-noise));
            }
            float wash=SahelMap.WashStrength(layout.Seed,point);
            float grass=Mathf.Clamp01(.12f+noise*.86f+wash*.30f);
            return new Color(wash*.84f,1-grass,grass);
        }

        internal static Color32 MinimapColor(MapLayout layout,Vector2 point)
        {
            if(layout.Id is MapTopology.Highlands or MapTopology.CedarPass)
                return layout.IsTerrainBlocked(point)?new Color32(78,88,95,255):
                    Color.Lerp(new Color32(90,118,77,255),new Color32(172,165,110,255),layout.BankHeight(point)/8.4f);
            if(layout.Id==MapTopology.BisonRange)return Color.Lerp(new Color32(146,127,63,255),new Color32(192,170,111,255),layout.BankHeight(point));
            if(layout.Id==MapTopology.SaltBasin)return Color.Lerp(new Color32(167,133,83,255),new Color32(219,208,172,255),CaravanPlains.SaltFlat(point));
            if(layout.Id==MapTopology.TwinTrails)return Color.Lerp(new Color32(83,111,70,255),new Color32(132,144,86,255),layout.BankHeight(point));
            return Color.Lerp(new Color32(165,142,81,255),new Color32(108,91,59,255),SahelMap.WashStrength(layout.Seed,point));
        }

        private static float Slope(MapLayout layout,Vector2 point)
        {
            var east=new Vector2(.5f,0);var north=new Vector2(0,.5f);
            return new Vector2(layout.BankHeight(point+east)-layout.BankHeight(point-east),
                layout.BankHeight(point+north)-layout.BankHeight(point-north)).magnitude;
        }
    }
}
