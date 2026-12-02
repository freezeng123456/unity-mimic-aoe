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

        static void BuildDockHoist(ArchitecturalGeometry detail,DockStyle style)
        {
            if(style==DockStyle.Dutch)
            {
                detail.Beam(new Vector3(-.48f,2.93f,0),new Vector3(1.54f,2.96f,0),.17f,.17f,DarkWood);
                detail.Beam(new Vector3(-.04f,2.52f,0),new Vector3(.80f,2.94f,0),.11f,.12f,PaleWood);
                detail.Cylinder(new Vector3(1.46f,2.86f,0),.12f,.12f,Iron,10,Quaternion.Euler(90,0,0));
                detail.Beam(new Vector3(1.53f,2.82f,0),new Vector3(1.53f,.89f,0),.03f,.03f,Rope);
                return;
            }
            if(style==DockStyle.Ottoman)
            {
                var peak=new Vector3(.83f,2.52f,.99f);
                detail.Beam(new Vector3(.34f,.26f,.99f),peak,.14f,.16f,DarkWood);
                detail.Beam(new Vector3(1.42f,.26f,.99f),peak,.14f,.16f,DarkWood);
                detail.Beam(new Vector3(.55f,2.43f,.99f),new Vector3(2.80f,2.31f,.99f),.17f,.18f,Wood);
                detail.Beam(new Vector3(2.70f,2.30f,.99f),new Vector3(2.70f,.87f,.99f),.035f,.035f,Rope);
                return;
            }

            float heightAdjust=style==DockStyle.British?-.30f:0;
            // One clear diagonal hoist reaches over the occupied quay; it adds
            // no navigable berth or separate renderers beyond the detail batch.
            const float craneSide=-1.05f;
            var mastTop=new Vector3(.66f,3.27f+heightAdjust,craneSide);
            var boomEnd=new Vector3(3.33f,2.82f+heightAdjust,craneSide);
            detail.Beam(new Vector3(.66f,.23f,craneSide),mastTop,.23f,.24f,DarkWood);
            detail.Beam(new Vector3(.18f,3.12f+heightAdjust,craneSide),boomEnd,.21f,.22f,Wood);
            detail.Beam(new Vector3(.66f,1.48f,craneSide),new Vector3(2.93f,2.84f+heightAdjust,craneSide),.14f,.16f,PaleWood);
            detail.Box(new Vector3(.66f,2.96f+heightAdjust,craneSide),new Vector3(.29f,.13f,.30f),Iron);
            detail.Cylinder(new Vector3(.86f,1.17f,craneSide),.17f,.38f,DarkWood,12,Quaternion.Euler(90,0,0));
            detail.Cylinder(new Vector3(3.29f,2.78f+heightAdjust,craneSide),.14f,.14f,Iron,12,Quaternion.Euler(90,0,0));
            detail.Beam(new Vector3(3.34f,2.72f+heightAdjust,craneSide),new Vector3(3.34f,1.10f,craneSide),.036f,.036f,Rope);
            detail.Cylinder(new Vector3(3.34f,1.04f,craneSide),.087f,.15f,Iron,10);
        }

        static void BuildSharedDockWarehouse(ArchitecturalGeometry foundation,ArchitecturalGeometry walls,
            ArchitecturalGeometry roof,ArchitecturalGeometry detail,Material banner)
        {
            // A hollow storehouse with a recessed, open doorway rather than a
            // painted door over a solid box. It remains one material batch.
            foreach(float side in new[]{-1f,1f})
                walls.Box(new Vector3(-1.68f,1.0f,side*.89f),new Vector3(.13f,1.56f,.76f),Wood);
            walls.Box(new Vector3(-1.68f,1.56f,0),new Vector3(.13f,.44f,1.02f),Wood);
            foreach(float z in new[]{-1.21f,1.21f})walls.Box(new Vector3(-.95f,1.0f,z),new Vector3(1.50f,1.56f,.13f),Wood);
            walls.Box(new Vector3(-.20f,1.0f,-.97f),new Vector3(.12f,1.56f,.56f),Wood);
            walls.Box(new Vector3(-.20f,1.0f,.81f),new Vector3(.12f,1.56f,.91f),Wood);
            walls.Box(new Vector3(-.20f,1.59f,-.18f),new Vector3(.12f,.37f,.96f),Wood);
            foreach(float z in new[]{-.68f,.33f})walls.Box(new Vector3(-.12f,.88f,z),new Vector3(.13f,1.25f,.09f),PaleWood);
            walls.Box(new Vector3(.16f,.88f,-.77f),new Vector3(.065f,1.20f,.72f),DarkWood,Quaternion.Euler(0,-55,0));
            detail.Box(new Vector3(-1.22f,.43f,-.41f),new Vector3(.47f,.35f,.49f),PaleWood);
            Barrel(detail,new Vector3(-.97f,.26f,.67f),.22f,.50f);
            foreach(float z in new[]{-.83f,.92f})
            {walls.Box(new Vector3(-.168f,1.22f,z),new Vector3(.06f,.49f,.43f),DarkWood);walls.Box(new Vector3(-.12f,1.22f,z),new Vector3(.024f,.035f,.44f),PaleWood);walls.Box(new Vector3(-.12f,1.22f,z),new Vector3(.024f,.49f,.035f),PaleWood);}
            foreach(float z in new[]{-1.3f,1.3f})foreach(float x in new[]{-1.73f,-.17f})walls.Box(new Vector3(x,1.0f,z),new Vector3(.13f,1.61f,.13f),PaleWood);
            BuildDockRoof085(roof);
            detail.Box(new Vector3(-.11f,1.55f,.02f),new Vector3(.06f,.21f,1.17f),banner);
            RefineDockArchitecture085(foundation,walls);
        }

        static void FinishDockPierEdges(ArchitecturalGeometry foundation)
        {
            foreach(float side in new[]{-1f,1f})
            {
                // A continuous fascia gives each finger pier a readable edge.
                foundation.Box(new Vector3(3.39f,.075f,side*1.41f),new Vector3(3.12f,.23f,.11f),DarkWood);
                foundation.Box(new Vector3(3.39f,.222f,side*1.41f),new Vector3(3.12f,.055f,.11f),PaleWood);
            }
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
