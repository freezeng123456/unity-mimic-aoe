using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed class ConsulateResearchOrderDef
    {
        public readonly string id,name,description,relation;
        public readonly int age;
        public readonly float exportCost,seconds;

        internal ConsulateResearchOrderDef(string id,string name,string description,string relation,int age,float exportCost,float seconds)
        {
            this.id=id;this.name=name;this.description=description;this.relation=relation;
            this.age=age;this.exportCost=exportCost;this.seconds=seconds;
        }
    }

    public partial class World
    {
        public const string ClanOfferings="consulate_clan_offerings",BushidoPrinciples="consulate_bushido_principles";
        public const string NanbanTrade="consulate_nanban_trade",MerchantMarine="consulate_merchant_marine";
        public const string ConsulateResearchJob="ConsulateResearch",ClanOfferingJob="ClanOffering";

        public static readonly IReadOnlyList<ConsulateResearchOrderDef> ConsulateResearchOrders=Array.AsReadOnly(new[]
        {
            new ConsulateResearchOrderDef(ClanOfferings,"Clan Offerings",
                "Each completed Castle musters one Samurai.",IsolationConsulate,3,120,30),
            new ConsulateResearchOrderDef(BushidoPrinciples,"Bushido Principles",
                "Core Japanese land troops train in paid batches up to twice their normal size, capped at 10.",IsolationConsulate,2,140,30),
            new ConsulateResearchOrderDef(NanbanTrade,"Nanban Trade",
                "Home City and age reward resource crates and trade route deliveries yield 25% more.",Spanish,2,150,30),
            new ConsulateResearchOrderDef(MerchantMarine,"Merchant Marine",
                "Home City shipments gain 15% delivery speed, even after changing relations.",Spanish,2,95,30)
        });

        public static ConsulateResearchOrderDef GetConsulateResearchOrder(string id)
        {
            foreach(var order in ConsulateResearchOrders)
                if(order.id==id)return order;
            return null;
        }

        private bool HasConsulateResearch(int player,string id)
        {
            var state=P(player);
            return state?.civilization==Japanese&&state.technologies.Contains(id);
        }

        public float ConsulateCrateMultiplier(int player)=>HasConsulateResearch(player,NanbanTrade)?1.25f:1;

        public int TrainingBatchLimit(int player,EntityDef unit)
            =>Math.Max(TrainingBatchSize(player,unit.id),TrainingBatchLimit(unit,HasConsulateResearch(player,BushidoPrinciples)));

        private static int TrainingBatchLimit(EntityDef unit,bool bushido)
        {
            if(!bushido||unit.civilization!=Japanese||
                !MeijiReplacements.ContainsKey(unit.id)&&!MeijiPredecessors.ContainsKey(unit.id))return unit.batch;
            return Math.Max(unit.batch,Math.Min(10,unit.batch*2));
        }

        private List<EntityState> ClanOfferingCastles(int player)=>Entities.FindAll(e=>
            e.Alive&&e.Complete&&e.owner==player&&e.def.id==JapaneseCastle);

        public string ConsulateResearchReason(int player,EntityState site,string id)
        {
            string reason=ConsulateSiteReason(player,site);
            if(reason!="")return reason;
            if(HasMeijiRestoration(player)||MeijiResearchQueued(player,MeijiRestorationJob))return "Meiji Restoration closes traditional research";
            var order=GetConsulateResearchOrder(id);
            if(order==null||Rules.Tech(id)==null)return "Unknown Consulate research";
            var state=Players[player];
            if(state.technologies.Contains(id)||site.queue.Exists(job=>job.kind==ConsulateResearchJob&&job.item==id))
                return "Already completed or queued";
            if(state.consulateRelation!=order.relation)return "Requires its own active Consulate relation";
            if(state.age<order.age)return "Requires age "+order.age;
            if(site.queue.Count>=ConsulateQueueLimit)return "Consulate queue full";
            if(id==ClanOfferings&&!Entities.Exists(e=>e.Alive&&e.Complete&&e.owner==player&&e.def.id==JapaneseCastle))
                return "Build a completed Castle first";
            return state.export>=order.exportCost?"":"Need "+order.exportCost.ToString("0")+" Export";
        }

        private CommandResult StartConsulateResearch(GameCommand command,EntityState site)
        {
            string reason=ConsulateResearchReason(command.player,site,command.item);
            if(reason!="")return CommandResult.Fail(reason);
            var order=GetConsulateResearchOrder(command.item);
            Players[command.player].export-=order.exportCost;
            site.queue.Add(new ProductionJob{kind=ConsulateResearchJob,item=order.id,duration=order.seconds});
            Emit("ConsulateResearchQueued",command.player,site.id,order.id,order.exportCost);
            return CommandResult.Ok("Consulate research commissioned");
        }

        private void CompleteConsulateResearch(EntityState site,ProductionJob job)
        {
            if(job.item==ClanOfferings)
            {
                foreach(var castle in ClanOfferingCastles(site.owner))
                    castle.queue.Add(new ProductionJob{kind=ClanOfferingJob,item="samurai"});
            }
            ApplyTechnology(site.owner,job.item);
            site.queue.RemoveAt(0);
            site.status="Ready";
            Emit("ConsulateResearchCompleted",site.owner,site.id,job.item);
        }

        private void DeliverClanOffering(EntityState castle)
        {
            var unit=MeijiOutputDefinition(castle.owner,Rules.Entity("samurai"));
            var state=Players[castle.owner];
            if(state.usedPopulation+state.reservedPopulation+unit.population>Mathf.Min(state.populationCap,Rules.populationLimit))
            {castle.status="Clan Offering waiting for housing";return;}
            if(!FindSpawnPositions(castle,1,unit,out var points))
            {castle.status="Clan Offering exit blocked";return;}
            castle.queue.RemoveAt(0);
            var recruit=Spawn(unit.id,castle.owner,points[0]);
            AssignProducerRally(castle,new List<EntityState>{recruit});
            castle.status="Ready";
            Emit("ClanOfferingArrived",castle.owner,castle.id,unit.id,1,recruit.id);
        }
    }
}
