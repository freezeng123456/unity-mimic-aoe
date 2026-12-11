using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string BerberNomad="hausa_berber_nomad";
        public const string BerberSaltCamel="hausa_berber_salt_camel";
        public const string BerberSaltMine="hausa_berber_salt_mine";
        public const string BerberKings="hausa_berber_kings";
        public const string BerberGhorfas="hausa_berber_ghorfas";
        private const int BerberGroupLimit=10;
        private const float BerberGhorfasRadius=9.5f;

        public bool HasBerberAlliance(int player)=>P(player) is PlayerState owner&&owner.civilization==Hausa&&
            owner.age>=2&&HasAlliance(owner.technologies,HausaBerberAlliance);

        private static bool BerberResearch(string tech)=>tech is BerberKings or BerberGhorfas;
        private static bool ValidBerberOwner(PlayerSnapshot owner)=>owner.state.civilization==Hausa&&
            owner.state.age>=2&&HasAlliance(owner.technologies,HausaBerberAlliance);

        private void CompleteBerberSaltMine(EntityState camel,Vector2 point)
        {
            int owner=camel.owner;
            camel.orders.Clear();
            RemoveEntity(camel,-1,true);
            var deposit=Spawn(BerberSaltMine,owner,point);
            Emit("BerberSaltMineOpened",owner,deposit.id,deposit.def.name,deposit.remaining,camel.id,point);
        }

        private float BerberNomadGather(EntityState worker,EntityState resource)
        {
            if(worker.def.id!=BerberNomad)return 1;
            if(Sustainable(resource))return .67f;
            bool natural=(resource.def.kind==EntityKind.Resource&&!resource.def.id.StartsWith("crate_",StringComparison.Ordinal))||
                IsEdibleLivestock(resource.def.id);
            return natural?1.33f:1;
        }

        private void RefreshBerberNomadGroups()
        {
            if(Rules.Entity(BerberNomad)==null)return;
            bool hasBerbers=false;
            foreach(var p in Players)
                if(IsPlayerActive(p.id)&&HasBerberAlliance(p.id)){hasBerbers=true;break;}
            if(!hasBerbers)return;
            foreach(var nomad in Entities)
            {
                if(!nomad.Alive||nomad.def.id!=BerberNomad)continue;
                int neighbors=0;
                if(nomad.garrisonedIn==0)
                    foreach(var ally in Nearby(nomad.position,20))
                    {
                        if(ally.owner!=nomad.owner||ally.id==nomad.id||ally.def.id!=BerberNomad)continue;
                        if(++neighbors==BerberGroupLimit)break;
                    }
                if(neighbors==nomad.berberNearbyNomads)continue;
                float hpFraction=nomad.hp/MaxHp(nomad);
                nomad.berberNearbyNomads=neighbors;
                nomad.hp=MaxHp(nomad)*hpFraction;
            }
        }

        private float BerberGhorfasMovement(EntityState unit)
        {
            if(!unit.Military||unit.def.waterborne||unit.owner<0)return 1;
            bool hostileResearch=false;
            foreach(var defender in Players)
                if(AreEnemies(unit.owner,defender.id)&&defender.technologies.Contains(BerberGhorfas)&&IsPlayerActive(defender.id))
                {hostileResearch=true;break;}
            if(!hostileResearch)return 1;
            foreach(var site in Nearby(unit.position,BerberGhorfasRadius))
                if(BerberGhorfasBuilding(site)&&AreEnemies(site.owner,unit.owner)&&
                    Players[site.owner].technologies.Contains(BerberGhorfas)&&IsPlayerActive(site.owner))return .7f;
            return 1;
        }

        private static bool BerberGhorfasBuilding(EntityState site)=>site.Alive&&site.Complete&&site.def.id is "farm" or "estate";

        internal static bool RemoveBerberRules(RuleCatalog rules)
        {
            if(rules.Tech(BerberKings)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id is not (BerberNomad or BerberSaltCamel or BerberSaltMine));
            var rider=rules.Entity(HausaBerberCamel);
            rider.description="Mobile ranged cavalry that intercepts heavy horsemen. Requires the Berber Alliance and 145 Influence.";
            rider.damage=23;rider.meleeDamage=12;rider.range=13;rider.period=2.5f;
            rider.damageKind=DamageKind.Ranged;rider.rangedResist=.15f;rider.meleeResist=0;
            rider.bonuses=new[]{new TargetBonus{tags=Tags.HeavyCavalry,multiplier=2.2f}};
            rules.Tech(HausaBerberAlliance).description="Unlocks Berber Camel Riders at the Palace.";
            rules.Tech(BerberCharter).description="Open Berber Caravan Trails at the University.";
            rules.Tech(BerberCaravans).building=HausaUniversity;
            rules.techs=Array.FindAll(rules.techs,tech=>!BerberResearch(tech.id));
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>choice.tech!=HausaBerberAlliance||choice.age==3);
            var route=Array.Find(rules.ageChoices,choice=>choice.id=="hausa_berber_alliance_3");
            route.description="Unlock Berber Camel Riders at the Palace and receive 120 wood.";
            route.unit="";
            route.count=0;
            route.crates=new Cost(0,120,0);
            rules.productionCharters=Array.FindAll(rules.productionCharters,charter=>
                charter.unit is not (BerberNomad or BerberSaltCamel)&&(charter.unit!=HausaBerberCamel||charter.producer!=NativeEmbassy));
            return true;
        }
    }
}
