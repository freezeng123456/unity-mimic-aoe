using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string SpanishReconquista = "spanish_reconquista";
        public const string SpanishReconquistaCard = "card_spanish_reconquista";
        public const string SpanishRecruitmentMission = "spanish_recruitment_mission";
        public const string SpanishConquistador = "spanish_conquistador";
        public const int ReconquistaLossesPerRider = 3;
        public const int ReconquistaShipmentLimit = 10;

        public int ReconquistaCargo(int player)
        {
            var state = P(player);
            return state?.civilization == Spanish ? state.spanishReconquistaLosses / ReconquistaLossesPerRider : 0;
        }

        public bool HasSpanishReconquista(int player) => P(player)?.civilization == Spanish &&
            Players[player].technologies.Contains(SpanishReconquista);

        private void RecordReconquistaLoss(EntityState victim, int attacker)
        {
            if (victim.def.id is not ("pike" or "rodelero" or SpanishCrossbowman) || !AreEnemies(victim.owner, attacker)) return;
            var state = P(victim.owner);
            if (state?.civilization != Spanish || IndependenceActive || Rules.Tech(SpanishReconquista) == null ||
                state.sentCards.Contains(SpanishReconquistaCard)) return;
            state.spanishReconquistaLosses = Mathf.Min(state.spanishReconquistaLosses + 1,
                ReconquistaLossesPerRider * ReconquistaShipmentLimit);
        }

        internal static bool RemoveSpanishReconquistaRules(RuleCatalog rules)
        {
            if (rules.Tech(SpanishReconquista) == null) return false;
            rules.techs = Array.FindAll(rules.techs, tech => tech.id != SpanishReconquista);
            rules.cards = Array.FindAll(rules.cards, card => card.id != SpanishReconquistaCard);
            rules.entities = Array.FindAll(rules.entities, entity => entity.id is not (SpanishConquistador or SpanishRecruitmentMission));
            return true;
        }
    }
}
