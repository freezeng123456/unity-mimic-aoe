using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class GroupFormationTests
    {
        [Test]
        public void LooseFormationReducesHitsFromTheSameCannonShot()
        {
            int line=ArtilleryVictims(MovementFormation.Line);
            int loose=ArtilleryVictims(MovementFormation.Loose);
            Assert.GreaterOrEqual(line,3,"The line must actually expose its neighbors to the cannon splash.");
            Assert.AreEqual(1,loose);
            Debug.Log($"FORMATION_SPLASH line={line} loose={loose}");
        }

        [Test]
        public void ColumnTakesLandUnitsAcrossTheRotatedWindingBridge()
        {
            var world=OpenField(MapTopology.Winding);
            var bridge=world.Layout.Bridges[0];
            Vector2 along=bridge.Direction;
            var start=bridge.Center-along*(bridge.HalfLength+5);
            var end=bridge.Center+along*(bridge.HalfLength+bridge.RampLength+13);
            var soldiers=Enumerable.Range(0,5).Select(i=>
                world.Spawn("pike",0,world.Navigation.NearestWalkable(start-along*i*1.9f,.8f))).ToArray();
            Accept(world.Issue(Travel(soldiers,end,MovementFormation.Column)));
            var slots=soldiers.Select(e=>e.orders.Peek().point).ToArray();
            var side=new Vector2(-along.y,along.x);
            Assert.That(slots.Select(p=>Vector2.Dot(p-slots[0],side)).Max(Mathf.Abs),Is.LessThan(.8f));
            var onBridge=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<650&&soldiers.Any(e=>e.orders.Count>0);i++)
            {
                world.Tick();
                foreach(var soldier in soldiers)
                {
                    if(world.IsBridge(soldier.position))onBridge.Add(soldier.id);
                    Assert.IsTrue(world.Navigation.IsWalkable(soldier.position,soldier.def.radius));
                }
            }
            Assert.AreEqual(soldiers.Length,onBridge.Count);
            Assert.IsTrue(soldiers.All(e=>e.orders.Count==0&&Vector2.Dot(e.position-bridge.Center,along)>bridge.HalfLength));
        }

        [Test]
        public void AppendedLineTurnsRelativeToTheFirstOrderAndKeepsItsSlotsAfterRestore()
        {
            var world=OpenField(MapTopology.Frontier);
            var rally=FieldCenter(world);
            var actors=Enumerable.Range(0,4).Select(i=>world.Spawn("pike",0,rally-Vector2.right*(8+i*2))).ToArray();
            Accept(world.Issue(Travel(actors,rally,MovementFormation.Column)));
            var next=Travel(actors,rally+Vector2.up*15,MovementFormation.Line);
            next.append=true;
            Accept(world.Issue(next));
            var destinations=actors.Select(unit=>unit.orders.Last().point).ToArray();
            Assert.That(destinations.Max(p=>p.x)-destinations.Min(p=>p.x),Is.GreaterThan(5));
            Assert.That(destinations.Max(p=>p.y)-destinations.Min(p=>p.y),Is.LessThan(1.5f));
            var restored=World.Restore(world.Rules,world.CaptureState());
            CollectionAssert.AreEqual(destinations,actors.Select(unit=>restored.Get(unit.id).orders.Last().point));
            Assert.IsTrue(actors.All(unit=>restored.Get(unit.id).orders.Count==2));
        }

        [Test]
        public void NavalLineResolvesInTheWaterChannel()
        {
            var world=OpenField(MapTopology.River);
            var ships=Enumerable.Range(0,3).Select(i=>world.Spawn("gunboat",0,new Vector2(64,39+i*4))).ToArray();
            Accept(world.Issue(Travel(ships,new Vector2(64,76),MovementFormation.Line)));
            var points=ships.Select(ship=>ship.orders.Peek().point).ToArray();
            Assert.IsTrue(points.All(p=>world.IsWater(p)&&world.WaterNavigation.IsWalkable(p,ships[0].def.radius)));
            Assert.That(points.Max(p=>p.x)-points.Min(p=>p.x),Is.GreaterThan(7));
            Assert.That(points.Max(p=>p.y)-points.Min(p=>p.y),Is.LessThan(.01f));
        }

        [Test]
        public void LanAndRecordingPreserveTheFormationAndRejectAChangedRetry()
        {
            var world=OpenField(MapTopology.Frontier);
            var center=FieldCenter(world);
            var actors=Enumerable.Range(0,4).Select(i=>world.Spawn("pike",0,center-Vector2.up*(8+i*2))).ToArray();
            var simulation=new MatchSimulation(world);
            var identity=ReplayIdentity.Create(world.Rules,"0.8.0","formation-build","formation-engine");
            using var recorder=new ReplayRecorder(simulation,identity);
            var authority=new LanAuthority(world,"formation-match","formation-epoch",recorder.Issue,(paused,reason)=>recorder.Pause(paused,reason));
            authority.BindPeer("host",0,1);
            var request=new LanCommandRequest{matchId="formation-match",epoch="formation-epoch",peerId="host",generation=1,
                sequence=1,operation=LanOperation.Command,command=Travel(actors,center,MovementFormation.Loose)};
            Assert.IsFalse(authority.Submit(request).terminal);
            var persisted=SnapshotCodec.Clone(request);
            persisted.command.formation=MovementFormation.Line;
            Assert.IsTrue(authority.Submit(persisted).protocolRejected);
            Assert.IsTrue(authority.Drain(0,1).Single().accepted);
            var document=SnapshotCodec.Clone(recorder.Capture());
            Assert.AreEqual(MovementFormation.Loose,document.records.Single(r=>r.hasCommand).command.formation);
            var slots=actors.Select(e=>e.orders.Peek().point).ToArray();
            Assert.That(NearestDistance(slots),Is.GreaterThan(3));
            using var replay=new ReplaySession(world.Rules,document,identity);
            Assert.IsTrue(replay.Verified,replay.Error);
            CollectionAssert.AreEqual(slots,actors.Select(e=>replay.World.Get(e.id).orders.Peek().point));
        }

        private static int ArtilleryVictims(MovementFormation formation)
        {
            var world=OpenField(MapTopology.Frontier);
            var center=FieldCenter(world);
            var infantry=Enumerable.Range(0,5).Select(i=>world.Spawn("musketeer",0,center+new Vector2((i-2)*2.2f,-10))).ToArray();
            foreach(var unit in infantry)unit.attackReadyAt=1000;
            Accept(world.Issue(Travel(infantry,center,formation)));
            for(int i=0;i<500&&infantry.Any(e=>e.orders.Count>0);i++)world.Tick();
            Assert.IsFalse(infantry.Any(e=>e.orders.Count>0),"All units must march to their slots.");
            foreach(var unit in infantry)unit.hold=true;

            var target=infantry.OrderBy(e=>(e.position-center).sqrMagnitude).First();
            var gun=world.Spawn("cannon",1,world.Navigation.NearestWalkable(center+Vector2.up*16,1));
            world.Fog.Reveal(1,center,14);
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{gun.id},target=target.id}));
            var before=infantry.Select(unit=>unit.hp).ToArray();
            for(int i=0;i<200&&!world.Events.Any(e=>e.kind=="Impact"&&e.entity==gun.id);i++)world.Tick();
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="Impact"&&e.entity==gun.id));
            return infantry.Where((unit,i)=>unit.hp<before[i]).Count();
        }

        private static World OpenField(string map)
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",5,map);
            foreach(var e in world.Entities.Where(e=>e.def.id!="town"))world.Remove(e);
            return world;
        }

        private static Vector2 FieldCenter(World world)
        {
            return Enumerable.Range(0,7).Select(i=>new Vector2(36+i*3,58))
                .First(p=>world.Navigation.IsAreaFree(p,24,38));
        }

        private static GameCommand Travel(EntityState[] actors,Vector2 point,MovementFormation formation)
            =>new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,actors=actors.Select(e=>e.id).ToArray(),point=point,formation=formation};

        private static float NearestDistance(Vector2[] points)
        {
            float nearest=float.MaxValue;
            for(int i=0;i<points.Length;i++)
                for(int j=i+1;j<points.Length;j++)nearest=Mathf.Min(nearest,Vector2.Distance(points[i],points[j]));
            return nearest;
        }

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
