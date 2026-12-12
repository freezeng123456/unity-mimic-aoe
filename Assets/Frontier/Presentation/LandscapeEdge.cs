using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class WorldView
    {
        Transform edgeLandscape;
        static Material edgeMaterial;

        // Only visible beyond the board. No actors, fog, walkable cells or colliders are added.
        // A continuous mesh under the bank also seals the seams of hand-sculpted scenarios.
        void RefreshLandscapeEdge(World world)
        {
            if(edgeLandscape!=null)Destroy(edgeLandscape.gameObject);
            if(world==null)return;
            if(edgeMaterial==null)
            {
                edgeMaterial=new Material(Resources.Load<Shader>("LandscapeEdge"));
                edgeMaterial.mainTexture=LandscapePresentation.GroundMaterial().GetTexture("_BaseMap");
            }
            bool arid=world.MapId is MapTopology.SaltBasin or MapTopology.Sahel;
            var layout=world.Layout;
            var vertices=new List<Vector3>();var colors=new List<Color>();var indices=new List<int>();
            // The first strip is tucked beneath the last row of terrain. Distant ridges fade into haze.
            float[] bands={-20,-2,0,1,2,4,6,9,12,16,21,27,35,45,56,70,88,112,152,208};
            const int steps=128;
            for(int face=0;face<4;face++)
            for(int band=0;band<bands.Length;band++)
            for(int j=0;j<=steps;j++)
            {
                float d=bands[band],u=Mathf.Lerp(-d,128+d,j/(float)steps);
                Vector2 point=face switch
                {
                    0=>new Vector2(u,-d),1=>new Vector2(128+d,u),
                    2=>new Vector2(128-u,128+d),_=>new Vector2(-d,128-u)
                };
                var inside=new Vector2(Mathf.Clamp(point.x,0,128),Mathf.Clamp(point.y,0,128));
                float shore=layout.HasWater?Mathf.Clamp01(.5f-layout.SignedBankDistance(inside)*.25f):0;
                float baseHeight=Mathf.Lerp(world.SurfaceHeight(inside),layout.WaterHeight,shore);
                float patch=Mathf.PerlinNoise(14+point.x*.073f,19+point.y*.073f);
                float ridge=Mathf.PerlinNoise(34+point.x*.039f,45+point.y*.039f);
                float distant=Mathf.SmoothStep(0,1,Mathf.Max(0,d)/30);
                float hills=(.7f+ridge*5+patch*2)*distant;
                float y=Mathf.Lerp(baseHeight,-1.2f+hills,distant);
                y=Mathf.Lerp(y,layout.WaterHeight-.12f,shore);
                var grass=arid?new Color(.44f,.35f,.22f):new Color(.29f,.38f,.21f);
                var wood=arid?new Color(.26f,.23f,.13f):new Color(.12f,.23f,.16f);
                var tint=Color.Lerp(grass,wood,Mathf.SmoothStep(0,1,(patch+ridge*.45f-.42f)*2.3f));
                tint=Color.Lerp(tint,new Color(.15f,.32f,.37f),shore);
                tint=Color.Lerp(tint,new Color(.37f,.45f,.46f),Mathf.Clamp01(d/75)*.8f);
                int n=vertices.Count;
                vertices.Add(new Vector3(point.x,y-.05f,point.y));
                colors.Add(tint.linear);
                if(j==0||band==0)continue;
                int previous=n-steps-1;
                indices.Add(previous-1);indices.Add(n-1);indices.Add(n);
                indices.Add(previous-1);indices.Add(n);indices.Add(previous);
            }
            var mesh=new Mesh{name="Beyond the frontier"};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            var obj=new GameObject("Landscape beyond playable bounds");
            edgeLandscape=obj.transform;edgeLandscape.SetParent(terrain,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<ProceduralMeshLifetime>().OwnedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=edgeMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
