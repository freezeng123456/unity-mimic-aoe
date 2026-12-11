using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string TexasRevolt = "rev_mexico_texas";
        public const string TexasVolunteer = "mx_texas_volunteer";
        public const string TexasRegular = "mx_texas_regular";
        public const string TexasSharpshooter = "mx_texas_sharpshooter";
        public const string TexasMinuteman = "mx_texas_minuteman";
        public const string TexasLevy = "mx_texas_levy";
        public const string TexasSettlementCard = "mx_texas_settlement";
        public const string TexasFortCard = "mx_texas_forts";
        public const string TexasArmyCard = "mx_texas_army";
        public const string TexasStatehoodCard = "mx_texas_statehood";
        public const string TexasStatehoodPermit = "mx_texas_statehood_permit";
        public const string TexasFortDrill = "mx_texas_fort_drill";
        public const string TexasArmyDrill = "mx_texas_army_drill";
        public static readonly Cost TexasSettlerCost = new Cost(0, 0, 70);
        private const string TexasPrefix = "mx_texas_";
        private const int TexasSettlementCap = 24;

        public bool HasTexasRevolt(int player) => P(player)?.revolutionId == TexasRevolt;

        public bool HasTexasFortDrill(int player) =>
            HasTexasRevolt(player) && Players[player].technologies.Contains(TexasFortDrill);

        internal static bool TexasInfantry(string id) => id is TexasVolunteer or TexasRegular or TexasSharpshooter;

        private static bool TexasInfantryProducer(string unit, string producer) =>
            TexasInfantry(unit) && (producer is "barracks" or IndependenceFort ||
                (unit == TexasVolunteer ? producer is "town" or TexasSteamer : producer is Galleon or TexasSteamer));

        public static float TexasMusterSeconds(string unit) => unit switch
        {
            TexasVolunteer => 65,
            TexasRegular => 78,
            TexasSharpshooter => 88,
            _ => 0
        };

        public static int TexasMusterCount(string unit) => unit == TexasVolunteer ? 3 : TexasInfantry(unit) ? 2 : 0;

        private CommandResult SetTexasFortMuster(GameCommand command)
        {
            var fort = command.actors.Length == 1 ? Get(command.actors[0]) : null;
            if (fort == null || !fort.Alive || !fort.Complete || fort.owner != command.player ||
                fort.def.id != IndependenceFort || !HasTexasFortDrill(command.player))
                return CommandResult.Fail("Select your completed Fort after sending the Frontier Forts charter");
            if (command.item != "" && !TexasInfantry(command.item))
                return CommandResult.Fail("Choose one of the three Texas infantry companies");
            if (fort.texasMusterUnit == command.item) return CommandResult.Ok("Fort muster unchanged");
            fort.texasMusterUnit = command.item;
            fort.texasMusterElapsed = 0;
            Emit("TexasMusterChanged", fort.owner, fort.id, command.item);
            return CommandResult.Ok(command.item == "" ? "Fort muster stopped" : "Fort muster ordered");
        }

        private void TickTexasFortMuster(EntityState fort, float dt)
        {
            string unit = fort.texasMusterUnit;
            float seconds = TexasMusterSeconds(unit);
            if (seconds <= 0 || !HasTexasFortDrill(fort.owner)) return;
            fort.texasMusterElapsed = Mathf.Min(seconds, fort.texasMusterElapsed + dt);
            if (fort.texasMusterElapsed < seconds) return;

            var owner = Players[fort.owner];
            var definition = Rules.Entity(unit);
            int count = TexasMusterCount(unit);
            if (owner.usedPopulation + owner.reservedPopulation + PopulationCost(fort.owner, definition) * count >
                Mathf.Min(owner.populationCap, Rules.populationLimit))
            {
                fort.status = "Fort muster waiting for housing";
                return;
            }
            if (!FindSpawnPositions(fort, count, definition, out var positions))
            {
                fort.status = "Fort muster waiting for a clear exit";
                return;
            }

            var company = new List<EntityState>(count);
            foreach (var position in positions) company.Add(Spawn(unit, fort.owner, position));
            AssignProducerRally(fort, company);
            fort.texasMusterElapsed = 0;
            fort.status = "Fort company ready";
            Emit("TexasCompanyMustered", fort.owner, fort.id, unit, count, company[0].id);
        }

        private int TexasSettlementQuote(int player)
        {
            int count = 0;
            foreach (var site in Entities)
                if (site.Alive && site.Complete && site.owner == player && site.def.kind == EntityKind.Building &&
                    !IsPalisade(site.def.id) && ++count >= TexasSettlementCap) break;
            return count;
        }

        private static bool ValidTexasTraining(RuleCatalog rules, PlayerSnapshot player, string producer, ProductionJob job)
        {
            var unit = rules.Entity(job.item);
            return player.state.revolutionId == TexasRevolt && player.state.politicalPhase != PoliticalPhase.Empire &&
                TexasInfantryProducer(job.item, producer) && player.state.age >= unit.age &&
                job.count > 0 && job.count <= unit.batch && job.population == unit.population * job.count &&
                job.paid.Equals(unit.cost * job.count) && job.paidInfluence == 0 &&
                job.duration == unit.time && job.elapsed <= job.duration;
        }

        private static bool IsTexasArmyResearch(string id) =>
            id is "mx_texas_imperial_volunteers" or "mx_texas_imperial_regulars" or "mx_texas_imperial_sharpshooters";

        private static bool ValidTexasArmyResearch(TechDef tech, PlayerSnapshot player, string producer, ProductionJob job) =>
            player.state.revolutionId == TexasRevolt && player.state.age >= tech.age && producer == tech.building &&
            Array.IndexOf(player.technologies, TexasArmyDrill) >= 0 && Array.IndexOf(player.technologies, tech.id) < 0 &&
            job.count == 1 && job.population == 0 && job.paid.Equals(tech.cost) && job.paidInfluence == 0 &&
            job.duration == tech.time && job.elapsed < job.duration;

        private static bool ValidTexasFortMuster(EntityState state, string definition, PlayerSnapshot player)
        {
            if (string.IsNullOrEmpty(state.texasMusterUnit)) return state.texasMusterElapsed == 0;
            return state.Alive && state.Complete && definition == IndependenceFort && player?.state.revolutionId == TexasRevolt &&
                Array.IndexOf(player.technologies, TexasFortDrill) >= 0 && TexasInfantry(state.texasMusterUnit) &&
                SnapshotCodec.Finite(state.texasMusterElapsed) && state.texasMusterElapsed >= 0 &&
                state.texasMusterElapsed <= TexasMusterSeconds(state.texasMusterUnit);
        }

        private static bool PoliticalCardDelivered(PlayerSnapshot player, string id) =>
            Array.IndexOf(player.sentCards, id) >= 0 && !Array.Exists(player.shipments, job => job.card == id);

        private static bool ValidTexasPoliticalState(PlayerSnapshot player)
        {
            bool texas = player.state.revolutionId == TexasRevolt;
            if (texas && !string.IsNullOrEmpty(player.state.regionalRevolt)) return false;
            if (texas && (player.state.politicalPhase == PoliticalPhase.CivilianRebuilt) != PoliticalCardDelivered(player, TexasSettlementCard))
                return false;
            if ((Array.IndexOf(player.technologies, TexasMarinesPermit)>=0)!=PoliticalCardDelivered(player, TexasMarinesCard))
                return false;
            if ((Array.IndexOf(player.technologies, TexasAlamoPermit)>=0)!=PoliticalCardDelivered(player, TexasAlamoCard))
                return false;
            foreach (var tech in player.technologies)
            {
                if (!tech.StartsWith(TexasPrefix, StringComparison.Ordinal)) continue;
                if (!texas) return false;
                if (tech == TexasFortDrill && !PoliticalCardDelivered(player, TexasFortCard)) return false;
                if (tech == TexasRobberBaronsPermit && !PoliticalCardDelivered(player, TexasRobberBaronsCard)) return false;
                if (tech == TexasFortifiedHaciendasPermit && !PoliticalCardDelivered(player, TexasFortifiedHaciendasCard)) return false;
                if (tech == TexasStatehoodPermit && !PoliticalCardDelivered(player, TexasStatehoodCard)) return false;
                if (tech == TexasBurnetPermit && !PoliticalCardDelivered(player, TexasBurnetCard)) return false;
                if (TexasLeadershipResearch(tech) && (!HasRevolutionStatehood(player) ||
                    tech==TexasBrigadier && Array.IndexOf(player.technologies,TexasCadets)<0)) return false;
                if (tech == TexasArmyDrill && !PoliticalCardDelivered(player, TexasArmyCard)) return false;
                if (tech == TexasNavyPermit && !PoliticalCardDelivered(player, TexasNavyCard)) return false;
                if (TexasNavyResearch(tech) && Array.IndexOf(player.technologies,TexasNavyPermit)<0) return false;
                if (IsTexasArmyResearch(tech) &&
                    Array.IndexOf(player.technologies, TexasArmyDrill) < 0) return false;
            }
            return true;
        }

        internal static bool RemoveTexasRules(RuleCatalog rules)
        {
            if (rules.Entity(TexasVolunteer) == null) return false;
            rules.entities = Array.FindAll(rules.entities, unit => unit.requiredRevolution != TexasRevolt);
            rules.techs = Array.FindAll(rules.techs, tech => !tech.id.StartsWith(TexasPrefix, StringComparison.Ordinal));
            rules.cards = Array.FindAll(rules.cards, card => !card.id.StartsWith(TexasPrefix, StringComparison.Ordinal));
            rules.revolutions = Array.FindAll(rules.revolutions, route => route.id != TexasRevolt);
            return true;
        }
    }
}
