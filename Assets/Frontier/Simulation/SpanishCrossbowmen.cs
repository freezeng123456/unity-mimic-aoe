using System;

namespace Frontier
{
    public partial class World
    {
        public const string SpanishCrossbowman = "spanish_crossbowman";
        public const string SpanishVeteranCrossbowmen = "spanish_veteran_crossbowmen";
        public const string SpanishAdventurer = "spanish_adventurer_3";

        internal static bool RemoveSpanishCrossbowRules(RuleCatalog rules)
        {
            if (rules.Entity(SpanishCrossbowman) == null) return false;
            rules.entities = Array.FindAll(rules.entities, unit => unit.id != SpanishCrossbowman);
            rules.techs = Array.FindAll(rules.techs, tech => tech.id != SpanishVeteranCrossbowmen);
            rules.ageChoices = Array.FindAll(rules.ageChoices, choice => choice.id != SpanishAdventurer);
            var reconquista = rules.Tech(SpanishReconquista);
            if (reconquista != null)
            {
                const string description = "For every 3 Pikemen or Rodeleros lost to enemies, receive one mounted arquebusier, up to 10. Unlocks the Recruitment Mission even with no losses.";
                reconquista.description = description;
                rules.Card(SpanishReconquistaCard).description = description;
            }
            var tercio = rules.Tech("spanish_tercio_drill");
            if (tercio != null)
            {
                const string description = "Pikemen and Rodeleros gain 18% base health and 10% base attack.";
                tercio.units = Array.FindAll(tercio.units, unit => unit != SpanishCrossbowman);
                tercio.description = description;
                rules.Card("card_spanish_tercio_drill").description = description;
            }
            return true;
        }
    }
}
