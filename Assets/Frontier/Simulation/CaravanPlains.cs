using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    internal static class CaravanPlains
    {
        internal static MapLayout Create(string id,int seed,MapStartLayout[] starts,float bend)
        {
            bool salt=id==MapTopology.SaltBasin;
            var hub=new Vector2(64,64);
            var stop=new Vector2(42,(salt?60:39)+bend);
            var far=salt?MapGeneration.Flip(stop):new Vector2(86,39-bend);
            var route=new[]{new Vector2(7,salt?68:48),stop,hub,far,new Vector2(121,salt?60:48)};
            var outpost=stop+new Vector2(0,-5);
            var sites=new[]{outpost,hub+new Vector2(0,6),MapGeneration.Flip(outpost)};
            var shared=new List<MapResourceAnchor>();
            void Pair(string kind,Vector2 point)
            {
                shared.Add(new MapResourceAnchor(kind,point));
                shared.Add(new MapResourceAnchor(kind,MapGeneration.Flip(point)));
            }
            if(salt)
            {
                // Keep each home mine. The second vein sits out in the open on the salt rim.
                foreach(var start in starts)
                {
                    float x=start.Town.x<64?-1:1,y=start.Town.y<64?-1:1;
                    start.Resources[28]=new MapResourceAnchor("mine",hub+new Vector2(x*(10+bend),y*15));
                }
                for(int i=0;i<5;i++)Pair("deer",new Vector2(18+i*2,68+i%2*2));
            }
            else
            {
                Pair("mine",new Vector2(65+bend,28));
                for(int i=0;i<12;i++)Pair("tree",new Vector2(54+i%4*2,31+i/4*2+bend));
            }
            var a=new Vector2(26,59+bend);
            var b=new Vector2(61, salt?34:17);
            var c=new Vector2(salt?47:75,salt?76:51);
            var camps=new[]{a,MapGeneration.Flip(a),b,MapGeneration.Flip(b),c,MapGeneration.Flip(c)};
            float Relief(Vector2 pos)
            {
                var v=pos-hub;
                return .45f+.25f*Mathf.Cos(v.x*.19f)*Mathf.Cos(v.y*.17f)-(salt?SaltFlat(pos)*1.15f:0);
            }
            return new MapLayout(id,Array.Empty<RiverChannel>(),Array.Empty<BridgeSpan>(),Array.Empty<Vector2>(),
                Array.Empty<Vector2>(),route,seed:seed,starts:starts,neutral:sites,objectives:camps,
                landHeight:Relief,sharedResources:shared.ToArray());
        }

        internal static float SaltFlat(Vector2 pos)
        {
            var v=pos-new Vector2(64,64);
            return 1-Mathf.SmoothStep(0,1,(v.x*v.x+.64f*v.y*v.y)/800);
        }
    }

    public partial class World
    {
        public const string SaltTrade="The central post earns 30 extra coin per visit. The second mines lie on the salt rim.";
        public const string TwinTrade="Hold both outer posts with your team for +50% deliveries at both. The shared hub pays once.";
        public const string CoralTrade="Land on the middle island to trade. Each working dock adds 15 food per visit, up to two docks.";
        public static string RegionalTradeRule(string map)=>map switch
        {
            MapTopology.SaltBasin=>SaltTrade,MapTopology.TwinTrails=>TwinTrade,MapTopology.CoralIsles=>CoralTrade,
            MapTopology.CedarPass=>CedarTrade,MapTopology.BisonRange=>RangeTrade,
            MapTopology.ThreeBridges=>BridgeTrade,MapTopology.PearlSound=>PearlTrade,_=>""
        };

        public bool LinkedTrail(int owner,int site)
        {
            if(MapId!=MapTopology.TwinTrails||TradeSockets.Count!=3)return false;
            int other=site==TradeSockets[0].entity?2:site==TradeSockets[2].entity?0:-1;
            if(other<0)return false;
            var partner=TradingPostAt(TradeSockets[other].entity);
            return partner!=null&&partner.Complete&&IsPlayerActive(partner.owner)&&Players[partner.owner].team==Players[owner].team;
        }

        public int IslandFood(int owner)
        {
            int docks=0;
            foreach(var e in Entities)
                if(e.owner==owner&&e.Alive&&e.Complete&&e.def.id=="dock"&&++docks==2)break;
            return docks*15;
        }

        private float RegionalDelivery(EntityState post,int site)
        {
            FrontierDelivery(post,site);
            if(MapId==MapTopology.SaltBasin&&site==TradeSockets[1].entity)
                CreditTrade(post,site,ResourceKind.Coin,30);
            if(MapId==MapTopology.CoralIsles)
            {
                int food=IslandFood(post.owner);
                if(food>0)CreditTrade(post,site,ResourceKind.Food,food);
            }
            return LinkedTrail(post.owner,site)?1.5f:1;
        }
    }
}
