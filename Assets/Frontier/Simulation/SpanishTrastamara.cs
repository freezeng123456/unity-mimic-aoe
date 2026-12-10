using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string SpanishTrastamara = "spanish_trastamara";
        public const string SpanishTrastamaraCard = "card_spanish_trastamara";
        public const int SpanishTrastamaraLimit = 11;
        public const int SpanishTrastamaraSavings = 80;
        public const float SpanishTrastamaraTimeDiscount = .085f;

        public int SpanishTrastamaraQuote(int player, int targetAge)
        {
            var state = P(player);
            return state != null && state.civilization == Spanish && state.age >= 2 && targetAge == state.age + 1 &&
                targetAge <= MaxAge && state.politicalPhase == PoliticalPhase.Empire && !state.spanishTrastamaraRedeemed &&
                state.technologies.Contains(SpanishTrastamara) ? state.spanishAgeArrivals : 0;
        }

        private void RecordSpanishAgeDelivery(PlayerState player)
        {
            if (player.civilization == Spanish && player.age >= 2 && player.age < MaxAge &&
                player.politicalPhase == PoliticalPhase.Empire && !player.spanishTrastamaraRedeemed &&
                player.spanishAgeArrivals < SpanishTrastamaraLimit && Rules.Tech(SpanishTrastamara) != null)
                player.spanishAgeArrivals++;
        }

        private static Cost SpanishTrastamaraCost(Cost baseCost, int arrivals)
        {
            float total = baseCost.food + baseCost.wood + baseCost.coin;
            return arrivals > 0 && total > 0 ? baseCost * Mathf.Max(0, 1 - SpanishTrastamaraSavings * arrivals / total) : baseCost;
        }

        private static float SpanishTrastamaraSeconds(float baseSeconds, int arrivals) =>
            baseSeconds * (1 - SpanishTrastamaraTimeDiscount * arrivals);

        internal static bool RemoveSpanishTrastamaraRules(RuleCatalog catalog)
        {
            if (catalog.Tech(SpanishTrastamara) == null) return false;
            catalog.techs = Array.FindAll(catalog.techs, tech => tech.id != SpanishTrastamara);
            catalog.cards = Array.FindAll(catalog.cards, card => card.id != SpanishTrastamaraCard);
            return true;
        }
    }
}
