using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frontier
{
    public sealed partial class WorldView
    {
        // Only the already-visible actors in the animation frustum contribute.
        // A single dynamic draw carries the contact patches and kicked-up dust.
        readonly List<Vector3> footprintPoints = new(512);
        readonly List<Vector2> footprintUv = new(512);
        readonly List<Color32> footprintInk = new(512);
        readonly List<int> footprintIndices = new(768);
        Mesh footfalls;
        MeshRenderer footprintRenderer;
        Material footprintMaterial;
        int footprintCount;

        void BeginFootfalls()
        {
            footprintPoints.Clear();
            footprintInk.Clear();
        }

        void Footfall(Vector3 p, Vector3 across, Vector3 along, Color32 ink)
        {
            footprintPoints.Add(p-across-along);footprintPoints.Add(p-across+along);
            footprintPoints.Add(p+across+along);footprintPoints.Add(p+across-along);
            for(int i=0;i<4;i++)footprintInk.Add(ink);
        }

        void AddFootfalls(EntityState entity, EntityVisual model, World world)
        {
            if(entity.def.waterborne || entity.garrisonedIn!=0 || !entity.Alive)return;
            var point = model.root.position + Vector3.up*.055f;
            bool mounted=(entity.def.tags&Tags.Cavalry)!=0;
            bool heavy=mounted || (entity.def.tags&Tags.Artillery)!=0;
            var direction=model.facing*Vector3.forward;
            var side=model.facing*Vector3.right;
            float width=heavy?.64f:.42f;
            Footfall(point,side*width,direction*(heavy?1.28f:.42f),new Color32(6,9,6,heavy?(byte)116:(byte)94));
            if(!entity.Military || (entity.status!="Moving" && entity.status!="Scouting") ||
                (entity.position-entity.previousPosition).sqrMagnitude<.0001f ||
                world.IsBridgeApproach(entity.position))return;

            // Simulated time drives a trailing pair of small, fading eddies.
            // No long-lived trail survives a unit disappearing into the fog.
            for(int i=0;i<(mounted?2:1);i++)
            {
                float phase=Mathf.Repeat(world.Time*(mounted?1.81f:2.47f)+entity.id*.373f+i*.5f,1);
                float fade=4*phase*(1-phase)*(1-phase);
                var dust=point-direction*((heavy?.72f:.20f)+phase*(mounted?1.93f:.86f))
                    +side*(Mathf.Sin(entity.id*7.3f+i*3.14f)*(.13f+phase*.24f));
                dust.y+=.036f+.24f*phase;
                float plume=(.35f+phase*.48f)*(heavy?1:.66f);
                Footfall(dust,side*plume,direction*plume*1.3f,new Color32(176,140,92,(byte)(fade*(heavy?113:64))));
            }
        }

        void DrawFootfalls()
        {
            int count=footprintPoints.Count;
            if(count==0)
            {
                if(footprintRenderer!=null)footprintRenderer.enabled=false;
                return;
            }
            if(footfalls==null)
            {
                var shader=Resources.Load<Shader>("Footfall");
                if(shader==null)return;
                var child=new GameObject("Ground contacts and drifting dust");
                child.transform.SetParent(effectsRoot,false);
                footfalls=new Mesh{name="Visible footfalls"};
                footfalls.MarkDynamic();
                child.AddComponent<MeshFilter>().sharedMesh=footfalls;
                child.AddComponent<ProceduralMeshLifetime>().OwnedMesh=footfalls;
                footprintRenderer=child.AddComponent<MeshRenderer>();
                footprintRenderer.shadowCastingMode=ShadowCastingMode.Off;
                footprintRenderer.receiveShadows=false;
                footprintRenderer.sharedMaterial=footprintMaterial=new Material(shader);
            }
            footprintRenderer.enabled=true;
            if(footprintCount!=count)
            {
                footfalls.Clear();
                while(footprintUv.Count<count)
                {
                    int j=footprintUv.Count;
                    footprintUv.Add(new Vector2(-1,-1));footprintUv.Add(new Vector2(-1,1));
                    footprintUv.Add(new Vector2(1,1));footprintUv.Add(new Vector2(1,-1));
                    footprintIndices.Add(j);footprintIndices.Add(j+1);footprintIndices.Add(j+2);
                    footprintIndices.Add(j);footprintIndices.Add(j+2);footprintIndices.Add(j+3);
                }
            }
            footfalls.SetVertices(footprintPoints);
            footfalls.SetColors(footprintInk);
            if(footprintCount!=count)
            {
                footfalls.SetUVs(0,footprintUv,0,count);
                footfalls.SetTriangles(footprintIndices,0,count/4*6,0,false);
                footprintCount=count;
            }
            footfalls.bounds=new Bounds(new Vector3(64,0,64),new Vector3(144,32,144));
        }
    }
}
