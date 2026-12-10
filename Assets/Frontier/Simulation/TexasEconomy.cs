using System;

namespace Frontier
{
    public partial class World
    {
        public const string TexasRobberBaronsCard="mx_texas_robber_barons";
        public const string TexasRobberBaronsPermit="mx_texas_robber_barons_permit";
        public const string TexasFortifiedHaciendasCard="mx_texas_fortified_haciendas";
        public const string TexasFortifiedHaciendasPermit="mx_texas_fortified_haciendas_permit";
        public const string TexasHaciendaWagonsCard="mx_texas_hacienda_wagons";
        public const string TexasHaciendaWagon="mx_texas_hacienda_wagon";
        public const int TexasHaciendaLimit=7;
        public const float TexasHaciendaNavalRange=40;
        private const float TexasHaciendaNavalDamage=75;

        public bool HasTexasRobberBarons(int player)=>
            HasTexasRevolt(player)&&P(player).technologies.Contains(TexasRobberBaronsPermit);

        public bool HasTexasFortifiedHaciendas(int player)=>
            HasTexasRevolt(player)&&P(player).technologies.Contains(TexasFortifiedHaciendasPermit);

        private bool TexasHaciendaNavalTarget(EntityState actor,EntityState target)=>
            actor.def.id==MexicanHacienda&&target?.def.waterborne==true&&target.def.kind==EntityKind.Unit&&
            HasTexasFortifiedHaciendas(actor.owner);

        private string TexasHaciendaShipmentReason(int player,CardDef card,bool arriving=false)
        {
            if(card.unit!=TexasHaciendaWagon)return "";
            int reserved=arriving?0:card.count;
            foreach(var asset in Entities)
                if(asset.Alive&&asset.owner==player&&asset.def.id is MexicanHacienda or TexasHaciendaWagon or CaliforniaEstateWagon)
                    reserved++;
            foreach(var shipment in P(player).shipments)
            {
                var pending=Rules.Card(shipment.card);
                if(pending?.unit==TexasHaciendaWagon)reserved+=pending.count;
            }
            return reserved>MexicanHaciendaLimit(player)?"Hacienda and wagon limit reached":"";
        }

        private void EnableTexasIndustry(int player)
        {
            foreach(var factory in Entities)
            {
                if(!factory.Alive||factory.owner!=player||factory.def.id!="factory"||factory.factoryMode!="artillery")continue;
                factory.factoryMode="food";
                factory.factoryElapsed=0;
                factory.status="Producing food";
                Emit("FactoryModeChanged",player,factory.id,"food");
            }
            RefundSupersededResearch(P(player),"Resource-only factory refunded",FactoryMassProduction);
        }

        internal static bool RemoveTexasEconomyRules(RuleCatalog rules)
        {
            if(rules.Card(TexasRobberBaronsCard)==null)return false;
            static bool EconomyCard(string id)=>id is TexasRobberBaronsCard or TexasFortifiedHaciendasCard or TexasHaciendaWagonsCard;
            rules.cards=Array.FindAll(rules.cards,card=>!EconomyCard(card.id));
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id is not (TexasRobberBaronsPermit or TexasFortifiedHaciendasPermit));
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id!=TexasHaciendaWagon);
            var hacienda=rules.Entity(MexicanHacienda);
            hacienda.description="One estate per player. Produces 0.55 food per second. Agrarian revolts increase its income.";
            hacienda.garrison=hacienda.garrisonAttackLimit=0;
            hacienda.damage=0;
            hacienda.damageKind=DamageKind.Melee;
            hacienda.range=1;
            hacienda.period=2;
            hacienda.projectileSpeed=30;
            var route=Array.Find(rules.revolutions,revolt=>revolt.id==TexasRevolt);
            route.cards=Array.FindAll(route.cards,id=>!EconomyCard(id));
            return true;
        }
    }
}
