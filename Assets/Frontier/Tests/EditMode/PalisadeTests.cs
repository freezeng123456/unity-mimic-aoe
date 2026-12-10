using System;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PalisadeTests
    {
        private static World Fixture()
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",5);
            foreach(var guardian in world.Entities.Where(e=>e.Alive&&World.Guardian(e)).ToArray())world.Remove(guardian);
            world.Players[0].resources=new Cost(1000,1000,1000);
            world.Fog.Reveal(0,new Vector2(64,64),180);
            return world;
        }

        private static PalisadeLine FindLine(World world, bool horizontal=true)
        {
            Vector2 axis=horizontal?Vector2.right:Vector2.up;
            for(int y=38;y<=62;y+=3)
                for(int x=24;x<=49;x+=3)
                {
                    var start=new Vector2(x,y);
                    var line=world.PreviewPalisadeLine(0,start,start+axis*8);
                    if(line.Valid&&world.Navigation.IsAreaFree(line.Center(1),14,14))return line;
                }
            throw new InvalidOperationException("No empty test site for a three-segment palisade");
        }

        private static CommandResult Build(World world,PalisadeLine line,EntityState builder)=>world.Issue(new GameCommand
            {player=0,kind=CommandKind.BuildPalisadeLine,point=line.Start,choice=line.Heading,count=line.Count,actors=new[]{builder.id}});

        private static CommandResult Gate(World world,EntityState gate,CommandKind kind)=>world.Issue(new GameCommand
            {player=0,kind=kind,actors=new[]{gate.id}});

        private static EntityState[] Walls(World world)=>world.Entities.Where(e=>e.Alive&&e.owner==0&&World.IsPalisade(e.def.id)).ToArray();
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        private static void Until(World world,Func<bool> ready,int ticks=600)
        {
            for(int i=0;i<ticks&&!ready()&&!world.IsMatchEnded;i++)world.Tick(.1f);
            Assert.IsTrue(ready(),"Condition not reached by "+world.Time+" simulation seconds");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LineValidatesEverySegmentAndStartsOnePaidConnectedConstruction(bool horizontal)
        {
            var world=Fixture();
            var line=FindLine(world,horizontal);
            var normal=horizontal?Vector2.up:Vector2.right;
            var worker=world.Spawn(world.WorkerDefinition(0).id,0,line.Center(1)+normal*5);
            var blocker=world.Spawn("villager",1,line.Center(1));
            Assert.IsFalse(Build(world,line,worker).accepted);
            Assert.IsEmpty(Walls(world));
            Assert.AreEqual(1000,world.Players[0].resources.wood);
            world.Remove(blocker);

            world.Players[0].resources.wood=59;
            Assert.IsFalse(Build(world,line,worker).accepted);
            Assert.IsEmpty(Walls(world));
            Assert.AreEqual(59,world.Players[0].resources.wood);
            world.Players[0].resources.wood=1000;

            Accept(Build(world,line,worker));
            var walls=Walls(world);
            Assert.AreEqual(3,walls.Length);
            Assert.AreEqual(940,world.Players[0].resources.wood);
            Assert.AreEqual(3,worker.orders.Count);
            CollectionAssert.AreEqual(walls.Select(e=>e.id),worker.orders.Select(order=>order.target));
            Assert.IsTrue(walls.All(wall=>wall.paidConstruction.wood==20));
            Vector2 seam=(walls[0].position+walls[1].position)*.5f;
            Assert.IsFalse(world.Navigation.IsWalkable(seam,.2f));
            Until(world,()=>walls.All(wall=>wall.Complete));
            Assert.IsTrue(walls.All(wall=>wall.hp>.95f*world.MaxHp(wall)));
        }

        [Test] public void GatePassageCanBeOpenedRestoredClosedAndBreached()
        {
            var world=Fixture();
            var line=FindLine(world);
            var walls=Enumerable.Range(0,3).Select(i=>world.Spawn(line.Wall,0,line.Center(i))).ToArray();
            var gate=walls[1];
            Vector2 center=gate.position;
            Vector2 from=center+Vector2.up*4,to=center+Vector2.down*4;
            Assert.IsFalse(world.Navigation.ClearLine(from,to,.45f));

            gate.hp=world.MaxHp(gate)*.5f;
            int id=gate.id;
            Accept(Gate(world,gate,CommandKind.ConvertPalisadeGate));
            Assert.AreEqual(World.PalisadeGate,gate.def.id);
            Assert.AreEqual(id,gate.id);
            Assert.AreEqual(945,world.Players[0].resources.wood);
            Assert.AreEqual(.5f,gate.hp/world.MaxHp(gate),.001f);
            Accept(Gate(world,gate,CommandKind.TogglePalisadeGate));
            Assert.IsTrue(world.Navigation.ClearLine(from,to,.45f));
            Assert.IsFalse(world.Navigation.IsWalkable(walls[0].position,.4f));

            var cold=World.Restore(world.Rules,world.CaptureState());
            var savedGate=cold.Get(id);
            Assert.IsTrue(savedGate.palisadeGateOpen);
            var soldier=cold.Spawn("pike",0,from);
            Accept(cold.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{soldier.id},point=to}));
            Until(cold,()=>Vector2.Distance(soldier.position,to)<.2f);
            var blockingSoldier=cold.Spawn("pike",1,center);
            Assert.IsFalse(Gate(cold,savedGate,CommandKind.TogglePalisadeGate).accepted);
            Assert.IsTrue(savedGate.palisadeGateOpen);
            cold.Remove(blockingSoldier);
            Accept(Gate(cold,savedGate,CommandKind.TogglePalisadeGate));
            Assert.IsFalse(cold.Navigation.ClearLine(from,to,.45f));

            var cannon=cold.Spawn("cannon",1,from+Vector2.up*4);
            cold.Fog.Reveal(1,center,15);
            savedGate.hp=40;
            Accept(cold.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{cannon.id},target=id}));
            Until(cold,()=>!savedGate.Alive);
            Assert.IsTrue(cold.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==cannon.id&&e.target==id));
            Assert.IsTrue(cold.Navigation.IsWalkable(center,.4f));
            Assert.IsFalse(cold.Navigation.IsWalkable(walls[0].position,.4f));
            Assert.IsFalse(cold.Navigation.IsWalkable(walls[2].position,.4f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AutomaticGateAdmitsTeammatesAndBlocksEnemiesWhileOpen(bool horizontal)
        {
            var world=new World(Catalog.Load(),314159,new[]{"france","ottoman","france","ottoman"},new[]{0,1,0,1},5);
            foreach(var guardian in world.Entities.Where(e=>e.Alive&&World.Guardian(e)).ToArray())world.Remove(guardian);
            var line=FindLineForTeam(world,horizontal);
            var walls=Enumerable.Range(0,3).Select(i=>world.Spawn(line.Wall,0,line.Center(i))).ToArray();
            var gate=walls[1];
            Vector2 across=horizontal?Vector2.up:Vector2.right;
            Vector2 along=horizontal?Vector2.right:Vector2.up;
            // Seal the remaining cells on this row so enemy paths cannot
            // satisfy the same order by taking a legitimate route around.
            for(int i=0;i<128;i++)
            {
                var cell=horizontal?new Vector2(i,gate.position.y):new Vector2(gate.position.x,i);
                if(Mathf.Abs(Vector2.Dot(cell-gate.position,along))>1.5f)world.Navigation.SetBlocked(cell,0,true);
            }
            var from=gate.position-across*8;
            var to=gate.position+across*8;
            var ally=world.Spawn("pike",2,from);
            var enemy=world.Spawn("pike",1,from+along*1.2f);
            Assert.IsFalse(world.NavigationFor(ally).ClearLine(from,to,ally.def.radius));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.ConvertPalisadeGate,
                actors=new[]{gate.id},index=(int)PalisadeGatePolicy.Automatic}));
            Assert.IsTrue(world.NavigationFor(ally).ClearLine(from,to,ally.def.radius));
            Assert.IsFalse(world.NavigationFor(enemy).ClearLine(from,to,enemy.def.radius));
            Accept(MoveForGate(world,enemy,to+along*1.2f));
            for(int i=0;i<30;i++)world.Tick(.1f);
            Assert.IsFalse(gate.palisadeGateOpen,"An enemy cannot trigger the gate");
            Accept(MoveForGate(world,ally,to));
            Until(world,()=>gate.palisadeGateOpen);
            Assert.IsFalse(world.Navigation.IsWalkable(gate.position,.4f));
            Assert.IsFalse(world.NavigationFor(enemy).IsWalkable(gate.position,.4f));

            var restored=World.Restore(world.Rules,world.CaptureState());
            gate=restored.Get(gate.id);ally=restored.Get(ally.id);enemy=restored.Get(enemy.id);
            Assert.IsTrue(gate.palisadeGateOpen);
            Assert.AreEqual(PalisadeGatePolicy.Automatic,gate.palisadeGatePolicy);
            Until(restored,()=>Mathf.Abs(Vector2.Dot(ally.position-gate.position,across))<.4f);
            Assert.IsFalse(SetPolicy(restored,gate,PalisadeGatePolicy.Locked).accepted);
            Assert.IsTrue(gate.palisadeGateOpen);
            Until(restored,()=>Vector2.Distance(ally.position,to)<.2f);
            Assert.IsFalse(gate.palisadeGateOpen);
            Assert.Less(Vector2.Dot(enemy.position-gate.position,across),0);
            Accept(SetPolicy(restored,gate,PalisadeGatePolicy.Locked));
            Assert.IsFalse(restored.NavigationFor(ally).ClearLine(to,from,ally.def.radius));
            Accept(SetPolicy(restored,gate,PalisadeGatePolicy.Automatic));
            Accept(MoveForGate(restored,ally,from));
            Until(restored,()=>Mathf.Abs(Vector2.Dot(ally.position-gate.position,across))<.4f);
            Accept(restored.Issue(new GameCommand{player=ally.owner,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{ally.id}}));
            var cannon=restored.Spawn("cannon",1,from-across*2);
            gate.hp=40;
            Assert.IsTrue(gate.palisadeGateOpen);
            Accept(restored.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{cannon.id},target=gate.id}));
            Until(restored,()=>!gate.Alive);
            Assert.IsTrue(restored.Events.Any(e=>e.kind=="AttackPrepared"&&e.entity==cannon.id&&e.target==gate.id));
            Assert.IsTrue(restored.NavigationFor(enemy).ClearLine(from,to,enemy.def.radius));
            Until(restored,()=>Vector2.Distance(enemy.position,to+along*1.2f)<.3f);
            Assert.IsFalse(restored.Navigation.IsWalkable(walls[0].position,.4f));
            Assert.IsFalse(restored.Navigation.IsWalkable(walls[2].position,.4f));
        }

        [Test] public void CivilianAiCanPlanGatheringAndMasonryBeyondItsAutomaticGate()
        {
            var world=Fixture();
            var line=FindLine(world);
            var wall=world.Spawn(line.Wall,0,line.Center(1));
            for(int x=0;x<128;x++)
                if(Mathf.Abs(x-wall.position.x)>1.5f)world.Navigation.SetBlocked(new Vector2(x,wall.position.y),0,true);
            var worker=world.Spawn(world.WorkerDefinition(0).id,0,wall.position+Vector2.down*5);
            var troops=new List<EntityState>();
            var crew=new List<EntityState>{worker};
            var routes=new AiGatherRoutes074(world,0,troops);
            var site=Vector2Int.RoundToInt(wall.position+Vector2.up*5);
            var tower=world.Rules.Entity("tower");
            Assert.IsFalse(routes.OrdinaryPathSafe(worker,site));
            Assert.IsFalse(AiResourceContinuity072.TryConstructionWorker(world,0,tower,site,crew,troops,out _));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.ConvertPalisadeGate,actors=new[]{wall.id},
                index=(int)PalisadeGatePolicy.Automatic}));
            Assert.IsTrue(routes.OrdinaryPathSafe(worker,site));
            Assert.IsTrue(AiResourceContinuity072.TryConstructionWorker(world,0,tower,site,crew,troops,out var builder));
            Assert.AreSame(worker,builder);
            world.Players[0].age=2;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{worker.id},item=tower.id,point=site}));
            var foundation=world.Entities.Last(entity=>entity.def==tower);
            Until(world,()=>foundation.Complete,800);
        }

        [Test] public void LanDeltaSynchronizesTheGateLeafAndRebuildsAlliedRoutesAfterLocking()
        {
            var host=Fixture();
            var line=FindLine(host);
            var gate=host.Spawn(line.Wall,0,line.Center(1));
            var from=gate.position+Vector2.down*6;
            var to=gate.position+Vector2.up*6;
            var unit=host.Spawn("pike",0,from);
            var tracker=new LanQueueTracker();
            LanFullState Full(int revision)=>LanProjection.Full(host,"gate-match","gate-epoch",revision,revision-1,tracker.Capture(host));
            var first=Full(1);
            var replica=new LanReplica(host.Rules);
            replica.Install(first);
            var remoteGate=replica.World.Get(gate.id);
            var remoteUnit=replica.World.Get(unit.id);
            Assert.IsFalse(replica.World.NavigationFor(remoteUnit).ClearLine(from,to,unit.def.radius));
            Accept(host.Issue(new GameCommand{player=0,kind=CommandKind.ConvertPalisadeGate,actors=new[]{gate.id},index=(int)PalisadeGatePolicy.Automatic}));
            Accept(MoveForGate(host,unit,to));
            Until(host,()=>gate.palisadeGateOpen);
            var opening=Full(2);
            Assert.IsTrue(replica.Apply(LanProjection.Delta(first,opening,host.Events)),replica.Error);
            Assert.AreSame(remoteGate,replica.World.Get(gate.id));
            Assert.AreEqual(PalisadeGatePolicy.Automatic,remoteGate.palisadeGatePolicy);
            Assert.IsTrue(remoteGate.palisadeGateOpen);
            Assert.IsFalse(replica.World.Navigation.IsWalkable(gate.position,.4f));
            Assert.IsTrue(replica.World.NavigationFor(remoteUnit).ClearLine(from,to,unit.def.radius));

            Until(host,()=>Vector2.Distance(unit.position,to)<.2f);
            Accept(SetPolicy(host,gate,PalisadeGatePolicy.Locked));
            var locked=Full(3);
            Assert.IsTrue(replica.Apply(LanProjection.Delta(opening,locked,host.Events)),replica.Error);
            Assert.AreEqual(PalisadeGatePolicy.Locked,remoteGate.palisadeGatePolicy);
            Assert.IsFalse(remoteGate.palisadeGateOpen);
            Assert.IsFalse(replica.World.NavigationFor(remoteUnit).ClearLine(from,to,unit.def.radius));
        }

        private static PalisadeLine FindLineForTeam(World world,bool horizontal)
        {
            world.Players[0].resources=new Cost(1000,1000,1000);
            world.Fog.Reveal(0,new Vector2(64,64),180);
            world.Fog.Reveal(1,new Vector2(64,64),180);
            world.Fog.Reveal(2,new Vector2(64,64),180);
            return FindLine(world,horizontal);
        }

        private static CommandResult SetPolicy(World world,EntityState gate,PalisadeGatePolicy policy)=>world.Issue(new GameCommand
            {player=gate.owner,kind=CommandKind.SetPalisadeGatePolicy,actors=new[]{gate.id},index=(int)policy});

        private static CommandResult MoveForGate(World world,EntityState unit,Vector2 point)=>world.Issue(new GameCommand
            {player=unit.owner,kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{unit.id},point=point});

        [Test] public void LineExtensionAndCornerShareAnEdgeWithoutSharingCells()
        {
            var world=Fixture();
            var line=FindLine(world);
            var first=world.Spawn(line.Wall,0,line.Center(0));
            Vector2 end=line.Start+Vector2.right*3;
            var overlap=world.PreviewPalisadeLine(0,line.Start+Vector2.right,line.Start+Vector2.right);
            var corner=world.PreviewPalisadeLine(0,end+Vector2.up,end+Vector2.up*3);
            var extension=world.PreviewPalisadeLine(0,line.Start+Vector2.right*4,line.Start+Vector2.right*4);
            Assert.IsFalse(overlap.Valid,"A new run cannot claim cells of an existing segment");
            Assert.IsTrue(corner.Valid,corner.Reason);
            Assert.IsTrue(extension.Valid,extension.Reason);
            var upright=world.Spawn(corner.Wall,0,corner.Center(0));
            var straight=world.Spawn(extension.Wall,0,extension.Center(0));
            world.Remove(upright);
            Assert.IsFalse(world.Navigation.IsWalkable(first.position,.4f));
            Assert.IsFalse(world.Navigation.IsWalkable(straight.position,.4f));
        }

        [Test] public void RulesFromBeforePalisadesStillRestoreExpeditionRush()
        {
            var world=Fixture();
            Accept(world.ConfigureMapObjective(World.ExpeditionRushMode));
            var earlier=PolishRevolutionsTests.CatalogBeforeIndustrialRoutes(world.Rules);
            earlier.techs=Array.FindAll(earlier.techs,tech=>tech.id!=World.PalisadeMasonry);
            earlier.entities=Array.FindAll(earlier.entities,entity=>!World.IsPalisade(entity.id));
            var saved=world.CaptureState();
            saved.rulesHash=SnapshotCodec.RulesHash(earlier);
            Assert.AreEqual(World.ExpeditionRushMode,World.Restore(world.Rules,saved).MapObjective.mode);
        }
    }
}
