using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AiSiege105Tests
    {
        private sealed class Arena
        {
            public readonly World World;
            public AiArmyPlan072 Plan {get;private set;}
            public readonly EntityState Gun;
            public readonly EntityState[] Screens;
            private readonly AiSearchPlan search;
            private readonly AiWaterEconomy water;
            private readonly AiRevolution071 revolution;
            private readonly AiCivilizationEconomy civilization;

            public Arena(string objective = "elimination", Vector2? origin = null, string map = MapTopology.Frontier,
                string playerCivilization = "coast", string rivalCivilization = "coast")
            {
                World = new World(Catalog.Load(), 314159, playerCivilization, rivalCivilization, 5, map);
                Assert.IsTrue(World.ConfigureMapObjective(objective).accepted);
                World.Players[0].age = 3;
                foreach (var guard in World.Entities.Where(Frontier.World.Guardian).ToArray()) World.Remove(guard);

                var center = origin ?? new Vector2(58, 63);
                Gun = World.Spawn("cannon", 0, OpenUnitPoint("cannon", center));
                var offsets = new[]
                {
                    new Vector2(-3, 0), new Vector2(-2, -3), new Vector2(-2, 3),
                    new Vector2(-5, 0), new Vector2(-4, -4), new Vector2(-4, 4),
                    new Vector2(0, -4), new Vector2(0, 4), new Vector2(-6, -2),
                };
                Screens = offsets.Select(offset => World.Spawn("musketeer", 0, OpenUnitPoint("musketeer", center + offset))).ToArray();
                World.Fog.Tick(World.Entities);
                var difficulty = AiDifficultyProfile.From(World.Rules, "standard");
                search = new AiSearchPlan(World, 0, World.OpeningTownPosition(1));
                water = new AiWaterEconomy(World, 0);
                revolution = new AiRevolution071(World, 0, difficulty);
                civilization = new AiCivilizationEconomy(World, 0);
                Plan = new AiArmyPlan072(World, 0, difficulty);
                Plan.RestoreState(CommittedWave());
            }

            public AiArmyPlan072Snapshot CommittedWave()
            {
                var ids = Screens.Select(unit => unit.id).Append(Gun.id).OrderBy(id => id).ToArray();
                return new AiArmyPlan072Snapshot
                {
                    phase = AiArmyPhase072.March, initialWaveSize = ids.Length, wave = ids,
                    destination = World.OpeningTownPosition(1)
                };
            }

            public void ReloadArmyPlan(bool reviewNow=false)
            {
                var checkpoint=JsonUtility.FromJson<AiArmyPlan072Snapshot>(JsonUtility.ToJson(Plan.CaptureState()));
                if(reviewNow)checkpoint.reviewAt=0;
                Plan=new AiArmyPlan072(World,0,AiDifficultyProfile.From(World.Rules,"standard"));
                Plan.RestoreState(checkpoint);
            }

            public Vector2 OpenUnitPoint(string definition, Vector2 near)
            {
                var unit = World.Rules.Entity(definition);
                foreach (var point in Nearby(near, 9))
                    if (World.Navigation.IsWalkable(point, unit.radius) &&
                        !World.Entities.Any(e => e.Alive && e.garrisonedIn == 0 &&
                            (e.position - point).sqrMagnitude < Mathf.Pow(e.def.radius + unit.radius + .3f, 2)))
                        return point;
                throw new AssertionException("Controlled siege arena has no open point for " + definition);
            }

            public EntityState Building(string definition, Vector2 near, int owner = 1)
            {
                var building = World.Rules.Entity(definition);
                foreach (var point in Nearby(near, 9))
                {
                    if (!World.Navigation.IsAreaFree(point, building.width + 1, building.depth + 1)) continue;
                    if (World.Entities.Any(e => e.Alive && e.garrisonedIn == 0 &&
                            (e.def.kind == EntityKind.Building
                                ? World.BuildingFootprintsOverlap(building, point, e.def, e.position, 1)
                                : World.BuildingFootprintContains(building, point, e.position, e.def.radius + .3f))))
                        continue;
                    return World.Spawn(definition, owner, point);
                }
                throw new AssertionException("Controlled siege arena has no footprint for " + definition);
            }

            public void Scout(EntityState target)
            {
                var scout = World.Spawn("explorer", 0, OpenUnitPoint("explorer", target.position + new Vector2(10, 0)));
                var result = World.Issue(new GameCommand
                {
                    player = 0, kind = CommandKind.Order, order = OrderKind.Hold, actors = new[] { scout.id }
                });
                Assert.IsTrue(result.accepted, result.reason);
                World.Fog.Tick(World.Entities);
            }

            public void Review(params EntityState[] extraKnown)=>ReviewTowards(World.OpeningTownPosition(1),extraKnown);

            public void ReviewTowards(Vector2 destination,params EntityState[] extraKnown)
            {
                var own = World.Entities.Where(e => e.Alive && e.owner == 0).ToList();
                var army = own.Where(e => e.Military && !e.def.waterborne).ToList();
                var visible = World.Entities.Where(e => e.Alive && World.AreEnemies(0, e.owner) && World.IsVisible(0, e)).ToList();
                visible.AddRange(extraKnown);
                Plan.Review(own, army, visible, destination, true, search, water, revolution, civilization);
            }

            public void TickUntil(Func<bool> condition, float seconds)
            {
                int steps = Mathf.CeilToInt(seconds / MatchSimulation.StepSeconds);
                for (int i = 0; i < steps && !condition() && !World.IsMatchEnded; i++)
                {
                    Review();
                    World.Tick(MatchSimulation.StepSeconds);
                }
                Assert.IsTrue(condition(), $"Expected siege condition by {World.Time:F1}s");
            }

            private static IEnumerable<Vector2> Nearby(Vector2 center, int maximum)
            {
                for (int ring = 0; ring <= maximum; ring++)
                    for (int y = -ring; y <= ring; y++)
                        for (int x = -ring; x <= ring; x++)
                            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) == ring)
                                yield return center + new Vector2(x, y);
            }
        }

        [Test]
        public void MarchBreachesReinforcedGateAcrossALongDetourAndThenPassesThrough()
        {
            var arena=new Arena(origin:new Vector2(32,59.5f));
            var world=arena.World;
            var destination=new Vector2(58,59.5f);
            var walls=Enumerable.Range(0,12).Select(i=>world.Spawn(i==6?World.PalisadeGateNorth:World.PalisadeWallNorth,
                1,new Vector2(46,35.5f+i*4))).ToArray();
            var gate=walls[6];
            world.Players[1].age=3;
            world.ApplyTechnology(1,World.PalisadeMasonry);
            Assert.AreEqual(1800,gate.hp);
            Assert.IsFalse(world.Navigation.ClearLine(arena.Gun.position,destination,arena.Gun.def.radius));

            world.Fog.Reveal(0,gate.position,24);
            arena.ReviewTowards(destination);
            Assert.AreEqual(gate.id,arena.Gun.orders.Peek().target);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="AISiegeFocus"&&e.target==gate.id&&e.message.Contains("route-blocking")));

            int reviewSteps=Mathf.CeilToInt(7/MatchSimulation.StepSeconds);
            for(int i=0;i<2400&&gate.Alive&&!world.IsMatchEnded;i++)
            {
                if(i%reviewSteps==0)arena.ReviewTowards(destination);
                world.Tick(MatchSimulation.StepSeconds);
            }
            Assert.IsFalse(gate.Alive,"Cannon must actually break the reinforced gate");
            Assert.IsTrue(walls.Where(piece=>piece.id!=gate.id).All(piece=>piece.Alive));
            Assert.IsTrue(world.Navigation.ClearLine(arena.Gun.position,destination,arena.Gun.def.radius));

            for(int i=0;i<480&&!arena.Screens.Any(unit=>unit.Alive&&unit.position.x>48);i++)
            {
                if(i%reviewSteps==0)arena.ReviewTowards(destination);
                world.Tick(MatchSimulation.StepSeconds);
            }
            Assert.IsTrue(arena.Screens.Any(unit=>unit.Alive&&unit.position.x>48),"Normal march must use the breach");
        }

        [Test]
        public void RealBreachSendsADetachmentThroughWhileCannonAndEscortsRemainOutside()
        {
            var arena=new Arena(origin:new Vector2(32,59.5f));
            var world=arena.World;
            var tower=arena.Building("tower",new Vector2(53,65));
            var gate=WaitForBreachParty(arena,out var destination,out var assault);
            Assert.GreaterOrEqual(assault.Length,2);
            Assert.AreEqual(3,assault.Length);
            Assert.IsTrue(assault.All(id=>world.Get(id).orders.Any(order=>order.kind==OrderKind.Move&&order.point.x>gate.position.x)));
            Assert.Less(arena.Gun.position.x,gate.position.x);
            var checkpoint=new MatchSimulation(world,0).CaptureState();
            checkpoint.controllers.Single().armyPlan=arena.Plan.CaptureState();
            var cold=World.Restore(world.Rules,world.CaptureState(false));
            var resumed=MatchSimulation.Restore(cold,SnapshotCodec.Clone(checkpoint));
            CollectionAssert.AreEqual(assault,resumed.CaptureState().controllers.Single().armyPlan.siegeBreachParty,
                "An eventless save preserves which units are crossing the opening");
            arena.ReloadArmyPlan();
            CollectionAssert.AreEqual(assault,arena.Plan.CaptureState().siegeBreachParty);
            float openedAt=world.Time;
            for(int i=0;i<200&&!assault.All(id=>world.Get(id).position.x>gate.position.x+2.2f)&&!world.IsMatchEnded;i++)
            {
                world.Fog.Reveal(0,gate.position,23);
                arena.ReviewTowards(destination);
                world.Tick(.1f);
            }
            Assert.IsTrue(assault.All(id=>world.Get(id).Alive&&world.Get(id).position.x>gate.position.x+2.2f));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==arena.Gun.id&&e.target==tower.id&&e.time>=openedAt-.1f));
            Assert.Less(arena.Gun.position.x,gate.position.x);
            Assert.GreaterOrEqual(arena.Screens.Count(e=>e.Alive&&!assault.Contains(e.id)&&e.position.x<gate.position.x&&
                Vector2.Distance(e.position,arena.Gun.position)<=11),2);
            TestContext.WriteLine($"Combat breach report: {assault.Length} units crossed, {(world.Time-openedAt):F1}s after assault order, cannon x={arena.Gun.position.x:F1}, gate x={gate.position.x:F1}.");
        }

        [Test]
        public void RebuiltGateCancelsTheBreachAssignmentBeforeInfantryCanWalkIntoIt()
        {
            var arena=new Arena(origin:new Vector2(32,59.5f));
            var world=arena.World;
            var gate=WaitForBreachParty(arena,out var destination,out var assault);
            world.Players[1].resources=new Cost(1000,1000,1000);
            world.Fog.Reveal(1,gate.position,18);
            var worker=world.Spawn(world.WorkerDefinition(1).id,1,arena.OpenUnitPoint(world.WorkerDefinition(1).id,gate.position+Vector2.right*6));
            var rebuild=world.Issue(new GameCommand{player=1,kind=CommandKind.BuildPalisadeLine,choice="north",count=1,index=1,
                point=gate.position-Vector2.up*1.5f,actors=new[]{worker.id}});
            Assert.IsTrue(rebuild.accepted,rebuild.reason);
            var replacement=world.Entities.Last(e=>e.Alive&&World.IsPalisadeGate(e.def.id));
            Assert.IsFalse(replacement.Complete);
            Assert.IsFalse(world.Navigation.ClearLine(gate.position-Vector2.right*3,gate.position+Vector2.right*3,.45f));
            arena.ReloadArmyPlan(reviewNow:true);
            arena.ReviewTowards(destination);
            Assert.IsEmpty(arena.Plan.CaptureState().siegeBreachParty);
            Assert.IsTrue(assault.All(id=>world.Get(id).orders.All(order=>order.kind!=OrderKind.Move||order.point.x<=gate.position.x)));
            Assert.IsTrue(Targeting(arena.Gun,replacement),"Siege replans against a visible foundation closing its route");
        }

        private static EntityState WaitForBreachParty(Arena arena,out Vector2 destination,out int[] assault)
        {
            var world=arena.World;
            destination=new Vector2(60,59.5f);
            var walls=Enumerable.Range(0,12).Select(i=>world.Spawn(i==6?World.PalisadeGateNorth:World.PalisadeWallNorth,
                1,new Vector2(46,35.5f+i*4))).ToArray();
            var gate=walls[6];
            gate.hp=90;
            int steps=0;
            for(;steps<420&&!world.Events.Any(e=>e.kind=="AISiegeBreachAssault"&&e.target==gate.id)&&!world.IsMatchEnded;steps++)
            {
                world.Fog.Reveal(0,gate.position,23);
                arena.ReviewTowards(destination);
                world.Tick(.1f);
            }
            Assert.Greater(world.Events.Count(e=>e.kind=="AttackPrepared"&&e.entity==arena.Gun.id&&e.target==gate.id),0);
            Assert.IsFalse(gate.Alive);
            Assert.IsTrue(walls.Where(piece=>piece.id!=gate.id).All(piece=>piece.Alive));
            assault=arena.Plan.CaptureState().siegeBreachParty;
            Assert.IsNotEmpty(assault);
            return gate;
        }

        [Test]
        public void SingleClosedGateWithNearbyRouteDoesNotHoldUpSiegeWave()
        {
            var arena=new Arena(origin:new Vector2(32,59.5f));
            var world=arena.World;
            var gate=world.Spawn(World.PalisadeGateNorth,1,new Vector2(44,59.5f));
            world.Fog.Reveal(0,gate.position,14);
            var goal=new Vector2(55,59.5f);
            Assert.IsFalse(world.Navigation.ClearLine(arena.Gun.position,goal,arena.Gun.def.radius));
            arena.ReviewTowards(goal);
            Assert.AreEqual(OrderKind.AttackMove,arena.Gun.orders.Peek().kind,"A short bypass should keep the wave marching");
            Assert.IsFalse(world.Events.Any(e=>e.kind=="AISiegeFocus"&&e.target==gate.id));
        }

        [Test]
        public void VisibleFortificationReceivesTheCannonOrderWhileItsScreenKeepsSeparateOrders()
        {
            var arena = new Arena();
            var tower = arena.Building("tower", new Vector2(73, 63));
            var farm = arena.Building("farm", new Vector2(68, 69));
            arena.Scout(tower);

            Assert.IsTrue(arena.World.IsVisible(0, tower));
            Assert.IsTrue(arena.World.IsVisible(0, farm));
            Assert.Less(arena.World.EdgeDistance(arena.Gun, farm), arena.World.EdgeDistance(arena.Gun, tower));

            arena.Review();

            Assert.AreEqual(AiArmyPhase072.March, arena.Plan.Phase);
            Assert.IsTrue(Targeting(arena.Gun, tower));
            Assert.IsFalse(arena.Screens.Any(unit => Targeting(unit, tower)), "A field screen must not rush the building under the gun's order");
            Assert.IsTrue(arena.Screens.Any(unit => unit.orders.Count > 0 || unit.hold));
            arena.TickUntil(() => Hit(arena.World, arena.Gun, tower), 15);
            Assert.Less(tower.hp, arena.World.MaxHp(tower));
        }

        [Test]
        public void NearbyEnemyCavalryIsInterceptedWhileCannonKeepsFiringOnTower()
        {
            var arena = new Arena();
            var tower = arena.Building("tower", new Vector2(73, 63));
            var rider = arena.World.Spawn("hussar", 1, arena.OpenUnitPoint("hussar", new Vector2(63, 66)));
            var hold = arena.World.Issue(new GameCommand
            {
                player = 1, kind = CommandKind.Order, order = OrderKind.Hold, actors = new[] { rider.id }
            });
            Assert.IsTrue(hold.accepted, hold.reason);
            arena.Scout(tower);
            Assert.IsTrue(arena.World.IsVisible(0, rider));

            arena.Review();

            Assert.IsTrue(Targeting(arena.Gun, tower));
            Assert.IsTrue(arena.Screens.Any(unit => Targeting(unit, rider)));
            arena.TickUntil(() => Hit(arena.World, arena.Gun, tower) &&
                arena.Screens.Any(unit => Hit(arena.World, unit, rider)), 15);
        }

        [Test]
        public void GunWaitsForDistantScreensBeforeClosingOnAVisibleTower()
        {
            var arena = new Arena();
            for (int i = 0; i < arena.Screens.Length; i++)
                arena.Screens[i].position = arena.OpenUnitPoint("musketeer", new Vector2(35 + i % 3 * 2, 33 + i / 3 * 2));
            var tower = arena.Building("tower", new Vector2(85, 63));
            arena.Scout(tower);
            Assert.Greater(arena.World.EdgeDistance(arena.Gun, tower), arena.Gun.def.range);

            arena.Review();

            Assert.IsTrue(arena.Gun.hold, "An out-of-range gun cannot approach before its screen is available");
            Assert.IsTrue(arena.Screens.Any(unit => unit.orders.Count > 0 && unit.orders.Peek().kind == OrderKind.Move));
            arena.TickUntil(() => Hit(arena.World, arena.Gun, tower), 55);
        }

        [Test]
        public void RememberedOrInjectedEnemyEntryCannotTargetABuildingHiddenByFog()
        {
            var arena = new Arena();
            var barracks = arena.Building("barracks", new Vector2(82, 63));
            arena.World.Fog.Tick(arena.World.Entities);
            Assert.IsFalse(arena.World.IsVisible(0, barracks), "Initial position must be beyond owned sight");
            arena.Review(barracks);

            Assert.IsFalse(Targeting(arena.Gun, barracks));
            Assert.IsFalse(arena.World.Events.Any(e => e.kind == "Command" && e.player == 0 && e.target == barracks.id));
        }

        [Test]
        public void ClosedLandCorridorRejectsAVisibleOutOfRangeTarget()
        {
            var arena = new Arena(origin: new Vector2(39, 63));
            var tower = arena.Building("tower", new Vector2(73, 63));
            arena.Scout(tower);
            for (int y = 0; y < arena.World.Navigation.Height; y++)
                arena.World.Navigation.SetTerrainBlocked(new Vector2(50, y), 0, true);
            Assert.IsTrue(arena.World.IsVisible(0, tower));
            Assert.Greater(arena.World.EdgeDistance(arena.Gun, tower), arena.Gun.def.range);

            arena.Review();

            Assert.IsFalse(Targeting(arena.Gun, tower), "Visibility alone cannot produce a siege order across blocked terrain");
            Assert.IsFalse(arena.World.Events.Any(e => e.kind == "Command" && e.player == 0 && e.target == tower.id));
        }

        [Test]
        public void LocalRangedGuardAnswersNavalRaidWithoutRecallingCommittedInlandWave()
        {
            var arena = new Arena(origin: new Vector2(30, 57), map: MapTopology.River);
            var world = arena.World;
            world.Fog.Reveal(0, new Vector2(55, 69), 20);
            world.Players[0].resources = world.EntityCost(0, world.Rules.Entity("dock"));
            var harbor = Enumerable.Range(55, 27).OrderBy(y => Mathf.Abs(y - 69))
                .Select(y => new Vector2(55, y)).First(point => world.CanBuild(0, "dock", point) == "");
            Assert.Greater(Vector2.Distance(harbor, arena.Plan.Home), 25);
            var dock = world.Spawn("dock", 0, harbor);
            var direction = world.DockWaterDirection(harbor);
            var shipDefinition = world.Rules.Entity("gunboat");
            var waterPoint = world.WaterNavigation.NearestWalkable(harbor + direction * 9, shipDefinition.radius);
            var ship = world.Spawn("gunboat", 1, waterPoint);
            var guard = world.Spawn("musketeer", 0, arena.OpenUnitPoint("musketeer", harbor + new Vector2(2, -6)));
            var committed = arena.CommittedWave();
            committed.guards = new[] { guard.id };
            arena.Plan.RestoreState(committed);
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0, ship));
            Assert.LessOrEqual(world.EdgeDistance(ship, dock), ship.def.range);
            Assert.LessOrEqual(world.EdgeDistance(guard, ship), guard.def.range);
            Assert.LessOrEqual(Vector2.Distance(ship.position, guard.position), 18);
            var raid = world.Issue(new GameCommand
            {
                player = 1, kind = CommandKind.Order, order = OrderKind.Attack, actors = new[] { ship.id }, target = dock.id
            });
            Assert.IsTrue(raid.accepted, raid.reason);

            arena.Review();

            Assert.AreEqual(AiArmyPhase072.March, arena.Plan.Phase);
            CollectionAssert.AreEqual(committed.wave, arena.Plan.WaveMembers);
            Assert.IsTrue(Targeting(guard, ship), "The local guard should fire from the shore");
            Assert.IsFalse(arena.Screens.Append(arena.Gun).Any(unit => Targeting(unit, ship)));
            arena.TickUntil(() => Hit(world, guard, ship) && Hit(world, ship, dock), 12);
        }

        [Test]
        public void PeripheralWorkerRaidKeepsItsLocalReserveAndTheExpeditionMovesOn()
        {
            var arena = new Arena();
            var world = arena.World;
            var worker = world.Spawn("villager", 0, arena.OpenUnitPoint("villager", new Vector2(66, 28)));
            var raider = world.Spawn("pike", 1, arena.OpenUnitPoint("pike", worker.position + new Vector2(3, 0)));
            var guard = world.Spawn("musketeer", 0, arena.OpenUnitPoint("musketeer", worker.position + new Vector2(-3, -3)));
            var committed = arena.CommittedWave();
            committed.guards = new[] { guard.id };
            arena.Plan.RestoreState(committed);
            world.Fog.Tick(world.Entities);
            Assert.Greater(Vector2.Distance(arena.Plan.Home, worker.position), 25);
            Assert.IsTrue(world.IsVisible(0, raider));
            var raid = world.Issue(new GameCommand
            {
                player = 1, kind = CommandKind.Order, order = OrderKind.Attack, actors = new[] { raider.id }, target = worker.id
            });
            Assert.IsTrue(raid.accepted, raid.reason);

            arena.Review();

            Assert.AreEqual(AiArmyPhase072.March, arena.Plan.Phase);
            CollectionAssert.AreEqual(committed.wave, arena.Plan.WaveMembers);
            Assert.IsTrue(Targeting(guard, raider));
            Assert.IsFalse(arena.Screens.Append(arena.Gun).Any(unit => Targeting(unit, raider)));
            Assert.IsTrue(arena.Screens.Any(unit => unit.orders.Count > 0 && unit.orders.Peek().kind == OrderKind.AttackMove));
            arena.TickUntil(() => Hit(world, guard, raider) && Hit(world, raider, worker), 12);
        }

        [Test]
        public void HealthySurvivorsOfAFormerlyLargerWaveContinueSiegeWithoutNewMusterGround()
        {
            var arena = new Arena(origin: new Vector2(73, 63));
            var tower = arena.Building("tower", new Vector2(88, 63));
            arena.Scout(tower);
            var commitment = arena.CommittedWave();
            commitment.initialWaveSize = 36;
            arena.Plan.RestoreState(commitment);
            // Dense obstacles remove every spacious home rally candidate while
            // leaving the already assembled expedition on open ground.
            for (int x = 0; x <= 68; x += 4)
                for (int y = 0; y <= 74; y++)
                    arena.World.Navigation.SetTerrainBlocked(new Vector2(x, y), 0, true);
            Assert.IsTrue(arena.World.Navigation.IsWalkable(arena.Gun.position, arena.Gun.def.radius));
            Assert.IsTrue(arena.World.IsVisible(0, tower));

            arena.Review();

            Assert.IsFalse(arena.Plan.CaptureState().hasStage);
            Assert.AreEqual(AiArmyPhase072.March, arena.Plan.Phase);
            CollectionAssert.AreEqual(commitment.wave, arena.Plan.WaveMembers);
            Assert.IsTrue(Targeting(arena.Gun, tower), "The existing wave may continue from its actual forward position");
            arena.TickUntil(() => Hit(arena.World, arena.Gun, tower), 15);
        }

        [Test]
        public void FirstFortressWaveIncludesAReadyGunEvenWhenItHasTheNewestIdentity()
        {
            var arena = new Arena();
            var world = arena.World;
            foreach (var unit in arena.Screens.Append(arena.Gun)) world.Remove(unit);
            arena.Plan.RestoreState(null);
            arena.Review();
            Assert.IsTrue(arena.Plan.CaptureState().hasStage);
            Assert.AreEqual(AiArmyPhase072.Muster, arena.Plan.Phase);
            var stage = arena.Plan.RallyPoint;
            const int muster = 10;
            for (int i = 0; i < muster; i++)
                world.Spawn("musketeer", 0, arena.OpenUnitPoint("musketeer", stage));
            var gun = world.Spawn("cannon", 0, arena.OpenUnitPoint("cannon", stage));
            world.Fog.Tick(world.Entities);

            arena.TickUntil(() => arena.Plan.Phase == AiArmyPhase072.March, 20);

            Assert.AreEqual(muster, arena.Plan.WaveMembers.Length);
            CollectionAssert.Contains(arena.Plan.WaveMembers, gun.id);
            Assert.IsTrue(world.Events.Any(e => e.kind == "AIArmyPhase" && e.message.Contains("assembled")));
        }

        [Test]
        public void ThreePaidReinforcementsCanJoinWhenTheyBringTheExpeditionsFirstSiegeGun()
        {
            var arena = new Arena();
            var world = arena.World;
            world.Remove(arena.Gun);
            arena.Review();
            Assert.IsTrue(arena.Plan.CaptureState().hasStage);
            var stage = arena.Plan.RallyPoint;
            var barracks = arena.Building("barracks", stage + new Vector2(0, 12), 0);
            var foundry = arena.Building("foundry", stage + new Vector2(11, -10), 0);
            arena.Building("house", stage + new Vector2(-12, 3), 0);
            for (int i = 0; i < 2; i++)
                world.Spawn("musketeer", 0, arena.OpenUnitPoint("musketeer", stage));
            world.Fog.Tick(world.Entities);
            var price = world.UnitCost(0, world.Rules.Entity("musketeer")) * 2 + world.UnitCost(0, world.Rules.Entity("cannon"));
            world.Players[0].resources = price;
            var infantry = world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Train, actors = new[] { barracks.id }, item = "musketeer", count = 2
            });
            var artillery = world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Train, actors = new[] { foundry.id }, item = "cannon", count = 1
            });
            Assert.IsTrue(infantry.accepted, infantry.reason);
            Assert.IsTrue(artillery.accepted, artillery.reason);
            Assert.AreEqual(price, world.Players[0].spent);

            arena.TickUntil(() => world.Events.Any(e => e.kind == "AIArmyReinforcement"), 100);

            var reinforcements = world.Events.Where(e => e.kind == "AIArmyReinforcement").ToArray();
            Assert.AreEqual(1, reinforcements.Length);
            Assert.AreEqual(3, reinforcements[0].amount);
            var trained = world.Events.Where(e => e.kind == "UnitTrained" && (e.entity == barracks.id || e.entity == foundry.id)).ToArray();
            Assert.AreEqual(3, trained.Length);
            Assert.AreEqual(2, arena.Plan.GuardMembers.Length);
            Assert.IsTrue(trained.All(e => arena.Plan.WaveMembers.Contains(e.target)));
        }

        [Test]
        public void TreatyRejectsRivalSiegeEvenIfTheObserverSeesTheBuilding()
        {
            var arena = new Arena("treaty_10");
            var tower = arena.Building("tower", new Vector2(73, 63));
            arena.Scout(tower);
            Assert.IsTrue(arena.World.TreatyActive);
            Assert.IsTrue(arena.World.IsVisible(0, tower));

            arena.Review();
            for (int i = 0; i < 30; i++)
            {
                arena.World.Tick(MatchSimulation.StepSeconds);
                arena.Review();
            }

            Assert.IsFalse(Targeting(arena.Gun, tower));
            Assert.IsFalse(Hit(arena.World, arena.Gun, tower));
            Assert.AreEqual(arena.World.MaxHp(tower), tower.hp);
        }

        [Test]
        public void VisibleRegentKeepsPriorityOverNearbySiegeTarget()
        {
            var arena = new Arena(World.RegicideMode);
            var tower = arena.Building("tower", new Vector2(73, 63));
            var regent = arena.World.Regent(1);
            regent.position = arena.OpenUnitPoint(regent.def.id, new Vector2(70, 69));
            arena.Scout(tower);
            Assert.IsTrue(arena.World.IsVisible(0, regent));

            arena.Review();

            Assert.IsTrue(Targeting(arena.Gun, regent));
            Assert.IsFalse(Targeting(arena.Gun, tower));
        }

        [Test]
        public void ActiveEnemyTradeMonopolyKeepsItsVisiblePostAsThePriority()
        {
            var arena = new Arena(World.TradeMonopolyMode);
            var tower = arena.Building("tower", new Vector2(73, 63));
            var postPosition = arena.World.Get(arena.World.TradeSockets[0].entity).position;
            var post = arena.World.Spawn("trade_post", 1, postPosition);
            var otherPosition = arena.World.Get(arena.World.TradeSockets[1].entity).position;
            arena.World.Spawn("trade_post", 1, otherPosition);
            arena.World.Players[1].age = 4;
            arena.World.Players[1].resources = World.TradeMonopolyCost;
            Assert.IsTrue(arena.World.Issue(new GameCommand { player = 1, kind = CommandKind.StartTradeMonopoly }).accepted);
            arena.Scout(tower);
            arena.World.Fog.Reveal(0, post.position, 2);
            arena.World.Fog.Reveal(0, otherPosition, 2);
            var objective = arena.World.AiTradeMonopolyTarget(0);
            Assert.IsNotNull(objective);

            arena.Review();

            Assert.IsTrue(Targeting(arena.Gun, objective));
            Assert.IsFalse(Targeting(arena.Gun, tower));
        }

        [Test]
        public void AssembledSiegeDetachmentCanBreakTheCountdownWithoutWaitingForAFullArmy()
        {
            var arena = new Arena(World.TradeMonopolyMode);
            var world = arena.World;
            var party = AssembleTradeDetachment(arena, 4);
            Assert.AreEqual(AiArmyPhase072.Muster, arena.Plan.Phase);
            Assert.IsFalse(world.Events.Any(e => e.kind == "AITradeMonopolyResponse"));

            var (nearest, exposed) = StartRivalMonopoly(arena);
            Vector2 start = arena.Gun.position;
            float countdownStarted = world.Time;
            arena.TickUntil(() => world.Events.Any(e => e.kind == "AITradeMonopolyResponse"), 12);
            var dispatch = world.Events.Single(e => e.kind == "AITradeMonopolyResponse");
            Assert.AreEqual(arena.Gun.id, dispatch.entity);
            Assert.AreEqual(exposed.id, dispatch.target, "The vulnerable trade post takes priority over the one near the opening town");
            Assert.AreEqual(AiArmyPhase072.March, arena.Plan.Phase);
            CollectionAssert.AreEquivalent(party.Select(unit => unit.id), arena.Plan.WaveMembers);
            Assert.IsTrue(party.All(unit => Targeting(unit, exposed)), "The detachment receives actual Attack orders");

            arena.ReloadArmyPlan();
            arena.TickUntil(() => world.Events.Any(e => e.kind == "MapTradeMonopolyBroken"), 210);
            var broken = world.Events.Single(e => e.kind == "MapTradeMonopolyBroken");
            Assert.IsTrue(Hit(world, arena.Gun, exposed), "The cannon fires on the post before the countdown stops");
            Assert.Greater((arena.Gun.position - start).sqrMagnitude, 1, "The cannon physically leaves the muster point");
            Assert.IsFalse(exposed.Alive);
            Assert.IsTrue(nearest.Alive);
            Assert.AreEqual(-1, world.MapObjective.player);
            Assert.IsFalse(world.IsMatchEnded);
            Assert.AreEqual(-1, World.Restore(world.Rules, world.CaptureState()).MapObjective.player);

            arena.TickUntil(() => arena.Plan.Phase == AiArmyPhase072.Muster, 12);
            Assert.IsEmpty(arena.Plan.WaveMembers);
            Assert.IsTrue(arena.Gun.orders.Count == 0 || arena.Gun.orders.Peek().kind == OrderKind.Move);
            TestContext.WriteLine($"TRADE_RELIEF dispatched={dispatch.time - countdownStarted:F2}s broken={broken.time - countdownStarted:F2}s " +
                $"gunTravel={Vector2.Distance(start, arena.Gun.position):F2} actors={party.Length}");
        }

        [Test]
        public void ActiveMonopolyDoesNotSendAnUnescortedCannon()
        {
            var arena = new Arena(World.TradeMonopolyMode);
            var party = AssembleTradeDetachment(arena, 3);
            var posts = StartRivalMonopoly(arena);
            for (int i = 0; i < 140; i++)
            {
                arena.Review();
                arena.World.Tick(MatchSimulation.StepSeconds);
            }
            Assert.AreEqual(AiArmyPhase072.Muster, arena.Plan.Phase);
            Assert.IsFalse(arena.World.Events.Any(e => e.kind == "AITradeMonopolyResponse"));
            Assert.IsFalse(party.Any(unit => Targeting(unit, posts.nearest) || Targeting(unit, posts.exposed)));
        }

        [Test]
        public void TradeCountdownDoesNotPullTheDetachmentAwayFromAnAttackOnItsTown()
        {
            var arena = new Arena(World.TradeMonopolyMode);
            AssembleTradeDetachment(arena, 4);
            StartRivalMonopoly(arena);
            var town = arena.World.Entities.Single(e => e.Alive && e.owner == 0 && e.def.id == "town");
            var raider = arena.World.Spawn("musketeer", 1, arena.OpenUnitPoint("musketeer", arena.Plan.Home + Vector2.right * 12));
            arena.World.Fog.Tick(arena.World.Entities);
            arena.World.Fog.Reveal(1, town.position, 8);
            var attack = arena.World.Issue(new GameCommand
            {
                player = 1, kind = CommandKind.Order, actors = new[] { raider.id }, order = OrderKind.Attack, target = town.id
            });
            Assert.IsTrue(attack.accepted, attack.reason);
            Assert.IsTrue(arena.World.IsVisible(0, raider));
            arena.ReloadArmyPlan(reviewNow: true);
            arena.Review();
            Assert.AreEqual(AiArmyPhase072.Defend, arena.Plan.Phase);
            Assert.IsFalse(arena.World.Events.Any(e => e.kind == "AITradeMonopolyResponse"));
        }

        [Test]
        public void ScheduledFrenchAiBreaksTheOttomanCountdownAfterColdRestore()
        {
            var arena = new Arena(World.TradeMonopolyMode, map: MapTopology.Winding,
                playerCivilization: "france", rivalCivilization: "ottoman");
            var world = arena.World;
            AssembleTradeDetachment(arena, 4);
            var posts = StartRivalMonopoly(arena);
            world.Players[0].resources = default;
            var simulation = new MatchSimulation(world, 0);
            float started = world.Time;
            for (int i = 0; i < 400 && !world.Events.Any(e => e.kind == "AITradeMonopolyResponse"); i++)
                simulation.Step();
            var dispatch = world.Events.Single(e => e.kind == "AITradeMonopolyResponse");
            var targeted = world.Get(dispatch.target);
            Assert.That(dispatch.target, Is.EqualTo(posts.nearest.id).Or.EqualTo(posts.exposed.id));

            var savedWorld = JsonUtility.FromJson<WorldSnapshot>(JsonUtility.ToJson(world.CaptureState()));
            var savedSimulation = JsonUtility.FromJson<MatchSimulationSnapshot>(JsonUtility.ToJson(simulation.CaptureState()));
            var coldWorld = World.Restore(world.Rules, savedWorld);
            var cold = MatchSimulation.Restore(coldWorld, savedSimulation);
            for (int i = 0; i < 2100 && world.MapObjective.player >= 0 && coldWorld.MapObjective.player >= 0; i++)
            {
                Assert.IsTrue(simulation.Step());
                Assert.IsTrue(cold.Step());
            }
            var broken = world.Events.Single(e => e.kind == "MapTradeMonopolyBroken");
            var coldBroken = coldWorld.Events.Single(e => e.kind == "MapTradeMonopolyBroken");
            Assert.AreEqual(broken.time, coldBroken.time);
            Assert.IsTrue(Hit(world, arena.Gun, targeted));
            Assert.IsTrue(Hit(coldWorld, coldWorld.Get(arena.Gun.id), coldWorld.Get(targeted.id)));
            Assert.IsFalse(targeted.Alive);
            Assert.IsFalse(coldWorld.Get(targeted.id).Alive);
            Assert.AreEqual(-1, world.MapObjective.player);
            Assert.AreEqual(-1, coldWorld.MapObjective.player);
            TestContext.WriteLine($"TRADE_RELIEF_WINDING dispatched={dispatch.time - started:F2}s broken={broken.time - started:F2}s " +
                $"restoreBroken={coldBroken.time - started:F2}s");
        }

        private static EntityState[] AssembleTradeDetachment(Arena arena, int escortCount)
        {
            foreach (var surplus in arena.Screens.Skip(escortCount)) arena.World.Remove(surplus);
            var party = arena.Screens.Take(escortCount).Prepend(arena.Gun).ToArray();
            arena.Plan.RestoreState(null);
            arena.Review();
            arena.TickUntil(() => party.All(unit => unit.hold && Vector2.Distance(unit.position, arena.Plan.RallyPoint) < 10), 80);
            return party;
        }

        private static (EntityState nearest, EntityState exposed) StartRivalMonopoly(Arena arena)
        {
            var world = arena.World;
            var points = world.TradeSockets.Select(socket => world.Get(socket.entity).position)
                .OrderBy(position => (position - world.OpeningTownPosition(0)).sqrMagnitude).Take(2).ToArray();
            var nearest = world.Spawn("trade_post", 1, points[0]);
            var exposed = world.Spawn("trade_post", 1, points[1]);
            exposed.hp = world.MaxHp(exposed) * .20f;
            arena.Scout(nearest);
            arena.Scout(exposed);
            Assert.AreEqual(2, world.TradeMonopolyPosts(1));
            world.Players[1].age = 4;
            world.Players[1].resources = World.TradeMonopolyCost;
            Assert.IsTrue(world.Issue(new GameCommand { player = 1, kind = CommandKind.StartTradeMonopoly }).accepted);
            Assert.AreSame(nearest, world.AiTradeMonopolyTarget(0));
            return (nearest, exposed);
        }

        [Test]
        public void ActiveCaravanMissionKeepsItsPublicDestinationOverNearbyTower()
        {
            var arena = new Arena("escort_caravan");
            var tower = arena.Building("tower", new Vector2(73, 63));
            arena.Scout(tower);
            Assert.IsTrue(arena.World.TryAiObjectiveDestination(0, out var objective));
            Assert.IsTrue(arena.World.IsVisible(0, tower));

            arena.Review();

            Assert.Less(Vector2.Distance(arena.Plan.Destination, objective), .01f);
            Assert.IsFalse(Targeting(arena.Gun, tower));
        }

        [Test]
        public void CommittedSiegeReplaysAndColdRestoresActualAttackEvents()
        {
            var arena = new Arena();
            var tower = arena.Building("tower", new Vector2(73, 63));
            arena.Scout(tower);
            var state = new MatchSimulation(arena.World, new[] { 0 }, "standard").CaptureState();
            state.controllers.Single().armyPlan = arena.CommittedWave();
            var host = MatchSimulation.Restore(arena.World, state);
            var identity = ReplayIdentity.Create(arena.World.Rules, "siege-105", "siege-build", "siege-unity");
            using var recorder = new ReplayRecorder(host, identity, segmentId: "siege105-segment", anchorInterval: 60);

            for (int i = 0; i < 120 && !Hit(host.World, arena.Gun, tower); i++) Assert.IsTrue(host.Step());
            Assert.IsTrue(Hit(host.World, arena.Gun, tower), "The ordinary AI scheduler must fire on the siege objective");
            Assert.IsTrue(host.World.Events.Any(e => e.kind == "AISiegeFocus" && e.entity == arena.Gun.id && e.target == tower.id));
            var coldWorld = World.Restore(host.World.Rules, SnapshotCodec.Clone(host.World.CaptureState()));
            var cold = MatchSimulation.Restore(coldWorld, SnapshotCodec.Clone(host.CaptureState()));
            int before = host.World.Events.Count;

            for (int i = 0; i < 120; i++)
            {
                Assert.IsTrue(host.Step());
                Assert.IsTrue(cold.Step());
            }

            Assert.IsTrue(host.World.Events.Skip(before).Any(e => e.kind == "Damage" && e.entity == arena.Gun.id && e.target == tower.id));
            Assert.AreEqual(JsonUtility.ToJson(host.CaptureState()), JsonUtility.ToJson(cold.CaptureState()));
            Assert.AreEqual(JsonUtility.ToJson(host.World.CaptureState()), JsonUtility.ToJson(cold.World.CaptureState()));
            using var replay = new ReplaySession(host.World.Rules, recorder.Finish(), identity);
            Assert.IsTrue(replay.Seek(host.StepCount), replay.Error);
            Assert.IsTrue(replay.Verified, replay.Error);
            Assert.AreEqual(JsonUtility.ToJson(host.World.CaptureState()), JsonUtility.ToJson(replay.World.CaptureState()));
        }

        private static bool Targeting(EntityState unit, EntityState target) =>
            unit.orders.Count > 0 && unit.orders.Peek().kind == OrderKind.Attack && unit.orders.Peek().target == target.id;

        private static bool Hit(World world, EntityState attacker, EntityState target) =>
            world.Events.Any(e => e.kind == "Damage" && e.entity == attacker.id && e.target == target.id);
    }
}
