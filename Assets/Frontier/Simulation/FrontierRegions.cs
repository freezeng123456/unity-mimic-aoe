using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    internal static class FrontierRegions
    {
        internal static MapLayout Overland(string id,int seed,MapStartLayout[] starts)
        {
            bool pass=id==MapTopology.CedarPass;
            var rng=new MapGeneration.RandomSequence(seed,pass?0x19d471a3u:0x8caab733u);
            float curve=rng.Range(2f,5.4f),slope=rng.Range(4.6f,6.8f);
            float Height(Vector2 p)
            {
                Vector2 v=p-new Vector2(64,64);
                float arc=curve*Mathf.Sin(v.x*.09f);
                if(!pass)
                {
                    float plain=Mathf.SmoothStep(0,1,(48-Mathf.Abs(v.y))/16);
                    return .55f+.23f*plain*Mathf.Cos(v.y*.15f+arc*.4f)*Mathf.Cos(v.x*.09f);
                }
                float plateau=Mathf.SmoothStep(0,1,(Mathf.Abs(v.x)-10)/10)*
                    Mathf.SmoothStep(0,1,(51-Mathf.Abs(v.x))/10);
                return slope*plateau*(1-Mathf.SmoothStep(0,1,(Mathf.Abs(v.y-arc)-3)/6));
            }
            bool Cliff(Vector2 p)
            {
                var dx=Vector2.right*.5f;var dy=Vector2.up*.5f;
                float x=Height(p+dx)-Height(p-dx),y=Height(p+dy)-Height(p-dy);
                return x*x+y*y>.88f;
            }

            var goods=new List<MapResourceAnchor>();
            void Pair(string kind,Vector2 point)
            {
                goods.Add(new MapResourceAnchor(kind,point));
                goods.Add(new MapResourceAnchor(kind,MapGeneration.Flip(point)));
            }
            Vector2[] route,sites,camps;
            Vector2 middle=new Vector2(64,64);
            if(pass)
            {
                // A switchback through a wooded saddle, with two low flanks.
                var turn=new Vector2(61,43+curve);
                route=new[]{new Vector2(50,10),turn,middle,MapGeneration.Flip(turn),new Vector2(78,118)};
                var stop=turn+Vector2.left*6;
                sites=new[]{stop,middle+Vector2.right*5,MapGeneration.Flip(stop)};
                // Keep the flank mines on the level shelf beyond the escarpment.
                Pair("mine",new Vector2(10,64-curve*.5f));
                for(int i=0;i<18;i++)Pair("tree",new Vector2(22+i%6*2,41+i/6*2+curve));
                var a=new Vector2(37,16);var b=new Vector2(22,82);var c=new Vector2(50,39);
                camps=new[]{a,b,c,MapGeneration.Flip(a),MapGeneration.Flip(b),MapGeneration.Flip(c)};
            }
            else
            {
                var bend=new Vector2(34,61+curve);
                route=new[]{new Vector2(7,78),bend,middle,MapGeneration.Flip(bend),new Vector2(121,50)};
                var camp=bend-Vector2.up*6;
                sites=new[]{camp,middle+Vector2.up*5,MapGeneration.Flip(camp)};
                for(int i=0;i<6;i++)Pair(World.LakotaBison,new Vector2(49+curve+i%3*2.5f,51+i/3*2.8f));
                for(int i=0;i<4;i++)Pair("deer",new Vector2(12+i*2,60+curve));
                Pair("mine",new Vector2(63-curve,23));
                var a=new Vector2(35,14);var b=new Vector2(48,67);var c=new Vector2(59,38);
                camps=new[]{a,b,c,MapGeneration.Flip(a),MapGeneration.Flip(b),MapGeneration.Flip(c)};
            }
            return new MapLayout(id,Array.Empty<RiverChannel>(),Array.Empty<BridgeSpan>(),Array.Empty<Vector2>(),
                Array.Empty<Vector2>(),route,seed:seed,starts:starts,neutral:sites,objectives:camps,
                landHeight:Height,landBlocked:pass?(Func<Vector2,bool>)Cliff:null,sharedResources:goods.ToArray());
        }

        // The island narrows toward both capes. Its two long fishing shelves open into
        // wide turning basins, leaving the centre of the island for a winding trade route.
        internal static RiverChannel Lagoon(MapGeneration.RandomSequence rng)
        {
            float c=rng.Range(1f,3f),d=rng.Range(-1.2f,1.2f);
            var points=new Vector2[145];var widths=new float[points.Length];
            for(int i=0;i<points.Length;i++)
            {
                float y=i-8,a=(y-64)*Mathf.PI/64;
                points[i]=new Vector2(44.5f-3.5f*Mathf.Cos(a)+c*Mathf.Sin(2*a)+d*Mathf.Sin(a),y);
                widths[i]=8.6f+1.8f*Mathf.Cos(3*a);
            }
            return new RiverChannel(points,widths);
        }
    }

    public partial class World
    {
        public const string CedarTrade="Keep two soldiers within 10 of a post for 35 extra coin on each caravan visit.";
        public const string RangeTrade="Hunt deer and bison. Every 5 food stores a pelt at your next trade stop, up to 60 coin.";
        public const string BridgeTrade="Each delivery reveals the central bridge and its approaches for 18 seconds.";
        public const string PearlTrade="Each fishing boat working at sea earns 6 coin per island delivery, up to five boats.";

        public bool CedarEscort(EntityState post)
        {
            int count=0;
            foreach(var unit in Nearby(post.position,10))
                if(unit.Alive&&unit.owner==post.owner&&unit.garrisonedIn==0&&!unit.Worker&&!unit.def.civilian&&
                    unit.def.kind==EntityKind.Unit&&unit.def.damage>0&&(unit.position-post.position).sqrMagnitude<=100&&++count>=2)
                    return true;
            return false;
        }

        public int PearlCatch(int owner)
        {
            int count=0;
            foreach(var ship in Entities)
            {
                if(!ship.Alive||ship.owner!=owner||!ship.def.fishingBoat||ship.orders.Count==0)continue;
                var order=ship.orders.Peek();
                if(order.kind==OrderKind.Gather&&Get(order.target) is EntityState fish&&fish.Alive&&fish.def.id=="fish"&&
                    EdgeDistance(ship,fish)<=1.5f&&++count>=5)break;
            }
            return count*6;
        }

        private void FrontierDelivery(EntityState post,int site)
        {
            var player=Players[post.owner];
            void Dividend(int amount)
            {
                CreditTrade(post,site,ResourceKind.Coin,amount);
                Emit("RegionalDividend",post.owner,post.id,MapId,amount,site);
            }
            switch(MapId)
            {
                case MapTopology.CedarPass:
                    if(CedarEscort(post))Dividend(35);
                    break;
                case MapTopology.BisonRange:
                    int pelts=Mathf.FloorToInt(player.rangePelts);
                    if(pelts>0){Dividend(pelts);player.rangePelts-=pelts;}
                    break;
                case MapTopology.ThreeBridges:
                    player.bridgeWatchUntil=Time+18;
                    Fog.Reveal(post.owner,Layout.Bridges[2].Center,19);
                    break;
                case MapTopology.PearlSound:
                    int pearls=PearlCatch(post.owner);
                    if(pearls>0)Dividend(pearls);
                    break;
            }
        }
    }
}
