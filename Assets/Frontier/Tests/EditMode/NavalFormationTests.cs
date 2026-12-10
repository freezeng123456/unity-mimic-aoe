using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class NavalFormationTests
    {
        static readonly Vector2 Mouth=new Vector2(61,114);

        static World OpenWater(string map=MapTopology.Estuary)
        {
            var world=new World(Catalog.Load(),314159,"river","ottoman",5,map);
            foreach(var entity in world.Entities.Where(e=>e.def.id!="town"))world.Remove(entity);
            return world;
        }

        static EntityState Boat(World world,string type,Vector2 point)
            =>world.Spawn(type,0,world.WaterNavigation.NearestWalkable(point,world.Rules.Entity(type).radius));

        static EntityState[] Escorts(World world)=>new[]
        {
            Boat(world,"gunboat",new Vector2(55,96)),Boat(world,"gunboat",new Vector2(60,96)),
            Boat(world,"gunboat",new Vector2(52,102)),Boat(world,"gunboat",new Vector2(58,102))
        };

        static GameCommand Advance(EntityState[] ships,Vector2 point,MovementFormation formation,OrderKind order=OrderKind.Move)
            =>new GameCommand{player=0,kind=CommandKind.Order,actors=ships.Select(e=>e.id).ToArray(),point=point,order=order,formation=formation};

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static void SailToOrders(World world,EntityState[] ships,Vector2[] goals=null,Vector2[] start=null)
        {
            goals??=ships.Select(e=>e.orders.Peek().point).ToArray();
            start??=ships.Select(e=>e.position).ToArray();
            float time=world.Time;
            for(int i=0;i<750&&ships.Any(ship=>ship.orders.Count>0);i++)
            {
                world.Tick();
                foreach(var ship in ships)Assert.IsTrue(world.WaterNavigation.IsWalkable(ship.position,ship.def.radius));
            }
            for(int i=0;i<ships.Length;i++)
            {
                Assert.IsEmpty(ships[i].orders,$"{ships[i].def.id} did not arrive");
                Assert.Greater(Vector2.Distance(ships[i].position,start[i]),4);
                Assert.Less(Vector2.Distance(ships[i].position,goals[i]),1.3f);
            }
            Debug.Log($"FLEET_FORMATION reached={ships.Length} seconds={world.Time-time:F2}");
        }

        [TestCase(MovementFormation.Flank)]
        [TestCase(MovementFormation.Square)]
        public void FleetsPhysicallyReachTheirWingsAndSquareCorners(MovementFormation shape)
        {
            var world=OpenWater();
            var fleet=Escorts(world);
            Vector2 forward=(Mouth-fleet.Aggregate(Vector2.zero,(sum,ship)=>sum+ship.position)/fleet.Length).normalized;
            Vector2 side=new Vector2(forward.y,-forward.x);
            var result=world.Issue(Advance(fleet,Mouth,shape));
            Accept(result);
            StringAssert.DoesNotContain("narrow water",result.reason);
            SailToOrders(world,fleet);
            var points=fleet.Select(ship=>ship.position-Mouth).ToArray();
            Assert.AreEqual(2,points.Count(point=>Vector2.Dot(point,side)>2));
            Assert.AreEqual(2,points.Count(point=>Vector2.Dot(point,side)<-2));
            if(shape==MovementFormation.Square)
                foreach(var point in points)
                    Assert.That(Mathf.Abs(Vector2.Dot(point,side)),Is.EqualTo(Mathf.Abs(Vector2.Dot(point,forward))).Within(.16f));
            else
                Assert.AreEqual(2,points.Count(point=>Vector2.Dot(point,forward)>.8f));
        }

        [Test]
        public void ALoadedArmedTransportSailsInsideItsRingAndKeepsItsCourse()
        {
            var world=OpenWater();
            var fluyt=Boat(world,World.Fluyt,new Vector2(66,94));
            var passenger=world.Spawn("musketeer",0,world.Navigation.NearestWalkable(new Vector2(73,94),.6f));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Embark,actors=new[]{passenger.id},target=fluyt.id,point=passenger.position}));
            for(int i=0;i<600&&passenger.garrisonedIn==0;i++)world.Tick();
            Assert.AreEqual(fluyt.id,passenger.garrisonedIn);
            var escorts=Escorts(world);
            var fleet=escorts.Append(fluyt).ToArray();
            var before=LanProjection.Full(world,"fleet","epoch",1,0);
            var replica=new LanReplica(world.Rules);
            replica.Install(before);
            var match=new MatchSimulation(world);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","fleet-formation","fleet-test-engine");
            using var recorder=new ReplayRecorder(match,identity,segmentId:"fleet-formation-256",anchorInterval:20);
            var result=recorder.Issue(Advance(fleet,Mouth,MovementFormation.Ring,OrderKind.AttackMove));
            Accept(result);
            StringAssert.DoesNotContain("narrow water",result.reason);
            Assert.AreEqual(OrderKind.Move,fluyt.orders.Peek().kind);
            Assert.IsTrue(escorts.All(ship=>ship.orders.Peek().kind==OrderKind.AttackMove));
            Assert.AreEqual(1,fleet.Select(ship=>ship.orders.Peek().formationGroup).Distinct().Count());
            Assert.That(Vector2.Distance(fluyt.orders.Peek().point,Mouth),Is.LessThan(.15f));
            Assert.IsTrue(escorts.All(ship=>Vector2.Distance(ship.orders.Peek().point,Mouth)>4));
            var goals=fleet.Select(ship=>ship.orders.Peek().point).ToArray();
            var origins=fleet.Select(ship=>ship.position).ToArray();

            for(int i=0;i<22;i++)Assert.IsTrue(match.Step());
            var after=LanProjection.Full(world,"fleet","epoch",2,match.StepCount);
            Assert.IsTrue(replica.Apply(LanProjection.Delta(before,after,world.Events)),replica.Error);
            Assert.AreEqual(OrderKind.Move,replica.World.Get(fluyt.id).orders.Peek().kind);
            Assert.AreEqual(OrderKind.AttackMove,replica.World.Get(escorts[0].id).orders.Peek().kind);
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".replay.json");
            try
            {
                ReplayStore.Write(path,recorder.Capture(),world.Rules,identity);
                using var replay=new ReplaySession(world.Rules,ReplayStore.Read(path,world.Rules,identity),identity);
                replay.Advance(23);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(replay.World,replay.Simulation));
            }
            finally{File.Delete(path);}

            SailToOrders(world,fleet,goals,origins);
            Assert.AreEqual(fluyt.id,passenger.garrisonedIn);
            Assert.That(Vector2.Distance(fluyt.position,Mouth),Is.LessThan(.1f));
            Assert.IsTrue(escorts.All(ship=>Vector2.Distance(ship.position,fluyt.position)>3));
        }

        [Test]
        public void ShellsHitAnEnemyWhileTheCivilianTransportContinues()
        {
            var world=OpenWater();
            var transport=Boat(world,"transport_ship",new Vector2(64,95));
            var fleet=Escorts(world).Append(transport).ToArray();
            var enemy=world.Spawn("gunboat",1,world.WaterNavigation.NearestWalkable(new Vector2(68,103),1));
            enemy.hold=true;
            world.Fog.Tick(world.Entities);
            var accepted=world.Issue(Advance(fleet,Mouth,MovementFormation.Ring,OrderKind.AttackMove));
            Accept(accepted);
            StringAssert.DoesNotContain("narrow water",accepted.reason);
            float distance=Vector2.Distance(transport.position,transport.orders.Peek().point);
            float enemyHealth=enemy.hp;
            for(int i=0;i<100&&enemy.hp>=enemyHealth;i++)world.Tick();
            Assert.Less(enemy.hp,enemyHealth);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&e.player==0&&e.target==enemy.id));
            Assert.AreEqual(OrderKind.Move,transport.orders.Peek().kind);
            Assert.Less(Vector2.Distance(transport.position,transport.orders.Peek().point),distance-1);
            Debug.Log($"FLEET_ESCORT enemy_damage={enemyHealth-enemy.hp:F2} transport_advance={distance-Vector2.Distance(transport.position,transport.orders.Peek().point):F2}");
        }

        [Test]
        public void AWideRingUsesAColumnInTheNarrowRiver()
        {
            var world=OpenWater(MapTopology.River);
            var ships=Enumerable.Range(0,8).Select(i=>Boat(world,"frigate",new Vector2(64,9+i*4))).ToArray();
            var result=world.Issue(Advance(ships,new Vector2(64,85),MovementFormation.Ring));
            Accept(result);
            StringAssert.Contains("Column in narrow water",result.reason);
            Assert.IsTrue(ships.All(ship=>Mathf.Abs(ship.orders.Peek().point.x-64)<.1f));
            SailToOrders(world,ships);
        }

        [Test]
        public void ASeaFormationCannotReplaceOrdersOnAMixedSelection()
        {
            var world=OpenWater();
            var ships=Escorts(world);
            var land=world.Spawn("pike",0,new Vector2(25,25));
            var accepted=world.Issue(Advance(ships.Append(land).ToArray(),Mouth,MovementFormation.Square));
            Assert.IsFalse(accepted.accepted);
            Assert.IsTrue(ships.Append(land).All(unit=>unit.orders.Count==0));
        }
    }
}
