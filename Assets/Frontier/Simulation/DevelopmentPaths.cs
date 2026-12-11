using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public enum BattleFocus { Defense, Expedition, Siege, Cavalry, Artillery, Infantry }

        public sealed class Development
        {
            public readonly string economy,military,building;
            public readonly ResourceKind output;
            public readonly BattleFocus focus;
            internal Development(string civilization,string building,ResourceKind output,BattleFocus focus)
            {
                economy="prosperity_"+civilization;military="doctrine_"+civilization;
                this.building=building;this.output=output;this.focus=focus;
            }
        }

        static readonly Dictionary<string,Development> developments=new Dictionary<string,Development>
        {
            ["coast"]=new Development("coast","house",ResourceKind.Food,BattleFocus.Defense),
            ["river"]=new Development("river","bank",ResourceKind.Wood,BattleFocus.Cavalry),
            ["france"]=new Development("france","trade_post",ResourceKind.Coin,BattleFocus.Expedition),
            ["ottoman"]=new Development("ottoman","mosque",ResourceKind.Food,BattleFocus.Siege),
            ["wayfarer"]=new Development("wayfarer","waystation",ResourceKind.Coin,BattleFocus.Expedition),
            ["highland"]=new Development("highland","workshop",ResourceKind.Wood,BattleFocus.Artillery),
            ["portuguese"]=new Development("portuguese","town",ResourceKind.Wood,BattleFocus.Defense),
            ["spanish"]=new Development("spanish","church",ResourceKind.Food,BattleFocus.Infantry),
            ["german"]=new Development("german","stable",ResourceKind.Food,BattleFocus.Artillery),
            ["swedish"]=new Development("swedish","torp",ResourceKind.Coin,BattleFocus.Cavalry),
            ["japanese"]=new Development("japanese","shrine",ResourceKind.Wood,BattleFocus.Defense),
            ["chinese"]=new Development("chinese","village",ResourceKind.Food,BattleFocus.Infantry),
            ["indian"]=new Development("indian","caravanserai",ResourceKind.Coin,BattleFocus.Expedition),
            ["russia"]=new Development("russia","blockhouse",ResourceKind.Wood,BattleFocus.Expedition),
            ["hausa"]=new Development("hausa","hausa_livestock_market",ResourceKind.Food,BattleFocus.Cavalry),
            ["ethiopia"]=new Development("ethiopia","mountain_monastery",ResourceKind.Wood,BattleFocus.Defense),
            ["inca"]=new Development("inca","inca_tambo",ResourceKind.Coin,BattleFocus.Siege),
            ["haudenosaunee"]=new Development("haudenosaunee","haud_longhouse",ResourceKind.Food,BattleFocus.Defense),
            ["aztec"]=new Development("aztec","aztec_chinampa",ResourceKind.Wood,BattleFocus.Siege),
            ["italian"]=new Development("italian","italian_loggia",ResourceKind.Wood,BattleFocus.Cavalry),
            ["malta"]=new Development("malta","malta_relief_hall",ResourceKind.Food,BattleFocus.Defense),
            ["lakota"]=new Development("lakota","lakota_teepee",ResourceKind.Wood,BattleFocus.Artillery),
            ["usa"]=new Development("usa","usa_federal_armory",ResourceKind.Coin,BattleFocus.Expedition),
            ["mexico"]=new Development("mexico","mx_hacienda",ResourceKind.Coin,BattleFocus.Infantry),
            ["denmark"]=new Development("denmark","dk_customs_house",ResourceKind.Coin,BattleFocus.Defense),
            ["poland"]=new Development("poland","pl_folwark",ResourceKind.Wood,BattleFocus.Infantry),
        };

        public static Development DevelopmentFor(string civilization)=>
            civilization!=null&&developments.TryGetValue(civilization,out var path)?path:null;
        public static bool DevelopmentResearch(string id)=>id!=null&&
            (id.StartsWith("prosperity_",StringComparison.Ordinal)||id.StartsWith("doctrine_",StringComparison.Ordinal));
        internal static bool RemoveDevelopmentRules(RuleCatalog rules)
        {
            int count=rules.techs.Length;
            rules.techs=Array.FindAll(rules.techs,t=>!DevelopmentResearch(t.id));
            return rules.techs.Length!=count;
        }

        static string OtherPath(TechDef tech)
        {
            var path=DevelopmentFor(tech.civilization);
            return tech.id==path.economy?path.military:path.economy;
        }
        public bool DevelopmentExcluded(int player,TechDef tech)=>
            DevelopmentResearch(tech.id)&&Players[player].technologies.Contains(OtherPath(tech));

        public float DevelopmentRate(int player,out int source)
        {
            var p=Players[player];var path=DevelopmentFor(p.civilization);source=0;
            if(p.age<4||path==null||!p.technologies.Contains(path.economy))return 0;
            int count=0;
            foreach(var site in Entities)
            {
                if(site.owner!=player||!site.Alive||!site.Complete||site.def.id!=path.building)continue;
                source=site.id;
                if(++count==3)break;
            }
            return count*(p.age>=5?.8f:.5f);
        }

        // Settle whole seconds against the match clock. There is no extra timer to drift on restore.
        void TickDevelopmentIncome(float previous)
        {
            int seconds=Mathf.FloorToInt(Time)-Mathf.FloorToInt(previous);
            if(seconds<=0)return;
            foreach(var p in Players)
            {
                if(p.age<4||!IsPlayerActive(p.id))continue;
                float amount=seconds*DevelopmentRate(p.id,out int source);
                if(amount<=0)continue;
                var path=DevelopmentFor(p.civilization);
                var credit=ResourceCost(path.output,amount);
                p.resources+=credit;p.passiveIncome+=credit;
                Emit("DevelopmentIncome",p.id,source,path.output.ToString(),amount);
            }
        }

        // This modifies only the attacker's listed units and only the actual target of this strike.
        public float DoctrineAttackBonus(EntityState unit,EntityState target)
        {
            var p=P(unit.owner);
            if(p==null||p.age<4||target==null||!unit.Military)return 0;
            var path=DevelopmentFor(p.civilization);
            if(path==null||!p.technologies.Contains(path.military)||!Applies(Rules.Tech(path.military),unit))return 0;
            bool active=path.focus switch
            {
                BattleFocus.Defense=>(unit.position-OpeningTownPosition(p.id)).sqrMagnitude<=26*26,
                BattleFocus.Expedition=>(unit.position-OpeningTownPosition(p.id)).sqrMagnitude>=48*48,
                BattleFocus.Siege=>target.def.kind==EntityKind.Building,
                BattleFocus.Cavalry=>(target.def.tags&Tags.Cavalry)!=0,
                BattleFocus.Infantry=>(target.def.tags&Tags.Infantry)!=0,
                BattleFocus.Artillery=>(target.def.tags&Tags.Artillery)!=0,
                _=>false
            };
            return active?(p.age>=5?.25f:.15f):0;
        }

        public TechDef PreferredDevelopment(int player,bool commerce)
        {
            var p=Players[player];var path=DevelopmentFor(p.civilization);
            if(p.age<3||path==null||p.technologies.Contains(path.economy)||p.technologies.Contains(path.military))return null;
            var doctrine=Rules.Tech(path.military);
            if(doctrine==null)return null;
            int troops=0,sites=0;
            foreach(var e in Entities)
            {
                if(!e.Alive||!e.Complete||e.owner!=player)continue;
                if(e.def.id==path.building)sites++;
                if(e.Military&&Applies(doctrine,e))troops++;
            }
            return !commerce&&troops>=Mathf.Max(2,sites*2)?doctrine:Rules.Tech(path.economy);
        }
    }
}
