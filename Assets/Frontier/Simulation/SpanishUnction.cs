using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string SpanishUnction = "spanish_unction";
        public const string SpanishUnctionCard = "card_spanish_unction";
        public const float SpanishUnctionRadius = 18;
        public const float SpanishUnctionBonus = .025f;
        public const int SpanishUnctionLimit = 10;

        public bool HasSpanishUnction(int player) => IsPlayerActive(player) && Players[player].civilization == Spanish &&
            Players[player].technologies.Contains(SpanishUnction);

        public bool SpanishUnctionSource(EntityState unit) => unit?.def.id == "missionary" && unit.Alive && unit.Complete &&
            unit.garrisonedIn == 0 && HasSpanishUnction(unit.owner);

        internal static bool SpanishUnctionRecipient(EntityState unit) =>
            unit != null && unit.Alive && unit.Complete && unit.garrisonedIn == 0 && unit.Military &&
            !unit.def.waterborne && (unit.def.tags & (Tags.Infantry | Tags.Cavalry)) != 0 &&
            (unit.def.tags & (Tags.Artillery | Tags.Explorer)) == 0;

        public int SpanishUnctionSourceCount(EntityState unit)
        {
            if (!SpanishUnctionRecipient(unit) || !HasSpanishUnction(unit.owner)) return 0;
            int count = 0;
            IEnumerable<EntityState> nearby = resolvingTick ? Nearby(unit.position, SpanishUnctionRadius) : Entities;
            foreach (var source in nearby)
            {
                if (source.owner != unit.owner || source.def.id != "missionary" || !source.Alive || !source.Complete ||
                    source.garrisonedIn != 0 || (source.position - unit.position).sqrMagnitude > SpanishUnctionRadius * SpanishUnctionRadius)
                    continue;
                if (++count == SpanishUnctionLimit) break;
            }
            return count;
        }

        public float SpanishUnctionAttackFactor(EntityState unit)
        {
            int count = SpanishUnctionSourceCount(unit);
            return count == 0 ? 1 : Mathf.Pow(1 + SpanishUnctionBonus, count);
        }

        internal static bool RemoveSpanishUnctionRules(RuleCatalog catalog)
        {
            if (catalog.Tech(SpanishUnction) == null) return false;
            catalog.techs = Array.FindAll(catalog.techs, tech => tech.id != SpanishUnction);
            catalog.cards = Array.FindAll(catalog.cards, card => card.id != SpanishUnctionCard);
            return true;
        }
    }
}
