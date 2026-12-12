using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string CaliforniaRevolt = "rev_mexico_california";
        public const string Californio = "mx_california_rider";
        public const string CaliforniaRanchos = "mx_california_ranchos";
        public const string CaliforniaGoldRush = "mx_california_gold_rush";
        public const string CaliforniaHaciendas = "mx_california_haciendas";
        private const string CaliforniaPrefix = "mx_california_";
        private const string RanchosPermit = CaliforniaRanchos + "_permit";
        private const string HaciendasPermit = CaliforniaHaciendas + "_permit";
        public const int CaliforniaCattleLimit = 60;
        public const float CaliforniaSettlerSeconds = 38;
        private const float CaliforniaCattleFoodPerSecond = .6f;
        private const float RanchosWorkRate = .65f;
        private const float HaciendaCrateRadius = 9;

        public bool HasCaliforniaRevolt(int player) => P(player)?.revolutionId == CaliforniaRevolt;

        internal static bool IsMexicanIndustrialRevolt(string route) => route is TexasRevolt or CaliforniaRevolt;

        private static bool CalifornioProducer(string producer) =>
            producer is "town" or "stable" or IndependenceFort or Galleon;

        public int MexicanHaciendaLimit(int player) =>
            HasTexasRevolt(player)?TexasHaciendaLimit:HasCaliforniaRevolt(player)&&Players[player].technologies.Contains(HaciendasPermit)?3:1;

        private bool CaliforniaHasRanchos(int player) =>
            HasCaliforniaRevolt(player) && Players[player].technologies.Contains(RanchosPermit);

        private bool CaliforniaHaciendaSettler(int player, string producer, string unit) =>
            producer == MexicanHacienda && unit == "villager" && HasCaliforniaRevolt(player);

        private bool CaliforniaHaciendaWorkAllowed(EntityState rider, EntityState estate) =>
            rider?.Alive == true && rider.def.id == Californio && rider.garrisonedIn == 0 &&
            CaliforniaHasRanchos(rider.owner) && estate?.Alive == true && estate.Complete &&
            estate.def.id == MexicanHacienda && estate.owner == rider.owner;

        private void WorkCaliforniaHacienda(EntityState rider, EntityState estate, float dt)
        {
            if (!CaliforniaHaciendaWorkAllowed(rider, estate))
            {
                FlushGather(rider.id);
                rider.orders.Dequeue();
                rider.status = "Ranch unavailable";
                return;
            }
            if (EdgeDistance(rider, estate) > 1.5f || RepositioningForWork(rider, estate, OrderKind.Gather)) return;

            Credit(rider.owner, ResourceKind.Food, RanchosWorkRate * dt, rider.id, estate.id, "Gather");
            rider.status = "Working at Hacienda";
            rider.work = new WorkActivity { kind = WorkKind.Gather, target = estate.id, resource = ResourceKind.Food, time = Time };
        }

        private EntityState CaliforniaEstateFor(EntityState source, float range)
        {
            EntityState nearest = null;
            float nearestDistance = range * range;
            foreach (var estate in Nearby(source.position, range))
            {
                if (!estate.Alive || !estate.Complete || estate.owner != source.owner || estate.def.id != MexicanHacienda)
                    continue;
                float distance = (estate.position - source.position).sqrMagnitude;
                if (distance > nearestDistance || distance == nearestDistance && nearest != null && nearest.id < estate.id ||
                    !DryResourceConnection(estate.position, source.position)) continue;
                nearest = estate;
                nearestDistance = distance;
            }
            return nearest;
        }

        public float MexicanHaciendaFoodRate(EntityState estate)
        {
            float rate = MexicanHaciendaFoodRate(estate.owner);
            if (!estate.Complete || !HasCaliforniaRevolt(estate.owner)) return rate;
            foreach (var cow in Nearby(estate.position, LivestockPaddockRadius))
                if (cow.def.id == BeefCattle && cow.Alive && cow.owner == estate.owner && cow.garrisonedIn == 0 &&
                    !cow.livestockHarvesting && cow.orders.Count == 0 && CaliforniaEstateFor(cow, LivestockPaddockRadius) == estate)
                    rate += CaliforniaCattleFoodPerSecond;
            return rate;
        }

        private void TickMexicanHacienda(EntityState estate, float dt)
        {
            float output=MexicanHaciendaFoodRate(estate)*dt;
            if(!RaiseCalves(estate,output))Credit(estate.owner,ResourceKind.Food,output,estate.id,estate.id,"HaciendaIncome");
            if (!HasCaliforniaRevolt(estate.owner) || !Players[estate.owner].technologies.Contains(HaciendasPermit)) return;

            EntityState crate = null;
            foreach (var candidate in Nearby(estate.position, HaciendaCrateRadius))
                if (candidate.Alive && candidate.owner == estate.owner && candidate.remaining > 0 &&
                    (candidate.def.id is "crate_food" or "crate_wood" or "crate_coin") &&
                    (crate == null || candidate.id < crate.id) && CaliforniaEstateFor(candidate, HaciendaCrateRadius) == estate)
                    crate = candidate;
            if (crate == null) return;

            float rate=crate.def.resource==ResourceKind.Coin&&Players[estate.owner].technologies.Contains(MountainGoldRush)?4.2f:3;
            float amount = Mathf.Min(crate.remaining, rate * dt);
            crate.remaining -= amount;
            Credit(estate.owner, crate.def.resource, amount, crate.id, estate.id, "HaciendaCrateIncome");
            if (crate.remaining <= 0)
            {
                FlushGather(crate.id);
                Emit("ResourceDepleted", estate.owner, crate.id, crate.def.name + " exhausted");
                RemoveEntity(crate, -1, true);
            }
        }

        private static bool ValidCaliforniaTrainingPayment(EntityDef unit, ProductionJob job) =>
            job.count > 0 && job.count <= unit.batch && job.population == unit.population * job.count &&
            job.paid.Equals(unit.cost * job.count) && job.paidInfluence == 0 &&
            job.duration == unit.time && job.elapsed <= job.duration;

        private static bool ValidCalifornioTraining(RuleCatalog rules, PlayerSnapshot player, string producer, ProductionJob job) =>
            player.state.revolutionId == CaliforniaRevolt && player.state.age >= 4 && CalifornioProducer(producer) &&
            ValidCaliforniaTrainingPayment(rules.Entity(Californio), job);

        private static bool ValidCaliforniaPoliticalState(PlayerSnapshot player)
        {
            bool california = player.state.revolutionId == CaliforniaRevolt;
            if (california && (!string.IsNullOrEmpty(player.state.regionalRevolt) ||
                (player.state.politicalPhase == PoliticalPhase.CivilianRebuilt) != PoliticalCardDelivered(player, CaliforniaGoldRush)))
                return false;
            foreach (var permit in player.technologies)
            {
                if (!permit.StartsWith(CaliforniaPrefix, StringComparison.Ordinal)) continue;
                if (SharedCapitolResearch(permit))
                {
                    if (!HasRevolutionStatehood(player)) return false;
                    continue;
                }
                if (!california) return false;
                if (permit == RanchosPermit && !PoliticalCardDelivered(player, CaliforniaRanchos)) return false;
                if (permit == HaciendasPermit && !PoliticalCardDelivered(player, CaliforniaHaciendas)) return false;
                if (permit == CaliforniaBearFlagPermit && !PoliticalCardDelivered(player, CaliforniaBearFlagCard)) return false;
                if (permit == CaliforniaStatehoodPermit && !PoliticalCardDelivered(player, CaliforniaStatehoodCard)) return false;
                if (permit==MountainGoldRush && !HasRevolutionStatehood(player))
                    return false;
            }
            return true;
        }

        internal static bool RemoveCaliforniaRules(RuleCatalog rules)
        {
            if (rules.Entity(Californio) == null) return false;
            rules.entities = Array.FindAll(rules.entities, unit => unit.requiredRevolution != CaliforniaRevolt);
            rules.techs = Array.FindAll(rules.techs, tech => !tech.id.StartsWith(CaliforniaPrefix, StringComparison.Ordinal));
            rules.cards = Array.FindAll(rules.cards, card => !card.id.StartsWith(CaliforniaPrefix, StringComparison.Ordinal));
            rules.revolutions = Array.FindAll(rules.revolutions, route => route.id != CaliforniaRevolt);
            return true;
        }
    }
}
