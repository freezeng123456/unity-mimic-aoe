using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        // A bell travels along a chain of manors. A gap in the chain can cut off
        // the outer houses. Reserve every exit before debiting a single ration.
        List<EntityState> WatchChain(PlayerState p,EntityState first)
        {
            var sites=new List<EntityState>{first};
            int limit=Tier(p,3,4,5);
            for(int i=0;i<sites.Count&&sites.Count<limit;i++)
                foreach(var house in TraditionNeighbors(sites[i],ManorReach,e=>e.def.id=="house"))
                {
                    if(sites.Contains(house)||!DryResourceConnection(sites[i].position,house.position))continue;
                    sites.Add(house);
                    if(sites.Count>=limit)break;
                }
            return sites;
        }

        internal int WatchSize(EntityState site)=>WatchChain(Players[site.owner],site).Count;

        string WatchCost(PlayerState p,EntityState site,out List<Vector2> exits,out Cost price)
        {
            var sites=WatchChain(p,site);
            price=new Cost(40*sites.Count,0,0);
            exits=new List<Vector2>(sites.Count);
            if(sites.Count<2)return "Link two manors within 18";
            var militia=Rules.Entity(Militiaman);
            if(p.usedPopulation+p.reservedPopulation+PopulationCost(p.id,militia)*sites.Count>
                Mathf.Min(p.populationCap,Rules.populationLimit))return NeedMoreHousing;
            var limit=UnitLimitReason(p.id,militia,sites.Count);
            if(limit!="")return limit;
            var money=PaymentReason(p.id,price);
            if(money!="")return money;
            foreach(var house in sites)
            {
                if(!FindSpawnPositions(house,1,militia.radius,out var points,exits,militia.radius,true))
                    return "Clear a path beside each manor";
                exits.Add(points[0]);
            }
            return "";
        }

        void RingWatchBells(PlayerState p,EntityState site)
        {
            WatchCost(p,site,out var exits,out var price);
            Pay(p.id,price,site.id,"Parish bells");
            foreach(var point in exits)
            {
                var guard=Spawn(Militiaman,p.id,point);
                guard.hold=true;
            }
            Emit("WatchMuster",p.id,site.id,"Parish bells",exits.Count);
        }

        void IssueBankAdvance(PlayerState p,EntityState bank)
        {
            int amount=Tier(p,250,400,550);
            p.tradition.debt=amount*1.2f;
            Credit(p.id,ResourceKind.Coin,amount,bank.id,bank.id,"BankAdvance");
            FlushGather(bank.id);
        }

        void SettleBankIncome(EntityState bank,float amount)
        {
            var p=Players[bank.owner];
            if(p.tradition.debt>0)
            {
                float repayment=Mathf.Min(amount,p.tradition.debt);
                p.tradition.debt-=repayment;amount-=repayment;
                if(p.tradition.debt<=0)Emit("BankDebtCleared",p.id,bank.id,"Loan repaid");
            }
            if(amount>0)Credit(p.id,ResourceKind.Coin,amount,bank.id,bank.id,"BankIncome");
        }

        // Only work actually performed in the hinterland of the selected post
        // creates stock. Neither idle workers nor collecting our own crates count.
        void RecordForestHarvest(EntityState worker,EntityState resource,float harvested)
        {
            if(worker.def.id!="coureur"||resource.def.id is not ("deer" or "tree" or "berry"))return;
            var p=Players[worker.owner];var post=TraditionSite(p.id);
            if(p.civilization!="france"||post==null||(post.position-resource.position).sqrMagnitude>ForestReach*ForestReach)return;
            p.tradition.pelts=Mathf.Min(Tier(p,120,180,240),p.tradition.pelts+harvested*.45f);
        }

        void SellPelts(PlayerState p,EntityState post)
        {
            if(p.tradition.pelts<=0||p.tradition.site!=post.id)return;
            var amount=p.tradition.pelts;p.tradition.pelts=0;
            var income=new Cost(0,0,amount);var before=p.resources;
            p.resources+=income;p.tradeIncome+=income;
            RecordTransaction("FurAuction",p,post.id,0,"Forest exchange",income,before).amount=amount;
        }

        void LoadPostBags(EntityState cart,EntityState station)
        {
            var p=Players[cart.owner];
            if(p.civilization!="wayfarer"||p.tradition.site!=station.id)return;
            if(!Entities.Exists(e=>e.Alive&&e.owner==cart.owner&&e.garrisonedIn==0&&
                e.def.id is "escort" or "outrider"&&(e.position-station.position).sqrMagnitude<=MailReach*MailReach))return;
            cart.returnPost=Mathf.Round(cart.routeDistance*Tier(p,80,110,140)/100f);
            Emit("MailLoaded",p.id,cart.id,"Return mail",cart.returnPost,station.id);
        }

        void DeliverPostBags(EntityState cart,EntityState town)
        {
            if(cart.returnPost<=0||cart.routeLeg!=3)return;
            float reward=cart.returnPost;cart.returnPost=0;
            AwardXp(cart.owner,reward,cart.id,"Return mail");
            Emit("MailDelivered",cart.owner,cart.id,"Return mail",reward,town.id);
        }

        // Shipments still have to pass the standard arrival checks (berth,
        // housing, blocked exits). A failed delivery never grants the card early.
        string DispatchReason(PlayerState p)
        {
            if(p.shipments.Count==0)return "Send a shipment first";
            var head=p.shipments[0];
            if(head.elapsed>=Rules.Card(head.card).travel)return "Shipment already at destination";
            return PaymentReason(p.id,new Cost(0,0,45));
        }

        float DispatchSeconds(PlayerState p,EntityState church)=>
            Tier(p,8,12,16)+Mathf.Min(3,TraditionNeighbors(church,DispatchReach,e=>e.def.id=="missionary").Count)*6;

        void DispatchFleet(PlayerState p,EntityState church)
        {
            var head=p.shipments[0];float before=head.elapsed;
            Pay(p.id,new Cost(0,0,45),church.id,"Royal dispatch");
            head.elapsed=Mathf.Min(Rules.Card(head.card).travel,head.elapsed+DispatchSeconds(p,church));
            Emit("RoyalDispatch",p.id,church.id,"Royal dispatch",head.elapsed-before);
        }

        void CollectSpoils(EntityState rider,EntityState victim)
        {
            if(rider==null||!rider.Alive||rider.owner<0||victim.owner<0||
                rider.def.id is not (Uhlan or "war_wagon")||!AreEnemies(rider.owner,victim.owner)||
                victim.def.kind!=EntityKind.Unit||(!victim.Military&&!victim.Worker))return;
            var p=Players[rider.owner];
            if(p.civilization!=German||p.tradition.site==0)return;
            float before=rider.spoils;
            rider.spoils=Mathf.Min(Tier(p,90,135,180),before+45);
            if(rider.spoils>before)Emit("RiderSpoils",p.id,rider.id,"Saddlebags",rider.spoils);
        }

        void ReturnSpoils(PlayerState p,EntityState stable)
        {
            foreach(var rider in Entities)
            {
                if(!rider.Alive||rider.owner!=p.id||rider.spoils<=0||rider.garrisonedIn!=0||
                    (rider.position-stable.position).sqrMagnitude>RiderReach*RiderReach)continue;
                Credit(p.id,ResourceKind.Coin,rider.spoils,stable.id,rider.id,"RaidProceeds");
                FlushGather(stable.id);rider.spoils=0;
            }
        }

        // A tenth of delivered contract goods buys cover at three times its face
        // value. No payout on demolition, unfinished sites, gifts or free walls.
        Cost UnderwriteDelivery(PlayerState p,EntityState loggia,Cost cargo)
        {
            if(p.tradition.site!=loggia.id)return cargo;
            float total=cargo.food+cargo.wood+cargo.coin;
            if(total<=0)return cargo;
            float room=Tier(p,240,360,480)-p.tradition.insurance;
            int premium=Mathf.Min(Mathf.CeilToInt(total*.1f),Mathf.FloorToInt(room/3));
            if(premium<=0)return cargo;
            if(cargo.coin>=premium)cargo.coin-=premium;else cargo.wood-=premium;
            return cargo;
        }

        void SettleInsurance(PlayerState p,EntityState lost)
        {
            if(lost.def.kind!=EntityKind.Building||!lost.Complete||IsPalisade(lost.def.id)||p.tradition.insurance<=0)return;
            var price=lost.paidConstruction;
            float cover=Mathf.Min(p.tradition.insurance,(price.food+price.wood+price.coin)*.6f);
            if(cover<=0)return;
            p.tradition.insurance-=cover;
            Credit(p.id,ResourceKind.Coin,cover,lost.id,lost.id,"InsurancePaid");FlushGather(lost.id);
        }

        void InspectCargo(PlayerState p,EntityState customs,EntityState receiver)
        {
            p.tradition.inspection=receiver.position;
            p.tradition.inspectionUntil=Time+Tier(p,10,15,20);
            Fog.Reveal(p.id,receiver.position,12);
            var sight=Emit("CustomsInspection",p.id,customs.id,"Cargo inspection",p.tradition.inspectionUntil-Time,
                position:receiver.position);
            sight.visibilityMask=0;
            for(int viewer=0;viewer<Players.Length;viewer++)if(AreAllies(viewer,p.id))sight.visibilityMask|=1<<viewer;
        }
    }
}
