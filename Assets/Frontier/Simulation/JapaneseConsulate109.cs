using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed class ConsulateOfferDef
    {
        public readonly string id,name,unit;
        public readonly int age,count;
        public readonly float exportCost,seconds;

        internal ConsulateOfferDef(string unit,string name,int age,int count,float exportCost,float seconds)
        {
            id=unit;this.unit=unit;this.name=name;this.age=age;this.count=count;
            this.exportCost=exportCost;this.seconds=seconds;
        }
    }

    public sealed class ConsulateRelationDef
    {
        public readonly string id,name,description;
        public readonly IReadOnlyList<ConsulateOfferDef> offers;

        internal ConsulateRelationDef(string id,string name,string description,params ConsulateOfferDef[] offers)
        {
            this.id=id;this.name=name;this.description=description;this.offers=Array.AsReadOnly(offers);
        }
    }

    public partial class World
    {
        public const string Consulate="consulate";
        public const string ConsulateContingentJob="ConsulateContingent";
        public const float ConsulateExportPerGatheredResource=.05f,ConsulateNegotiationSeconds=30;
        private const int ConsulateQueueLimit=2;
        private const string DutchConsulate="dutch", IsolationConsulate="isolation";

        public static readonly IReadOnlyList<ConsulateRelationDef> ConsulateRelations=Array.AsReadOnly(new[]
        {
            new ConsulateRelationDef(Portuguese,"Portuguese Relations","Ordinary buildings cost 15% less.",
                new ConsulateOfferDef("consulate_besteiro","Besteiro Detachment",2,4,100,32),
                new ConsulateOfferDef("consulate_organ_gun","Organ Gun Battery",4,1,200,52)),
            new ConsulateRelationDef(Spanish,"Spanish Relations","Home City shipments travel 20% faster.",
                new ConsulateOfferDef("consulate_tercio","Tercio Detachment",2,4,110,34),
                new ConsulateOfferDef("consulate_garrochista","Garrochista Cavalry",4,3,220,52)),
            new ConsulateRelationDef(DutchConsulate,"Dutch Relations","Land settlers gather coin 10% faster.",
                new ConsulateOfferDef("consulate_blue_guard","Blue Guard Detachment",2,3,95,32),
                new ConsulateOfferDef("consulate_ruyter","Ruyter Patrol",3,4,140,40)),
            new ConsulateRelationDef(IsolationConsulate,"Japanese Isolation","Land military units gain 7% base attack.",
                new ConsulateOfferDef("consulate_yamabushi","Yamabushi Detachment",2,4,90,30),
                new ConsulateOfferDef("consulate_hatamoto","Hatamoto Guard",3,2,150,42))
        });

        public static ConsulateRelationDef GetConsulateRelation(string id)
        {
            foreach(var relation in ConsulateRelations)
                if(relation.id==id)return relation;
            foreach(var relation in ForeignMissions)
                if(relation.id==id)return relation;
            return null;
        }

        public static ConsulateOfferDef GetConsulateOffer(string id)
        {
            if(id==MeijiGatling)return MeijiGatlingOffer;
            if(MissionUnit(id))
                foreach(var relation in ForeignMissions)
                    foreach(var offer in relation.offers)if(offer.id==id)return offer;
            foreach(var relation in ConsulateRelations)
                foreach(var offer in relation.offers)
                    if(offer.id==id)return offer;
            return null;
        }

        public string ActiveConsulateRelation(int player)=>P(player)?.consulateRelation??"";
        public string PendingConsulateRelation(int player)=>P(player)?.consulatePendingRelation??"";
        public float ConsulateRelationSecondsRemaining(int player)=>Mathf.Max(0,(P(player)?.consulateRelationReadyAt??0)-Time);
        public float ConsulateRelationCost(int player)=>ActiveConsulateRelation(player)==""?50:75;
        public float ConsulateShipmentRate(int player)=>1+(ActiveConsulateRelation(player) is Spanish or MissionPortugal?.2f:0)+
            (HasConsulateResearch(player,MerchantMarine)?.15f:0);

        private string ConsulateSiteReason(int player,EntityState site)
        {
            if(!IsPlayerActive(player)||!UsesExport(Players[player].civilization)||Players[player].age<2)
                return "Requires Commerce Age and a Consulate civilization";
            return site!=null&&site.owner==player&&site.Alive&&site.Complete&&site.def.id==Consulate?"":"Select your completed Consulate";
        }

        public string ConsulateRelationReason(int player,EntityState site,string relation)
        {
            string reason=ConsulateSiteReason(player,site);
            if(reason!="")return reason;
            if(HasMeijiRestoration(player)||MeijiResearchQueued(player,MeijiRestorationJob))return "Meiji Restoration closes traditional relations";
            if(!PermitsRelation(Players[player].civilization,relation))return "Unknown Consulate relation";
            var state=Players[player];
            if(!string.IsNullOrEmpty(state.consulatePendingRelation))return "A negotiation is in progress";
            if(state.consulateRelation==relation)return "This relation is already active";
            float cost=ConsulateRelationCost(player);
            return state.export>=cost?"":"Need "+cost.ToString("0")+" Export";
        }

        public string ConsulateRecruitReason(int player,EntityState site,string offerId)
        {
            string reason=ConsulateSiteReason(player,site);
            if(reason!="")return reason;
            var state=Players[player];
            ConsulateOfferDef offer=null;
            if(HasMeijiRestoration(player))
            {
                if(offerId!=MeijiGatling)return "Meiji Restoration closes traditional contingents";
                offer=MeijiGatlingOffer;
            }
            else
            {
                if(offerId==MeijiGatling)return "Requires completed Meiji Restoration";
                if(MeijiResearchQueued(player,MeijiRestorationJob))return "Meiji Restoration is already queued";
                var relation=GetConsulateRelation(state.consulateRelation);
                if(relation==null)return "Establish a Consulate relation first";
                foreach(var candidate in relation.offers)
                    if(candidate.id==offerId){offer=candidate;break;}
            }
            if(offer==null)return "This contingent requires its own active relation";
            if(state.age<offer.age)return "Requires age "+offer.age;
            if(site.queue.Count>=ConsulateQueueLimit)return "Consulate queue full";
            var definition=Rules.Entity(offer.unit);
            if(!EntityAvailable(player,definition))return "Contingent unavailable";
            if(state.usedPopulation+state.reservedPopulation+definition.population*offer.count>Mathf.Min(state.populationCap,Rules.populationLimit))
                return "Need more housing";
            return state.export>=offer.exportCost?"":"Need "+offer.exportCost.ToString("0")+" Export";
        }

        private CommandResult IssueConsulateCommand(GameCommand command)
        {
            var site=command.actors.Length==1?Get(command.actors[0]):null;
            var state=Players[command.player];
            if(command.kind==CommandKind.ConsulateRelation)
            {
                string reason=ConsulateRelationReason(command.player,site,command.item);
                if(reason!="")return CommandResult.Fail(reason);
                float cost=ConsulateRelationCost(command.player);
                state.export-=cost;
                state.consulatePendingRelation=command.item;
                state.consulateRelationReadyAt=Time+ConsulateNegotiationSeconds;
                Emit("ConsulateRelationStarted",command.player,site.id,command.item,cost);
                return CommandResult.Ok("Consulate negotiation started");
            }

            if(IsMeijiResearch(command.item))return StartMeijiResearch(command,site);
            if(GetConsulateResearchOrder(command.item)!=null)return StartConsulateResearch(command,site);
            string recruitReason=ConsulateRecruitReason(command.player,site,command.item);
            if(recruitReason!="")return CommandResult.Fail(recruitReason);
            var offer=GetConsulateOffer(command.item);
            int population=Rules.Entity(offer.unit).population*offer.count;
            state.export-=offer.exportCost;
            state.reservedPopulation+=population;
            site.queue.Add(new ProductionJob{kind=ConsulateContingentJob,item=offer.id,count=offer.count,
                population=population,duration=offer.seconds});
            Emit("ConsulateContingentQueued",command.player,site.id,offer.id,offer.exportCost);
            return CommandResult.Ok("Contingent commissioned");
        }

        private void TickConsulateRelation(EntityState site)
        {
            var state=Players[site.owner];
            if(string.IsNullOrEmpty(state.consulatePendingRelation)||Time<state.consulateRelationReadyAt)return;
            string relation=state.consulatePendingRelation;
            state.consulatePendingRelation="";
            state.consulateRelationReadyAt=0;
            state.consulateRelation=relation;
            Emit("ConsulateRelationChanged",site.owner,site.id,relation);
        }

        private void EndConsulateRelations(EntityState site)
        {
            if(Entities.Exists(e=>e!=site&&e.Alive&&e.Complete&&e.owner==site.owner&&e.def.id==Consulate))return;
            ClearConsulateRelations(site,"Consulate lost");
        }

        private void ClearConsulateRelations(EntityState site,string reason)
        {
            var state=Players[site.owner];
            state.intensiveExport=false;
            if(string.IsNullOrEmpty(state.consulateRelation)&&string.IsNullOrEmpty(state.consulatePendingRelation))return;
            state.consulatePendingRelation="";
            state.consulateRelationReadyAt=0;
            state.consulateRelation="";
            Emit("ConsulateRelationEnded",site.owner,site.id,reason);
        }

        private float ConsulateAttackBonus(EntityState unit)=>
            unit.Military&&!unit.def.waterborne&&(unit.def.tags&Tags.Explorer)==0?
                ActiveConsulateRelation(unit.owner) switch
                {
                    IsolationConsulate=>.07f,
                    MissionBritain when (unit.def.tags&Tags.Infantry)!=0=>.1f,
                    _=>0
                }:0;

        private void CreditConsulateExport(EntityState worker,EntityState resource,float amount)
        {
            var p=Players[worker.owner];
            if(UsesExport(p.civilization)&&ExportWork(worker,resource))
                p.export+=amount*ConsulateExportPerGatheredResource*(p.intensiveExport?2:1);
        }

        private void GrantToshoguExport(EntityState site,int age)
        {
            if(site.def.id!=Toshogu)return;
            float amount=age==2?100:250;
            Players[site.owner].export+=amount;
            Emit("ExportGranted",site.owner,site.id,"Toshogu Shrine",amount);
        }

        private void DeliverConsulateContingent(EntityState site,ProductionJob job)
        {
            var state=Players[site.owner];
            var offer=GetConsulateOffer(job.item);
            var unit=Rules.Entity(offer.unit);
            if(state.usedPopulation+state.reservedPopulation>Mathf.Min(state.populationCap,Rules.populationLimit))
            {site.status="Contingent waiting for housing";return;}
            if(!FindSpawnPositions(site,offer.count,unit,out var points))
            {site.status="Contingent exit blocked";return;}
            site.queue.RemoveAt(0);
            state.reservedPopulation-=job.population;
            var produced=new List<EntityState>();
            foreach(var point in points)
            {
                var recruit=Spawn(unit.id,site.owner,point);
                produced.Add(recruit);
                state.trained++;
                AwardXp(site.owner,unit.trainXp,site.id,"Consulate unit recruited");
                Emit("UnitTrained",site.owner,site.id,unit.id,1,recruit.id);
            }
            AssignProducerRally(site,produced);
            site.status="Ready";
            Emit("ConsulateContingentArrived",site.owner,site.id,offer.id,offer.count);
        }
    }
}
