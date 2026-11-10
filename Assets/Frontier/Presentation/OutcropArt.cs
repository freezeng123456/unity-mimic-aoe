using UnityEngine;

namespace Frontier
{
    // Imported rock surfaces with a procedural fallback. The caller owns
    // material, renderer, collider and GameObject lifetime.
    public static class OutcropArt
    {
        private const int Sides=12;
        public static Mesh CreateMesh(float halfExtent,int variation)
        {
            if(AuthoredOutcrop140.TryCreateMesh(halfExtent,variation,out var authored))return authored;
            halfExtent=Mathf.Max(.1f,halfExtent);int seed=variation*199+17;
            float Phase(int i,float scale)=>Mathf.Sin(seed*.013f+i*scale)*.5f+.5f;
            var vertices=new Vector3[Sides*4+2];var triangles=new int[Sides*24];
            // Twelve perimeter samples: three on each edge, with all four
            // corners retained exactly so the base follows the square grid
            // obstruction footprint.
            float[] px={-1f,-.333333f,.333333f,1f,1f,1f,1f,.333333f,-.333333f,-1f,-1f,-1f};
            float[] pz={-1f,-1f,-1f,-1f,-.333333f,.333333f,1f,1f,1f,1f,.333333f,-.333333f};
            var drift=new Vector3((Phase(1,1.8f)-.5f)*halfExtent*.18f,0,(Phase(2,1.8f)-.5f)*halfExtent*.20f);
            for(int i=0;i<Sides;i++)
            {
                // The original square survives at ground level. The raised
                // foot, broken middle shelf and pitched crown vary independently.
                var edge=new Vector3(px[i]*halfExtent,0,pz[i]*halfExtent);
                float corner=i%3==0?.79f:1f;
                float foot=corner*Mathf.Lerp(.79f,.92f,Phase(i,1.9f));
                float shelf=corner*Mathf.Lerp(.75f,.91f,Phase(i,1.45f));
                float crown=corner*Mathf.Lerp(.48f,.77f,Phase(i,1.66f));
                float tilt=px[i]*(Phase(7,1.66f)-.5f)*.44f+pz[i]*.32f;
                vertices[i]=edge;
                vertices[Sides+i]=edge*foot+Vector3.up*Mathf.Lerp(.12f,.25f,Phase(i,1.7f));
                vertices[2*Sides+i]=edge*shelf+drift*.65f+Vector3.up*(1.12f+tilt*.43f+(Phase(i,1.31f)-.5f)*.24f);
                vertices[3*Sides+i]=edge*crown+drift+Vector3.up*(2.10f+tilt+(Phase(i,2.11f)-.5f)*.32f);
            }
            vertices[Sides*4+1]=drift+new Vector3(halfExtent*.04f,2.36f+.14f*Phase(3,1.3f),halfExtent*.11f);
            // A quarter turn varies the exposed fractures without changing the occupied square.
            int orientation=variation&3;
            for(int i=0;i<vertices.Length;i++)
            {
                var p=vertices[i];
                vertices[i]=orientation switch
                {
                    1=>new Vector3(-p.z,p.y,p.x),
                    2=>new Vector3(-p.x,p.y,-p.z),
                    3=>new Vector3(p.z,p.y,-p.x),
                    _=>p
                };
            }
            int t=0;
            for(int i=0;i<Sides;i++){int n=(i+1)%Sides;triangles[t++]=i;triangles[t++]=Sides+i;triangles[t++]=n;triangles[t++]=Sides+i;triangles[t++]=Sides+n;triangles[t++]=n;}
            for(int ring=1;ring<3;ring++)for(int i=0;i<Sides;i++){int n=(i+1)%Sides;int a=ring*Sides+i,b=ring*Sides+n,c=(ring+1)*Sides+i,d=(ring+1)*Sides+n;triangles[t++]=a;triangles[t++]=c;triangles[t++]=b;triangles[t++]=c;triangles[t++]=d;triangles[t++]=b;}
            int bottom=Sides*4,apex=Sides*4+1;vertices[bottom]=Vector3.zero;
            for(int i=0;i<Sides;i++){int n=(i+1)%Sides;triangles[t++]=bottom;triangles[t++]=i;triangles[t++]=n;}
            for(int i=0;i<Sides;i++){int n=(i+1)%Sides;triangles[t++]=3*Sides+i;triangles[t++]=apex;triangles[t++]=3*Sides+n;}
            // Expand each face so adjacent faces retain hard, authored edges.
            // The construction mesh remains 50 logical vertices; the output
            // has one independent vertex and one explicit normal per corner.
            var flatVertices=new Vector3[triangles.Length];var flatNormals=new Vector3[triangles.Length];
            for(int i=0;i<triangles.Length;i+=3)
            {
                Vector3 a=vertices[triangles[i]],b=vertices[triangles[i+1]],c=vertices[triangles[i+2]];
                Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
                flatVertices[i]=a;flatVertices[i+1]=b;flatVertices[i+2]=c;
                flatNormals[i]=normal;flatNormals[i+1]=normal;flatNormals[i+2]=normal;
            }
            var flatTriangles=new int[triangles.Length];for(int i=0;i<flatTriangles.Length;i++)flatTriangles[i]=i;
            var mesh=new Mesh{name="Frontier Outcrop "+variation};mesh.vertices=flatVertices;mesh.normals=flatNormals;mesh.triangles=flatTriangles;mesh.RecalculateBounds();
            RockSurfaceArt.ProjectBeds(mesh,variation&15);
            return mesh;
        }
    }
}
