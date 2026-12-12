using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frontier
{
    public static partial class RiverLandscapePresentation
    {
        static void BridgeApproaches(Transform root, MapLayout layout)
        {
            if (layout.Bridges.Length == 0) return;
            var cells = new HashSet<Vector2Int>();
            foreach (var span in layout.Bridges)
            {
                float end = span.HalfLength + span.RampLength;
                for (int side = -1; side <= 1; side+=2)
                {
                    var center = span.Point((end+2.65f)*side,0);
                    var extent = Vector2.one * (span.HalfWidth + 3.1f);
                    foreach(var cell in TerrainOverlayMesh.Cells(layout,center-extent,center+extent))
                        cells.Add(cell);
                }
            }

            // The wheel runners on each ramp turn into scuffed earth on the
            // dry side. Match the ground mesh's triangles, including at bends.
            float Wear(Vector2Int cell, Vector2 point)
            {
                float alpha = 0;
                foreach (var span in layout.Bridges)
                {
                    var local = span.Local(point);
                    float reach = Mathf.Abs(local.x)-span.HalfLength-span.RampLength;
                    if (reach<0 || reach>=6) continue;
                    float width = span.HalfWidth*Mathf.Lerp(.89f,.36f,reach/6);
                    float edge = Mathf.PerlinNoise(point.x*1.35f,point.y*1.35f)-.5f;
                    float side = Mathf.Abs(local.y+Mathf.Sin(reach*.63f)*.22f);
                    float wheels = Mathf.Clamp01(1-Mathf.Abs(side-span.HalfWidth*.30f+edge*.23f)*2);
                    float fade = 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,6,reach+edge*.93f));
                    float shoulder = 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(width*.41f,width,side+edge*.61f));
                    alpha = Mathf.Max(alpha, (.74f + wheels*.24f)*fade*shoulder);
                }
                return alpha;
            }
            var mesh = TerrainOverlayMesh.Build(layout,cells,Wear,"Bridgehead worn earth",.029f);
            if (mesh == null) return;
            var path = MeshObject(root,"Bridgehead wheel paths",mesh,new[]{ LandscapePresentation.RoadMaterial() });
            path.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void BridgeJoinery(ArchitecturalGeometry g,BridgeSpan span,Material iron,Material cap,Material plank)
        {
            float deck=span.HalfLength, end=deck+span.RampLength;
            float rail=span.HalfWidth-.23f;
            var timber=DarkWood;
            var oak=PaleWood;
            Vector3 Point(float x,float z,float y=0) => new Vector3(x,span.GroundHeight(span.Point(x,0))+y,z);

            // Longitudinal oak runners break up the cross grain. Keep their
            // edges at the three plane boundaries so they never span a kink.
            void Runners(float left,float right,float z,float width)
            {
                int sections=Mathf.CeilToInt((right-left)/3.05f);
                for(int j=0;j<sections;j++)
                {
                    float a=Mathf.Lerp(left,right,j/(float)sections)+.014f;
                    float b=Mathf.Lerp(left,right,(j+1)/(float)sections)-.014f;
                    g.Quad(Point(a,z-width,.018f),Point(a,z+width,.018f),
                        Point(b,z+width,.018f),Point(b,z-width,.018f),plank);
                }
            }
            for (int side=-1;side<=1;side+=2)
            {
                float z=side*rail, runner=side*span.HalfWidth*.30f;
                foreach(var piece in new[]{(-end,-deck),(-deck,deck),(deck,end)})
                {
                    Runners(piece.Item1,piece.Item2,runner,.235f);
                    g.Beam(Point(piece.Item1,z-side*.31f,.055f),Point(piece.Item2,z-side*.31f,.055f),.15f,.12f,timber);
                }
                for(int bank=-1;bank<=1;bank+=2)
                {
                    // Dressed stone newels carry bronze-banded lanterns. Their
                    // footings are on land, outside the navigable channel.
                    foreach(float x in new[]{bank*(end-.25f),bank*(deck+.42f)})
                    {
                        bool summit=Mathf.Abs(x)<deck+1;
                        var p=Point(x,z,-.16f);
                        float h=summit?1.94f:1.54f;
                        g.Box(p+Vector3.up*.27f,new Vector3(.65f,.65f,.56f),Stone);
                        g.Box(p+Vector3.up*.60f,new Vector3(.67f,.15f,.60f),cap);
                        g.Box(p+Vector3.up*((h+.65f)*.5f),new Vector3(.36f,h-.65f,.34f),timber);
                        var head=p+Vector3.up*h;
                        g.Box(head,new Vector3(.52f,.13f,.51f),iron);
                        g.Box(head+Vector3.up*.28f,new Vector3(.34f,.48f,.34f),oak);
                        for(int a=-1;a<=1;a+=2)
                        for(int b=-1;b<=1;b+=2)
                            g.Box(head+new Vector3(.17f*a,.27f,.17f*b),new Vector3(.052f,.48f,.052f),timber);
                        g.Lathe(head+Vector3.up*.52f,new[]{new Vector2(.47f,0),new Vector2(.44f,.074f),
                            new Vector2(.075f,.37f),new Vector2(0,.49f)},iron,4,Quaternion.Euler(0,45,0));
                    }
                }
            }
        }
    }
}
