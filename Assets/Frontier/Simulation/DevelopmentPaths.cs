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
            public readonly string partner,lead,escort;
            public readonly int leadCount,escortCount;
            public readonly ResourceKind bonus;
            internal Development(string civilization,string building,ResourceKind output,BattleFocus focus,
                string partner,ResourceKind bonus,string lead,int leadCount,string escort,int escortCount)
            {
                economy="prosperity_"+civilization;military="doctrine_"+civilization;
                this.building=building;this.output=output;this.focus=focus;
                this.partner=partner;this.bonus=bonus;
                this.lead=lead;this.leadCount=leadCount;this.escort=escort;this.escortCount=escortCount;
            }
        }

        static readonly Dictionary<string,Development> developments=new Dictionary<string,Development>
        {
            ["coast"]=new Development("coast","house",ResourceKind.Food,BattleFocus.Defense,
                "market",ResourceKind.Coin,"longbow",4,"pike",2),
            ["river"]=new Development("river","bank",ResourceKind.Wood,BattleFocus.Cavalry,
                "trade_post",ResourceKind.Food,"carabineer",2,"halberdier",3),
            ["france"]=new Development("france","trade_post",ResourceKind.Coin,BattleFocus.Expedition,
                "market",ResourceKind.Wood,"cuirassier",2,"skirmisher",3),
            ["ottoman"]=new Development("ottoman","mosque",ResourceKind.Food,BattleFocus.Siege,
                "market",ResourceKind.Coin,"janissary",4,"abus",2),
            ["wayfarer"]=new Development("wayfarer","waystation",ResourceKind.Coin,BattleFocus.Expedition,
                "stable",ResourceKind.Food,"outrider",3,"escort",2),
            ["highland"]=new Development("highland","workshop",ResourceKind.Wood,BattleFocus.Artillery,
                "trade_post",ResourceKind.Coin,"culverin",1,"shield_guard",4),
            ["portuguese"]=new Development("portuguese","town",ResourceKind.Wood,BattleFocus.Defense,
                "dock",ResourceKind.Coin,"organ_gun",1,"cassador",4),
            ["spanish"]=new Development("spanish","church",ResourceKind.Food,BattleFocus.Infantry,
                "trade_post",ResourceKind.Wood,"lancer",2,"rodelero",4),
            ["german"]=new Development("german","stable",ResourceKind.Food,BattleFocus.Artillery,
                "market",ResourceKind.Wood,"war_wagon",1,"uhlan",3),
            ["swedish"]=new Development("swedish","torp",ResourceKind.Coin,BattleFocus.Cavalry,
                "market",ResourceKind.Food,"leather_cannon",1,"carolean",4),
            ["japanese"]=new Development("japanese","shrine",ResourceKind.Wood,BattleFocus.Defense,
                "market",ResourceKind.Food,"samurai",2,"ashigaru",4),
            ["chinese"]=new Development("chinese","village",ResourceKind.Food,BattleFocus.Infantry,
                "trade_post",ResourceKind.Coin,"changdao_swordsman",3,"arquebusier",4),
            ["indian"]=new Development("indian","caravanserai",ResourceKind.Coin,BattleFocus.Expedition,
                "market",ResourceKind.Wood,"gurkha",4,"sepoy",3),
            ["russia"]=new Development("russia","blockhouse",ResourceKind.Wood,BattleFocus.Expedition,
                "stable",ResourceKind.Food,"cossack",2,"strelet",5),
            ["hausa"]=new Development("hausa","hausa_livestock_market",ResourceKind.Food,BattleFocus.Cavalry,
                "trade_post",ResourceKind.Coin,"lifidi_knight",2,"fulani_archer",3),
            ["ethiopia"]=new Development("ethiopia","mountain_monastery",ResourceKind.Wood,BattleFocus.Defense,
                "market",ResourceKind.Coin,"shotel_warrior",3,"gascenya",3),
            ["inca"]=new Development("inca","inca_tambo",ResourceKind.Coin,BattleFocus.Siege,
                "market",ResourceKind.Food,"inca_maulguard",2,"inca_cord_thrower",4),
            ["haudenosaunee"]=new Development("haudenosaunee","haud_longhouse",ResourceKind.Food,BattleFocus.Defense,
                "trade_post",ResourceKind.Wood,"haud_woodland_marksman",3,"haud_forest_archer",3),
            ["aztec"]=new Development("aztec","aztec_chinampa",ResourceKind.Wood,BattleFocus.Siege,
                "market",ResourceKind.Food,"aztec_embankment_sapper",2,"aztec_causeway_guard",4),
            ["italian"]=new Development("italian","italian_loggia",ResourceKind.Wood,BattleFocus.Cavalry,
                "trade_post",ResourceKind.Coin,"italian_billman",4,"skirmisher",3),
            ["malta"]=new Development("malta","malta_relief_hall",ResourceKind.Food,BattleFocus.Defense,
                "dock",ResourceKind.Wood,"malta_warden",4,"malta_surgeon",1),
            ["lakota"]=new Development("lakota","lakota_teepee",ResourceKind.Wood,BattleFocus.Artillery,
                "trade_post",ResourceKind.Food,"lakota_axe_rider",2,"lakota_bow_rider",3),
            ["usa"]=new Development("usa","usa_federal_armory",ResourceKind.Coin,BattleFocus.Expedition,
                "market",ResourceKind.Wood,"usa_regular",4,"usa_long_rifle",2),
            ["mexico"]=new Development("mexico","mx_hacienda",ResourceKind.Coin,BattleFocus.Infantry,
                "stable",ResourceKind.Food,"mx_vaquero",2,"mx_guard",4),
            ["denmark"]=new Development("denmark","dk_customs_house",ResourceKind.Coin,BattleFocus.Defense,
                "dock",ResourceKind.Wood,"dk_strait_guard",4,"dk_fjord_ranger",2),
            ["poland"]=new Development("poland","pl_folwark",ResourceKind.Wood,BattleFocus.Infantry,
                "stable",ResourceKind.Food,"pl_winged_lancer",2,"pl_foot_rifle",3),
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

        public TechDef PreferredDevelopment(int player,bool commerce,bool enteringThirdAge=false)
        {
            var p=Players[player];var path=DevelopmentFor(p.civilization);
            if((p.age<3&&!(enteringThirdAge&&p.age==2))||path==null||
                p.technologies.Contains(path.economy)||p.technologies.Contains(path.military)||
                TechnologyQueued(player,path.economy)||TechnologyQueued(player,path.military))return null;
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
