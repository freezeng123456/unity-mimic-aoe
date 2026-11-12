using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string MeijiRestorationTechnology="meiji_restoration", MeijiImperialTechnology="meiji_imperial_army";
        public const string MeijiRestorationJob="MeijiRestoration", MeijiImperialJob="MeijiImperial";
        public const string MeijiGatling="meiji_gatling";
        public const float MeijiRestorationCost=700, MeijiRestorationSeconds=75, MeijiImperialCost=500, MeijiImperialSeconds=55;
        public const float MeijiExportPerSecond=.6f, MeijiXpRate=.5f;
        public static readonly ConsulateOfferDef MeijiGatlingOffer=new ConsulateOfferDef(MeijiGatling,"Gatling Gun",4,1,260,48);

        private static readonly Dictionary<string,string> MeijiReplacements=new Dictionary<string,string>
        {
            ["ashigaru"]="meiji_musketeer",
            ["yumi"]="meiji_rifleman",
            ["samurai"]="meiji_grenadier",
            ["naginata"]="meiji_uhlan",
            [Yabusame]="meiji_dragoon"
        };
        private static readonly Dictionary<string,string> MeijiPredecessors=CreateMeijiPredecessors();
        private static Dictionary<string,string> CreateMeijiPredecessors()
        {
            var predecessors=new Dictionary<string,string>();
            foreach(var pair in MeijiReplacements)predecessors.Add(pair.Value,pair.Key);
            return predecessors;
        }
        private static bool IsModernMeijiUnit(string id)=>id==MeijiGatling||id!=null&&MeijiPredecessors.ContainsKey(id);
        internal static bool IsMeijiReplacement(string original,string current)=>
            original!=null&&MeijiReplacements.TryGetValue(original,out var replacement)&&replacement==current;
        private static bool IsMeijiResearch(string id)=>id==MeijiRestorationTechnology||id==MeijiImperialTechnology;
        public bool HasMeijiRestoration(int player)
        {
            var state=P(player);
            return state?.civilization==Japanese&&state.technologies.Contains(MeijiRestorationTechnology);
        }
        public EntityDef MeijiOutputDefinition(int player,EntityDef original)
        {
            if(original==null||original.civilization!=Japanese||!HasMeijiRestoration(player)||
                !MeijiReplacements.TryGetValue(original.id,out var replacement))return original;
            return Rules.Entity(replacement);
        }
        private bool MeijiUnitAvailable(int player,EntityDef definition)
        {
            if(definition.civilization!=Japanese||definition.kind!=EntityKind.Unit)return true;
            bool restored=HasMeijiRestoration(player);
            if(IsModernMeijiUnit(definition.id))return restored;
            return !restored||(definition.id!=Daimyo&&!MeijiReplacements.ContainsKey(definition.id));
        }
        private static bool TechTargetsUnit(string[] units,EntityDef definition)=>
            units==null||units.Length==0||Array.IndexOf(units,definition.id)>=0||
            definition.id==BritishRanger&&Array.IndexOf(units,"longbow")>=0||
            definition.id==Yoruk&&Array.IndexOf(units,"villager")>=0||
            definition.civilization==Japanese&&MeijiPredecessors.TryGetValue(definition.id,out string old)&&Array.IndexOf(units,old)>=0;

        private bool MeijiResearchQueued(int player,string kind)=>
            Entities.Exists(site=>site.Alive&&site.owner==player&&site.def.id==Consulate&&site.queue.Exists(job=>job.kind==kind));

        public string MeijiRestorationReason(int player,EntityState site)
        {
            string reason=ConsulateSiteReason(player,site);
            if(reason!="")return reason;
            if(HasMeijiRestoration(player))return "Meiji Restoration is already complete";
            var state=Players[player];
            if(state.age<4)return "Requires Industrial Age";
            if(state.consulateRelation!=IsolationConsulate||!string.IsNullOrEmpty(state.consulatePendingRelation))
                return "Requires an active Japanese Isolation relation";
            if(MeijiResearchQueued(player,MeijiRestorationJob))return "Meiji Restoration is already queued";
            if(site.queue.Count>=ConsulateQueueLimit)return "Consulate queue full";
            if(Rules.Tech(MeijiRestorationTechnology)==null||!MeijiRosterValid(Rules))return "Meiji roster is unavailable";
            return state.export>=MeijiRestorationCost?"":"Need "+MeijiRestorationCost+" Export";
        }

        public string MeijiImperialReason(int player,EntityState site)
        {
            string reason=ConsulateSiteReason(player,site);
            if(reason!="")return reason;
            if(!HasMeijiRestoration(player))return "Requires completed Meiji Restoration";
            var state=Players[player];
            if(state.age<5)return "Requires Imperial Age";
            if(state.technologies.Contains(MeijiImperialTechnology)||MeijiResearchQueued(player,MeijiImperialJob))
                return "Imperial Meiji Army is already complete or queued";
            if(site.queue.Count>=ConsulateQueueLimit)return "Consulate queue full";
            if(Rules.Tech(MeijiImperialTechnology)==null)return "Imperial Meiji Army is unavailable";
            return state.export>=MeijiImperialCost?"":"Need "+MeijiImperialCost+" Export";
        }

        private CommandResult StartMeijiResearch(GameCommand command,EntityState site)
        {
            bool restoring=command.item==MeijiRestorationTechnology;
            string reason=restoring?MeijiRestorationReason(command.player,site):MeijiImperialReason(command.player,site);
            if(reason!="")return CommandResult.Fail(reason);
            float cost=restoring?MeijiRestorationCost:MeijiImperialCost;
            Players[command.player].export-=cost;
            site.queue.Add(new ProductionJob
            {
                item=command.item,kind=restoring?MeijiRestorationJob:MeijiImperialJob,
                duration=restoring?MeijiRestorationSeconds:MeijiImperialSeconds
            });
            Emit("MeijiResearchQueued",command.player,site.id,command.item,cost);
            return CommandResult.Ok(restoring?"Meiji Restoration commissioned":"Imperial Meiji Army commissioned");
        }

        private void CompleteMeijiResearch(EntityState site,ProductionJob job)
        {
            var state=Players[site.owner];
            site.queue.RemoveAt(0);
            if(job.kind==MeijiImperialJob)
            {
                ApplyTechnology(state.id,MeijiImperialTechnology);
                site.status="Imperial Meiji Army ready";
                Emit("MeijiImperialCompleted",state.id,site.id,MeijiImperialTechnology);
                return;
            }

            ClearConsulateRelations(site,"Meiji Restoration");
            ApplyTechnology(state.id,MeijiRestorationTechnology);
            int converted=0;
            foreach(var unit in Entities)
            {
                if(!unit.Alive||unit.owner!=state.id||!MeijiReplacements.TryGetValue(unit.def.id,out string replacement))continue;
                float healthFraction=Mathf.Clamp01(unit.hp/MaxHp(unit));
                unit.def=Rules.Entity(replacement);
                unit.hp=MaxHp(unit)*healthFraction;
                // Preserve the current mission and its target. A pending shot
                // is cancelled so it cannot use the previous weapon's mode.
                if(unit.def.meleeDamage<=0)unit.forceMelee=false;
                unit.fireAt=-1;
                unit.shotMelee=false;
                Emit("MeijiUnitConverted",state.id,unit.id,replacement,1);
                converted++;
            }
            site.status="Meiji Restoration complete";
            Emit("MeijiRestorationCompleted",state.id,site.id,MeijiRestorationTechnology,converted);
        }

        private static bool MeijiRosterValid(RuleCatalog rules)
        {
            foreach(var pair in MeijiReplacements)
            {
                var old=rules.Entity(pair.Key);
                var replacement=rules.Entity(pair.Value);
                if(old==null||replacement==null||replacement.kind!=EntityKind.Unit||replacement.civilization!=Japanese||
                    replacement.waterborne||old.population!=replacement.population||old.radius!=replacement.radius)return false;
            }
            return true;
        }
    }
}
