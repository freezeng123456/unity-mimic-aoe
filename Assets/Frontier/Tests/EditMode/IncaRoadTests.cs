using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IncaRoadTests
    {
        [Test]
        public void CompletedRoadShortensTheSameMarchAndObstaclesSeverIt()
        {
            var world=new World(Catalog.Load(),42,World.Inca,"france",5,MapTopology.Frontier);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settler=world.Entities.First(e=>e.owner==0&&e.Worker);
            var player=world.Players[0];
            player.resources=new Cost(2000,1700,900);
            var site=FindSite(town.position,point=>Vector2.Distance(point,town.position)>=17);
            Assert.That(world.CanBuild(0,World.IncaTambo,site),Does.Contain("age 2"));
            player.age=2;
            var first=StartTambo(site);
            Assert.IsEmpty(world.IncaRoads,"A foundation must provide no road before it is complete");
            Finish(first);
            var road=world.IncaRoads.Single();
            Assert.AreEqual(1,world.IncaRoadLinkCount(first.id));

            var start=Vector2.Lerp(road.Start,road.End,.15f);
            var end=Vector2.Lerp(road.Start,road.End,.85f);
            var guard=world.Spawn(World.IncaGuard,0,start);
            var state=world.CaptureState();
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(state));
            Assert.AreEqual(road.Start,restored.IncaRoads.Single().Start);
            var restoredGuard=restored.Get(guard.id);
            var onRoad=March(restored,restoredGuard,start,end);
            restored=World.Restore(world.Rules,SnapshotCodec.Clone(state));
            restored.Remove(restored.Get(first.id),1);
            Assert.IsEmpty(restored.IncaRoads);
            var withoutRoad=March(restored,restored.Get(guard.id),start,end);
            Assert.Less(onRoad,withoutRoad*.90f);
            TestContext.WriteLine($"Inca road march {Vector2.Distance(start,end):F2} m: {onRoad:F2}s with road; {withoutRoad:F2}s after demolition");

            var midpoint=(road.Start+road.End)*.5f;
            var enemy=world.Spawn("pike",1,midpoint);
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(enemy));
            var blocker=world.Spawn("house",1,midpoint);
            Assert.IsEmpty(world.IncaRoads,"A building across the carriageway cuts the link");
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(guard));
            world.Remove(blocker,0);
            world.Remove(enemy,0);
            Assert.AreEqual(1.25f,world.IncaRoadSpeedFactor(guard));

            var secondSite=FindSite(first.position,point=>Vector2.Distance(point,town.position)>World.IncaRoadReach);
            var second=StartTambo(secondSite);
            Finish(second);
            Assert.AreEqual(2,world.IncaRoads.Count);
            Assert.AreEqual(2,world.IncaRoadLinkCount(first.id));
            Assert.AreEqual(1,world.IncaRoadLinkCount(second.id));
            Accept(world,new GameCommand{kind=CommandKind.Demolish,actors=new[]{first.id}});
            Assert.IsTrue(second.Alive);
            Assert.IsEmpty(world.IncaRoads);
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(guard));

            Vector2 FindSite(Vector2 anchor,Func<Vector2,bool> allowed)
            {
                for(int radius=20;radius>=12;radius--)
                    for(int direction=0;direction<32;direction++)
                    {
                        float angle=direction*Mathf.PI/16;
                        var point=anchor+new Vector2(Mathf.Round(radius*Mathf.Cos(angle)),
                            Mathf.Round(radius*Mathf.Sin(angle)));
                        if(!allowed(point))continue;
                        world.Fog.Reveal(0,point,2);
                        int previousAge=player.age;
                        player.age=2;
                        var reason=world.CanBuild(0,World.IncaTambo,point);
                        player.age=previousAge;
                        if(reason=="")return point;
                    }
                throw new InvalidOperationException("No legal Tambo site near "+anchor);
            }

            EntityState StartTambo(Vector2 point)
            {
                var cost=world.EntityCost(0,world.Rules.Entity(World.IncaTambo));
                var before=player.resources;
                Accept(world,new GameCommand{kind=CommandKind.Build,item=World.IncaTambo,point=point,actors=new[]{settler.id}});
                Assert.AreEqual(before,player.resources+cost);
                return world.Entities.Last(e=>e.owner==0&&e.def.id==World.IncaTambo);
            }

            void Finish(EntityState building)
            {
                for(int tick=0;tick<850&&!building.Complete;tick++)world.Tick();
                Assert.IsTrue(building.Complete);
            }
        }

        [Test]
        public void StandardAiFromAgeOneBuildsARoadAndTrainsItsOwnInfantry()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,World.Haudenosaunee,5,MapTopology.Winding);
            var simulation=new MatchSimulation(world,new[]{0,1},"standard");
            float roadAt=-1,trainedAt=-1;
            int ledger=world.Events.Count;
            for(int step=0;step<7200&&(roadAt<0||trainedAt<0)&&simulation.Step();step++)
                for(;ledger<world.Events.Count;ledger++)
                {
                    var item=world.Events[ledger];
                    if(item.player!=0)continue;
                    if(roadAt<0&&item.kind=="BuildingComplete"&&world.Get(item.entity)?.def.id==World.IncaTambo&&
                        world.IncaRoadLinkCount(item.entity)>0)roadAt=item.time;
                    if(trainedAt<0&&item.kind=="UnitTrained"&&item.message is World.IncaGuard or World.IncaBowman)
                        trainedAt=item.time;
                }
            TestContext.WriteLine($"Winding standard AI at {world.Time:F1}s: road {roadAt:F1}s; paid infantry {trainedAt:F1}s");
            Assert.Greater(roadAt,0,"Standard AI never completed a linked waystation");
            Assert.Greater(trainedAt,0,"Standard AI never trained paid native infantry");
        }

        static float March(World world,EntityState unit,Vector2 start,Vector2 end)
        {
            Assert.AreEqual(start,unit.position);
            float initialTime=world.Time;
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,point=end,actors=new[]{unit.id}});
            for(int tick=0;tick<150&&Vector2.Distance(unit.position,end)>.65f;tick++)world.Tick();
            Assert.That(Vector2.Distance(unit.position,end),Is.LessThanOrEqualTo(.65f));
            return world.Time-initialTime;
        }

        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
    }
}
