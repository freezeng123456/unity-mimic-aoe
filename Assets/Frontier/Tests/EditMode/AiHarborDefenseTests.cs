using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AiHarborDefenseTests
    {
        private static World PreparedHarbor(string civilization,string map,out EntityState dock)
        {
            var world=new World(Catalog.Load(),314159,civilization,"ottoman",2,map);
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(5000,5000,5000);
            world.Fog.Reveal(0,new Vector2(64,64),180);
            foreach(var guardian in world.Entities.Where(e=>e.Alive&&World.Guardian(e)).ToArray())world.Remove(guardian);
            var dockPoint=world.Layout.DockSites[0].First(point=>world.CanBuild(0,"dock",point)=="");
            dock=world.Spawn("dock",0,dockPoint);
            var outward=world.DockWaterDirection(dockPoint);
            var side=new Vector2(-outward.y,outward.x);
            for(int i=-4;i<=4;i++)
                world.Spawn(world.WorkerDefinition(0).id,0,world.Navigation.NearestWalkable(dockPoint-outward*11+side*(i*1.8f),.45f));
            for(int i=-2;i<=2;i++)
                world.Spawn("pike",0,world.Navigation.NearestWalkable(dockPoint-outward*16+side*(i*2),.45f));
            return world;
        }

        private static void Until(MatchSimulation simulation,Func<bool> condition,int limit)
        {
            for(int i=0;i<limit&&!condition()&&simulation.Step();i++){}
            Assert.IsTrue(condition(),$"Condition not reached at {simulation.World.Time:F1} s, wallet {simulation.World.Players[0].resources}");
        }

        private static SimEvent DefenseFor(World world,EntityState dock)=>
            world.Events.FirstOrDefault(item=>item.kind=="AIHarborDefense"&&item.player==dock.owner&&item.target==dock.id);

        [TestCase("france",MapTopology.River,"tower")]
        [TestCase("russia",MapTopology.Winding,"blockhouse")]
        public void HarborGetsAPaidBatteryThatActuallyFiresIntoTheBerth(string civilization,string map,string defenseId)
        {
            var world=PreparedHarbor(civilization,map,out var dock);
            var simulation=new MatchSimulation(world,0);
            Until(simulation,()=>DefenseFor(world,dock)!=null,1000);
            var order=DefenseFor(world,dock);
            var defense=world.Get(order.entity);
            Assert.AreEqual(defenseId,defense.def.id);
            Assert.AreEqual(world.EntityCost(0,defense.def),defense.paidConstruction);
            Assert.Less(Vector2.Distance(dock.position,defense.position),16.1f);
            Assert.IsFalse(world.IsBridgeApproach(defense.position));
            Until(simulation,()=>defense.Complete,1500);
            float completedAt=world.Time;
            var inland=dock.position-world.DockWaterDirection(dock.position)*12;
            var worker=world.Spawn(world.WorkerDefinition(0).id,0,world.Navigation.NearestWalkable(inland,.45f));
            var dockAccess=world.WorkPoint(dock,worker);
            var move=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{worker.id},point=dockAccess});
            Assert.IsTrue(move.accepted,move.reason);
            for(int i=0;i<180&&Vector2.Distance(worker.position,dockAccess)>.35f;i++)world.Tick(.1f);
            Assert.LessOrEqual(Vector2.Distance(worker.position,dockAccess),.35f,"A worker can still reach the dock's land approach");
            var vessel=world.Rules.Entity("gunboat");
            var frontage=dock.position+world.DockWaterDirection(dock.position)*(World.DockQuayLength+vessel.radius+2);
            var berth=world.WaterNavigation.NearestWalkable(frontage,vessel.radius);
            var attacker=world.Spawn(vessel.id,1,berth);
            world.Fog.Reveal(0,berth,5);
            float hp=attacker.hp;
            Until(simulation,()=>world.Events.Any(item=>item.kind=="AttackPrepared"&&item.entity==defense.id&&item.target==attacker.id),120);
            Until(simulation,()=>attacker.hp<hp,120);
            TestContext.WriteLine($"Harbor report: {civilization} {map}, {defense.def.id} at {defense.position}, construction {completedAt:F1}s, attacker damage {hp-attacker.hp:F1}");
            Assert.AreEqual(1,world.Events.Count(item=>item.kind=="AIHarborDefense"&&item.target==dock.id));
        }

        [Test] public void AlreadyCoveredAndCommerceHarborsDoNotRequestANewBattery()
        {
            var covered=PreparedHarbor("france",MapTopology.River,out var dock);
            var shore=covered.DockWaterDirection(dock.position);
            var side=new Vector2(-shore.y,shore.x);
            var point=dock.position-shore*5+side*7;
            var tower=covered.Spawn("tower",0,point);
            var simulation=new MatchSimulation(covered,0);
            for(int i=0;i<150;i++)Assert.IsTrue(simulation.Step());
            Assert.IsTrue(tower.Alive);
            Assert.IsNull(DefenseFor(covered,dock));

            var commerce=PreparedHarbor("france",MapTopology.River,out var tradeDock);
            var mode=commerce.ConfigureMapObjective(World.CommerceLeagueMode);
            Assert.IsTrue(mode.accepted,mode.reason);
            simulation=new MatchSimulation(commerce,0);
            for(int i=0;i<150;i++)Assert.IsTrue(simulation.Step());
            Assert.IsNull(DefenseFor(commerce,tradeDock));
        }

        [TestCase(MapTopology.River)]
        [TestCase(MapTopology.Estuary)]
        public void OriginalResourceOpeningFinishesItsDockFishingAndHarborDefense(string map)
        {
            var world=new World(Catalog.Load(),314159,"coast","coast",2,map);
            Assert.AreEqual(new Cost(300,300,100),world.Players[0].resources);
            Assert.AreEqual(1,world.Players[0].age);
            var simulation=new MatchSimulation(world,0,1);
            SimEvent battery=null,fish=null;
            int cursor=0;
            for(int step=0;step<14000&&simulation.Step();step++)
            {
                for(;cursor<world.Events.Count;cursor++)
                {
                    var item=world.Events[cursor];
                    if(item.player!=0)continue;
                    if(item.kind=="AIHarborDefense")battery??=item;
                    if(item.kind=="Gather"&&item.amount>0&&world.Get(item.entity)?.def.fishingBoat==true)fish??=item;
                }
                if(fish!=null&&battery!=null&&world.Get(battery.entity).Complete)break;
            }
            var dockReady=world.Events.FirstOrDefault(item=>item.kind=="BuildingComplete"&&item.player==0&&world.Get(item.entity)?.def.id=="dock");
            TestContext.WriteLine($"Opening report: {map}, dock completion {dockReady?.time:F1}s, first fish {fish?.time:F1}s, battery order {battery?.time:F1}s, clock {world.Time:F1}s, winner {world.Winner}, wallet {world.Players[0].resources}.");
            Assert.IsNotNull(fish);
            Assert.IsNotNull(battery);
            Assert.IsTrue(world.Get(battery.entity).Complete);
            var defense=world.Get(battery.entity);
            var dock=world.Get(battery.target);
            Assert.IsTrue(dock.Complete&&dock.Alive&&defense.Alive);
            Assert.IsTrue(world.Events.Any(item=>item.kind=="Payment"&&item.player==0&&item.message.StartsWith("Foundation River Dock: ")));
            Assert.IsTrue(world.Events.Any(item=>item.kind=="Payment"&&item.player==0&&item.message.StartsWith("Fishing Boat ×")));
            Assert.AreEqual(world.EntityCost(0,defense.def),defense.paidConstruction);
            TestContext.WriteLine($"Original resource report: dock {dock.position}, first fishing income {fish.time:F1}s, battery ordered {battery.time:F1}s, both complete {world.Time:F1}s.");
        }
    }
}
