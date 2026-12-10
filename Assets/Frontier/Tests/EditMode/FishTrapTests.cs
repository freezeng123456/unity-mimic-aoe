using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FishTrapTests
    {
        [TestCase(MapTopology.River)]
        [TestCase(MapTopology.Winding)]
        public void PaidTrapSurvivesRestoreAndFeedsTheBoatUntilDestroyed(string map)
        {
            var (world,_,boat,point)=Harbor(map);
            var player=world.Players[0];
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var unauthorized=world.Issue(Build(worker,point));
            Assert.IsFalse(unauthorized.accepted);
            Assert.AreEqual(300,player.resources.wood);
            Assert.That(world.CanBuild(0,World.FishTrap,world.OpeningTownPosition(0)),Does.Contain("nearshore"));
            Vector2[] footprint=world.BuildingFootprintCells(world.Rules.Entity(World.FishTrap),point).ToArray();
            int landVersion=world.Navigation.Version;
            var result=world.Issue(Build(boat,point));
            Assert.IsTrue(result.accepted,result.reason);
            Assert.AreEqual(220,player.resources.wood);
            Assert.AreEqual(landVersion,world.Navigation.Version);
            var trap=world.Entities.Single(e=>e.def.id==World.FishTrap);
            Assert.IsFalse(world.WaterNavigation.IsWalkable(point,.25f));
            Assert.IsFalse(world.CanGather(worker,trap));
            Assert.IsFalse(world.Issue(Build(boat,point)).accepted);
            Assert.AreEqual(220,player.resources.wood);
            Advance(world,()=>trap.construction>=.2f);
            Assert.IsFalse(trap.Complete);

            world=World.Restore(world.Rules,world.CaptureState());
            trap=world.Get(trap.id);
            boat=world.Get(boat.id);
            Assert.IsFalse(trap.Complete);
            Assert.IsFalse(world.WaterNavigation.IsWalkable(point,.25f));
            Advance(world,()=>world.Players[0].gathered.food>=4);
            Assert.IsTrue(trap.Complete);
            Assert.AreEqual(trap.id,boat.orders.Peek().target);
            Assert.AreEqual(OrderKind.Gather,boat.orders.Peek().kind);
            Assert.AreEqual(-1,trap.remaining);
            Assert.Less(world.GatherRate(boat,trap),world.GatherRate(boat,world.Entities.First(e=>e.def.id=="fish")));

            Vector2 firingPoint=world.WaterNavigation.NearestWalkable(point+Vector2.up*5,.85f);
            var enemy=world.Spawn("gunboat",1,firingPoint);
            world.Fog.Reveal(1,point,12);
            var attack=world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,player=1,
                actors=new[]{enemy.id},target=trap.id});
            Assert.IsTrue(attack.accepted,attack.reason);
            Advance(world,()=>!trap.Alive,1000);
            Assert.IsTrue(footprint.All(cell=>world.WaterNavigation.IsWalkable(cell,.22f)));
        }

        [Test]
        public void AiReplacesExhaustedFishWithPaidTrapAndKeepsTheBuilderAtWork()
        {
            var (world,_,boat,_)=Harbor(MapTopology.River);
            foreach(var fish in world.Entities.Where(e=>e.def.id=="fish"))world.Remove(fish);
            var economy=new AiWaterEconomy(world,0);
            bool interrupted=false;
            for(int step=0;step<550;step++)
            {
                if(step%20==0)economy.Tick(world.Entities.Where(e=>e.Alive&&e.owner==0).ToList(),
                    world.Entities.Where(e=>e.Alive&&e.owner==0&&e.Worker).ToList(),
                    new System.Collections.Generic.List<EntityState>(),new Cost(),false,false);
                world.Tick();
                if(!interrupted&&world.Entities.Any(e=>e.def.id==World.FishTrap&&e.construction>=.2f))
                {
                    Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Stop,
                        player=0,actors=new[]{boat.id}}).accepted);
                    interrupted=true;
                }
                if(world.Players[0].gathered.food>=2)break;
            }
            var trap=world.Entities.Single(e=>e.def.id==World.FishTrap);
            Assert.IsTrue(trap.Complete);
            Assert.AreEqual(trap.id,boat.orders.Peek().target);
            Assert.That(world.Players[0].gathered.food,Is.GreaterThanOrEqualTo(2));
            Assert.IsTrue(interrupted);
            var payment=world.Events.Single(e=>e.kind=="Payment"&&e.message.StartsWith("Foundation Fish Trap",StringComparison.Ordinal));
            Assert.AreEqual(-80,payment.economy.actualDelta.wood);
        }

        [Test]
        public void PreservesReadabilityOfSavesBeforeTheAdditiveRule()
        {
            var rules=Catalog.Load();
            var previous=SnapshotCodec.Clone(rules);
            previous.techs=previous.techs.Where(technology=>technology.id!=World.PalisadeMasonry).ToArray();
            previous.entities=previous.entities.Where(definition=>definition.id!=World.FishTrap&&
                definition.id!=World.FieldWorksWagon&&!World.IsPalisade(definition.id)).ToArray();
            var older=new World(previous,314159,"france","ottoman",5,MapTopology.River);
            older.Tick();
            var restored=World.Restore(rules,older.CaptureState());
            Assert.AreEqual(older.Time,restored.Time);
            Assert.AreEqual(older.Entities.Count,restored.Entities.Count);
            var unrelated=SnapshotCodec.Clone(previous);
            unrelated.Entity("dock").hp++;
            older=new World(unrelated,314159,"france","ottoman",5,MapTopology.River);
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,older.CaptureState()));
        }

        private static (World world,EntityState dock,EntityState boat,Vector2 point) Harbor(string map)
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",5,map);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(0,300,0);
            var dock=world.Spawn("dock",0,world.Layout.DockSites[0][0]);
            Assert.IsTrue(world.FindSpawnPositions(dock,1,world.Rules.Entity("fishing_boat"),out var berths));
            var boat=world.Spawn("fishing_boat",0,berths[0]);
            world.Fog.Reveal(0,dock.position,20);
            var forward=world.DockWaterDirection(dock.position);
            var bank=new Vector2(-forward.y,forward.x);
            var point=Enumerable.Range(0,100).Select(index=>world.BuildPoint(0,World.FishTrap,
                dock.position+bank*((index<50?1:-1)*(5+index%50/5))+forward*(4+index%5)))
                .First(candidate=>world.CanBuild(0,World.FishTrap,candidate)=="");
            return (world,dock,boat,point);
        }

        private static GameCommand Build(EntityState actor,Vector2 point)=>new GameCommand
            {player=0,kind=CommandKind.Build,item=World.FishTrap,actors=new[]{actor.id},point=point};

        private static void Advance(World world,Func<bool> done,int max=550)
        {
            for(int i=0;i<max&&!done();i++)world.Tick();
            Assert.IsTrue(done(),"The normal simulation did not reach the expected phase.");
        }
    }
}
