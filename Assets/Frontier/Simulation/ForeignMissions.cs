using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string MissionBritain="mission_britain";
        public const string MissionFrance="mission_france";
        public const string MissionGermany="mission_germany";
        public const string MissionRussia="mission_russia";
        public const string MissionPortugal="mission_portugal";
        public const string MissionOttomans="mission_ottomans";
        private static readonly ConsulateRelationDef[] ForeignMissions={
            new ConsulateRelationDef(MissionBritain,"British Mission","Land infantry gain 10% base attack.",
                new ConsulateOfferDef("consulate_mission_redcoat","Treaty Redcoats",2,4,122,33),
                new ConsulateOfferDef("consulate_mission_horse_gun","Horse Battery",4,1,230,49)),
            new ConsulateRelationDef(MissionFrance,"French Mission","Settlers cut timber 12% faster.",
                new ConsulateOfferDef("consulate_mission_chasseur","Chasseurs",2,4,125,34),
                new ConsulateOfferDef("consulate_mission_cuirass","Armoured Horse",3,2,194,46)),
            new ConsulateRelationDef(MissionGermany,"German Mission","Buildings go up 15% faster.",
                new ConsulateOfferDef("consulate_mission_pioneer","Sapper Company",2,4,115,32),
                new ConsulateOfferDef("consulate_mission_reiters","Mounted Pistoliers",3,3,178,43)),
            new ConsulateRelationDef(MissionRussia,"Russian Mission","Paid Banner Armies train 15% faster.",
                new ConsulateOfferDef("consulate_mission_line","Frontier Levy",2,6,115,35),
                new ConsulateOfferDef("consulate_mission_cossack","Cossack Patrol",3,3,156,37)),
            new ConsulateRelationDef(MissionPortugal,"Portuguese Mission","Shipments travel 20% faster.",
                new ConsulateOfferDef("consulate_mission_terco","Portuguese Pikes",2,5,114,35),
                new ConsulateOfferDef("consulate_mission_culverin","Long Culverin",3,1,181,43)),
            new ConsulateRelationDef(MissionOttomans,"Ottoman Mission","Land cavalry move 12% faster.",
                new ConsulateOfferDef("consulate_mission_lancers","Frontier Lancers",2,2,132,36),
                new ConsulateOfferDef("consulate_mission_fusil","Palace Fusiliers",3,4,185,45))
        };

        private static readonly IReadOnlyList<ConsulateRelationDef> ChineseMissions=
            Array.AsReadOnly(new[]{ForeignMissions[0],ForeignMissions[1],ForeignMissions[2],ForeignMissions[3]});
        private static readonly IReadOnlyList<ConsulateRelationDef> IndianMissions=
            Array.AsReadOnly(new[]{ForeignMissions[0],ForeignMissions[1],ForeignMissions[4],ForeignMissions[5]});

        public static bool UsesExport(string civilization)=>civilization is Chinese or Indian or Japanese;
        public static IReadOnlyList<ConsulateRelationDef> RelationsFor(string civilization)=>civilization switch
        {
            Japanese=>ConsulateRelations, Chinese=>ChineseMissions, Indian=>IndianMissions, _=>Array.Empty<ConsulateRelationDef>()
        };

        private static bool PermitsRelation(string civilization,string id)
        {
            foreach(var relation in RelationsFor(civilization))if(relation.id==id)return true;
            return false;
        }

        internal static bool PermitsContingent(string civilization,string unit)
        {
            if(unit==MeijiGatling)return civilization==Japanese;
            foreach(var relation in RelationsFor(civilization))
                foreach(var offer in relation.offers)
                    if(offer.unit==unit)return true;
            return false;
        }

        internal static bool MissionUnit(string id)=>id!=null&&id.StartsWith("consulate_mission_",StringComparison.Ordinal);

        // Intensive contracts redirect part of a settler's working time. Applying the penalty
        // in GatherRate keeps estimates, delivered goods and actual depletion in agreement.
        private static bool ExportWork(EntityState worker,EntityState resource)=>
            worker.Worker&&!worker.def.waterborne&&!resource.def.id.StartsWith("crate_",StringComparison.Ordinal)&&
            resource.def.resource is ResourceKind.Food or ResourceKind.Wood or ResourceKind.Coin;

        public string ExportPolicyReason(int player,EntityState site)
        {
            string reason=ConsulateSiteReason(player,site);
            if(reason!="")return reason;
            return Players[player].civilization is Chinese or Indian?"":"Requires a Chinese or Indian Consulate";
        }

        private CommandResult SetExportPolicy(GameCommand command)
        {
            var site=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=ExportPolicyReason(command.player,site);
            if(reason!="")return CommandResult.Fail(reason);
            if(command.item is not ("domestic" or "foreign"))return CommandResult.Fail("Unknown export policy");
            var state=Players[command.player];
            state.intensiveExport=command.item=="foreign";
            string label=state.intensiveExport?"Export priority":"Domestic priority";
            Emit("ExportPolicy",command.player,site.id,label);
            return CommandResult.Ok(label);
        }
    }
}
