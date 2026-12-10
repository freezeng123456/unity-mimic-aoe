using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string PortugueseCrossbowman = "portuguese_crossbowman";
        public const string PortugueseOrdinanceRifleman = "portuguese_ordinance_rifleman";
        public const string PortugueseTordesillas = "portuguese_tordesillas";
        public const string PortugueseTordesillasCard = "card_portuguese_tordesillas";
        public const string PortugueseOrdenanca = "portuguese_ordenanca";
        public const string PortugueseCrossbowShipment = "portuguese_crossbowmen_2";
        public const string PortugueseCrossbowVeteran = "portuguese_veteran_crossbowmen";
        public const string PortugueseCrossbowGuard = "portuguese_order_besteiros";
        public const string PortugueseCrossbowImperial = "portuguese_imperial_besteiros";

        private static readonly string[] OrdenancaGrants =
            { "veteran_pike", GuardPike, PortugueseCrossbowVeteran, PortugueseCrossbowGuard };

        public bool HasPortugueseTordesillas(int player)
            => P(player) is PlayerState state && state.civilization==Portuguese && state.technologies.Contains(PortugueseTordesillas);

        public bool HasPortugueseOrdenanca(int player)
            => P(player) is PlayerState state && state.civilization==Portuguese && state.technologies.Contains(PortugueseOrdenanca);

        private float PortugueseInfantryTrainingTimeFactor(int player,EntityDef unit)
            => (unit.id is "pike" or PortugueseCrossbowman or PortugueseOrdinanceRifleman)&&HasPortugueseOrdenanca(player)?.7f:1;

        private void CompletePortugueseOrdenanca(PlayerState player)
        {
            foreach(var tech in OrdenancaGrants)ApplyTechnology(player.id,tech);
            RefundSupersededResearch(player,"Granted by Ordenança",OrdenancaGrants);
            var rifleman=Rules.Entity(PortugueseOrdinanceRifleman);
            int converted=0;
            foreach(var unit in Entities)
            {
                if(!unit.Alive||unit.owner!=player.id||unit.def.id!=PortugueseCrossbowman)continue;
                float healthFraction=Mathf.Clamp01(unit.hp/MaxHp(unit));
                unit.def=rifleman;
                unit.hp=MaxHp(unit)*healthFraction;
                unit.fireAt=-1;
                unit.shotMelee=false;
                converted++;
            }
            Emit("PortugueseOrdenancaConverted",player.id,0,"Crossbowmen equipped with rifles",converted);
        }

        private static bool PortugueseInfantryResearch(string id)
            => id is PortugueseOrdenanca or PortugueseCrossbowVeteran or PortugueseCrossbowGuard or PortugueseCrossbowImperial;

        private static bool ValidPortugueseOrdenancaPlayer(RuleCatalog rules,PlayerSnapshot player)
        {
            var state=player.state;
            var technologies=player.technologies;
            bool treaty=Array.IndexOf(technologies,PortugueseTordesillas)>=0;
            bool reform=Array.IndexOf(technologies,PortugueseOrdenanca)>=0;
            if(treaty&&(state.civilization!=Portuguese||state.age<2||
                Array.IndexOf(player.sentCards,PortugueseTordesillasCard)<0||
                Array.Exists(player.shipments,job=>job?.card==PortugueseTordesillasCard)))return false;
            if(reform&&(!treaty||state.age<4||Array.Exists(OrdenancaGrants,id=>Array.IndexOf(technologies,id)<0)))return false;
            foreach(var id in technologies)
            {
                if(!PortugueseInfantryResearch(id))continue;
                var definition=rules.Tech(id);
                if(definition==null||state.civilization!=Portuguese||state.age<definition.age||
                    !string.IsNullOrEmpty(definition.requires)&&Array.IndexOf(technologies,definition.requires)<0)return false;
            }
            return true;
        }

        private static bool ValidPortugueseInfantryResearchReceipt(TechDef technology,PlayerSnapshot player,ProductionJob job)
            => player.state.civilization==Portuguese&&player.state.age>=technology.age&&job.count==1&&job.population==0&&
                job.paidInfluence==0&&job.choice==""&&job.elapsed<job.duration&&job.duration==technology.time&&
                job.paid.Equals(technology.cost)&&Array.IndexOf(player.technologies,technology.id)<0&&
                (string.IsNullOrEmpty(technology.requires)||Array.IndexOf(player.technologies,technology.requires)>=0);

        internal static bool RemovePortugueseOrdenancaRules(RuleCatalog rules)
        {
            if(rules.Tech(PortugueseTordesillas)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id is not (PortugueseCrossbowman or PortugueseOrdinanceRifleman));
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=PortugueseTordesillas&&!PortugueseInfantryResearch(tech.id));
            rules.cards=Array.FindAll(rules.cards,card=>card.id is not (PortugueseTordesillasCard or PortugueseCrossbowShipment));
            return true;
        }
    }
}
