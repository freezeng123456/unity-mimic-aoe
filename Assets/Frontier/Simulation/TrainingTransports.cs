using System;

namespace Frontier
{
    public partial class World
    {
        public const string Fluyt = "fluyt";
        public const string Galleon = "galleon";
        public const string PortugueseGalleon = "portuguese_galleon";

        public const string CapturedGalleonsCommerce = "mexico_captured_galleons_2";
        public const string CapturedGalleonsFortress = "mexico_captured_galleons_3";

        internal static string TrainingTransportFor(string civilization) => civilization switch
        {
            "river" => Fluyt,
            Portuguese => PortugueseGalleon,
            UnitedStates => AmericanSteamer,
            Italian => Galleass,
            "coast" or "france" or "ottoman" or Spanish or German or Swedish or Indian or Russian or
                "malta" or Denmark or Poland or Mexico => Galleon,
            _ => ""
        };

        internal static bool IsGalleon(string definition) => definition is Galleon or PortugueseGalleon;

        internal static bool IsTrainingTransport(string definition) => definition is Fluyt or Galleass || IsSteamer(definition) || IsGalleon(definition);

        internal static bool IsTrainingTransportRecruiting(EntityState ship) =>
            ship != null && IsTrainingTransport(ship.def.id) && ship.queue.Count > 0;

        private static string TrainingTransportAnchored(EntityState ship) => ship.def.name + " anchored for recruitment";

        private static bool TrainingTransportCanTrain(string civilization, EntityDef unit) =>
            unit != null && unit.kind == EntityKind.Unit && !unit.waterborne && !unit.revolutionary &&
            (string.IsNullOrEmpty(unit.civilization) || unit.civilization == civilization) &&
            (unit.excludedCivilizations == null || Array.IndexOf(unit.excludedCivilizations, civilization) < 0) &&
            (unit.producer == "barracks" && (unit.tags & Tags.Infantry) != 0 ||
             unit.producer == "stable" && (unit.tags & Tags.Cavalry) != 0 ||
             civilization == Russian && unit.producer == Blockhouse && (unit.tags & Tags.Infantry) != 0 ||
             civilization == Indian && unit.producer == Caravanserai && unit.id is "sowar" or "zamburak" ||
             civilization == "ottoman" && unit.id is "abus" or Humbaraci);

        internal static Cost ShipmentPrice(CardDef card) =>
            card.id switch
            {
                CapturedGalleonsCommerce or CapturedGalleonsFortress => new Cost(300,300,0),
                CaliforniaBearFlagCard => new Cost(1000,1000,card.coinCost),
                _ => new Cost(0,0,card.coinCost)
            };

        private int TrainingShipsInTransit(int player, string definition, ShipmentJob arriving)
        {
            int count = 0;
            foreach (var shipment in Players[player].shipments)
            {
                if (shipment == arriving) continue;
                var card = Rules.Card(shipment.card);
                if (card?.unit == definition) count += card.count;
                if (PairedFleetSteamer(card?.id)==definition) count++;
            }
            return count;
        }

        private static bool ValidTrainingTransportOwner(PlayerSnapshot owner,string ship) =>
            ship==TexasSteamer?owner.state.revolutionId==TexasRevolt&&owner.state.politicalPhase!=PoliticalPhase.Empire:
                TrainingTransportFor(owner.state.civilization)==ship;

        private static bool ValidTrainingTransportReceipt(RuleCatalog rules, PlayerSnapshot player, string producer,
            EntityDef recruit, ProductionJob job, bool independence)
        {
            string civilization = player.state.civilization;
            int age = MinimumTrainingAge(rules, civilization, player.technologies, recruit, producer, independence);
            // Queue payments predate reforms. A paid British longbow order may finish as Rangers.
            if (producer == Galleon && civilization == "coast" && recruit.id == "longbow" && age == int.MaxValue)
                age = Math.Max(2, UnitAge(rules, civilization, recruit));
            int fixedCount = FixedTrainingBatch(civilization, recruit.id);
            return player.state.age >= age && (fixedCount > 1 ? job.count == fixedCount : job.count <= recruit.batch) &&
                job.population == recruit.population * job.count && job.paidInfluence == 0 &&
                (civilization == "ottoman" ? ValidOttomanTrainingPayment(recruit, job, player.technologies) :
                    job.paid.Equals(recruit.cost * job.count)) &&
                job.duration == TrainingDuration(civilization, recruit) && job.elapsed <= job.duration;
        }

        internal static bool RemoveSharedGalleonRules(RuleCatalog rules)
        {
            if (rules.Entity(Galleon) == null) return false;
            rules.entities = Array.FindAll(rules.entities, unit => unit.id != Galleon);
            rules.cards = Array.FindAll(rules.cards, card => !IsGalleon(card.unit));
            return true;
        }

        private string TrainingTransportRecruitmentReason(EntityState ship, EntityDef recruit, int count)
        {
            if (ship.orders.Count > 0 || TransportReservations(ship) > 0)
                return "Stop the " + ship.def.name + " and finish boarding before recruiting";
            return FindShoreRecruitPositions(ship, count, recruit, out _) ?
                "" : "Moor beside a visible clear shore to recruit";
        }

        internal static bool RemovePortugueseGalleonRules(RuleCatalog rules)
        {
            if (rules.Entity(PortugueseGalleon) == null) return false;
            rules.entities = Array.FindAll(rules.entities, unit => unit.id != PortugueseGalleon);
            return true;
        }
    }
}
