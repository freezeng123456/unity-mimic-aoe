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

        public bool CanTrainBritishRangers(int player) =>
            HasBritishRangers(player) || P(player)?.technologies.Contains(QueensRangersTechnology) == true;

        // The command, its queue and the completed unit must show the same identity.
        public EntityDef TrainingOutputDefinition(int player, EntityDef original, string producer) =>
            CaliforniaHaciendaSettler(player,producer,original?.id) ? original : TrainingOutputDefinition(player,original);

        public EntityDef TrainingOutputDefinition(int player, EntityDef original) =>
            original?.id == "longbow" && CanTrainBritishRangers(player)
                ? Rules.Entity(BritishRanger)
                : RevolutionOutputDefinition(player, original);

        public EntityDef ModernizedOutputDefinition(int player, EntityDef original)
        {
            if(original?.id=="longbow"&&HasBritishRangers(player))return Rules.Entity(BritishRanger);
            if(original?.id=="villager"&&P(player)?.civilization=="ottoman")return WorkerDefinition(player);
            if(original?.id==PortugueseCrossbowman&&HasPortugueseOrdenanca(player))return Rules.Entity(PortugueseOrdinanceRifleman);
            return MeijiOutputDefinition(player,original);
        }

        public string ShipmentName(int player, CardDef card)
        {
            if (card.musterCap>0) return card.name;
            if (card.unit == "janissary" && !card.revolutionOnly && HasNewOrderInfantry(player))
                return card.count + " Nizam Fusiliers";
            if (card.id == PortugueseCrossbowShipment && HasPortugueseOrdenanca(player)) return "8 Ordinance Riflemen";
            if (!HasBritishRangers(player)) return card.name;
            if (card.id == "card_coast_yeomen") return "Baker Rifles";
            if (card.id == SiegeArcheryCard) return "Ranger Combat";
            if (card.unit == "longbow" && !card.revolutionOnly) return card.count + " Rangers";
            return card.name;
        }

        public string ResearchName(int player, TechDef technology)
        {
            if (technology == null) return null;
            if (technology.id==CaliforniaTrail && HasTexasRevolt(player)) return "Santa Fe Trail";
            if (P(player)?.civilization == Spanish && Rules.Tech(SpanishPapalGuard) != null)
            {
                if (technology.id == GuardPike) return "Tercio";
                if (technology.id == "imperial_pike") return "Imperial Tercio";
            }
            if (!CanTrainBritishRangers(player)) return technology.name;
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
            ConvertBritishLongbowmen(player, "Longbowmen converted to Guard Rangers");
            RefundSupersededBritishResearch(player, VeteranLongbow, GuardLongbow);
        }

        void ConvertBritishLongbowmen(PlayerState player, string message)
        {
            var rifleman = Rules.Entity(BritishRanger);
            int converted = 0;
            foreach (var entity in Entities)
            {
                if (!entity.Alive || entity.owner != player.id || entity.def.id != "longbow") continue;
                float healthFraction = Mathf.Clamp01(entity.hp / MaxHp(entity));
                entity.def = rifleman;
                entity.hp = MaxHp(entity) * healthFraction;
                entity.fireAt = -1;
                entity.shotMelee = false;
                converted++;
            }
            Emit("BritishRangersConverted", player.id, 0, message, converted);
        }

        void RefundSupersededBritishResearch(PlayerState player, string first, string second = null)
            => RefundSupersededResearch(player,"Ranger reform granted",first,second);

        private void RefundSupersededResearch(PlayerState player,string reason,params string[] granted)
        {
            foreach (var entity in Entities)
            {
                if (!entity.Alive || entity.owner != player.id) continue;
                for (int i = entity.queue.Count - 1; i >= 0; i--)
                {
                    var order = entity.queue[i];
                    if (order.kind != "Research" || System.Array.IndexOf(granted,order.item)<0) continue;
                    entity.queue.RemoveAt(i);
                    Refund(player.id, order.paid, entity.id, reason + " " + ResearchName(player.id, Rules.Tech(order.item)));
                }
            }
        }
    }
}
