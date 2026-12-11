using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string YorubaCharter="hausa_yoruba_charter";
        public const string YorubaImperialCharter="hausa_yoruba_imperial_charter";
        public const string YorubaLegionary="hausa_yoruba_legionary";
        public const string YorubaEsoRider="hausa_yoruba_eso_rider";
        public const string YorubaWrestling="hausa_yoruba_wrestling";
        public const string YorubaTwins="hausa_yoruba_twins";
        private static readonly int[] YorubaIndustrialTokens={500,500};
        private static readonly int[] YorubaImperialTokens={500,500,500,500};

        internal static bool YorubaUnit(string unit)=>unit is YorubaLegionary or YorubaEsoRider;
        private static bool YorubaResearch(string tech)=>tech is YorubaWrestling or YorubaTwins;
        public static bool YorubaAllianceTech(string tech)=>tech is YorubaCharter or YorubaImperialCharter;
        public bool HasYorubaAlliance(int player)=>P(player) is PlayerState owner&&owner.civilization==Hausa&&
            owner.age>=4&&owner.technologies.Contains(YorubaCharter);

        private static int[] YorubaTokens(string tech)=>tech switch
        {
            YorubaCharter=>YorubaIndustrialTokens,
            YorubaImperialCharter=>YorubaImperialTokens,
            _=>null
        };

        private bool HasYorubaWrestling(EntityState unit)=>
            unit.def.id is (YorubaEsoRider or LeviedGunner)&&P(unit.owner)?.technologies.Contains(YorubaWrestling)==true;

        private float YorubaWeaponPeriod(EntityState unit,bool melee,EntityState target,float period)
        {
            if(unit.def.id==YorubaLegionary&&!melee&&target?.def.kind==EntityKind.Unit)
                return Mathf.Lerp(1.5f,period,Mathf.InverseLerp(4,unit.def.range,WeaponDistance(unit,target)));
            if(unit.def.id==YorubaEsoRider)
            {
                float slow=target?.def.kind==EntityKind.Building?3:period;
                return Mathf.Lerp(slow-1,slow,Mathf.Clamp01(unit.hp/MaxHp(unit)));
            }
            return period;
        }

        private bool TryDeliverYorubaTwins(EntityState university)
        {
            var owner=P(university.owner);
            var warriors=new List<EntityState>();
            int population=0;
            float clearance=0;
            foreach(var unit in Entities)
            {
                if(!unit.Alive||unit.owner!=owner.id||!YorubaUnit(unit.def.id))continue;
                warriors.Add(unit);
                population+=PopulationCost(owner.id,unit.def);
                clearance=Mathf.Max(clearance,unit.def.radius);
            }
            if(owner.usedPopulation+owner.reservedPopulation+population>Mathf.Min(owner.populationCap,Rules.populationLimit))
            {
                university.status="Yoruba Twins waiting for housing";
                return false;
            }
            var placements=new List<Vector2>(warriors.Count);
            foreach(var unit in warriors)
            {
                var receiver=unit.garrisonedIn==0?unit:university;
                if(!FindSpawnPositions(receiver,1,unit.def.radius,out var sites,placements,clearance,sameDryLand:true))
                {
                    university.status="Yoruba Twins waiting for clear ground";
                    return false;
                }
                placements.Add(sites[0]);
            }
            for(int i=0;i<warriors.Count;i++)Spawn(warriors[i].def.id,owner.id,placements[i]);
            university.status="Ready";
            Emit("YorubaTwinsArrived",owner.id,university.id,"Yoruba reinforcements",warriors.Count);
            return true;
        }

        private static bool ValidYorubaTechnology(RuleCatalog rules,PlayerSnapshot player,string tech)
        {
            var definition=rules.Tech(tech);
            return definition!=null&&player.state.civilization==Hausa&&player.state.age>=definition.age&&
                (tech==YorubaCharter||Array.IndexOf(player.technologies,YorubaCharter)>=0);
        }

        internal static bool RemoveYorubaRules(RuleCatalog rules)
        {
            if(rules.Tech(YorubaCharter)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>!YorubaUnit(unit.id));
            var gunner=rules.Entity(LeviedGunner);
            gunner.healthDecay=0;
            gunner.description="A modest Palace firearm levy for 90 Influence.";
            rules.techs=Array.FindAll(rules.techs,tech=>!YorubaAllianceTech(tech.id)&&!YorubaResearch(tech.id));
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>!YorubaAllianceTech(choice.tech));
            rules.productionCharters=Array.FindAll(rules.productionCharters,charter=>charter.technology!=YorubaCharter);
            return true;
        }
    }
}
