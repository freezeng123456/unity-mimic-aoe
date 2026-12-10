using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class BeaconHoldTests
    {
        [TestCase(MapTopology.Frontier,2)]
        [TestCase(MapTopology.Winding,2)]
        [TestCase(MapTopology.Highlands,4)]
        public void StandardMapOffersAccessibleDryCaptureGround(string map,int players)
        {
            var world=NewWorld(map,players);
            Start(world);
            var center=world.MapObjective.center;
            Assert.IsFalse(world.IsWater(center));
            Assert.IsTrue(world.Navigation.IsWalkable(center,2.5f));
            world.Players[0].resources=new Cost(999,999,999);
            StringAssert.Contains("capture ground",world.CanBuild(0,"house",center));
            for(int slot=0;slot<players;slot++)
            {
                Assert.IsTrue(world.TryAiObjectiveDestination(slot,out var destination));
                Assert.AreEqual(center,destination);
            }
        }

        [Test]
        public void SeparatedIslandsRejectACommonLandObjective()
        {
            var world=NewWorld(MapTopology.GeneratedStrait,2);
            Assert.IsTrue(world.Layout.RequiresTransport);
            Assert.IsFalse(world.ConfigureMapObjective(World.BeaconHoldMode).accepted);
            Assert.AreEqual("elimination",world.MapObjective.mode);
        }

        [Test]
        public void AlliedHandoffAndContestationSurviveRestoreBeforeRivalVictory()
        {
            var world=NewWorld(MapTopology.Frontier,4);
            Start(world);
            var state=world.MapObjective;
            world.Spawn("villager",0,state.center);
            world.Tick(1);
            Assert.AreEqual(-1,state.player,"Villagers cannot claim the beacon.");
            var blue=HoldPike(world,0,Vector2.left*3);
            world.Tick(12);
            Assert.AreEqual(12,state.progress,.01f);
            world.Remove(blue);
            var green=HoldPike(world,2,Vector2.left*3);
            world.Tick(3);
            Assert.AreEqual(2,state.player);
            Assert.AreEqual(15,state.progress,.01f,"A teammate holds the same clock.");
            var red=HoldPike(world,1,Vector2.right*3);
            world.Tick(9);
            Assert.IsTrue(state.contested);
            Assert.AreEqual(15,state.progress,.01f);

            world=World.Restore(world.Rules,world.CaptureState());
            state=world.MapObjective;
            Assert.AreEqual(2,state.player);
            Assert.IsTrue(state.contested);
            world.Remove(world.Get(green.id));
            world.Tick(1);
            Assert.AreEqual(1,state.player);
            Assert.IsFalse(state.contested);
            Assert.AreEqual(1,state.progress,.01f,"The other team starts its own full clock.");
            Assert.IsTrue(world.Get(red.id).Alive);
            for(int i=0;i<World.BeaconHoldSeconds&&!world.IsMatchEnded;i++)world.Tick(1);

            Assert.AreEqual(1,world.Winner);
            Assert.AreEqual("won",state.status);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="MapObjectiveWon"));
            Assert.AreEqual(World.BeaconHoldSeconds,state.progress);
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()));
        }

        [Test]
        public void EmptyBeaconLosesItsClockAndEliminationStillEndsTheMatch()
        {
            var world=NewWorld(MapTopology.Frontier,2);
            Start(world);
            var soldier=HoldPike(world,0,Vector2.left);
            world.Tick(8);
            Assert.AreEqual(8,world.MapObjective.progress);
            world.Remove(soldier);
            world.Tick(2);
            Assert.AreEqual(0,world.MapObjective.progress);
            Assert.AreEqual(-1,world.MapObjective.player);
            Assert.IsTrue(world.Issue(new GameCommand{player=1,kind=CommandKind.Resign}).accepted);
            Assert.AreEqual(0,world.Winner);
            Assert.AreEqual("ended",world.MapObjective.status);
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()));
        }

        [Test]
        public void FrenchAndOttomanAiReachTheBeaconFromAnUnmodifiedOpening()
        {
            var world=NewWorld(MapTopology.Frontier,2);
            Start(world);
            var simulation=new MatchSimulation(world,0,1);
            for(int step=0;step<7500&&!world.IsMatchEnded;step++)
            {
                simulation.Step();
                if(world.Events.Any(e=>e.kind=="MapObjectiveContest"&&e.message=="Signal beacon contested"))break;
            }
            var control=world.Events.FirstOrDefault(e=>e.kind=="MapBeaconControl"&&e.player>=0);
            var contest=world.Events.FirstOrDefault(e=>e.kind=="MapObjectiveContest"&&e.message=="Signal beacon contested");
            Assert.IsNotNull(control,"A real AI army must move onto the objective.");
            Assert.IsNotNull(contest,"Both AI armies must actually arrive and contest the beacon.");
            Debug.Log($"BEACON_AI center={world.MapObjective.center} first=P{control.player+1}@{control.time:F1}s contest={contest.time:F1}s");
        }

        [Test]
        public void ContestDetachmentCrossesTheRingBeforeTheRivalClockExpires()
        {
            var world = NewWorld(MapTopology.Winding, 2);
            Start(world);
            var center = world.MapObjective.center;
            Vector2 towardHome = (world.OpeningTownPosition(0) - center).normalized;
            Vector2 across = new Vector2(-towardHome.y, towardHome.x);
            for (int i = 0; i < 5; i++)
            {
                var holder = SpawnNear(world, "pike", 1, center + towardHome * 6.6f + across * (i - 2) * 1.55f);
                holder.hold = true;
                holder.attackReadyAt = 10000;
                Assert.That(Vector2.Distance(holder.position, center), Is.LessThan(World.BeaconRadius));
            }
            for (int i = 0; i < 296; i++) world.Tick(1);
            Assert.AreEqual(1, world.MapObjective.player);
            Assert.AreEqual(296, world.MapObjective.progress, .01f);

            var attack = Enumerable.Range(0, 6).Select(i => SpawnNear(world, "musketeer", 0,
                center + towardHome * 16 + across * (i - 2.5f) * 1.5f)).ToArray();
            Assert.IsTrue(attack.All(unit => Vector2.Distance(unit.position, center) > World.BeaconRadius));
            foreach(var unit in attack)unit.attackReadyAt = world.Time + 8;
            world.Fog.Tick(world.Entities);
            var simulation = CommitWave(world, attack);
            var started = world.Time;
            simulation.Step();
            Assert.AreEqual(2, attack.Count(unit => unit.orders.Count > 0 && unit.orders.Peek().kind == OrderKind.Move));
            AdvanceUntil(simulation, () => world.MapObjective.contested, 6);

            Assert.AreEqual(1, world.MapObjective.player);
            Assert.That(world.MapObjective.progress, Is.LessThan(World.BeaconHoldSeconds));
            Assert.That(attack.Count(unit => Vector2.Distance(unit.position, center) <= World.BeaconRadius), Is.GreaterThan(0));
            TestContext.WriteLine($"BEACON_LATE_CONTEST after={world.Time - started:F2}s rivalClock={world.MapObjective.progress:F2}s");
        }

        [Test]
        public void SurvivorsKeepTheWinningClockWhileTheAiMustersAgain()
        {
            var world = NewWorld(MapTopology.Frontier, 2);
            Start(world);
            var center = world.MapObjective.center;
            Vector2 towardHome = (world.OpeningTownPosition(0) - center).normalized;
            Vector2 across = new Vector2(-towardHome.y, towardHome.x);
            var survivors = new[]
            {
                HoldPike(world,0,towardHome * 8 + across * 1.5f),
                HoldPike(world,0,towardHome * 8 - across * 1.5f)
            };
            var detachment = Enumerable.Range(0,4).Select(i => SpawnNear(world,"musketeer",0,
                center + towardHome * 16 + across * (i - 1.5f) * 2)).ToArray();
            for(int i=0;i<296;i++)world.Tick(1);
            Assert.AreEqual(296,world.MapObjective.progress,.01f);

            var simulation = CommitWave(world,survivors.Concat(detachment).ToArray());
            foreach(var unit in detachment)world.Remove(unit);
            float started = world.Time;
            simulation.Step();
            Assert.AreEqual(AiArmyPhase072.Muster,simulation.CaptureState().controllers.Single().armyPlan.phase);
            Assert.IsTrue(survivors.All(unit=>unit.hold&&unit.orders.Count==0));
            AdvanceUntil(simulation,()=>world.IsMatchEnded,5);

            Assert.AreEqual(0,world.Winner);
            Assert.AreEqual(World.BeaconHoldSeconds,world.MapObjective.progress);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="MapBeaconControl"));
            TestContext.WriteLine($"BEACON_SURVIVORS winner={world.Winner} after={world.Time-started:F2}s");
        }

        [Test]
        public void WoundedGuardHandsOverOnlyAfterHealthyReinforcementsReachAnAlliedBeacon()
        {
            var world = NewWorld(MapTopology.Frontier, 4);
            Start(world);
            var center = world.MapObjective.center;
            Vector2 towardHome = (world.OpeningTownPosition(0) - center).normalized;
            Vector2 across = new Vector2(-towardHome.y, towardHome.x);
            var ally = HoldPike(world, 2, across * 4);
            world.Tick(12);
            Assert.AreEqual(2, world.MapObjective.player);
            var anchors = new[]{SpawnNear(world,"pike",0,center+across*2),SpawnNear(world,"pike",0,center-across*2)};
            var reserves = Enumerable.Range(0,5).Select(i => SpawnNear(world,"musketeer",0,
                center+across*13+towardHome*(i-2)*1.6f)).ToArray();
            var rivals = Enumerable.Range(0,3).Select(i => SpawnNear(world,"hussar",1,
                center+across*(15+i*.55f)+towardHome*(i-1)*2)).ToArray();
            foreach(var rival in rivals)
            {
                rival.hold = true;
                rival.attackReadyAt = 10000;
            }
            world.Fog.Tick(world.Entities);
            var simulation = CommitWave(world,anchors.Concat(reserves).ToArray());
            simulation.Step();
            Assert.IsTrue(anchors.All(unit=>unit.hold));
            Assert.IsTrue(reserves.Any(unit=>unit.orders.Count>0&&unit.orders.Peek().kind==OrderKind.Attack&&
                rivals.Any(rival=>rival.id==unit.orders.Peek().target)));
            world.Remove(ally);
            simulation.Step();
            Assert.AreEqual(0,world.MapObjective.player);
            Assert.Greater(world.MapObjective.progress,12);

            var wounded = anchors[0];
            world.ApplyDamage(wounded,world.MaxHp(wounded)*.52f/(1-wounded.def.siegeResist),DamageKind.Siege,-1);
            Assert.That(wounded.hp/world.MaxHp(wounded),Is.InRange(.40f,.52f));
            var watchSince = world.Time;
            bool Entering(EntityState unit) => unit.orders.Count>0&&unit.orders.Peek().kind==OrderKind.Move&&
                Vector2.Distance(unit.orders.Peek().point,center)<World.BeaconRadius;
            AdvanceUntil(simulation,()=>reserves.Any(Entering),20);
            var sent = world.Time;
            Assert.IsTrue(wounded.hold,"A replacement order alone cannot vacate the circle");
            Assert.IsTrue(reserves.All(unit=>Vector2.Distance(unit.position,center)>World.BeaconRadius-1));

            var coldWorld = World.Restore(world.Rules,world.CaptureState());
            var cold = MatchSimulation.Restore(coldWorld,simulation.CaptureState());
            bool Relieved(EntityState unit) => !unit.hold&&unit.orders.Count>0&&unit.orders.Peek().kind==OrderKind.Move&&
                Vector2.Distance(unit.orders.Peek().point,center)>World.BeaconRadius;
            for(int i=0;i<230&&!Relieved(wounded)&&simulation.Step();i++)Assert.IsTrue(cold.Step());
            Assert.IsTrue(Relieved(wounded));
            Assert.IsTrue(Relieved(coldWorld.Get(wounded.id)));
            Assert.IsTrue(reserves.Any(unit=>unit.hold&&Vector2.Distance(unit.position,center)<World.BeaconRadius));
            Assert.AreEqual(world.MapObjective.progress,coldWorld.MapObjective.progress);
            Assert.AreEqual(0,world.MapObjective.player);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="MapBeaconControl"),"Allied handoff preserves the team clock without losing the position");
            Assert.Greater(world.MapObjective.progress,12 + world.Time - watchSince - .01f);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&reserves.Any(unit=>unit.id==e.entity)&&rivals.Any(rival=>rival.id==e.target)));
            TestContext.WriteLine($"BEACON_GUARD_RELIEF replacementTravel={world.Time - sent:F2}s clock={world.MapObjective.progress:F2}s");
        }

        private static MatchSimulation CommitWave(World world,EntityState[] units)
        {
            world.Players[0].resources = default;
            var saved = new MatchSimulation(world,0).CaptureState();
            var army = saved.controllers.Single().armyPlan;
            army.phase = AiArmyPhase072.March;
            army.initialWaveSize = units.Length;
            army.wave = units.Select(unit=>unit.id).ToArray();
            army.destination = world.MapObjective.center;
            return MatchSimulation.Restore(world,saved);
        }

        private static void AdvanceUntil(MatchSimulation simulation,System.Func<bool> condition,float seconds)
        {
            int steps=Mathf.CeilToInt(seconds/MatchSimulation.StepSeconds);
            for(int i=0;i<steps&&!condition();i++)
                if(!simulation.Step())break;
            Assert.IsTrue(condition(),"The beacon position must change before the timeout");
        }

        private static EntityState SpawnNear(World world,string definition,int player,Vector2 point) =>
            world.Spawn(definition,player,world.Navigation.NearestWalkable(point,world.Rules.Entity(definition).radius));

        private static World NewWorld(string map,int count)
        {
            var civs=new[]{"france","ottoman","coast","river"}.Take(count).ToArray();
            return new World(Catalog.Load(),314159,civs,new[]{0,1,0,1}.Take(count).ToArray(),5,map);
        }

        private static void Start(World world)
        {
            var result=world.ConfigureMapObjective(World.BeaconHoldMode);
            Assert.IsTrue(result.accepted,result.reason);
            Assert.AreEqual(-1,world.MapObjective.player);
        }

        private static EntityState HoldPike(World world,int player,Vector2 offset)
        {
            var unit=world.Spawn("pike",player,world.MapObjective.center+offset);
            unit.hold=true;
            unit.attackReadyAt=10000;
            return unit;
        }
    }
}
