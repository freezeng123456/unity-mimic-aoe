using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string TexasBurnetCard="mx_texas_land_of_burnet";
        public const string TexasBurnetPermit="mx_texas_burnet_permit";
        public const float TexasBurnetRadius=36;
        public const float TexasSaberCooldown=20,TexasSaberRadius=3;
        private const float TexasSaberDamage=8,TexasBurnetHealthFactor=1.1f;
        private readonly List<EntityState> burnetFlags=new List<EntityState>();

        private static bool HasBurnet(PlayerState player)=>player.technologies.Contains(TexasBurnetPermit);

        public float TexasFlagSupportRadius(int player)=>
            P(player) is PlayerState state&&HasBurnet(state)?TexasBurnetRadius:TexasFlagRadius;

        private bool TexasFlagCovers(EntityState flag,EntityState unit)
        {
            float radius=TexasFlagSupportRadius(flag.owner);
            return AreAllies(flag.owner,unit.owner)&&(flag.position-unit.position).sqrMagnitude<=radius*radius&&
                TexasFlagLandCorridor(Layout,flag.position,unit.position);
        }

        private static bool TexasFlagLandCorridor(MapLayout layout,Vector2 flag,Vector2 unit)
        {
            int region=layout.LandRegion(flag);
            if(region==0||layout.LandRegion(unit)!=region)return false;
            if(!layout.HasWater)return true;
            int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(flag,unit)));
            for(int i=0;i<=steps;i++)
                if(layout.IsWater(Vector2.Lerp(flag,unit,(float)i/steps)))return false;
            return true;
        }

        private bool CanGainBurnetHealth(EntityState unit)=>
            unit.def.kind==EntityKind.Unit&&!unit.def.waterborne&&unit.garrisonedIn==0&&IsPlayerActive(unit.owner);

        private bool IsBurnetFlag(EntityState flag)=>
            flag.Alive&&flag.def.id==TexasInspiringFlag&&IsPlayerActive(flag.owner)&&HasBurnet(Players[flag.owner]);

        private bool StartsWithBurnetHealth(EntityState unit) =>
            CanGainBurnetHealth(unit)&&Array.Exists(Players,HasBurnet)&&
            Entities.Exists(flag=>IsBurnetFlag(flag)&&TexasFlagCovers(flag,unit));

        private void RefreshTexasFlagHealth()
        {
            if(!Array.Exists(Players,HasBurnet))return;
            burnetFlags.Clear();
            foreach(var flag in Entities)
                if(IsBurnetFlag(flag))burnetFlags.Add(flag);
            foreach(var unit in Entities)
            {
                if(!unit.Alive||unit.def.kind!=EntityKind.Unit)continue;
                bool supported=false;
                if(CanGainBurnetHealth(unit))
                    foreach(var flag in burnetFlags)
                        if(TexasFlagCovers(flag,unit)){supported=true;break;}
                if(supported==unit.texasFlagHealth)continue;
                unit.hp=supported?unit.hp*TexasBurnetHealthFactor:unit.hp/TexasBurnetHealthFactor;
                unit.texasFlagHealth=supported;
            }
        }

        public float TexasSaberCooldownRemaining(EntityState general)=>
            general?.def.id==TexasGeneral?Mathf.Max(0,general.texasSaberReadyAt-Time):0;

        private bool TexasSaberReady(EntityState general,EntityState target) =>
            general.def.id==TexasGeneral&&target.def.kind==EntityKind.Unit&&Time>=general.texasSaberReadyAt;

        private float TexasSaberDamageAgainst(EntityState general,EntityState victim)
        {
            float targetFactor=Guardian(victim)?4f:victim.Worker ? .25f : 1f;
            return TexasSaberDamage*AttackFactor(general,victim)*targetFactor;
        }

        private float FireTexasSaber(EntityState general,EntityState target)
        {
            Vector2 impact=target.position;
            var secondary=new List<EntityState>();
            foreach(var victim in Nearby(impact,TexasSaberRadius))
                if(victim!=target&&victim.def.kind==EntityKind.Unit&&!victim.def.waterborne&&victim.garrisonedIn==0&&
                    (victim.owner>=0||Guardian(victim))&&CanAttackTarget(general,victim))
                    secondary.Add(victim);
            general.texasSaberReadyAt=Time+TexasSaberCooldown;
            float damage=TexasSaberDamageAgainst(general,target);
            ApplyDamage(target,damage,DamageKind.Melee,general.owner,general.id,contactHit:true);
            foreach(var victim in secondary)
                ApplyDamage(victim,TexasSaberDamageAgainst(general,victim),DamageKind.Melee,general.owner,general.id);
            Emit("TexasSaberStrike",general.owner,general.id,"Charged saber strike",1+secondary.Count,target.id,impact);
            return damage;
        }

        internal static bool RemoveTexasFrontlineRules(RuleCatalog rules)
        {
            if(rules.Card(TexasBurnetCard)==null)return false;
            rules.cards=Array.FindAll(rules.cards,card=>card.id!=TexasBurnetCard);
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=TexasBurnetPermit);
            var route=Array.Find(rules.revolutions,revolution=>revolution.id==TexasRevolt);
            route.cards=Array.FindAll(route.cards,card=>card!=TexasBurnetCard);
            return true;
        }
    }
}
