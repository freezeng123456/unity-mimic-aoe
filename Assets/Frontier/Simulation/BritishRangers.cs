using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string BritishRanger = "ranger";
        public const string BritishRangersTechnology = "coast_rangers";
        public const string BritishRangersCard = "card_coast_rangers";
        const string VeteranLongbow = "veteran_longbow";
        const string GuardLongbow = "guard_longbow";

        public bool HasBritishRangers(int player) =>
            P(player) is PlayerState state && state.civilization == "coast" &&
            state.technologies.Contains(BritishRangersTechnology);

        public EntityDef ModernizedOutputDefinition(int player, EntityDef original) =>
            original?.id == "longbow" && HasBritishRangers(player)
                ? Rules.Entity(BritishRanger)
                : MeijiOutputDefinition(player, original);

        public string ShipmentName(int player, CardDef card)
        {
            if (!HasBritishRangers(player)) return card.name;
            if (card.id == "card_coast_yeomen") return "Baker Rifles";
            if (card.id == SiegeArcheryCard) return "Ranger Combat";
            if (card.unit == "longbow" && !card.revolutionOnly) return card.count + " Rangers";
            return card.name;
        }

        public string ResearchName(int player, TechDef technology)
        {
            if (technology == null) return null;
            if (!HasBritishRangers(player)) return technology.name;
            return technology.id switch
            {
                VeteranLongbow => "Veteran Rangers",
                GuardLongbow => "Guard Rangers",
                "imperial_longbow" => "Imperial Rangers",
                _ => technology.name
            };
        }

        void CompleteBritishRangers(PlayerState player)
        {
            ApplyTechnology(player.id, VeteranLongbow);
            ApplyTechnology(player.id, GuardLongbow);
            var rifleman = Rules.Entity(BritishRanger);
            int converted = 0;
            foreach (var entity in Entities)
            {
                if (!entity.Alive || entity.owner != player.id) continue;
                if (entity.def.id == "longbow")
                {
                    float healthFraction = Mathf.Clamp01(entity.hp / MaxHp(entity));
                    entity.def = rifleman;
                    entity.hp = MaxHp(entity) * healthFraction;
                    entity.fireAt = -1;
                    entity.shotMelee = false;
                    converted++;
                }
                // Guard and Veteran are supplied by the card. Cancel paid work
                // for those same technologies, leaving every other order intact.
                for (int i = entity.queue.Count - 1; i >= 0; i--)
                {
                    var order = entity.queue[i];
                    if (order.kind != "Research" || order.item != VeteranLongbow && order.item != GuardLongbow) continue;
                    entity.queue.RemoveAt(i);
                    Refund(player.id, order.paid, entity.id, "Rangers shipment completed " + ResearchName(player.id, Rules.Tech(order.item)));
                }
            }
            Emit("BritishRangersConverted", player.id, 0, "Longbowmen converted to Guard Rangers", converted);
        }
    }
}
