using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public enum NizamStance { Volley, Stagger, Defend }

    public partial class World
    {
        public const string PalaceIntrigueCard = "card_ottoman_palace_intrigue";
        public const string PalaceIntrigueTechnology = "ottoman_palace_intrigue";
        public const string MosqueConstructionCard = "card_ottoman_mosque_construction";
        public const string MosqueConstructionTechnology = "ottoman_mosque_construction";
        public const string NewOrderInfantryTechnology = "ottoman_new_order_infantry";
        public const string KapikuluCorpsTechnology = "ottoman_kapikulu_corps";
        public const string TopcuCorpsTechnology = "ottoman_topcu_corps";
        public const string NizamFusilier = "nizam_fusilier";
        public const string GreatBombard = "great_bombard";
        public const float NizamAssaultSeconds = 8, NizamAssaultCooldown = 90;

        static (string unit, int count) PalaceReinforcements(string technology) => technology switch
        {
            NewOrderInfantryTechnology => (NizamFusilier, 20),
            KapikuluCorpsTechnology => ("spahi", 5),
            TopcuCorpsTechnology => (GreatBombard, 3),
            _ => (null, 0)
        };

        public static bool IsPalaceResearch(string technology) => PalaceReinforcements(technology).count > 0;
        public bool HasPalaceIntrigue(int player) => P(player)?.technologies.Contains(PalaceIntrigueTechnology) == true;
        public bool HasNewOrderInfantry(int player) => P(player)?.technologies.Contains(NewOrderInfantryTechnology) == true;

        public EntityDef ShipmentUnit(int player, CardDef card)
        {
            if (card == null) return null;
            if (card.id == TexasSettlementCard) return Rules.Entity(card.unit);
            if (card.id == TexasAlamoCard) return Rules.Entity(HasTexasMarines(player)?TexasMarine:TexasMinuteman);
            if (card.unit == "janissary" && HasNewOrderInfantry(player) && !card.revolutionOnly)
                return Rules.Entity(NizamFusilier);
            return RevolutionOutputDefinition(player, Rules.Entity(card.unit));
        }

        static Cost MosqueResearchCost(TechDef technology, bool hasDiscount)
        {
            if (!hasDiscount || technology.building != "mosque" || IsCivicOrder(technology.id)) return technology.cost;
            float multiplier = IsPalaceResearch(technology.id) ? .70f : .50f;
            var cost = technology.cost * multiplier;
            return new Cost(Mathf.Round(cost.food), Mathf.Round(cost.wood), Mathf.Round(cost.coin));
        }

        public int PopulationCost(int player, EntityDef definition) =>
            PopulationCost(definition, P(player)?.technologies);

        static int PopulationCost(EntityDef definition, ICollection<string> technologies) =>
            definition == null ? 0 : definition.population -
                (definition.id == GreatBombard && technologies?.Contains(TopcuCorpsTechnology) == true ? 1 : 0);

        public float MeleeResistance(EntityState unit) => unit.def.meleeResist +
            (unit.def.id == "spahi" && P(unit.owner)?.technologies.Contains(KapikuluCorpsTechnology) == true ? .10f : 0)+
            (HasServiceRetinues(unit)?.07f:0);

        void CompleteOttomanPalaceReform(PlayerState player, string technology)
        {
            var reinforcements = PalaceReinforcements(technology);
            if (technology == TopcuCorpsTechnology)
                foreach (var unit in Entities)
                    if (unit.Alive && unit.owner == player.id && unit.def.id == GreatBombard)
                        player.usedPopulation--;
            player.rewards.Add(new RewardJob { unit = reinforcements.unit, count = reinforcements.count, technology = technology });
            Emit("OttomanPalaceMuster", player.id, 0, Rules.Tech(technology).name, reinforcements.count);
        }

        public float NizamAssaultRemaining(int player) => Mathf.Max(0, (P(player)?.nizamAssaultReadyAt ?? 0) - NizamAssaultCooldown + NizamAssaultSeconds - Time);
        public float NizamAssaultCooldownRemaining(int player) => Mathf.Max(0, (P(player)?.nizamAssaultReadyAt ?? 0) - Time);
        public bool NizamAssaultActive(EntityState unit) => unit.def.id == NizamFusilier && NizamAssaultRemaining(unit.owner) > 0;
        public bool IsMeleeMode(EntityState unit) => unit.forceMelee || NizamAssaultActive(unit);

        public static float AttackInterval(EntityDef weapon, bool melee) =>
            melee && weapon.meleePeriod > 0 ? weapon.meleePeriod : weapon.period;

        static float NizamAgeBonus(int age) => age >= 5 ? 1 : age == 4 ? .50f : age == 3 ? .20f : 0;

        float NizamAgeBonus(EntityState unit) => unit.def.id == NizamFusilier ? NizamAgeBonus(P(unit.owner)?.age ?? 0) : 0;

        void PreserveNizamHealthOnAgeUp(PlayerState player, int previousAge)
        {
            if (player.civilization != "ottoman" || NizamAgeBonus(player.age) == NizamAgeBonus(previousAge)) return;
            float gained = NizamAgeBonus(player.age) - NizamAgeBonus(previousAge);
            foreach (var unit in Entities)
                if (unit.Alive && unit.owner == player.id && unit.def.id == NizamFusilier)
                {
                    float maximum = MaxHp(unit);
                    unit.hp *= maximum / (maximum - unit.def.hp * gained);
                }
        }

        public float NizamRangedMultiplier(EntityState unit, Tags targets)
        {
            if (unit.hold) return 1;
            return unit.nizamStance switch
            {
                NizamStance.Volley when (targets & Tags.HeavyInfantry) != 0 => 2,
                NizamStance.Stagger when (targets & Tags.Artillery) != 0 => 2,
                NizamStance.Defend when (targets & Tags.Cavalry) != 0 => 2.5f,
                _ => 1
            };
        }

        CommandResult SetNizamStance(GameCommand command)
        {
            if (command.index < (int)NizamStance.Volley || command.index > (int)NizamStance.Defend)
                return CommandResult.Fail("Invalid fusilier stance");
            if (NizamAssaultRemaining(command.player) > 0)
                return CommandResult.Fail("Sürat Assault is active");
            int changed = 0;
            foreach (int id in command.actors)
            {
                var unit = Get(id);
                if (unit?.Alive != true || unit.owner != command.player || unit.def.id != NizamFusilier) continue;
                unit.nizamStance = (NizamStance)command.index;
                unit.forceMelee = false;
                unit.hold = false;
                unit.fireAt = -1;
                changed++;
            }
            return changed > 0 ? CommandResult.Ok("Fusilier stance changed") : CommandResult.Fail("Select Nizam Fusiliers");
        }

        public string NizamAssaultReason(int player, EntityState unit)
        {
            if (unit?.Alive != true || unit.owner != player || unit.def.id != NizamFusilier || unit.garrisonedIn != 0)
                return "Select an active Nizam Fusilier";
            if (NizamAssaultCooldownRemaining(player) > 0) return "Sürat Assault is recharging";
            return "";
        }

        CommandResult UseNizamAssault(GameCommand command)
        {
            var unit = Array.Find(command.actors, id => NizamAssaultReason(command.player, Get(id)) == "");
            if (unit == 0) return CommandResult.Fail(NizamAssaultCooldownRemaining(command.player) > 0 ?
                "Sürat Assault is recharging" : "Select an active Nizam Fusilier");
            Players[command.player].nizamAssaultReadyAt = Time + NizamAssaultCooldown;
            foreach (var fusilier in Entities)
                if (fusilier.Alive && fusilier.owner == command.player && fusilier.def.id == NizamFusilier)
                    fusilier.fireAt = -1;
            Emit("NizamAssault", command.player, unit, "Sürat Assault", NizamAssaultSeconds);
            return CommandResult.Ok("Sürat Assault");
        }

        static void ValidateOttomanPalacePlayer(RuleCatalog rules, PlayerSnapshot snapshot, float time, Action<bool,string> require)
        {
            var player = snapshot.state;
            var technologies = snapshot.technologies;
            float readyAt = player.nizamAssaultReadyAt;
            bool ottoman = player.civilization == "ottoman";
            require(SnapshotCodec.Finite(readyAt) && readyAt >= 0 && readyAt <= time + NizamAssaultCooldown + .01f &&
                (readyAt == 0 || ottoman && player.age >= 3 && readyAt >= NizamAssaultCooldown), "Nizam assault cooldown");
            foreach (string id in technologies)
            {
                if (id != PalaceIntrigueTechnology && id != MosqueConstructionTechnology && !IsPalaceResearch(id)) continue;
                var tech = rules.Tech(id);
                require(tech != null && ottoman && player.age >= tech.age &&
                    (string.IsNullOrEmpty(tech.requires) || Array.IndexOf(technologies,tech.requires) >= 0), "Ottoman reform prerequisites");
            }
            var pending = new HashSet<string>();
            foreach (var reward in snapshot.rewards)
            {
                if (!IsPalaceResearch(reward?.technology)) continue;
                var expected = PalaceReinforcements(reward.technology);
                require(ottoman && expected.count > 0 && expected.unit == reward.unit &&
                    (reward.technology == NewOrderInfantryTechnology ? reward.count > 0 && reward.count <= expected.count : reward.count == expected.count) &&
                    reward.crates.Equals(new Cost()) && Array.IndexOf(technologies,reward.technology) >= 0 &&
                    pending.Add(reward.technology), "Ottoman palace reinforcements");
            }
        }

        static bool ValidPalaceResearchReceipt(RuleCatalog rules, PlayerSnapshot player, ProductionJob job)
        {
            var tech = rules.Tech(job.item);
            var technologies = player.technologies;
            bool discount = Array.IndexOf(technologies,MosqueConstructionTechnology) >= 0;
            // A later Home City discount does not change an already paid order.
            return tech != null && player.state.civilization == "ottoman" && player.state.age >= tech.age &&
                Array.IndexOf(technologies,PalaceIntrigueTechnology) >= 0 && Array.IndexOf(technologies,tech.id) < 0 &&
                job.count == 1 && job.population == 0 && job.duration == tech.time && job.elapsed < job.duration &&
                (job.paid.Equals(tech.cost) || discount && job.paid.Equals(MosqueResearchCost(tech,true)));
        }
    }
}
