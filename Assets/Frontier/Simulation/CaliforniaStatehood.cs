using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string CaliforniaStatehoodCard = "mx_california_statehood";
        public const string CaliforniaStatehoodPermit = "mx_california_statehood_permit";
        public const string CaliforniaCapitol = "mx_california_capitol";
        public const string CaliforniaCapitolWagon = "mx_california_capitol_wagon";
        public const string CaliforniaProspector = "mx_california_prospector";
        public const string CaliforniaTownWagon = "mx_california_town_wagon";
        public const string CaliforniaEstateWagon = "mx_california_estate_wagon";
        public const string CaliforniaTradingPostWagon = "mx_california_trade_post_wagon";
        public const string CaliforniaOutpostWagon = "mx_california_outpost_wagon";
        public const int CaliforniaOutpostLimit = 7;
        public const string CaliforniaTrail = "mx_california_trail";
        public const string MountainGoldRush = "mx_california_mountain_gold";
        public const string CaliforniaBlockade = "mx_california_blockade";
        public const string CaliforniaSpies = "mx_california_spies";
        public const string BlockadeShipmentReason = "Held by an enemy blockade";

        private static bool IsCapitolIntelligence(string technology) =>
            technology is CaliforniaBlockade or CaliforniaSpies;

        private int CapitolEnemyUnitCount(int player)
        {
            int count=0;
            if (!IsPlayerActive(player)) return count;
            foreach (var unit in Entities)
                if (unit.Alive && unit.def.kind==EntityKind.Unit && AreEnemies(player,unit.owner) && IsPlayerActive(unit.owner))
                    count++;
            return count;
        }

        private static Cost CapitolIntelligenceCost(string technology,int enemies) =>
            new Cost(0,0,(technology==CaliforniaBlockade?100f:75f)*enemies);

        private bool HasCapitolSpies(int player) =>
            IsPlayerActive(player) && Players[player].technologies.Contains(CaliforniaSpies);

        public bool IsShipmentBlockaded(int player)
        {
            if (!IsPlayerActive(player)) return false;
            foreach (var source in Players)
                if (AreEnemies(player,source.id) && IsPlayerActive(source.id) && source.technologies.Contains(CaliforniaBlockade))
                    return true;
            return false;
        }

        internal static bool RemoveCapitolIntelligenceRules(RuleCatalog rules)
        {
            if (rules.Tech(CaliforniaBlockade)==null) return false;
            rules.techs=Array.FindAll(rules.techs,tech=>!IsCapitolIntelligence(tech.id));
            return true;
        }
        public const float ProspectedGold = 5000;

        private const string PreviousGoldRushDescription =
            "Town centers muster a settler every 38 seconds when housing and a clear exit are available.";

        private static string StatehoodPermit(string revolt) => revolt switch
        {
            CaliforniaRevolt=>CaliforniaStatehoodPermit,
            TexasRevolt=>TexasStatehoodPermit,
            _=>null
        };

        public bool HasCaliforniaStatehood(int player) => HasCaliforniaRevolt(player) && HasRevolutionStatehood(player);

        internal bool HasRevolutionStatehood(int player) => P(player) is PlayerState state &&
            StatehoodPermit(state.revolutionId) is string permit && state.technologies.Contains(permit);

        private static bool HasRevolutionStatehood(PlayerSnapshot player) =>
            StatehoodPermit(player.state.revolutionId) is string permit && Array.IndexOf(player.technologies,permit)>=0;

        private static bool StateCapitolAsset(string unit) =>
            unit is CaliforniaCapitol or CaliforniaCapitolWagon || CaliforniaCapitolTrainable(unit);

        private static bool EntityMatchesRevolution(EntityDef definition,string revolt) =>
            string.IsNullOrEmpty(definition?.requiredRevolution) || definition.requiredRevolution==revolt ||
            revolt==TexasRevolt && StateCapitolAsset(definition.id);

        private static bool SharedCapitolResearch(string technology) =>
            technology==CaliforniaTrail || IsCapitolIntelligence(technology);

        private static bool StateCapitolResearchFitsRevolt(string technology,string revolt) =>
            TexasLeadershipResearch(technology)||TexasNavyResearch(technology)?revolt==TexasRevolt:
            technology!=MountainGoldRush||revolt==CaliforniaRevolt;

        internal bool ResearchFitsRevolution(int player,TechDef technology) =>
            StateCapitolResearchFitsRevolt(technology.id,P(player)?.revolutionId);

        internal string ResearchPrerequisite(int player,TechDef technology) =>
            SharedCapitolResearch(technology.id) && HasTexasRevolt(player) ? TexasStatehoodPermit : technology.requires;

        internal static bool RemoveTexasStatehoodRules(RuleCatalog rules)
        {
            if(rules.Card(TexasStatehoodCard)==null)return false;
            rules.cards=Array.FindAll(rules.cards,card=>card.id!=TexasStatehoodCard);
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=TexasStatehoodPermit);
            var route=Array.Find(rules.revolutions,revolution=>revolution.id==TexasRevolt);
            route.cards=Array.FindAll(route.cards,card=>card!=TexasStatehoodCard);
            return true;
        }

        public static string CaliforniaWagonProject(string wagon) => wagon switch
        {
            CaliforniaCapitolWagon => CaliforniaCapitol,
            CaliforniaProspector => "mine",
            CaliforniaTownWagon => "town",
            CaliforniaEstateWagon or TexasHaciendaWagon => MexicanHacienda,
            CaliforniaTradingPostWagon => "trade_post",
            CaliforniaOutpostWagon => "tower",
            _ => null
        };

        private static bool CaliforniaCapitolTrainable(string unit) =>
            unit is CaliforniaTownWagon or CaliforniaEstateWagon or CaliforniaTradingPostWagon or CaliforniaOutpostWagon;

        private static Cost CaliforniaWagonCost(EntityDef wagon,bool trail) =>
            trail ? wagon.cost * .75f : wagon.cost;

        private bool CaliforniaWagonCanDeploy(EntityState actor,string project) =>
            actor?.Alive==true && actor.Complete && actor.garrisonedIn==0 && project!=null &&
            CaliforniaWagonProject(actor.def.id)==project &&
            (actor.def.id==CaliforniaProspector ? HasCaliforniaRevolt(actor.owner) &&
                P(actor.owner).politicalPhase==PoliticalPhase.CivilianRebuilt :
                actor.def.id==TexasHaciendaWagon?HasTexasRevolt(actor.owner):HasRevolutionStatehood(actor.owner));

        public string CaliforniaWagonDeploymentReason(int player,Vector2 point,int wagonId)
        {
            var wagon=Get(wagonId);
            string project=CaliforniaWagonProject(wagon?.def.id);
            if(wagon?.owner!=player||!CaliforniaWagonCanDeploy(wagon,project))
                return "Select your available construction wagon";
            if(project=="tower"&&UnitCountIncludingProduction(player,"tower")>=CaliforniaOutpostLimit)
                return "Watchtower limit reached ("+CaliforniaOutpostLimit+")";
            string reason=CanBuild(player,project,point,true);
            return reason!=""?reason:WagonSiteReservationReason(player,point,wagonId,project,OrderKind.DeployCaliforniaWagon);
        }

        private void CompleteCaliforniaWagonDeployment(EntityState wagon,string project,Vector2 site)
        {
            int owner=wagon.owner;
            wagon.orders.Clear();
            RemoveEntity(wagon,-1,true);
            if(project=="mine")
            {
                var mine=Spawn("mine",-1,site);
                mine.remaining=ProspectedGold;
                mine.prospectedMine=true;
                Emit("GoldMineProspected",owner,mine.id,"Prospector opened a gold seam",ProspectedGold,wagon.id,site);
                return;
            }
            var foundation=Spawn(project,owner,site,false);
            foundation.wagonFoundation=true;
            foundation.status=foundation.def.name+" under construction";
            Emit(wagon.def.id==TexasHaciendaWagon?"TexasHaciendaFoundationStarted":"CaliforniaFoundationStarted",owner,foundation.id,foundation.def.name,1,wagon.id,site);
        }

        private static bool ValidCapitolTraining(PlayerSnapshot player,EntityDef unit,ProductionJob job) =>
            HasRevolutionStatehood(player) &&
            job.count==1 && job.population==0 && job.paidInfluence==0 && job.duration==unit.time &&
            job.elapsed<=job.duration &&
            (job.paid.Equals(unit.cost) || Array.IndexOf(player.technologies,CaliforniaTrail)>=0 &&
                job.paid.Equals(CaliforniaWagonCost(unit,true)));

        internal static bool RemoveCaliforniaUtilityWagonRules(RuleCatalog rules)
        {
            if(rules.Entity(CaliforniaOutpostWagon)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id is not (CaliforniaTradingPostWagon or CaliforniaOutpostWagon));
            var trail=rules.Tech(CaliforniaTrail);
            trail.units=Array.FindAll(trail.units,unit=>unit is not (CaliforniaTradingPostWagon or CaliforniaOutpostWagon));
            return true;
        }

        internal static bool RemoveCaliforniaStatehoodRules(RuleCatalog rules)
        {
            if(rules.Card(CaliforniaStatehoodCard)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id!=CaliforniaCapitol&&CaliforniaWagonProject(unit.id)==null);
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id is not (CaliforniaStatehoodPermit or CaliforniaTrail or MountainGoldRush));
            rules.cards=Array.FindAll(rules.cards,card=>card.id!=CaliforniaStatehoodCard);
            var goldRush=rules.Card(CaliforniaGoldRush);
            goldRush.unit="";
            goldRush.count=0;
            goldRush.description=PreviousGoldRushDescription;
            var route=Array.Find(rules.revolutions,revolution=>revolution.id==CaliforniaRevolt);
            route.cards=Array.FindAll(route.cards,card=>card!=CaliforniaStatehoodCard);
            return true;
        }
    }
}
