using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class GroupFormationTests
    {
        [Test]
        public void CavalryAndArtilleryMaintainTheirLineDuringTheMarchAndAfterLoading()
        {
            var world=OpenField(MapTopology.Frontier);
            var center=FieldCenter(world);
            var types=new[]{"hussar","pike","cannon"};
            var units=types.Select((type,i)=>world.Spawn(type,0,center+new Vector2((i-1)*3.5f,-13))).ToArray();
            var old=world.CaptureState();
            old.nextFormationGroup=0;
            var control=World.Restore(world.Rules,old);
            var uncontrolled=units.Select(unit=>control.Get(unit.id)).ToArray();
            var destination=center+Vector2.up*10;
            var before=LanProjection.Full(world,"formation","epoch",1,0);
            var replica=new LanReplica(world.Rules);
            replica.Install(before);
            Accept(world.Issue(Travel(units,destination,MovementFormation.Line)));
            Accept(control.Issue(Travel(uncontrolled,destination,MovementFormation.Line)));
            Assert.AreEqual(1,units.Select(e=>e.orders.Peek().formationGroup).Distinct().Count());
            Assert.Greater(units[0].orders.Peek().formationGroup,0);
            for(int i=0;i<24;i++){world.Tick();control.Tick();}

            float Spread(EntityState[] group)=>group.Max(unit=>unit.position.y)-group.Min(unit=>unit.position.y);
            float paced=Spread(units),unpaced=Spread(uncontrolled);
            Assert.Less(paced,1.5f,"The movement order must keep the row together before arrival");
            Assert.Greater(unpaced,4f,"The control must actually separate under the same move");
            Assert.That(units.All(e=>e.position.y>center.y-11&&e.orders.Count>0));
            Debug.Log($"FORMATION_MARCH depth_after_2.4s paced={paced:F2} legacy={unpaced:F2}");

            var current=LanProjection.Full(world,"formation","epoch",2,24);
            Assert.IsTrue(replica.Apply(LanProjection.Delta(before,current,world.Events)),replica.Error);
            Assert.AreEqual(world.CaptureState().nextFormationGroup,replica.World.CaptureState().nextFormationGroup);
            foreach(var unit in units)
            {
                var remote=replica.World.Get(unit.id);
                Assert.AreEqual(unit.orders.Peek().formationGroup,remote.orders.Peek().formationGroup);
                Assert.AreEqual(unit.position,remote.position);
            }

            var resumed=World.Restore(world.Rules,world.CaptureState());
            int arrival=0;
            for(int i=0;i<240&&units.Any(unit=>unit.orders.Count>0);i++)
            {world.Tick();resumed.Tick();arrival++;}
            Assert.IsFalse(units.Any(unit=>unit.orders.Count>0));
            foreach(var unit in units)Assert.AreEqual(unit.position,resumed.Get(unit.id).position);
            Assert.AreEqual(world.Time,resumed.Time);
            Debug.Log($"FORMATION_MARCH all_arrived_s={world.Time:F2} remaining_steps_from_restore={arrival}");
        }

        [Test]
        public void NewOrdersDetachAUnitAndReleaseTheRemainingTroopsFromItsPace()
        {
            var world=OpenField(MapTopology.Frontier);
            var center=FieldCenter(world);
            var horse=world.Spawn("hussar",0,center+new Vector2(-4,-13));
            var cannon=world.Spawn("cannon",0,center+new Vector2(4,-13));
            Accept(world.Issue(Travel(new[]{horse,cannon},center+Vector2.up*10,MovementFormation.Line)));
            for(int i=0;i<16;i++)world.Tick();
            float terrain=horse.position.y;
            int group=horse.orders.Peek().formationGroup;
            Accept(world.Issue(Travel(new[]{cannon},cannon.position,MovementFormation.Automatic)));
            Assert.AreEqual(0,cannon.orders.Peek().formationGroup);
            Assert.AreEqual(group,horse.orders.Peek().formationGroup);
            for(int i=0;i<10;i++)world.Tick();
            Assert.Greater(horse.position.y-terrain,world.Speed(cannon)+1);
        }

        [Test]
        public void AFormationContinuesDeterministicallyInNewAndLegacyReplayFiles()
        {
            foreach(bool legacy in new[]{false,true})
            {
                var world=OpenField(MapTopology.Frontier);
                var center=FieldCenter(world);
                var horse=world.Spawn("hussar",0,center+new Vector2(-3,-12));
                var cannon=world.Spawn("cannon",0,center+new Vector2(3,-12));
                int[] ids={horse.id,cannon.id};
                if(legacy)
                {
                    var earlier=world.CaptureState();
                    earlier.nextFormationGroup=0;
                    world=World.Restore(world.Rules,earlier);
                }
                var match=new MatchSimulation(world);
                var identity=ReplayIdentity.Create(world.Rules,"0.25.0","formation-march","formation-march-test-engine");
                using var recorder=new ReplayRecorder(match,identity,segmentId:"formation-march-255",anchorInterval:20);
                Accept(recorder.Issue(Travel(ids.Select(world.Get).ToArray(),center+Vector2.up*10,MovementFormation.Line)));
                for(int i=0;i<26;i++)Assert.IsTrue(match.Step());
                string file=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".replay.json");
                try
                {
                    if(legacy)
                    {
                        string payload=JsonUtility.ToJson(recorder.Capture()).Replace(",\"nextFormationGroup\":0","")
                            .Replace(",\"formationGroup\":0","");
                        StringAssert.DoesNotContain("\"nextFormationGroup\"",payload);
                        StringAssert.DoesNotContain("\"formationGroup\"",payload);
                        File.WriteAllText(file,JsonUtility.ToJson(new SaveEnvelope{schema=1,payload=payload,sha256=SnapshotCodec.Hash(payload)}));
                    }
                    else ReplayStore.Write(file,recorder.Capture(),world.Rules,identity);
                    using var replay=new ReplaySession(world.Rules,ReplayStore.Read(file,world.Rules,identity),identity);
                    replay.Advance(27);
                    Assert.IsTrue(replay.Verified,replay.Error);
                    Assert.AreEqual(legacy,replay.World.CaptureState().nextFormationGroup==0);
                    Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(replay.World,replay.Simulation));
                }
                finally{File.Delete(file);}
            }
        }

        [Test]
        public void LooseFormationReducesHitsFromTheSameCannonShot()
        {
            int line=ArtilleryVictims(MovementFormation.Line);
            int loose=ArtilleryVictims(MovementFormation.Loose);
            Assert.GreaterOrEqual(line,3,"The line must actually expose its neighbors to the cannon splash.");
            Assert.AreEqual(1,loose);
            Debug.Log($"FORMATION_SPLASH line={line} loose={loose}");
        }

        [TestCase(MovementFormation.Line)]
        [TestCase(MovementFormation.Loose)]
        public void WideFormationsRegroupOnTheRotatedBridgeWithoutOccupyingTheBanks(MovementFormation shape)
        {
            var world=OpenField(MapTopology.Winding);
            var bridge=world.Layout.Bridges[0];
            var start=bridge.Center-bridge.Direction*(bridge.HalfLength+8);
            var units=Enumerable.Range(0,8).Select(i=>world.Spawn("pike",0,
                world.Navigation.NearestWalkable(start-bridge.Direction*(2*i),.5f))).ToArray();
            Accept(world.Issue(Travel(units,bridge.Center,shape)));
            var orders=units.Select(unit=>unit.orders.Peek()).ToArray();
            Assert.Greater(orders[0].formationGroup,0);
            Assert.IsTrue(orders.All(order=>order.formationGroup==orders[0].formationGroup));
            Assert.AreEqual(units.Length,orders.Select(order=>order.point).Distinct().Count());
            Assert.IsTrue(orders.All(order=>bridge.Contains(order.point)));
            var lanes=orders.Select(order=>Mathf.RoundToInt(bridge.Local(order.point).y*10)).Distinct().Count();
            Assert.Less(lanes,units.Length);
            for(int i=0;i<650&&units.Any(unit=>unit.orders.Count>0);i++)
            {
                world.Tick();
                foreach(var unit in units)Assert.IsTrue(world.Navigation.IsWalkable(unit.position,unit.def.radius));
            }
            Assert.IsTrue(units.All(unit=>unit.orders.Count==0&&bridge.Contains(unit.position)));
            Debug.Log($"FORMATION_REGROUP shape={shape} lanes={lanes} arrived={units.Length} seconds={world.Time:F1}");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ColumnTakesLandUnitsAcrossTheRotatedWindingBridge(bool mixed)
        {
            var world=OpenField(MapTopology.Winding);
            var bridge=world.Layout.Bridges[0];
            Vector2 along=bridge.Direction;
            var start=bridge.Center-along*(bridge.HalfLength+5);
            var end=bridge.Center+along*(bridge.HalfLength+bridge.RampLength+(mixed?20:13));
            string[] roster=mixed?new[]{"hussar","pike","pike","hussar","cannon"}:
                new[]{"pike","pike","pike","pike","pike"};
            var soldiers=roster.Select((type,i)=>
                world.Spawn(type,0,world.Navigation.NearestWalkable(start-along*i*(mixed?3:1.9f),.8f))).ToArray();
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
            Debug.Log($"FORMATION_BRIDGE mixed={mixed} crossed={onBridge.Count} all_arrived_s={world.Time:F2}");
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
