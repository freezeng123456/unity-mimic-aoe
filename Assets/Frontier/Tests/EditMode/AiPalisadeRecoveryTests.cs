using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AiPalisadeRecoveryTests
    {
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        private static World PreparedDefense(out EntityState[] fortifications,out Vector2 outward)
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",2);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(5000,5000,5000);
            world.Fog.Reveal(0,new Vector2(64,64),180);
            world.Fog.Reveal(1,new Vector2(64,64),180);
            var town=world.Entities.First(e=>e.owner==0&&e.def.id=="town");
            var sites=Enumerable.Range(0,7).SelectMany(x=>Enumerable.Range(0,7).Select(y=>new Vector2(24+x*3,34+y*3)));
            var line=sites.Select(site=>world.PreviewPalisadeLine(0,site,site+Vector2.right*8))
                .First(site=>site.Valid&&Vector2.Distance(site.Center(1),town.position)<22&&
                    Mathf.Abs(site.Center(1).y-town.position.y)>8&&world.Navigation.IsAreaFree(site.Center(1),14,14));
            outward=Vector2.up*Mathf.Sign(line.Center(1).y-town.position.y);
            var worker=world.Spawn(world.WorkerDefinition(0).id,0,line.Center(1)-outward*5);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.BuildPalisadeLine,actors=new[]{worker.id},
                point=line.Start,choice=line.Heading,count=line.Count,index=2}));
            var sitesBuilt=world.Entities.Where(e=>e.owner==0&&World.IsPalisade(e.def.id)).ToArray();
            for(int i=0;i<1000&&sitesBuilt.Any(e=>!e.Complete);i++)world.Tick(.1f);
            Assert.AreEqual(3,sitesBuilt.Length);
            Assert.IsTrue(sitesBuilt.All(e=>e.Complete),worker.status);
            fortifications=sitesBuilt;
            return world;
        }

        private static void FireAt(World world,EntityState cannon,EntityState target)
        {
            target.hp=30;
            world.Fog.Reveal(1,target.position,25);
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{cannon.id},target=target.id}));
            for(int i=0;i<180&&target.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(target.Alive,cannon.status);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==cannon.id&&e.target==target.id));
            Assert.IsTrue(target.palisadeBreached);
        }

        [Test] public void AiPaysToRestoreTwoCombatBreachesAfterTheThreatClearsEvenFromAnEventlessSave()
        {
            var world=PreparedDefense(out var fortifications,out var outward);
            var gate=fortifications[1];
            var flank=fortifications[0];
            var cannon=world.Spawn("cannon",1,world.Navigation.NearestWalkable(gate.position+outward*10,.6f));
            FireAt(world,cannon,gate);
            FireAt(world,cannon,flank);
            Assert.IsTrue(fortifications[2].Alive);
            var from=gate.position-outward*4;
            var to=gate.position+outward*4;
            Assert.IsTrue(world.Navigation.ClearLine(from,to,.4f),"Enemy artillery opens a real route");
            var original=new MatchSimulation(world,0);
            for(int i=0;i<20;i++)Assert.IsTrue(original.Step());
            Assert.IsFalse(world.Events.Any(e=>e.kind=="AIPalisadeRebuild"),"The crew must wait while the visible cannon covers the breach");

            world.Remove(cannon);
            var full=LanProjection.Full(world,"breach-checkpoint","recovery-epoch",1,original.StepCount,new LanQueueTracker().Capture(world));
            var replica=new LanReplica(world.Rules);
            replica.Install(LanWire.Body<LanFullState>(LanWire.Decode(LanWire.Encode("full",full,"breach-checkpoint","recovery-epoch"))));
            Assert.IsTrue(replica.World.Get(gate.id).palisadeBreached);
            Assert.IsTrue(replica.World.Navigation.ClearLine(from,to,.4f));
            var cold=World.Restore(world.Rules,world.CaptureState(false));
            Assert.IsEmpty(cold.Events);
            var simulation=MatchSimulation.Restore(cold,original.CaptureState());
            EntityState Gate()=>Replacement(cold,gate);
            EntityState Wall()=>Replacement(cold,flank);
            for(int i=0;i<420&&Gate()==null&&simulation.Step();i++){}
            Assert.IsNotNull(Gate());
            Assert.IsFalse(Gate().Complete);
            var returning=PlaceVisibleThreat(cold,Gate().position+outward*8);
            for(int i=0;i<24;i++)Assert.IsTrue(simulation.Step());
            Assert.IsFalse(cold.Entities.Any(worker=>worker.owner==0&&worker.orders.Count>0&&
                worker.orders.Peek().kind==OrderKind.Build&&worker.orders.Peek().target==Gate().id));
            cold.Remove(returning);
            for(int i=0;i<1600&&(Gate()?.Complete!=true||Wall()?.Complete!=true)&&simulation.Step();i++){}
            Assert.IsTrue(Gate()?.Complete==true&&Wall()?.Complete==true,"Both missing segments must be rebuilt");
            Assert.AreEqual(gate.def.id,Gate().def.id);
            Assert.AreEqual(PalisadeGatePolicy.Automatic,Gate().palisadeGatePolicy);
            Assert.AreEqual(flank.def.id,Wall().def.id);
            var orders=cold.Events.Where(e=>e.kind=="AIPalisadeRebuild").ToArray();
            CollectionAssert.AreEqual(new[]{gate.id,flank.id},orders.Select(e=>e.target));
            foreach(var originalSite in new[]{gate,flank})
            {
                var replacement=Replacement(cold,originalSite);
                var wallRule=cold.Rules.Entity(World.PalisadeWall);
                var gateFee=World.IsPalisadeGate(originalSite.def.id)?World.PalisadeGateCost:new Cost();
                Assert.AreEqual(cold.EntityCost(0,wallRule)+gateFee,replacement.paidConstruction);
                Assert.IsTrue(cold.Events.Any(e=>e.kind=="Payment"&&e.player==0&&e.message.StartsWith("Palisade line")&&
                    Mathf.Abs(e.economy.actualDelta.wood+replacement.paidConstruction.wood)<.001f));
            }
            var traveler=cold.Spawn(cold.WorkerDefinition(0).id,0,from);
            Assert.IsFalse(cold.Navigation.ClearLine(from,to,traveler.def.radius));
            Assert.IsTrue(cold.NavigationFor(traveler).ClearLine(from,to,traveler.def.radius));
            Accept(cold.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,point=to,actors=new[]{traveler.id}}));
            for(int i=0;i<120&&Vector2.Distance(traveler.position,to)>.25f;i++)cold.Tick(.1f);
            Assert.LessOrEqual(Vector2.Distance(traveler.position,to),.25f);
            TestContext.WriteLine($"Recovery report: gate wood {Gate().paidConstruction.wood:F1}, flank wood {Wall().paidConstruction.wood:F1}, gate ordered {orders[0].time:F1}s, flank ordered {orders[1].time:F1}s.");
        }

        [Test] public void AiRepairsAStandingWallWithWoodAndStopsWhenAnEnemyApproaches()
        {
            var world=PreparedDefense(out var fortifications,out var outward);
            var wall=fortifications[0];
            wall.hp=world.MaxHp(wall)*.3f;
            var initial=wall.hp;
            var simulation=new MatchSimulation(world,0);
            for(int i=0;i<260&&wall.hp<=initial&&simulation.Step();i++){}
            Assert.Greater(wall.hp,initial);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Payment"&&e.hasEconomy&&e.economy.hasRepair&&
                e.economy.healthTarget==wall.id&&e.economy.actualDelta.wood<0));
            var worker=world.Entities.Single(e=>e.owner==0&&e.orders.Count>0&&e.orders.Peek().kind==OrderKind.Repair&&e.orders.Peek().target==wall.id);
            PlaceVisibleThreat(world,wall.position+outward*8);
            for(int i=0;i<24;i++)Assert.IsTrue(simulation.Step());
            Assert.IsFalse(worker.orders.Count>0&&worker.orders.Peek().kind==OrderKind.Repair&&worker.orders.Peek().target==wall.id);
            Assert.Less(wall.hp,world.MaxHp(wall));
        }

        [Test] public void VoluntaryDemolitionDoesNotCreateAnAiRebuild()
        {
            var world=PreparedDefense(out var fortifications,out _);
            var wall=fortifications[0];
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Demolish,actors=new[]{wall.id}}));
            Assert.IsFalse(wall.palisadeBreached);
            var simulation=new MatchSimulation(world,0);
            for(int i=0;i<150;i++)Assert.IsTrue(simulation.Step());
            Assert.IsNull(Replacement(world,wall));
        }

        private static EntityState PlaceVisibleThreat(World world,Vector2 point)
        {
            var threat=world.Spawn("pike",1,world.Navigation.NearestWalkable(point,.4f));
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{threat.id}}));
            world.Fog.Reveal(0,threat.position,6);
            Assert.IsTrue(world.IsVisible(0,threat));
            return threat;
        }

        private static EntityState Replacement(World world,EntityState previous)=>world.Entities.LastOrDefault(e=>
            e.Alive&&e.owner==previous.owner&&e.id!=previous.id&&World.IsPalisade(e.def.id)&&(e.position-previous.position).sqrMagnitude<.01f);
    }
}
