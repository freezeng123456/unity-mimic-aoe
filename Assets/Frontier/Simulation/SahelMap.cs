using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    internal static class SahelMap
    {
        internal static MapLayout Create(int seed,MapStartLayout[] starts)
        {
            float bend=SeedOffset(seed,0x85ebca6bu)*2f;
            var westWaypoint=new Vector2(43,59+bend);
            var route=new[]{new Vector2(8,64),new Vector2(25,60+bend),westWaypoint,
                new Vector2(64,64),MapGeneration.Flip(westWaypoint),new Vector2(103,68-bend),new Vector2(120,64)};
            var westSocket=westWaypoint+new Vector2(0,-6);
            var sockets=new[]{westSocket,new Vector2(64,70),MapGeneration.Flip(westSocket)};

            // The low seasonal pans have dry floors. Their rims carry food,
            // while the broad intervening plain leaves both flanks open.
            var pan=PanCenter(seed);
            var resources=new List<MapResourceAnchor>();
            void AddPair(string id,Vector2 point)
            {
                resources.Add(new MapResourceAnchor(id,point));
                resources.Add(new MapResourceAnchor(id,MapGeneration.Flip(point)));
            }
            for(int i=0;i<7;i++)
            {
                float angle=(.46f+i*.116f)*Mathf.PI;
                float variation=SeedOffset(seed,(uint)i+0xb5297a4du)*.8f;
                var point=pan+new Vector2(Mathf.Cos(angle)*(9+variation),Mathf.Sin(angle)*(6+variation));
                AddPair("deer",point);
            }
            AddPair("berry",pan+new Vector2(7,-5));
            AddPair("berry",pan+new Vector2(9,-4));
            for(int i=0;i<9;i++)
            {
                float angle=i*2.39996f;
                float radius=1.25f+1.65f*Mathf.Sqrt(i);
                var offset=new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.75f);
                AddPair("tree",new Vector2(36+bend,75)+offset);
            }
            AddPair("mine",new Vector2(59+bend,78));

            var westWood=new Vector2(33+bend,35);
            var westExperience=pan+new Vector2(-2,-7);
            var westCoin=new Vector2(48+bend,70);
            var treasures=new[]{westWood,westExperience,westCoin,MapGeneration.Flip(westWood),
                MapGeneration.Flip(westExperience),MapGeneration.Flip(westCoin)};
            return new MapLayout(MapTopology.Sahel,Array.Empty<RiverChannel>(),Array.Empty<BridgeSpan>(),
                Array.Empty<Vector2>(),Array.Empty<Vector2>(),route,seed:seed,starts:starts,neutral:sockets,
                objectives:treasures,landHeight:point=>LandHeight(pan,point),sharedResources:resources.ToArray());
        }

        internal static float WashStrength(int seed,Vector2 point)=>WashStrength(PanCenter(seed),point);

        static Vector2 PanCenter(int seed)=>new Vector2(54+SeedOffset(seed,0x68e31da4u)*3.5f,40);

        static float WashStrength(Vector2 center,Vector2 point)
        {
            float Basin(Vector2 p)
            {
                var offset=p-center;
                float along=offset.x*.96f+offset.y*.28f;
                float across=offset.y*.96f-offset.x*.28f;
                float core=1-Mathf.SmoothStep(0,1,(along*along)/121+(across*across)/38);
                float lobe=1-Mathf.SmoothStep(0,1,((along-7)*(along-7))/91+((across+1.8f)*(across+1.8f))/20);
                return 1-(1-core)*(1-lobe*.64f);
            }
            return Mathf.Max(Basin(point),Basin(MapGeneration.Flip(point)));
        }

        static float LandHeight(Vector2 pan,Vector2 point)
        {
            var offset=point-new Vector2(64,64);
            float rolling=.19f*Mathf.Cos(offset.x*.13f+offset.y*.06f)*Mathf.Cos(offset.y*.12f);
            return .3f+rolling-1.48f*WashStrength(pan,point);
        }

        static float SeedOffset(int seed,uint salt)
        {
            uint value=unchecked((uint)seed+salt);
            value=unchecked((value^(value>>16))*0x85ebca6bu);
            value=unchecked((value^(value>>13))*0xc2b2ae35u);
            value^=value>>16;
            return (value>>8)*(2f/16777216)-1;
        }
    }
}
