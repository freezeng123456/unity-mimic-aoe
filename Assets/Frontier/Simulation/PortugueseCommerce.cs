using System;

namespace Frontier
{
    public partial class World
    {
        public const string PortugueseFeitorias = "portuguese_feitorias";
        public const string PortugueseFeitoriasCard = "card_portuguese_feitorias";
        public const string PortugueseRoadCharter = "portuguese_road_charter";
        public const string PortugueseRoadCharterCard = "card_portuguese_road_charter";
        public static readonly Cost FeitoriaIncomePerSecond = new Cost(.5f, .24f, .24f);

        public bool HasFeitoriaIncome(EntityState town) => town?.def.id == "town" && town.Alive && town.Complete &&
            IsPlayerActive(town.owner) && Players[town.owner].civilization == Portuguese &&
            Players[town.owner].technologies.Contains(PortugueseFeitorias);

        private void TickFeitoriaIncome(EntityState town, float dt)
        {
            if (dt <= 0 || !HasFeitoriaIncome(town)) return;
            Cost income = FeitoriaIncomePerSecond * dt;
            Credit(town.owner, income, income.food + income.wood + income.coin, town.id, town.id, "FeitoriaIncome");
        }

        public bool HasPortugueseRoadCharter(int player) =>
            !IndependenceActive && Array.Exists(Players, sponsor => AreAllies(player, sponsor.id) &&
                sponsor.civilization == Portuguese && sponsor.age >= 2 && sponsor.technologies.Contains(PortugueseRoadCharter));

        private bool PortugueseRoadCharterPending(int player) =>
            Array.Exists(Players, sponsor => AreAllies(player, sponsor.id) && IsPlayerActive(sponsor.id) &&
                sponsor.shipments.Exists(job => job.card == PortugueseRoadCharterCard));

        internal static bool RemovePortugueseCommerceRules(RuleCatalog catalog)
        {
            if (catalog.Tech(PortugueseFeitorias) == null && catalog.Tech(PortugueseRoadCharter) == null) return false;
            catalog.techs = Array.FindAll(catalog.techs, tech => tech.id is not (PortugueseFeitorias or PortugueseRoadCharter));
            catalog.cards = Array.FindAll(catalog.cards, card => card.id is not (PortugueseFeitoriasCard or PortugueseRoadCharterCard));
            return true;
        }
    }
}
