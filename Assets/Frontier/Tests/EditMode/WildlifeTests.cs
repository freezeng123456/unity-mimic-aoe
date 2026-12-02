using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class WildlifeTests
    {
        [Test]
        public void DeerAndSheepGrazeOnLandResumeAfterLoadingAndStandForGathering()
        {
            var world=new World(Catalog.Load(),314156,World.Hausa,World.Indian,5,mapId:MapTopology.Winding);
            var sheep=world.Entities.First(e=>e.def.id==World.Sheep&&world.IsVisible(0,e));
            var deer=world.Entities.First(e=>e.def.id=="deer"&&world.IsVisible(0,e));
            var animals=new[]{sheep,deer};
            var moved=new bool[2];
            for(int i=0;i<120;i++)
            {
                world.Tick();
                for(int index=0;index<animals.Length;index++)
                {
                    var animal=animals[index];
                    moved[index]|=(animal.position-animal.origin).sqrMagnitude>.1f;
                    Assert.IsFalse(world.IsWater(animal.position));
                    Assert.AreEqual(world.Layout.LandRegion(animal.origin),world.Layout.LandRegion(animal.position));
                }
            }
            Assert.IsTrue(moved.All(x=>x));
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            for(int i=0;i<70;i++)
            {
                world.Tick();
                restored.Tick();
                foreach(var animal in animals)
                {
                    Assert.AreEqual(animal.position,restored.Get(animal.id).position);
                    Assert.AreEqual(animal.facing,restored.Get(animal.id).facing);
                }
            }

            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            Assert.AreEqual(-1,sheep.owner);
            Assert.IsFalse(world.CanGather(worker,sheep));
            worker.position=world.Navigation.NearestWalkable(sheep.position+Vector2.right*1.4f,worker.def.radius);
            for(int i=0;i<4&&sheep.owner<0;i++)world.Tick();
            Assert.AreEqual(0,sheep.owner);
            var gather=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{worker.id},
                order=OrderKind.Gather,target=sheep.id});
            Assert.IsTrue(gather.accepted,gather.reason);
            Vector2 position=sheep.position;
            float food=world.Players[0].gathered.food;
            for(int i=0;i<90;i++)world.Tick();
            Assert.AreEqual(position,sheep.position,"An animal already within the hunter's work area stays in place");
            Assert.Greater(world.Players[0].gathered.food,food);
            Assert.IsTrue(sheep.sheepHarvesting);
        }

        [Test]
        public void SheepfoldFattensLiveSheepAndColdLoadKeepsHarvestStopped()
        {
            var world=new World(Catalog.Load(),314156,"france","ottoman",5,mapId:MapTopology.Frontier);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var town=world.Entities.First(e=>e.owner==0&&e.def.id=="town");
            world.Players[0].resources=new Cost(400,300,100);
            var foldPoint=Enumerable.Range(8,7).Select(x=>town.position+new Vector2(x,11))
                .First(point=>world.CanBuild(0,World.Sheepfold,point)=="");
            var goal=foldPoint-Vector2.up*4;
            var start=goal-Vector2.up*6;
            var build=world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{worker.id},
                item=World.Sheepfold,point=foldPoint});
            Assert.IsTrue(build.accepted,build.reason);
            var fold=world.Entities.Single(e=>e.owner==0&&e.def.id==World.Sheepfold);
            Assert.AreEqual(150,world.Players[0].resources.wood);
            for(int i=0;i<1100&&!fold.Complete;i++)world.Tick();
            Assert.IsTrue(fold.Complete,"The sheepfold must be built through the ordinary construction order");
            var sheep=world.Spawn(World.Sheep,0,start);
            Assert.That(world.SheepFatteningRate(sheep),Is.EqualTo(.24f));
            var move=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{sheep.id},
                order=OrderKind.Move,point=goal});
            Assert.IsTrue(move.accepted,move.reason);
            Assert.AreEqual(0,world.SheepFatteningRate(sheep));
            for(int i=0;i<260&&sheep.orders.Count>0;i++)world.Tick();
            Assert.Less(Vector2.Distance(sheep.position,goal),1);
            Assert.That(world.SheepFatteningRate(sheep),Is.EqualTo(1.25f));
            var owner=world.Players[0];
            float bank=owner.resources.food;
            for(int i=0;i<3300&&sheep.remaining<World.SheepMatureFood;i++)world.Tick();
            Assert.AreEqual(World.SheepMatureFood,sheep.remaining);
            Assert.AreEqual(bank,owner.resources.food);

            var gather=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{worker.id},
                order=OrderKind.Gather,target=sheep.id});
            Assert.IsTrue(gather.accepted,gather.reason);
            for(int i=0;i<260&&!sheep.sheepHarvesting;i++)world.Tick();
            Assert.IsTrue(sheep.sheepHarvesting);
            Assert.Greater(owner.resources.food,bank);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            var carcass=restored.Get(sheep.id);
            Assert.AreEqual(0,carcass.owner);
            Assert.IsTrue(carcass.sheepHarvesting);
            Assert.AreEqual(sheep.remaining,carcass.remaining);
            Assert.AreEqual(0,restored.SheepFatteningRate(carcass));
            Assert.IsFalse(restored.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{sheep.id},
                order=OrderKind.Move,point=start}).accepted);
            int losses=restored.Players[0].losses;
            carcass.remaining=.1f;
            for(int i=0;i<5;i++)restored.Tick();
            Assert.IsFalse(carcass.Alive);
            Assert.AreEqual(losses,restored.Players[0].losses);
            Assert.AreEqual(1,restored.Events.Count(e=>e.kind=="ResourceDepleted"&&e.entity==sheep.id));
        }
    }
}
