using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class NavalScouting265Tests
    {
        [TestCase(MapTopology.Winding)]
        [TestCase(MapTopology.Estuary)]
        public void NavalScoutExploresWaterWithoutTakingLandRoutes(string map)
        {
            var world=WaterMap(map);
            var scout=Boat(world,0,"gunboat",new Vector2(64,22));
            Vector2 origin=scout.position;
            world.Fog.Tick(world.Entities);
            int before=ExploredWater(world,0);
            Accept(Order(world,scout,OrderKind.Scout));

            for(int i=0;i<220;i++)
            {
                world.Tick();
                var leg=scout.orders.Peek();
                Assert.IsTrue(world.WaterNavigation.IsWalkable(scout.position,scout.def.radius));
                if(leg.hasResolvedPoint)
                    Assert.IsTrue(world.WaterNavigation.IsWalkable(leg.resolvedPoint,scout.def.radius));
            }
            int explored=ExploredWater(world,0)-before;
            Debug.Log($"NAVAL_SCOUT map={map} reached={scout.position} start={origin} explored={explored}");
            Assert.Greater(Vector2.Distance(origin,scout.position),12);
            Assert.Greater(explored,50);
            Assert.IsFalse(world.Events.Any(e=>e.entity==scout.id&&e.kind=="AttackPrepared"));
        }

        [Test]
        public void OnlyVisibleWeaponsCanTurnAWarshipScoutBack()
        {
            var world=WaterMap(MapTopology.River);
            var scout=Boat(world,0,"gunboat",new Vector2(63,55));
            var attacker=Boat(world,1,"frigate",new Vector2(63,65));
            attacker.attackReadyAt=1000;
            attacker.hold=true;
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0,attacker));
            Accept(Order(world,scout,OrderKind.Scout));
            world.Tick();

            var retreat=scout.orders.Peek();
            Assert.IsTrue(retreat.hasResolvedPoint);
            Assert.IsTrue(retreat.scoutRetreat);
            Assert.IsTrue(world.WaterNavigation.IsWalkable(retreat.resolvedPoint,scout.def.radius));
            Assert.AreNotEqual(VisibilityState.Unexplored,world.Fog.At(0,retreat.resolvedPoint));
            Assert.Greater(Vector2.Distance(retreat.resolvedPoint,attacker.position),Vector2.Distance(scout.position,attacker.position));
            float distance=Vector2.Distance(scout.position,attacker.position);
            for(int i=0;i<20;i++)world.Tick();
            Assert.Greater(Vector2.Distance(scout.position,attacker.position),distance+2);
            Debug.Log($"NAVAL_SCOUT_RETREAT clearanceGain={Vector2.Distance(scout.position,attacker.position)-distance:F2}");

            var hiddenWorld=WaterMap(MapTopology.River);
            var hiddenScout=Boat(hiddenWorld,0,"gunboat",new Vector2(63,55));
            var unseen=Boat(hiddenWorld,1,"frigate",new Vector2(63,102));
            unseen.hold=true;
            unseen.attackReadyAt=1000;
            hiddenWorld.Fog.Tick(hiddenWorld.Entities);
            Assert.IsFalse(hiddenWorld.IsVisible(0,unseen));
            Accept(Order(hiddenWorld,hiddenScout,OrderKind.Scout));
            hiddenWorld.Tick();
            Assert.IsTrue(hiddenScout.orders.Peek().hasResolvedPoint);
            Assert.IsFalse(hiddenScout.orders.Peek().scoutRetreat);
        }

        [Test]
        public void CrewedTransportAndCivilianVesselsKeepTheirExistingOrders()
        {
            var world=WaterMap(MapTopology.Estuary);
            var scout=Boat(world,0,"gunboat",new Vector2(72,104));
            var transport=Boat(world,0,"fluyt",new Vector2(67,110));
            var fishing=Boat(world,0,"fishing_boat",new Vector2(74,112));
            var unarmed=Boat(world,0,"transport_ship",new Vector2(61,111));
            var passenger=world.Spawn("musketeer",0,world.OpeningTownPosition(0));
            transport.occupants.Add(passenger.id);
            passenger.garrisonedIn=transport.id;
            passenger.position=transport.position;
            foreach(var boat in new[]{transport,fishing,unarmed})
            {
                var destination=world.WaterNavigation.NearestWalkable(boat.position+Vector2.up*4,boat.def.radius);
                Accept(Order(world,boat,OrderKind.Move,destination));
                Assert.IsFalse(Order(world,boat,OrderKind.Scout).accepted);
                Assert.AreEqual(OrderKind.Move,boat.orders.Peek().kind);
            }
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Scout,
                actors=new[]{scout.id,transport.id,fishing.id,unarmed.id}}));
            Assert.AreEqual(OrderKind.Scout,scout.orders.Peek().kind);
            foreach(var boat in new[]{transport,fishing,unarmed})
                Assert.AreEqual(OrderKind.Move,boat.orders.Peek().kind);

            var manual=world.WaterNavigation.NearestWalkable(scout.position+Vector2.down*6,scout.def.radius);
            Accept(Order(world,scout,OrderKind.Move,manual));
            Assert.AreEqual(OrderKind.Move,scout.orders.Single().kind);
        }

        private static World WaterMap(string map)
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",5,map);
            foreach(var entity in world.Entities.Where(e=>e.def.id!="town"))world.Remove(entity);
            return world;
        }

        private static EntityState Boat(World world,int player,string id,Vector2 point)
            =>world.Spawn(id,player,world.WaterNavigation.NearestWalkable(point,world.Rules.Entity(id).radius));

        private static CommandResult Order(World world,EntityState boat,OrderKind kind,Vector2 point=default)
            =>world.Issue(new GameCommand{player=boat.owner,kind=CommandKind.Order,actors=new[]{boat.id},order=kind,point=point});

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        private static int ExploredWater(World world,int observer)
        {
            int count=0;
            for(int z=0;z<128;z++)
                for(int x=0;x<128;x++)
                {
                    var point=new Vector2(x+.5f,z+.5f);
                    if(world.IsWater(point)&&world.Fog.At(observer,point)!=VisibilityState.Unexplored)count++;
                }
            return count;
        }
    }
}
