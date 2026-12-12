using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public bool SchoolRecruiting(int player)=>P(player)?.civilization=="ottoman"&&TraditionSite(player)!=null&&
            CivilianWorkersEnabled(player)&&!WorkerSourcesClosed(player);

        EntityDef SchoolRecruit(PlayerState p)=>Rules.Entity(p.age<4?"azap":
            p.age>=5&&HasNewOrderInfantry(p.id)?NizamFusilier:"janissary");

        // The workers stay at their benches. A dispatch consumes a real kit and
        // diverts their labor from manufacture to the oldest eligible project.
        EntityState WorksTarget(EntityState workshop)
        {
            EntityState target=null;
            foreach(var b in Entities)
            {
                if(!b.Alive||b.owner!=workshop.owner||b.Complete||b.ageWonderAge>0||
                    b.def.id is not ("tower" or "barracks" or "stable" or "foundry" or "workshop")||
                    (b.position-workshop.position).sqrMagnitude>CrewReach*CrewReach||
                    !DryResourceConnection(workshop.position,b.position))continue;
                if(target==null||b.id<target.id)target=b;
            }
            return target;
        }

        bool WorksDispatched(EntityState workshop)=>
            workshop.def.id=="workshop"&&P(workshop.owner)?.tradition.site==workshop.id&&
            Time<Players[workshop.owner].tradition.until&&WorksTarget(workshop)!=null;

        void AssignWorksTeams(EntityState workshop)
        {
            if(workshop.def.id!="workshop"||!WorksDispatched(workshop))return;
            var target=WorksTarget(workshop);
            int teams=Mathf.Min(AssignedArtisans(workshop),Tier(Players[workshop.owner],3,5,8));
            for(int i=0;i<teams;i++)AddBuilder(target);
        }

        string ColonyReason(EntityState site)
        {
            if((OpeningTownPosition(site.owner)-site.position).sqrMagnitude<24*24)return "Choose a town at least 24 from the capital site";
            if(!Entities.Exists(e=>e!=site&&e.owner==site.owner&&e.Alive&&e.Complete&&e.def.id=="town"))
                return "Build a second town first";
            return "";
        }

        EntityState EmigrationDestination(EntityState producer,ProductionJob job,EntityDef unit)
        {
            if(job.kind!="Train"||producer.def.id!="town"||(unit.tags&Tags.Villager)==0||
                P(producer.owner)?.civilization!="portuguese")return producer;
            return TraditionSite(producer.owner)??producer;
        }

        void SettleColony(EntityState colony,int arrivals)
        {
            var p=Players[colony.owner];
            bool port=Entities.Exists(e=>e.owner==p.id&&e.Alive&&e.Complete&&e.def.id=="dock"&&
                (e.position-colony.position).sqrMagnitude<=DockReach*DockReach);
            if(port)
            {
                Credit(p.id,ResourceKind.Wood,arrivals*Tier(p,20,30,40),colony.id,colony.id,"ColonialTimber");
                FlushGather(colony.id);
            }
            Emit("SettlersDiverted",p.id,colony.id,"Colonial passage",arrivals);
        }

        bool BannerDistrict(EntityState producer)
        {
            var village=TraditionSite(producer.owner);
            return village!=null&&village.def.id=="village"&&(village.position-producer.position).sqrMagnitude<=BannerReach*BannerReach;
        }

        public float BannerRotationRate(EntityState producer,string banner)
        {
            if(!BannerDistrict(producer))return 1;
            var p=Players[producer.owner];
            return string.IsNullOrEmpty(p.tradition.lastBanner)||banner==p.tradition.lastBanner?1:
                1+.01f*Tier(p,30,50,65);
        }

        // The same people return from drill. Neither a training batch nor a
        // second population debit is created, and wounds carry across the change.
        string RefitReason(PlayerState p,EntityState site,out List<EntityState> trainees,out Cost price)
        {
            trainees=new List<EntityState>();
            int limit=Tier(p,3,4,5);
            foreach(int id in site.occupants)
            {
                var e=Get(id);
                if(e!=null&&e.Alive&&e.owner==p.id&&e.def.id==Strelet&&e.garrisonedIn==site.id)trainees.Add(e);
                if(trainees.Count==limit)break;
            }
            price=new Cost(20,0,18)*trainees.Count;
            if(trainees.Count==0)return "Garrison Strelets in this blockhouse";
            var reason=UnitLimitReason(p.id,Rules.Entity(RussianMusketeer),trainees.Count);
            return reason!=""?reason:PaymentReason(p.id,price);
        }

        void RefitStrelets(PlayerState p,EntityState site)
        {
            RefitReason(p,site,out var trainees,out var price);
            Pay(p.id,price,site.id,"Winter training");
            foreach(var e in trainees)
            {
                float ratio=e.hp/MaxHp(e);
                e.def=Rules.Entity(RussianMusketeer);
                e.hp=Mathf.Clamp(MaxHp(e)*ratio,.01f,MaxHp(e));
                Emit("BlockhouseRefit",p.id,site.id,e.def.name,1,e.id);
            }
        }

        // A resting ranch spends only its own food stream. The rest of the
        // economy is untouched, even when the herd is full or an exit is blocked.
        bool RaiseCalves(EntityState estate,float amount)
        {
            var p=Players[estate.owner];
            if(p.tradition.site!=estate.id)return false;
            float needed=Tier(p,100,85,70);
            float total=p.tradition.fodder+amount;
            p.tradition.fodder=Mathf.Min(needed,total);
            if(p.tradition.fodder<needed)return true;
            var cow=Rules.Entity(BeefCattle);
            if(UnitLimitReason(p.id,cow,1)!=""||
                !FindSpawnPositions(estate,1,cow.radius,out var points,null,0,true))
            {
                if(total>needed)Credit(p.id,ResourceKind.Food,total-needed,estate.id,estate.id,"HaciendaIncome");
                return true;
            }
            var calf=Spawn(BeefCattle,p.id,points[0]);
            p.tradition.fodder=Mathf.Min(needed,total-needed);
            if(total>2*needed)Credit(p.id,ResourceKind.Food,total-2*needed,estate.id,estate.id,"HaciendaIncome");
            Emit("HaciendaCalf",p.id,estate.id,"Ranch breeding",1,calf.id);
            return true;
        }
    }
}
