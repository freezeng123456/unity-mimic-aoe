using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        static void WingedLancerHarness(Transform root,UnitRig rig,float seat)
        {
            rig.TorsoKit=Pivot(root,"Lancer wing harness",Vector3.zero);
            var leather=new Color(.22f,.14f,.087f);
            var ivory=new Color(.83f,.77f,.63f);
            foreach(var side in new[]{-1,1})
            {
                Vector3 Rail(float height)=>new Vector3(side*(.25f+.30f*height),seat+1.00f+height*1.56f,-.22f-.46f*height*height);
                var vertices=new List<Vector3>();
                var triangles=new List<int>();
                var front=new[]{0,1,2,0,2,3,0,3,4};
                for(int i=0;i<12;i++)
                {
                    float height=i/12f;
                    var basePoint=Rail(height);
                    Beam(rig.TorsoKit,"Curved harness rail",basePoint,Rail((i+1)/12f),.041f,.047f,leather);
                    float spread=.37f+.23f*Mathf.Sin(height*Mathf.PI);
                    var feather=new Vector3(side*spread,.27f,-.13f);
                    int start=vertices.Count;
                    vertices.Add(basePoint);
                    vertices.Add(basePoint+feather*.47f+Vector3.up*.05f);
                    vertices.Add(basePoint+feather);
                    vertices.Add(basePoint+feather*.78f-Vector3.up*.055f);
                    vertices.Add(basePoint+feather*.25f-Vector3.up*.045f);
                    for(int vertex=0;vertex<5;vertex++)vertices.Add(vertices[start+vertex]+Vector3.forward*.012f);
                    for(int triangle=0;triangle<front.Length;triangle+=3)
                    {
                        triangles.Add(start+front[triangle]);
                        triangles.Add(start+front[triangle+1]);
                        triangles.Add(start+front[triangle+2]);
                        triangles.Add(start+5+front[triangle]);
                        triangles.Add(start+5+front[triangle+2]);
                        triangles.Add(start+5+front[triangle+1]);
                    }
                }
                MeshPart(rig.TorsoKit,"Tapered feathers",vertices.ToArray(),triangles.ToArray(),ivory);
            }
        }
    }
}
