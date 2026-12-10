using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string BankWagon = "bank_wagon";
        public const string BankWagonCard = "river_bank_wagon_2";
        public const string DutchBranchCharter = "river_branch_charter";
        public const string DutchBranchCharterCard = "card_river_branch_charter";

        internal static bool RemoveDutchBankingRules(RuleCatalog catalog)
        {
            if (catalog.Entity(BankWagon) == null) return false;
            catalog.entities = Array.FindAll(catalog.entities, entity => entity.id != BankWagon);
            catalog.techs = Array.FindAll(catalog.techs, technology => technology.id != DutchBranchCharter);
            catalog.cards = Array.FindAll(catalog.cards, card => card.id != BankWagonCard && card.id != DutchBranchCharterCard);
            return true;
        }

        public string BankWagonDeploymentReason(int player, Vector2 point, int wagonId)
        {
            var wagon = Get(wagonId);
            if (wagon?.def.id != BankWagon || wagon.owner != player || P(player)?.civilization != "river" ||
                !CanConstruct(wagon, "bank"))
                return "Select your available Bank Wagon";
            string reason = CanBuild(player, "bank", point, costCovered: true);
            return reason != "" ? reason : WagonSiteReservationReason(player, point, wagonId, "bank", OrderKind.DeployBank);
        }
    }

    public sealed partial class SkirmishAI
    {
        bool BankWagonPending(List<EntityState> own) => own.Exists(unit => unit.def.id == World.BankWagon &&
            unit.orders.Count > 0 && unit.orders.Peek().kind == OrderKind.DeployBank) ||
            world.Players[player].shipments.Exists(shipment => shipment.card == World.BankWagonCard);

        void DeployBankWagon(List<EntityState> own, EntityState town, List<EntityState> threats)
        {
            if (town?.Complete != true) return;
            var wagon = own.Find(unit => unit.def.id == World.BankWagon && unit.garrisonedIn == 0 && unit.orders.Count == 0);
            if (wagon == null) return;
            var routes = new AiGatherRoutes074(world, player, threats);
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6;
                    var point = world.BuildPoint(player, "bank",
                        town.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (8 + ring * 4));
                    if (world.BankWagonDeploymentReason(player, point, wagon.id) != "" || !routes.OrdinaryPathSafe(wagon, point))
                        continue;
                    if (Send(new GameCommand { kind = CommandKind.Build, actors = new[] { wagon.id }, item = "bank", point = point }).accepted)
                        return;
                }
        }
    }
}
