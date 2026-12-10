using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AiTownPalisadeTests
    {
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        [Test]
        public void GatedLinePaysUpfrontAndKeepsTheOpeningClosedUntilItsSavedFoundationFinishes()
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",2);
            world.Fog.Reveal(0,new Vector2(64,64),160);
            world.Players[0].resources=new Cost(0,1000,0);
            var line=Enumerable.Range(0,10).Select(x=>new Vector2(36+x*4,60))
                .Select(start=>world.PreviewPalisadeLine(0,start,start+Vector2.right*8))
                .First(preview=>preview.Valid&&world.Navigation.IsAreaFree(preview.Center(1),15,15));
            var worker=world.Spawn(world.WorkerDefinition(0).id,0,line.Center(1)+Vector2.down*5);
            var command=new GameCommand{kind=CommandKind.BuildPalisadeLine,player=0,actors=new[]{worker.id},
                choice=line.Heading,point=line.Start,count=line.Count,index=2};
            var fullCost=line.Cost+World.PalisadeGateCost;
            world.Players[0].resources=new Cost(fullCost.food,fullCost.wood-1,fullCost.coin);
            Assert.IsFalse(world.Issue(command).accepted,"The walls alone must not consume the intended gate funding");
            Assert.IsFalse(world.Entities.Any(e=>World.IsPalisade(e.def.id)));
            world.Players[0].resources=fullCost;
            command.index=4;
            Assert.IsFalse(world.Issue(command).accepted);
            Assert.AreEqual(fullCost,world.Players[0].resources);
            command.index=2;
            Accept(world.Issue(command));
            Assert.AreEqual(new Cost(),world.Players[0].resources);
            var gate=world.Entities.Single(e=>World.IsPalisadeGate(e.def.id));
            Assert.AreEqual(World.PalisadeGateCost+world.EntityCost(0,world.Rules.Entity(line.Wall)),gate.paidConstruction);
            Assert.IsFalse(gate.Complete);
            Assert.IsFalse(world.NavigationFor(worker).IsWalkable(gate.position));
            var tracker=new LanQueueTracker();
            var full=LanProjection.Full(world,"building-gate","gate-epoch",1,0,tracker.Capture(world));
            var wire=LanWire.Decode(LanWire.Encode("full",full,"building-gate","gate-epoch"));
            var replica=new LanReplica(world.Rules);
            replica.Install(LanWire.Body<LanFullState>(wire));
            Assert.AreEqual(PalisadeGatePolicy.Automatic,replica.World.Get(gate.id).palisadeGatePolicy);
            Assert.IsFalse(replica.World.NavigationFor(replica.World.Get(worker.id)).IsWalkable(gate.position));
            var cold=World.Restore(world.Rules,world.CaptureState());
            var saved=cold.Get(gate.id);
            var builder=cold.Get(worker.id);
            Accept(cold.Issue(new GameCommand{kind=CommandKind.Order,player=0,actors=new[]{builder.id},order=OrderKind.Build,target=saved.id}));
            for(int i=0;i<450&&!saved.Complete;i++)cold.Tick(.1f);
            Assert.IsTrue(saved.Complete,builder.status);
            Assert.IsTrue(cold.NavigationFor(builder).IsWalkable(saved.position));
            Assert.IsFalse(cold.Navigation.IsWalkable(saved.position));
            Assert.IsFalse(saved.palisadeGateOpen,"An idle builder does not hold the gate open");
            Assert.AreEqual(new Cost(),cold.Players[0].resources);
            var from=saved.position+Vector2.down*4;
            var to=saved.position+Vector2.up*4;
            var traveler=cold.Spawn(cold.WorkerDefinition(0).id,0,from);
            Accept(cold.Issue(new GameCommand{kind=CommandKind.Order,player=0,actors=new[]{traveler.id},order=OrderKind.Move,point=to}));
            for(int i=0;i<120&&Vector2.Distance(traveler.position,to)>.24f;i++)cold.Tick(.1f);
            Assert.LessOrEqual(Vector2.Distance(traveler.position,to),.24f);
        }

        [Test]
        public void CancellingAnUnfinishedGateUsesItsActualPaymentAndTheDeadFoundationCanBeRestored()
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",2);
            world.Fog.Reveal(0,new Vector2(64,64),160);
            world.Players[0].resources=new Cost(0,1000,0);
            var line=Enumerable.Range(0,10).Select(x=>new Vector2(36+x*4,60))
                .Select(start=>world.PreviewPalisadeLine(0,start,start)).First(preview=>preview.Valid);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            Accept(world.Issue(new GameCommand{kind=CommandKind.BuildPalisadeLine,player=0,actors=new[]{worker.id},
                choice=line.Heading,point=line.Start,count=1,index=1}));
            var gate=world.Entities.Single(e=>World.IsPalisadeGate(e.def.id));
            var before=world.Players[0].resources;
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelBuilding,player=0,actors=new[]{gate.id}}));
            Assert.AreEqual(before+gate.paidConstruction*world.Rules.constructionRefund,world.Players[0].resources);
            Assert.IsFalse(World.Restore(world.Rules,world.CaptureState()).Get(gate.id).Alive);
        }

        [TestCase(MapTopology.Frontier)]
        [TestCase(MapTopology.River)]
        public void StandardResourceAiCompletesAGatedDefenseThatDelaysAnEnemyApproach(string map)
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",2,map);
            Assert.AreEqual(new Cost(300,300,100),world.Players[0].resources);
            var simulation=new MatchSimulation(world,0,1);
            SimEvent built=null;
            EntityState gate=null;
            int cursor=0;
            for(int i=0;i<11000&&simulation.Step();i++)
            {
                for(;cursor<world.Events.Count;cursor++)
                {
                    var item=world.Events[cursor];
                    if(item.kind=="AITownPalisade"&&item.player==0&&built==null)
                    {built=item;gate=world.Get(item.target);}
                }
                if(gate?.Complete==true&&world.Entities.Count(e=>e.owner==0&&e.Alive&&e.Complete&&World.IsPalisade(e.def.id))>=3)break;
            }
            TestContext.WriteLine($"Land opening report: {map}, wall order {built?.time:F1}s, clock {world.Time:F1}s, winner {world.Winner}, resources {world.Players[0].resources}.");
            Assert.IsNotNull(built);
            Assert.IsTrue(gate.Alive&&gate.Complete);
            Assert.AreEqual(3,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.Complete&&World.IsPalisade(e.def.id)&&
                (e.position-gate.position).sqrMagnitude<=4.01f*4.01f));
            Assert.AreEqual(PalisadeGatePolicy.Automatic,gate.palisadeGatePolicy);
            Assert.IsTrue(world.Events.Any(e=>e.player==0&&e.kind=="Payment"&&e.message.StartsWith("Palisade line")));
            var axis=gate.def.width>gate.def.depth?Vector2.up:Vector2.right;
            var from=gate.position-axis*4;
            var to=gate.position+axis*4;
            var friendly=new EntityState{owner=0,def=world.WorkerDefinition(0)};
            var hostile=new EntityState{owner=1,def=world.Rules.Entity("pike")};
            Assert.IsTrue(world.NavigationFor(friendly).ClearLine(from,to,.4f));
            Assert.IsFalse(world.NavigationFor(hostile).ClearLine(from,to,.4f));
            var detour=world.NavigationFor(hostile).FindPath(from,to,.4f);
            float distance=0;
            for(int i=1;i<detour.Count;i++)distance+=Vector2.Distance(detour[i-1],detour[i]);
            TestContext.WriteLine($"Gated approach: {map}, friendly direct {Vector2.Distance(from,to):F2}, enemy length {distance:F2}, waypoints {detour.Count}.");
            Assert.IsTrue(detour.Count==0||detour.Count>=2&&distance>Vector2.Distance(from,to)+3);
        }
    }
}
