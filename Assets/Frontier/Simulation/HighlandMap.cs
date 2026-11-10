using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    internal static class HighlandMap
    {
        internal static MapLayout Create(int seed,MapStartLayout[] starts)
        {
            var random=new MapGeneration.RandomSequence(seed,0x781d5bafu);
            float bend=random.Range(2.4f,5.6f),spur=random.Range(-1.4f,1.4f),summit=random.Range(7.6f,8.4f);

            float RidgeAxis(float y)
            {
                float angle=(y-64)*Mathf.PI/64;
                return 64+bend*Mathf.Sin(angle)+spur*Mathf.Sin(angle*2);
            }

            float Height(Vector2 point)
            {
                float distanceFromPass=Mathf.Abs(point.y-64);
                // Long north/south ramps lead onto each plateau. The middle
                // gap and the low ground beyond either ramp cross the ridge.
                float profile=Rise(9,25,distanceFromPass)*(1-Rise(33,49,distanceFromPass));
                if(profile<=0)return 0;
                float distanceFromAxis=Mathf.Abs(point.x-RidgeAxis(point.y));
                float rim=8.6f+1.3f*Mathf.Cos(distanceFromPass*.14f)+.7f*Mathf.Cos(distanceFromPass*.31f);
                float tableland=1-Rise(rim,rim+3.7f,distanceFromAxis);
                float shoulder=1-Rise(rim+2.6f,rim+11,distanceFromAxis);
                return profile*((summit-1.4f)*tableland+1.4f*shoulder);
            }

            bool Escarpment(Vector2 point)
            {
                // Use the same height field that the terrain mesh displays.
                // A cell on a steep side is blocked while the ramps stay open.
                var x=new Vector2(.5f,0);var y=new Vector2(0,.5f);
                float across=Height(point+x)-Height(point-x),along=Height(point+y)-Height(point-y);
                return across*across+along*along>.9f*.9f;
            }

            var route=new[]{new Vector2(12,57),new Vector2(42,58),new Vector2(64,58),new Vector2(86,58),new Vector2(116,57)};
            var sockets=new[]{new Vector2(42,64),new Vector2(64,64),new Vector2(86,64)};
            var camps=new[]{new Vector2(36,32),new Vector2(40,84),new Vector2(52,68),
                new Vector2(92,96),new Vector2(88,44),new Vector2(76,60)};

            // The ore sits on a wide level pad so a monastery can claim it.
            var mine=new Vector2(RidgeAxis(35),35);
            var shared=new List<MapResourceAnchor>();
            void Pair(string id,Vector2 point)
            {
                shared.Add(new MapResourceAnchor(id,point));
                shared.Add(new MapResourceAnchor(id,MapGeneration.Flip(point)));
            }
            Pair("mine",mine);
            Pair("deer",new Vector2(29,47));Pair("deer",new Vector2(32,47));Pair("deer",new Vector2(30,50));
            Pair("tree",new Vector2(37,74));Pair("tree",new Vector2(39.5f,75));Pair("tree",new Vector2(38,77.5f));

            return new MapLayout(MapTopology.Highlands,Array.Empty<RiverChannel>(),Array.Empty<BridgeSpan>(),
                Array.Empty<Vector2>(),Array.Empty<Vector2>(),route,seed:seed,starts:starts,neutral:sockets,objectives:camps,
                landHeight:Height,landBlocked:Escarpment,sharedResources:shared.ToArray());
        }

        private static float Rise(float start,float end,float value)=>Mathf.SmoothStep(0,1,(value-start)/(end-start));
    }
}
