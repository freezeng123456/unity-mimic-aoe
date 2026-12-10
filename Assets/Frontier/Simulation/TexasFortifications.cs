using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string TexasAlamoCard="mx_texas_alamo";
        public const string TexasAlamoPermit="mx_texas_alamo_permit";
        public const string TexasGonzalesCard="mx_texas_gonzales_guns";
        public const string TexasNapoleonGun="mx_texas_napoleon_gun";
        public const float TexasNapoleonCaseRange=11.5f;
        private const float TexasNapoleonCaseDamage=7.5f;
        private const float TexasNapoleonCaseSplash=3f;

        public int TexasAlamoDefenders(EntityState building)
        {
            if(building==null||!building.Complete||building.def.kind!=EntityKind.Building||!HasTexasRevolt(building.owner)||
                !P(building.owner).technologies.Contains(TexasAlamoPermit))return 0;
            var cost=building.def.cost;
            if(cost.Equals(default(Cost)))cost=building.def.repairCost;
            return Mathf.CeilToInt((cost.food+cost.wood+cost.coin)*.015f);
        }

        private void MusterTexasAlamo(EntityState building,int killer)
        {
            if(!AreEnemies(building.owner,killer)||!IsPlayerActive(building.owner))return;
            int count=TexasAlamoDefenders(building);
            if(count==0)return;
            var unit=TownLevyUnit(building.owner);
            var owner=P(building.owner);
            int headroom=Mathf.Max(0,Rules.populationLimit-owner.usedPopulation-owner.reservedPopulation);
            count=Mathf.Min(count,headroom/PopulationCost(building.owner,unit));
            if(count==0)return;
            FindSpawnPositions(building,count,unit.radius,out var positions,null,0,sameDryLand:true);
            if(positions.Count==0)return;

            int first=0;
            foreach(var point in positions)
            {
                var defender=Spawn(unit.id,building.owner,point);
                if(first==0)first=defender.id;
            }
            Emit("TexasAlamoMustered",building.owner,building.id,unit.id,positions.Count,first);
        }

        private static bool TexasGunSite(EntityState building,int player)=>
            building.Alive&&building.Complete&&building.owner==player&&building.def.id is "town" or IndependenceFort;

        private int TexasGunCargoCount(int player)
        {
            int count=0;
            foreach(var building in Entities)if(TexasGunSite(building,player))count++;
            return count;
        }

        private bool FindTexasGunLanding(int player,EntityDef gun,out EntityState receiver,out List<Vector2> positions)
        {
            receiver=null;
            positions=new List<Vector2>();
            foreach(var site in Entities)
            {
                if(!TexasGunSite(site,player))continue;
                receiver??=site;
                if(!FindSpawnPositions(site,1,gun.radius,out var landing,positions,gun.radius,sameDryLand:true))
                    return false;
                positions.Add(landing[0]);
            }
            return receiver!=null;
        }

        private static float TexasNapoleonCaseMultiplier(EntityDef target)=>
            (target.tags&(Tags.Cavalry|Tags.HeavyCavalry|Tags.LightCavalry))!=0?.5f:1f;

        internal static bool RemoveTexasFortificationRules(RuleCatalog rules)
        {
            if(rules.Card(TexasAlamoCard)==null)return false;
            rules.cards=Array.FindAll(rules.cards,card=>card.id is not (TexasAlamoCard or TexasGonzalesCard));
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=TexasAlamoPermit);
            rules.entities=Array.FindAll(rules.entities,entity=>entity.id!=TexasNapoleonGun);
            var route=Array.Find(rules.revolutions,revolt=>revolt.id==TexasRevolt);
            route.cards=Array.FindAll(route.cards,id=>id is not (TexasAlamoCard or TexasGonzalesCard));
            return true;
        }
    }
}
