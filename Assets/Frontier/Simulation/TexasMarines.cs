using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string TexasMarinesCard="mx_texas_marines";
        public const string TexasMarinesPermit="mx_texas_marines_permit";
        public const string TexasMarine="mx_texas_marine";
        public const float TexasMarineNavalRange=20f;
        private const float TexasMarineNavalDamage=26f;
        private const float TexasMarineShipBonus=3f;

        public bool HasTexasMarines(int player)=>
            HasTexasRevolt(player)&&P(player).technologies.Contains(TexasMarinesPermit);

        private void CompleteTexasMarines(int player)
        {
            var marine=Rules.Entity(TexasMarine);
            int converted=0;
            foreach(var unit in Entities)
            {
                if(!unit.Alive||unit.owner!=player||unit.def.id!=TexasMinuteman)continue;
                float health=Mathf.Clamp01(unit.hp/MaxHp(unit));
                unit.def=marine;
                unit.hp=MaxHp(unit)*health;
                unit.fireAt=-1;
                unit.shotMelee=false;
                converted++;
            }
            RefreshWorldVisibility();
            Emit("TexasMarinesConverted",player,0,"Minutemen upgraded to Texian Marines",converted);
        }

        private static bool TexasMarineNavalTarget(EntityState actor,EntityState target)=>
            actor.def.id==TexasMarine&&target?.def.waterborne==true&&target.def.kind==EntityKind.Unit;

        internal static bool RemoveTexasMarinesRules(RuleCatalog rules)
        {
            if(rules.Card(TexasMarinesCard)==null)return false;
            rules.cards=Array.FindAll(rules.cards,card=>card.id!=TexasMarinesCard);
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=TexasMarinesPermit);
            rules.entities=Array.FindAll(rules.entities,entity=>entity.id!=TexasMarine);
            rules.Tech(TexasLevy).description="Pays for six emergency defenders. Once per player.";
            rules.Entity(TexasMinuteman).description="Emergency defender raised at the town center. Health falls over time.";
            var route=Array.Find(rules.revolutions,revolt=>revolt.id==TexasRevolt);
            route.cards=Array.FindAll(route.cards,card=>card!=TexasMarinesCard);
            return true;
        }
    }
}
