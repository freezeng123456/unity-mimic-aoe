using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        public const string UnitedStates="usa";
        public const string AmericanSurveyor="usa_field_surveyor";
        public const string AmericanRegular="usa_regular";
        public const string AmericanRifleman="usa_long_rifle";
        public const string AmericanDragoon="usa_volunteer_dragoon";
        public const string AmericanArmory="usa_federal_armory";

        internal static bool FederalCardUnlocked(PlayerState player,CardDef card,ICollection<string> technologies)
        {
            return (player.civilization is UnitedStates or Mexico)&&card?.civilization==player.civilization&&
                !string.IsNullOrEmpty(card.statehood)&&card.age<=player.age&&technologies.Contains(card.statehood);
        }

        private void AppendFederalCards(PlayerState player,List<string> cards)
        {
            if(player.civilization is not (UnitedStates or Mexico))return;
            foreach(var card in Rules.cards)
                if(FederalCardUnlocked(player,card,player.technologies))cards.Add(card.id);
        }

        private static void ValidateFederalStatehood(RuleCatalog rules,PlayerSnapshot saved,Action<bool,string> require)
        {
            int admittedAges=0;
            foreach(var choice in rules.ageChoices)
            {
                if(choice.civilization is not (UnitedStates or Mexico)||string.IsNullOrEmpty(choice.tech)||Array.IndexOf(saved.technologies,choice.tech)<0)continue;
                int ageMask=1<<choice.age;
                require(saved.state.civilization==choice.civilization&&choice.age<=saved.state.age&&(admittedAges&ageMask)==0,
                    "invalid or competing federal states");
                admittedAges|=ageMask;
            }
        }
    }
}
