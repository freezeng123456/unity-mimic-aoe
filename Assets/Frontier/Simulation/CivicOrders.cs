using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public static bool IsCivicOrder(string id)=>id!=null&&
            (id.StartsWith("supply_order_",StringComparison.Ordinal)||id.StartsWith("company_order_",StringComparison.Ordinal));

        internal static bool RemoveCivicOrders(RuleCatalog rules)
        {
            int count=rules.techs.Length;
            rules.techs=Array.FindAll(rules.techs,t=>!IsCivicOrder(t.id));
            return rules.techs.Length!=count;
        }

        public TechDef CivicOrderFor(int player)
        {
            var p=Players[player];var path=DevelopmentFor(p.civilization);
            if(path==null||p.age<3)return null;
            if(p.technologies.Contains(path.economy))return Rules.Tech("supply_order_"+p.civilization);
            if(p.technologies.Contains(path.military))return Rules.Tech("company_order_"+p.civilization);
            return null;
        }

        // The paid headcount fixes the tier, even if the owner enters V while waiting.
        static int CompanyPopulation(RuleCatalog rules,Development path,int count,ICollection<string> technologies)=>
            PopulationCost(rules.Entity(path.lead),technologies)*path.leadCount+
            PopulationCost(rules.Entity(path.escort),technologies)*(count-path.leadCount);

        void CivicReceipt(int player,TechDef order,out int count,out int population)
        {
            var owner=Players[player];var path=DevelopmentFor(owner.civilization);
            bool muster=order.requires==path.military;
            count=muster?path.leadCount+path.escortCount+(owner.age>=5?1:0):1;
            population=muster?CompanyPopulation(Rules,path,count,owner.technologies):0;
        }

        string CivicOrderReason(int player,TechDef order)
        {
            var owner=Players[player];var path=DevelopmentFor(owner.civilization);
            if(order.requires!=path.military)return "";
            CivicReceipt(player,order,out int count,out int population);
            if(owner.usedPopulation+owner.reservedPopulation+population>Mathf.Min(owner.populationCap,Rules.populationLimit))return NeedMoreHousing;
            string reason=UnitLimitReason(player,ModernizedOutputDefinition(player,Rules.Entity(path.lead)),path.leadCount);
            return reason!=""?reason:UnitLimitReason(player,Rules.Entity(path.escort),count-path.leadCount);
        }

        void DeliverCivicOrder(EntityState site,ProductionJob job)
        {
            var owner=Players[site.owner];var path=DevelopmentFor(owner.civilization);
            site.status="Waiting for space";
            if(job.population==0)
            {
                var cargo=ResourceCost(path.output,owner.age>=5?410:290);
                foreach(var partner in Entities)
                    if(partner.owner==site.owner&&partner.def.id==path.partner&&partner.Alive&&partner.Complete)
                    {cargo+=ResourceCost(path.bonus,100);break;}
                if(!SpawnCrates(site.owner,site.position,cargo,deliveryReceiver:site,sameLand:true))return;
            }
            else
            {
                if(owner.usedPopulation+job.population>Mathf.Min(owner.populationCap,Rules.populationLimit))
                {site.status=NeedMoreHousing;return;}
                var lead=ModernizedOutputDefinition(site.owner,Rules.Entity(path.lead));
                var escort=Rules.Entity(path.escort);
                if(!FindSpawnPositions(site,job.count,Mathf.Max(lead.radius,escort.radius),out var spots,null,0,sameDryLand:true))return;
                owner.reservedPopulation-=job.population;
                var arrivals=new List<EntityState>(job.count);
                for(int i=0;i<job.count;i++)
                    arrivals.Add(Spawn(i<path.leadCount?lead.id:escort.id,site.owner,spots[i]));
                AssignProducerRally(site,arrivals);
            }
            site.queue.RemoveAt(0);site.status="Order delivered";
            Emit("CivicOrderDelivered",owner.id,site.id,Rules.Tech(job.item).name,job.count);
        }
    }
}
