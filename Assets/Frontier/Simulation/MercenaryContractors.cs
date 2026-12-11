using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        const string ContractorPrefix = "mercenary_contractor_";
        const string CharteredCompanyPrefix = "charter_mercenary_";
        public const string ImperialMercenaryContract = "imperial_mercenary_contract";
        public const string Harquebusier = CharteredCompanyPrefix + "harquebusier";
        public const string ContractFusilier = CharteredCompanyPrefix + "fusilier";
        public const string Elmetto = CharteredCompanyPrefix + "elmetto";
        public const string BarbaryCorsair = CharteredCompanyPrefix + "corsair";
        public const string Mameluke = CharteredCompanyPrefix + "mameluke";
        public const string Ronin = CharteredCompanyPrefix + "ronin";
        public const string ContractBombard = CharteredCompanyPrefix + "bombard";
        public const string MountedRifleman = CharteredCompanyPrefix + "mounted_rifleman";
        public const string RoyalHorseman = CharteredCompanyPrefix + "royal_horseman";
        public const string ArmoredPistoleer = CharteredCompanyPrefix + "armored_pistoleer";
        public const string ContractCannoneer = CharteredCompanyPrefix + "cannoneer";
        public const string Gallowglass = CharteredCompanyPrefix + "gallowglass";

        public static string FortressMercenaryContract(string civilization) => ContractorPrefix + civilization;
        public static bool IsCharteredCompany(string id) => id?.StartsWith(CharteredCompanyPrefix,StringComparison.Ordinal)==true;

        static bool HasMercenaryLicense(RuleCatalog rules,string civilization,ICollection<string> techs,string unit,string producer=null)
        {
            string license=FortressMercenaryContract(civilization);
            if(!techs.Contains(license))return false;
            foreach(var charter in rules.productionCharters??Array.Empty<ProductionCharterDef>())
                if(charter!=null&&charter.technology==license&&charter.unit==unit&&(producer==null||charter.producer==producer))return true;
            return false;
        }

        static bool IsContractTrainingOffer(RuleCatalog rules,string civilization,ICollection<string> techs,
            string unit,string producer,string map,string[] draw)
        {
            if(producer==null)return false;
            if(producer==ContractProducer(civilization,unit)&&IsSavedContractOffer(rules,unit,producer,map,draw,
                techs.Contains(EmbassyArmsTrade)))return true;
            return HasMercenaryLicense(rules,civilization,techs,unit,producer);
        }

        public bool IsContractTrainingOffer(int player,string producer,string unit)
        {
            var state=Players[player];
            return IsContractTrainingOffer(Rules,state.civilization,state.technologies,unit,producer,MapId,publicContracts);
        }

        public bool AgeChoiceRewardAvailable(int player,AgeChoiceDef choice,EntityDef definition)
        {
            if(EntityAvailable(player,definition))return true;
            if(definition==null||choice.civilization!=Players[player].civilization)return false;
            return definition.id==MoroccanMosqueWagon&&MoroccanBookExperience(choice)>0||
                definition.id==HausaArsenalWagon&&choice.tech==HausaBritishCharter||
                definition.id==MountedRifleman&&choice.tech==FortressMercenaryContract(choice.civilization)||
                definition.id==RoyalHorseman&&choice.tech==ImperialMercenaryContract;
        }

        static bool IsMercenaryContractAgeChoice(string id)=>id?.StartsWith(ContractorPrefix,StringComparison.Ordinal)==true;

        static bool ValidMercenaryAdvancement(RuleCatalog rules,string civilization,int age,string technology)
        {
            if(technology!=ImperialMercenaryContract&&!IsMercenaryContractAgeChoice(technology))return true;
            return Array.Exists(rules.ageChoices,choice=>choice.tech==technology&&choice.civilization==civilization&&choice.age<=age);
        }

        static float MercenaryImperialPenalty(TechDef technology,EntityDef unit) =>
            technology.id==ImperialMercenaryContract&&unit.age>=4?.15f:0;

        internal static bool RemoveMercenaryContractorRules(RuleCatalog rules)
        {
            if(rules.Tech(ImperialMercenaryContract)==null)return false;
            bool ContractorTech(string id)=>id==ImperialMercenaryContract||IsMercenaryContractAgeChoice(id);
            rules.entities=Array.FindAll(rules.entities,unit=>!IsCharteredCompany(unit.id));
            rules.techs=Array.FindAll(rules.techs,tech=>!ContractorTech(tech.id));
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>!ContractorTech(choice.tech));
            rules.productionCharters=Array.FindAll(rules.productionCharters,charter=>!ContractorTech(charter.technology));
            return true;
        }
    }
}
