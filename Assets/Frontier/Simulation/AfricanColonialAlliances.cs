using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        const string ColonialAlliancePrefix="african_colonial_";
        public const string AkanCharter=ColonialAlliancePrefix+"akan";
        public const string BerberCharter=ColonialAlliancePrefix+"berber";
        public const string HausaCharter=ColonialAlliancePrefix+"hausa";
        public const string MoroccanCharter=ColonialAlliancePrefix+"moroccan";
        public const string JesuitCharter=ColonialAlliancePrefix+"jesuit";
        public const string PortugueseCharter=ColonialAlliancePrefix+"portuguese";
        public const string SomaliCharter=ColonialAlliancePrefix+"somali";
        public const string EmbassyBuilder=ColonialAlliancePrefix+"embassy_builder";
        public const string HausaBuilder=ColonialAlliancePrefix+"hausa_builder";
        public const string JesuitBuilder=ColonialAlliancePrefix+"jesuit_builder";
        public const string AkanMining=ColonialAlliancePrefix+"akan_mining";
        public const string BerberCaravans=ColonialAlliancePrefix+"berber_caravans";
        public const string KanoScholarships=ColonialAlliancePrefix+"kano_scholarships";
        public const string MoroccanDrill=ColonialAlliancePrefix+"moroccan_drill";
        public const string JesuitSchools=ColonialAlliancePrefix+"jesuit_schools";
        public const string PortuguesePowder=ColonialAlliancePrefix+"portuguese_powder";
        public const string SomaliRunners=ColonialAlliancePrefix+"somali_runners";

        static readonly int[] AllianceInfluenceTokens={100,100,100};

        public static int AllianceInfluenceReward(string technology)
            =>YorubaTokens(technology) is int[] tokens?tokens.Length*500:
                technology is AkanCharter or BerberCharter or SomaliCharter?300:0;

        public static int AllianceExperienceReward(string technology)
            =>technology is JesuitCharter or MoroccanCharter?400:0;

        static bool IsColonialCharter(string technology)=>technology is AkanCharter or BerberCharter or HausaCharter or
            MoroccanCharter or JesuitCharter or PortugueseCharter or SomaliCharter;

        internal static bool IsColonialResearch(string technology)=>technology is AkanMining or BerberCaravans or KanoScholarships or
            MoroccanDrill or JesuitSchools or PortuguesePowder or SomaliRunners;

        static bool HasAlliance(ICollection<string> technologies,string alliance)
        {
            if(technologies.Contains(alliance))return true;
            return alliance switch
            {
                HausaHomeCharter=>technologies.Contains(HausaCharter),
                HausaMoroccanAlliance=>technologies.Contains(MoroccanCharter),
                HausaAkanAlliance=>technologies.Contains(AkanCharter),
                HausaBerberAlliance=>technologies.Contains(BerberCharter),
                EthiopianJesuitAlliance=>technologies.Contains(JesuitCharter)||technologies.Contains(PortugueseCharter),
                EthiopianSomaliAlliance=>technologies.Contains(SomaliCharter),
                _=>false
            };
        }

        static bool AlreadyChosenAlliance(ICollection<string> technologies,AgeChoiceDef choice)=>choice?.id switch
        {
            string id when SonghaiAgeChoice(id)=>technologies.Contains(SonghaiCharter),
            _ when YorubaAllianceTech(choice?.tech)=>technologies.Contains(YorubaCharter),
            _ when choice?.tech==FulaniCharter=>technologies.Contains(FulaniCharter),
            _ when choice?.tech==HausaAkanAlliance=>HasAlliance(technologies,HausaAkanAlliance),
            _ when choice?.tech==HausaBerberAlliance=>HasAlliance(technologies,HausaBerberAlliance),
            _ when choice?.tech==HausaHomeCharter=>HasAlliance(technologies,HausaHomeCharter),
            _ when choice?.tech==HausaBritishCharter=>technologies.Contains(HausaBritishCharter),
            _ when choice?.tech is MoroccanCharter or HausaMoroccanAlliance||choice?.id=="hausa_moroccan_alliance_4"
                =>HasAlliance(technologies,HausaMoroccanAlliance),
            "ethiopian_jesuit_alliance_3"=>technologies.Contains(JesuitCharter),
            "ethiopian_somali_alliance_3"=>technologies.Contains(SomaliCharter),
            _=>false
        };

        static bool EmbassyCharter(ICollection<string> technologies)=>HasAlliance(technologies,HausaAkanAlliance)||
            HasAlliance(technologies,HausaBerberAlliance)||technologies.Contains(SomaliCharter)||technologies.Contains(YorubaCharter);

        public static string AllianceBuilderProject(string unit)=>unit switch
        {
            EmbassyBuilder=>NativeEmbassy,
            AkanProspector=>"mine",
            BerberSaltCamel=>BerberSaltMine,
            HausaBuilder=>HausaUniversity,
            JesuitBuilder=>"church",
            MoroccanMosqueWagon=>HausaMosque,
            HausaArsenalWagon=>HausaArsenal,
            MoroccanTowerBuilder=>"tower",
            _=>null
        };

        private static string[] AllianceBuilderProjects(string unit)=>unit switch
        {
            KingdomBuilder=>KingdomProjects,
            HausaBuilder=>HausaBuilderProjects,
            SonghaiCampBuilder=>SonghaiCampProjects,
            _=>null
        };

        private static bool AllianceEmbassyRecruit(string unit)=>unit is HausaAkanMusketeer or HausaBerberCamel or BerberNomad||YorubaUnit(unit);

        public static bool IsAllianceBuilder(string unit)=>AllianceBuilderProjects(unit)!=null||AllianceBuilderProject(unit)!=null;

        public static bool AllianceBuilderCanPlace(string unit,string building)
            =>building!=null&&(AllianceBuilderProjects(unit) is string[] projects?
                Array.IndexOf(projects,building)>=0:AllianceBuilderProject(unit)==building);

        // Existing Hausa Builder orders use selection zero for a University.
        private static int AllianceProjectBase(string unit)=>unit==HausaBuilder?0:1;

        private static int AllianceProjectSelection(string unit,string building)
            =>AllianceBuilderProjects(unit) is string[] projects?Array.IndexOf(projects,building)+AllianceProjectBase(unit):0;

        private static string AllianceOrderProject(string unit,int selection)
        {
            if(AllianceBuilderProjects(unit) is not string[] projects)
                return selection==0?AllianceBuilderProject(unit):null;
            int index=selection-AllianceProjectBase(unit);
            return index>=0&&index<projects.Length?projects[index]:null;
        }

        internal string AllianceDeploymentProject(EntityState builder)
            =>builder.orders.Count>0&&builder.orders.Peek().kind==OrderKind.DeployAlliance?
                AllianceOrderProject(builder.def.id,builder.orders.Peek().target):null;

        static bool ValidAllianceFoundation(RuleCatalog rules,string building,PlayerSnapshot owner)
        {
            if(rules.Entity(KingdomBuilder)!=null&&AllianceBuilderCanPlace(KingdomBuilder,building)&&
                owner.state.age>=2&&CanReceiveKingdomBuilder(owner.state.civilization,owner.technologies))return true;
            if(rules.Entity(SonghaiCampBuilder)!=null&&AllianceBuilderCanPlace(SonghaiCampBuilder,building)&&
                owner.state.age>=2&&CanReceiveAllianceBuilder(SonghaiCampBuilder,owner.state.civilization,owner.technologies))return true;
            if(rules.Entity(HausaBuilder)!=null&&AllianceBuilderCanPlace(HausaBuilder,building)&&
                CanReceiveAllianceBuilder(HausaBuilder,owner.state.civilization,owner.technologies)&&
                HausaBuilderMayPlace(owner.technologies,building))return true;
            string unit=building switch {NativeEmbassy=>EmbassyBuilder,"church"=>JesuitBuilder,HausaMosque=>MoroccanMosqueWagon,HausaArsenal=>HausaArsenalWagon,"tower"=>MoroccanTowerBuilder,_=>null};
            return unit!=null&&rules.Entity(unit)!=null&&CanReceiveAllianceBuilder(unit,owner.state.civilization,owner.technologies);
        }

        static bool CanReceiveAllianceBuilder(string unit,string civilization,ICollection<string> technologies)=>unit switch
        {
            EmbassyBuilder when civilization==Hausa=>HasAlliance(technologies,HausaAkanAlliance)||HasAlliance(technologies,HausaBerberAlliance),
            BerberSaltCamel=>civilization==Hausa&&HasAlliance(technologies,HausaBerberAlliance),
            AkanProspector=>civilization==Hausa&&HasAlliance(technologies,HausaAkanAlliance)&&technologies.Contains(AkanGoldEconomy),
            EmbassyBuilder when civilization==Ethiopian=>technologies.Contains(SomaliCharter),
            HausaBuilder=>civilization==Hausa&&(HasAlliance(technologies,HausaHomeCharter)||technologies.Contains(TimbuktuUniversity)),
            JesuitBuilder=>civilization==Ethiopian&&technologies.Contains(JesuitCharter),
            MoroccanMosqueWagon=>civilization==Hausa&&HasAlliance(technologies,HausaMoroccanAlliance),
            HausaArsenalWagon=>civilization==Hausa&&technologies.Contains(HausaBritishCharter),
            MoroccanTowerBuilder=>civilization==Hausa&&HasAlliance(technologies,HausaMoroccanAlliance)&&technologies.Contains(ArmaGarrisons),
            KingdomBuilder=>CanReceiveKingdomBuilder(civilization,technologies),
            SonghaiCampBuilder=>civilization==Hausa&&technologies.Contains(SonghaiCharter),
            _=>false
        };

        public string AllianceBuilderDeploymentReason(int player,Vector2 point,int builderId,string building=null)
        {
            var builder=Get(builderId);
            var leader=P(player);
            string project=building??AllianceBuilderProject(builder?.def.id);
            if(builder==null||leader==null||builder.owner!=player||!AllianceBuilderCanPlace(builder.def.id,project)||
                builder.def.id is (KingdomBuilder or SonghaiCampBuilder)&&leader.age<2||
                !CanReceiveAllianceBuilder(builder.def.id,leader.civilization,leader.technologies)||!CanConstruct(builder,project))
                return "Select an eligible builder and construction project";
            string reason=CanBuild(player,project,point,true);
            return reason!=""?reason:WagonSiteReservationReason(player,point,builderId,project,OrderKind.DeployAlliance);
        }

        private bool TryDeliverAllianceInfluence(PlayerState player,RewardJob reward)
        {
            if(AllianceInfluenceReward(reward.technology)==0)return false;
            var receiver=FindReceiver(player.id);
            if(receiver==null)
            {reward.waiting="Alliance tokens need a completed land receiver";return true;}
            if(!SpawnCrates(player.id,receiver.position,default,deliveryReceiver:receiver,influenceTokens:YorubaTokens(reward.technology)??AllianceInfluenceTokens))
            {reward.waiting="Alliance token landing area blocked";return true;}
            player.rewards.Remove(reward);
            Emit("AllianceInfluenceDelivered",player.id,receiver.id,reward.technology,AllianceInfluenceReward(reward.technology));
            return true;
        }

        internal static bool RemoveColonialAllianceRules(RuleCatalog rules)
        {
            if(rules.Tech(AkanCharter)==null)return false;
            bool Added(string id)=>id?.StartsWith(ColonialAlliancePrefix,StringComparison.Ordinal)==true;
            rules.entities=Array.FindAll(rules.entities,unit=>!Added(unit.id));
            rules.techs=Array.FindAll(rules.techs,tech=>!Added(tech.id));
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>!Added(choice.id));
            rules.productionCharters=Array.FindAll(rules.productionCharters,charter=>!Added(charter.technology));
            return true;
        }
    }
}
