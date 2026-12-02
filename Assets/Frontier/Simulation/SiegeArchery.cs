using System;
using System.Collections.Generic;

namespace Frontier
{
    [Serializable]
    public struct BurningArrowState
    {
        public int owner, source, target, remaining;
        public float nextTick;
    }

    public partial class World
    {
        public const string SiegeArcheryTechnology = "coast_siege_archery";
        public const string SiegeArcheryCard = "card_coast_siege_archery";
        const float FireArrowRange = 22;
        const int FireArrowBurnSeconds = 10;

        readonly List<BurningArrowState> burningArrows = new List<BurningArrowState>();
        public IReadOnlyList<BurningArrowState> BurningArrows => burningArrows;

        public bool HasSiegeArchery(EntityState archer) =>
            archer.def.id == "longbow" && P(archer.owner)?.technologies.Contains(SiegeArcheryTechnology) == true;

        public float SiegeRange(EntityState actor) => HasSiegeArchery(actor)
            ? FireArrowRange + RangedRange(actor) - actor.def.range
            : (actor.def.siegeRange>0?actor.def.siegeRange:actor.def.range)+(HasGrenadeLaunchers(actor)?2:0);

        bool CanBurnBuilding(int owner, EntityState building) =>
            IsPlayerActive(owner) && building?.Alive == true &&
            building.def.kind == EntityKind.Building && IsHostileTarget(owner, building);

        public bool IsSiegeBurning(EntityState building)
        {
            foreach(var fire in burningArrows)
                if(fire.target==building.id&&CanBurnBuilding(fire.owner,building))return true;
            return false;
        }

        void IgniteBuilding(ProjectileState arrow, EntityState building)
        {
            if (!CanBurnBuilding(arrow.owner, building)) return;
            burningArrows.Add(new BurningArrowState
            {
                owner = arrow.owner, source = arrow.source, target = building.id,
                remaining = FireArrowBurnSeconds, nextTick = Time + 1
            });
        }

        void TickBurningArrows()
        {
            for (int i = 0; i < burningArrows.Count;)
            {
                var fire = burningArrows[i];
                var target = Get(fire.target);
                while (fire.remaining > 0 && Time >= fire.nextTick && CanBurnBuilding(fire.owner, target))
                {
                    ApplyDamage(target, 1, DamageKind.Siege, fire.owner, fire.source);
                    fire.remaining--;
                    fire.nextTick += 1;
                }
                if (fire.remaining == 0 || !CanBurnBuilding(fire.owner, target))
                    burningArrows.RemoveAt(i);
                else
                    burningArrows[i++] = fire;
            }
        }

        static void ValidateSiegeArcherySnapshot(RuleCatalog rules, WorldSnapshot snapshot, int[] teams, Action<bool, string> require)
        {
            var fires = snapshot.burningArrows ?? Array.Empty<BurningArrowState>();
            if (fires.Length == 0 && !Array.Exists(snapshot.projectiles, projectile => projectile.incendiary))
                return;
            var entities = new Dictionary<int, EntitySnapshot>();
            foreach (var entity in snapshot.entities) entities.Add(entity.state.id, entity);

            bool ValidSource(int owner, int source) =>
                owner >= 0 && owner < snapshot.players.Length &&
                entities.TryGetValue(source, out var archer) &&
                (archer.definition==IncaRaft&&snapshot.players[owner].state.civilization==Inca||
                    (archer.definition=="longbow"||archer.definition==BritishRanger&&
                        CanHaveBritishRangers(snapshot.players[owner].technologies))&&
                    Array.IndexOf(snapshot.players[owner].technologies,SiegeArcheryTechnology)>=0);

            foreach (var projectile in snapshot.projectiles)
                if (projectile.incendiary)
                    require(projectile.kind == DamageKind.Siege && projectile.baseKind == DamageKind.Ranged &&
                        ValidSource(projectile.owner, projectile.source) &&
                        rules.Entity(entities[projectile.target].definition).kind == EntityKind.Building,
                        "incendiary projectile");

            foreach (var fire in fires)
            {
                require(ValidSource(fire.owner, fire.source) && entities.TryGetValue(fire.target, out _) &&
                    fire.remaining >= 1 && fire.remaining <= FireArrowBurnSeconds &&
                    SnapshotCodec.Finite(fire.nextTick) && fire.nextTick > snapshot.time &&
                    fire.nextTick <= snapshot.time + 1.001f, "burning arrow timing");
                var target = entities[fire.target];
                var player = snapshot.players[fire.owner].state;
                require(target.state.Alive && !player.eliminated && !player.resigned &&
                    rules.Entity(target.definition).kind == EntityKind.Building &&
                    (target.state.owner < 0 || teams[fire.owner] != teams[target.state.owner]),
                    "burning arrow target");
            }
        }
    }
}
