using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static class AiMarket073
    {
        // A recovery sale can fund a replacement source in stages. With safe
        // income, trade only when the quoted sales close the age-up coin gap.
        public static bool TryRelieve(World world,int player,List<EntityState> own,AiResourceContinuity072.Plan plan,Cost obligations,
            Cost readyAge=default)
        {
            if(plan==null||world.Players[player].age<2)return false;
            var p=world.Players[player];
            bool recovery=plan.NeedsCoin||plan.CoinChannelNeeded;
            bool bridgeAge=!recovery&&p.age>=3&&readyAge.coin>p.resources.coin+.001f&&
                p.resources.food>=readyAge.food+200&&p.resources.wood>=readyAge.wood;
            if(!recovery&&!bridgeAge)return false;
            var market=own.Find(e=>e.Alive&&e.Complete&&e.owner==player&&e.def.id=="market");
            if(market==null)return false;
            var reserve=plan.ProtectedReserve(obligations);
            // Keep food for another defensive training cycle, even if no age is pending.
            reserve.food=Mathf.Max(reserve.food,(bridgeAge?readyAge.food:0)+400);
            // Keep a house and a replacement food source payable when selling
            // wood. Core recovery and age obligations may require a larger sum.
            reserve.wood=Mathf.Max(reserve.wood,
                (bridgeAge?readyAge.wood:0)+world.EntityCost(player,world.HousingDefinition(player)).wood+
                world.EntityCost(player,world.FoodFieldDefinition(player)).wood);
            float goal=Mathf.Max(bridgeAge?readyAge.coin:plan.CoinDemand,reserve.coin);
            // A funded age can still leave an unpaid trade dependency short.
            // CoinChannelNeeded keeps that source gap eligible until both fit.
            if(p.resources.coin+.001f>=goal)return false;
            if(bridgeAge)return TryBridgeAge(world,player,market,reserve,goal);
            int chosen=0;int maximum=world.Rules.market?.maxLots??0;
            ResourceKind selected=ResourceKind.None;
            float largestSurplus=0;
            foreach(var resource in new[]{ResourceKind.Food,ResourceKind.Wood})
            {
                float surplus=resource==ResourceKind.Food?p.resources.food-reserve.food:p.resources.wood-reserve.wood;
                if(surplus<=largestSurplus)continue;
                int payable=0;
                for(int lots=1;lots<=maximum;lots++)
                {
                    var quote=world.QuoteMarket(player,market,resource,false,lots);
                    if(!quote.Allowed||!AiResourceContinuity072.CanSpend(world,player,quote.Paid,reserve))break;
                    payable=lots;
                    if(p.resources.coin+quote.Received.coin+.001f>=goal)break;
                }
                if(payable==0)continue;
                selected=resource;chosen=payable;largestSurplus=surplus;
            }
            if(chosen==0)return false;
            return Sell(world,player,market,selected,chosen);
        }

        internal static bool FundResearch(World world,int player,List<EntityState> own,Cost price,Cost reserve)
        {
            var market=own.Find(e=>e.def.id=="market"&&e.Alive&&e.Complete&&e.owner==player);
            if(market==null||world.SharedTeamResources)return false;
            var keep=price+reserve;
            var stock=world.Players[player].resources;
            if(stock.wood<keep.wood||stock.food<keep.food||stock.coin>=price.coin)return false;
            // A sale must still leave food for the workforce and timber for housing.
            keep.food=Mathf.Max(keep.food,price.food+120);
            var owner=world.Players[player];
            if(owner.populationCap<world.Rules.populationLimit&&owner.populationCap-owner.usedPopulation-owner.reservedPopulation<5)
                keep.wood=Mathf.Max(keep.wood,price.wood+world.EntityCost(player,world.HousingDefinition(player)).wood);
            return TryBridgeAge(world,player,market,keep,keep.coin,true);
        }

        private static bool TryBridgeAge(World world,int player,EntityState market,Cost reserve,float goal,bool research=false)
        {
            int max=world.Rules.market?.maxLots??0;
            var food=new MarketQuote[max+1];var wood=new MarketQuote[max+1];
            food[0]=wood[0]=new MarketQuote();
            for(int i=1;i<=max;i++)
            {
                food[i]=world.QuoteMarket(player,market,ResourceKind.Food,false,i);
                wood[i]=world.QuoteMarket(player,market,ResourceKind.Wood,false,i);
            }
            var p=world.Players[player];
            // Food and wood have independent prices. Check the combined debit
            // before choosing the fewest lots that fund an actual commitment.
            for(int lots=1;lots<=max*2;lots++)
            {
                for(int f=Math.Max(0,lots-max);f<=Math.Min(lots,max);f++)
                {
                    int w=lots-f;
                    if(f>0&&!food[f].Allowed||w>0&&!wood[w].Allowed||
                        p.resources.coin+food[f].Coin+wood[w].Coin+.001f<goal)continue;
                    Cost sold=food[f].Paid+wood[w].Paid;
                    if(!AiResourceContinuity072.CanSpend(world,player,sold,reserve)||!world.TeamAgeBudgetAllows(player,sold))continue;
                    if(f>0&&!Sell(world,player,market,ResourceKind.Food,f))return false;
                    if(w>0&&!Sell(world,player,market,ResourceKind.Wood,w))return f>0;
                    world.Emit("AIStrategy",player,market.id,research?"Funded development from a market surplus":"Funded age coin with a market surplus");
                    return true;
                }
            }
            return false;
        }
        private static bool Sell(World world,int player,EntityState market,ResourceKind resource,int lots)
            =>world.Issue(new GameCommand{player=player,kind=CommandKind.Market,actors=new[]{market.id},
                item=resource==ResourceKind.Food?"food":"wood",index=0,count=lots}).accepted;
    }
}
