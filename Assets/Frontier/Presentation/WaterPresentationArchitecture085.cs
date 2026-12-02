using UnityEngine;
using Surface=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        static Material DockRoof085=>ArchitecturalMaterials.Get(Surface.Slate,new Color(.39f,.46f,.48f));
        static Material DockInfill085=>ArchitecturalMaterials.Get(Surface.Plaster,new Color(.69f,.65f,.50f));
        static Material DockGlass085=>ArchitecturalMaterials.Get(Surface.Glass,new Color(.14f,.22f,.22f));

        static void BuildDockRoof085(ArchitecturalGeometry roof)
        {
            // Present the gable and loft door to the loading quay.
            const float land=-1.89f,front=-.04f,eave=1.80f,top=2.87f,halfWidth=1.47f;
            var covering=DockRoof085;
            var peakLand=new Vector3(land,top,0);
            var peakFront=new Vector3(front,top,0);
            roof.Quad(new Vector3(land,eave,-halfWidth),peakLand,peakFront,new Vector3(front,eave,-halfWidth),covering);
            roof.Quad(peakLand,new Vector3(land,eave,halfWidth),new Vector3(front,eave,halfWidth),peakFront,covering);
            roof.Triangle(new Vector3(front,eave,-halfWidth),peakFront,new Vector3(front,eave,halfWidth),DockInfill085);
            roof.Triangle(new Vector3(land,eave,halfWidth),peakLand,new Vector3(land,eave,-halfWidth),DockInfill085);
            roof.Beam(peakLand,peakFront,.12f,.13f,DarkWood);
            foreach(float side in new[]{-1f,1f})
            {
                float z=side*(halfWidth-.025f);
                roof.Beam(new Vector3(land,eave-.03f,z),new Vector3(front,eave-.03f,z),.12f,.13f,DarkWood);
                roof.Beam(new Vector3(land,eave,z),peakLand,.105f,.13f,DarkWood);
                roof.Beam(new Vector3(front,eave,z),peakFront,.105f,.13f,DarkWood);
            }
            roof.Box(new Vector3(front+.03f,2.13f,0),new Vector3(.085f,.59f,.63f),DarkWood);
            foreach(float side in new[]{-1f,1f})
                roof.Box(new Vector3(front+.081f,2.14f,.138f*side),new Vector3(.045f,.50f,.269f),Wood);
            roof.Box(new Vector3(front+.10f,1.87f,0),new Vector3(.15f,.085f,.74f),PaleWood);

            // A short catslide canopy marks the recessed cargo door below.
            const float canopyHalfWidth=.73f;
            var nearLeft=new Vector3(-.09f,1.84f,-canopyHalfWidth);
            var nearRight=new Vector3(-.09f,1.84f,canopyHalfWidth);
            var farLeft=new Vector3(.46f,1.60f,-canopyHalfWidth);
            var farRight=new Vector3(.46f,1.60f,canopyHalfWidth);
            roof.Quad(nearLeft,nearRight,farRight,farLeft,covering);
            roof.Beam(farLeft,farRight,.09f,.08f,DarkWood);
            roof.Beam(nearLeft,farLeft,.085f,.085f,DarkWood);
            roof.Beam(nearRight,farRight,.085f,.085f,DarkWood);
        }

        static void RefineDockArchitecture085(ArchitecturalGeometry foundation,ArchitecturalGeometry walls)
        {
            // Broad plaster bays and dark timber break up the former single
            // brown storehouse. The +X opening and its swinging leaf stay clear.
            foreach(float side in new[]{-1f,1f})
            {
                float z=side*1.295f;
                walls.Box(new Vector3(-.95f,.995f,z),new Vector3(1.30f,1.34f,.035f),DockInfill085);
                foreach(float x in new[]{-1.59f,-.31f})
                    walls.Box(new Vector3(x,1.0f,z+side*.035f),new Vector3(.085f,1.50f,.075f),DarkWood);
                foreach(float y in new[]{.36f,1.69f})
                    walls.Box(new Vector3(-.95f,y,z+side*.035f),new Vector3(1.40f,.095f,.075f),DarkWood);
                float face=z+side*.056f;
                walls.Box(new Vector3(-.95f,1.12f,face),new Vector3(.74f,.64f,.06f),DarkWood);
                walls.Box(new Vector3(-.95f,1.12f,face+side*.038f),new Vector3(.62f,.52f,.025f),DockGlass085);
                foreach(float x in new[]{-1.30f,-.60f})
                    walls.Box(new Vector3(x,1.12f,face+side*.065f),new Vector3(.065f,.66f,.07f),PaleWood);
                foreach(float y in new[]{.815f,1.425f})
                    walls.Box(new Vector3(-.95f,y,face+side*.065f),new Vector3(.77f,.065f,.07f),PaleWood);
                walls.Box(new Vector3(-.95f,1.12f,face+side*.075f),new Vector3(.055f,.54f,.045f),PaleWood);
                walls.Box(new Vector3(-.95f,1.12f,face+side*.075f),new Vector3(.64f,.045f,.045f),PaleWood);
                // A continuous fascia gives each finger pier a readable edge.
                foundation.Box(new Vector3(3.39f,.075f,side*1.41f),new Vector3(3.12f,.23f,.11f),DarkWood);
                foundation.Box(new Vector3(3.39f,.222f,side*1.41f),new Vector3(3.12f,.055f,.11f),PaleWood);
            }
            // The village path meets an open landward door and a low step.
            foreach(float side in new[]{-1f,1f})
                walls.Box(new Vector3(-1.765f,.995f,side*.81f),new Vector3(.035f,1.34f,.65f),DockInfill085);
            foreach(float z in new[]{-1.11f,-.51f,.51f,1.11f})
                walls.Box(new Vector3(-1.795f,1.0f,z),new Vector3(.075f,1.50f,.085f),DarkWood);
            walls.Box(new Vector3(-1.795f,1.69f,0),new Vector3(.075f,.095f,2.35f),DarkWood);
            walls.Box(new Vector3(-1.815f,1.40f,0),new Vector3(.11f,.12f,1.18f),PaleWood);
            foundation.Box(new Vector3(-1.895f,.106f,0),new Vector3(.21f,.16f,1.10f),PaleWood);
            walls.Box(new Vector3(-.12f,1.78f,0),new Vector3(.16f,.15f,2.62f),DarkWood);
        }
    }
}
