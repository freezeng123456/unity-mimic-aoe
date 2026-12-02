using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frontier
{
    public sealed partial class WorldView
    {
        int renderedIncaRoadRevision=-1;
        int renderedIncaRoadObserver=-1;
        Transform incaRoadView;

        void ResetIncaRoadView()
        {
            if(incaRoadView!=null)Destroy(incaRoadView.gameObject);
            incaRoadView=null;
            renderedIncaRoadRevision=renderedIncaRoadObserver=-1;
        }

        void UpdateIncaRoadView(World world,int observer)
        {
            int revision=world.IncaRoadRevision;
            if(revision==renderedIncaRoadRevision&&observer==renderedIncaRoadObserver)return;
            ResetIncaRoadView();
            renderedIncaRoadRevision=revision;
            renderedIncaRoadObserver=observer;

            var vertices=new List<Vector3>();
            var colors=new List<Color>();
            var indices=new List<int>();
            var run=new List<Vector2>();
            foreach(var road in world.IncaRoads)
            {
                if(!world.AreAllies(road.Owner,observer)||!world.IsPlayerActive(road.Owner))continue;
                run.Clear();
                int pieces=Mathf.CeilToInt(Vector2.Distance(road.Start,road.End)*2);
                for(int i=0;i<=pieces;i++)run.Add(Vector2.Lerp(road.Start,road.End,i/(float)pieces));
                AppendRoadRun087(world,run,vertices,colors,indices);
            }
            if(indices.Count==0)return;
            incaRoadView=ProceduralArt.MeshPart(terrain,"Inca waystation roads",vertices.ToArray(),indices.ToArray(),
                new Color(.54f,.46f,.34f)).transform;
            var mesh=incaRoadView.GetComponent<MeshFilter>().sharedMesh;
            mesh.uv=vertices.ConvertAll(v=>new Vector2(v.x,v.z)).ToArray();
            mesh.colors=colors.ToArray();
            mesh.RecalculateTangents();
            var renderer=incaRoadView.GetComponent<Renderer>();
            renderer.sharedMaterial=LandscapePresentation.IncaPavingMaterial();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
