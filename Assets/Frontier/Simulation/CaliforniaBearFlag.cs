using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string CaliforniaBearFlagCard = "mx_california_bear_flag";
        public const string CaliforniaBearFlagPermit = "mx_california_bear_flag_permit";
        public const string CaliforniaStandard = "mx_california_standard";
        public const string CaliforniaGrizzly = "mx_california_grizzly";
        public const float BearFlagRadius = 18, BearFlagCooldown = 160, BearFlagPlacementRange = 20;
        public const int BearFlagCompanySize = 6, BearFlagHerdLimit = 12;
        private const float BearFlagEnemyRadius = 6;

        public bool HasBearFlag(int player) => HasCaliforniaRevolt(player) &&
            Players[player].technologies.Contains(CaliforniaBearFlagPermit);

        public float BearFlagCooldownRemaining(EntityState general) =>
            general == null ? 0 : Mathf.Max(0, general.bearFlagReadyAt - Time);

        public string BearFlagReason(int player, EntityState general)
        {
            if (!HasBearFlag(player) || !IsPlayerActive(player)) return "Send Bear Flag Revolt from the Home City";
            if (general?.Alive != true || general.owner != player || general.def.id != MexicanSurveyor || general.garrisonedIn != 0)
                return "Select your active Mexican General";
            if (BearFlagCooldownRemaining(general) > 0) return "Bear Flag is recharging";
            if (UnitCountIncludingProduction(player, CaliforniaGrizzly) + BearFlagCompanySize > BearFlagHerdLimit)
                return "Need room for six under the grizzly limit";
            var state = Players[player];
            if (state.usedPopulation + state.reservedPopulation + BearFlagCompanySize * Rules.Entity(CaliforniaGrizzly).population >
                Mathf.Min(state.populationCap, Rules.populationLimit))
                return "Need 12 free population for the grizzlies";
            return "";
        }

        private CommandResult RaiseBearFlag(GameCommand command)
        {
            var general = command.actors.Length == 1 ? Get(command.actors[0]) : null;
            string reason = BearFlagReason(command.player, general);
            if (reason != "") return CommandResult.Fail(reason);

            Vector2 point = command.point;
            var standard = Rules.Entity(CaliforniaStandard);
            if (!SnapshotCodec.Finite(point.x) || !SnapshotCodec.Finite(point.y) ||
                (point-general.position).sqrMagnitude>BearFlagPlacementRange*BearFlagPlacementRange ||
                Fog.At(command.player,point)!=VisibilityState.Visible || !Navigation.IsWalkable(point,.45f) ||
                !DryResourceConnection(general.position,point) || PositionOccupied(point,.45f) ||
                Entities.Exists(e=>e.Alive&&e.def.id=="town"&&(e.position-point).sqrMagnitude<8*8) ||
                EnemyNearFieldStandard(command.player,point))
                return CommandResult.Fail("Choose clear nearby field ground away from town centers and enemies");

            var site = new EntityState { def=standard, owner=command.player, position=point };
            var grizzly = Rules.Entity(CaliforniaGrizzly);
            if (!FindSpawnPositions(site,BearFlagCompanySize,grizzly.radius,out var positions,
                new List<Vector2>{point},.45f,sameDryLand:true))
                return CommandResult.Fail("Need clear ground for all six grizzlies");

            // A failed replacement leaves the existing flag and the entire
            // reinforcement entitlement intact.
            foreach (var other in Entities)
                if (other.Alive && other.owner==command.player && other.def.id==CaliforniaStandard)
                    Remove(other);
            var flag = Spawn(CaliforniaStandard,command.player,point);
            foreach (var position in positions) Spawn(CaliforniaGrizzly,command.player,position);
            general.bearFlagReadyAt = Time + BearFlagCooldown;
            Emit("BearFlagRaised",command.player,general.id,"Six grizzlies rallied at the Bear Flag",BearFlagCompanySize,flag.id,point);
            return CommandResult.Ok("Bear Flag raised");
        }

        private bool EnemyNearFieldStandard(int owner,Vector2 point)
        {
            var candidates = resolvingTick ? Nearby(point,BearFlagEnemyRadius) : Entities;
            foreach (var enemy in candidates)
                if (enemy.Alive && enemy.def.kind==EntityKind.Unit && enemy.garrisonedIn==0 && !enemy.def.waterborne &&
                    AreEnemies(owner,enemy.owner) && (enemy.position-point).sqrMagnitude < BearFlagEnemyRadius*BearFlagEnemyRadius)
                    return true;
            return false;
        }

        private void TickBearFlag(EntityState flag)
        {
            if (!EnemyNearFieldStandard(flag.owner,flag.position)) return;
            Remove(flag);
            Emit("BearFlagLost",flag.owner,flag.id,"Enemy troops overran the standard");
        }

        internal bool SupportedByBearFlag(EntityState unit)
        {
            if (unit.owner<0 || unit.def.waterborne || unit.garrisonedIn!=0) return false;
            bool hasAlliedStandard=false;
            foreach (var player in Players)
                if (AreAllies(unit.owner,player.id) && HasBearFlag(player.id))
                {hasAlliedStandard=true;break;}
            if (!hasAlliedStandard) return false;
            var candidates = resolvingTick ? Nearby(unit.position,BearFlagRadius) : Entities;
            foreach (var flag in candidates)
                if (flag.Alive && flag.def.id==CaliforniaStandard && AreAllies(flag.owner,unit.owner) &&
                    (flag.position-unit.position).sqrMagnitude<=BearFlagRadius*BearFlagRadius &&
                    DryResourceConnection(flag.position,unit.position)) return true;
            return false;
        }

        private void CompleteBearFlagMobilization(PlayerState player,EntityState receiver)
        {
            int converted = ConvertLandSettlers(player.id,Rules.Entity(Californio));
            Emit("BearFlagMobilized",player.id,receiver.id,"Bear Flag Revolt mobilized the current land settlers",converted);
        }

        private static void ValidateBearFlagSnapshot(WorldSnapshot snapshot)
        {
            var flags = new int[snapshot.players.Length];
            var bears = new int[snapshot.players.Length];
            foreach (var entity in snapshot.entities)
            {
                var unit = entity.state;
                var player = unit.owner>=0 ? snapshot.players[unit.owner] : null;
                bool charter = player?.state.revolutionId==CaliforniaRevolt &&
                    Array.IndexOf(player.technologies,CaliforniaBearFlagPermit)>=0;
                if (!SnapshotCodec.Finite(unit.bearFlagReadyAt) || unit.bearFlagReadyAt<0 ||
                    unit.bearFlagReadyAt>snapshot.time+BearFlagCooldown+.01f ||
                    unit.bearFlagReadyAt>0 && (entity.definition!=MexicanSurveyor || !charter))
                    throw new ArgumentException("Invalid saved match: Bear Flag cooldown");
                if (!unit.Alive || entity.definition is not (CaliforniaStandard or CaliforniaGrizzly)) continue;
                if (!charter || !unit.Complete || entity.definition==CaliforniaStandard && ++flags[unit.owner]>1 ||
                    entity.definition==CaliforniaGrizzly && ++bears[unit.owner]>BearFlagHerdLimit)
                    throw new ArgumentException("Invalid saved match: Bear Flag deployment");
            }
        }

        internal static bool RemoveBearFlagRules(RuleCatalog rules)
        {
            if (rules.Card(CaliforniaBearFlagCard)==null) return false;
            rules.entities = Array.FindAll(rules.entities,unit=>unit.id is not (CaliforniaStandard or CaliforniaGrizzly));
            rules.cards = Array.FindAll(rules.cards,card=>card.id!=CaliforniaBearFlagCard);
            rules.techs = Array.FindAll(rules.techs,tech=>tech.id!=CaliforniaBearFlagPermit);
            var route = Array.Find(rules.revolutions,rule=>rule.id==CaliforniaRevolt);
            route.cards = Array.FindAll(route.cards,card=>card!=CaliforniaBearFlagCard);
            return true;
        }
    }
}
