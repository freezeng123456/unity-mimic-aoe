using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        public const string SpanishPapalGuardAge = "spanish_papal_guard_4";
        public const string SpanishPapalGuard = "spanish_papal_guard";
        public const string SpanishGuardCrossbowmen = "spanish_guard_crossbowmen";
        public const string SpanishImperialCrossbowmen = "spanish_imperial_crossbowmen";
        public const string SpanishCrossbowCompany = "spanish_crossbow_company_4";
        public const string GuardPike = "guard_pike";

        public bool HasSpanishPapalGuard(int player) => P(player) is PlayerState state &&
            state.civilization == Spanish && state.age >= 4 && state.technologies.Contains(SpanishPapalGuard);

        private static bool PapalCrossbowResearch(string technology)
            => technology is SpanishGuardCrossbowmen or SpanishImperialCrossbowmen;

        private static bool SpanishTercioResearch(RuleCatalog rules, string civilization, string technology)
            => civilization == Spanish && technology == GuardPike && rules.Tech(SpanishPapalGuard) != null;

        private float SpanishTercioBonus(EntityState unit)
            => unit.def.id == "pike" && P(unit.owner) is PlayerState state &&
                state.technologies.Contains(GuardPike) && SpanishTercioResearch(Rules,state.civilization,GuardPike) ? .1f : 0;

        private static Cost SpanishTercioCost(ICollection<string> technologies)
        {
            float price = technologies.Contains(SpanishPapalGuard) ? 300 : 750;
            return new Cost(0,price,price);
        }

        public float ResearchSeconds(TechDef technology,int player)
            => SpanishTercioResearch(Rules,P(player)?.civilization,technology.id) ? 15 : technology.time;

        internal static string SpanishInfantryRankName(EntityDef unit,PlayerState player)
        {
            if(unit==null||player?.civilization!=Spanish)return null;
            if(unit.id=="pike"&&player.technologies.Contains(GuardPike))
                return player.technologies.Contains("imperial_pike")?"Imperial Tercio":"Tercio";
            if(unit.id==SpanishCrossbowman&&player.technologies.Contains(SpanishGuardCrossbowmen))
                return player.technologies.Contains(SpanishImperialCrossbowmen)?"Imperial Crossbowmen":"Guard Crossbowmen";
            return null;
        }

        private static bool ValidPapalGuardTechnologies(PlayerSnapshot player)
        {
            var techs=player.technologies;
            bool policy=Array.IndexOf(techs,SpanishPapalGuard)>=0;
            bool guard=Array.IndexOf(techs,SpanishGuardCrossbowmen)>=0;
            bool imperial=Array.IndexOf(techs,SpanishImperialCrossbowmen)>=0;
            return (!policy||player.state.civilization==Spanish&&player.state.age>=4)&&
                (!guard||policy&&Array.IndexOf(techs,SpanishVeteranCrossbowmen)>=0)&&
                (!imperial||guard&&player.state.age>=5);
        }

        private static bool ValidSpanishInfantryResearchReceipt(TechDef technology,PlayerSnapshot player,ProductionJob job)
        {
            var techs=player.technologies;
            if(player.state.civilization!=Spanish||player.state.age<technology.age||job.count!=1||job.population!=0||
                job.paidInfluence!=0||job.choice!=""||job.elapsed>=job.duration||
                Array.IndexOf(techs,technology.requires)<0||Array.IndexOf(techs,technology.id)>=0) return false;
            bool policy=Array.IndexOf(techs,SpanishPapalGuard)>=0;
            if(PapalCrossbowResearch(technology.id))
                return policy&&job.paid.Equals(technology.cost)&&job.duration==technology.time;
            // A paid pike order saved before this route existed can finish or refund its original receipt.
            return job.duration==15&&job.paid.Equals(SpanishTercioCost(techs))||
                !policy&&job.duration==technology.time&&job.paid.Equals(technology.cost);
        }

        internal static bool RemoveSpanishPapalGuardRules(RuleCatalog rules)
        {
            if(rules.Tech(SpanishPapalGuard)==null)return false;
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id is not (SpanishPapalGuard or SpanishGuardCrossbowmen or SpanishImperialCrossbowmen));
            rules.cards=Array.FindAll(rules.cards,card=>card.id!=SpanishCrossbowCompany);
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>choice.id!=SpanishPapalGuardAge);
            return true;
        }
    }

    public sealed partial class SkirmishAI
    {
        private static readonly string[] SpanishGuardResearch =
        {
            World.SpanishGuardCrossbowmen,World.SpanishVeteranCrossbowmen,World.GuardPike,"veteran_pike"
        };

        private bool TryResearchSpanishGuard(EntityState barracks,Cost reserve)
        {
            foreach(var id in SpanishGuardResearch)
            {
                var tech=world.Rules.Tech(id);
                if(tech==null||world.UnitCountIncludingProduction(player,tech.units[0])<4||
                    world.ProductionReason(player,barracks,id,research:true)!="")continue;
                var price=world.ResearchCost(tech,player);
                if(!price.Equals(new Cost())&&!CanSpend(price,reserve,id))continue;
                if(Send(new GameCommand{kind=CommandKind.Research,actors=new[]{barracks.id},item=id}).accepted)return true;
            }
            return false;
        }
    }
}
