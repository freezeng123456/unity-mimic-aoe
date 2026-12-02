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
            worker.position=world.Navigation.NearestWalkable(sheep.position+Vector2.right*1.4f,worker.def.radius);
            var gather=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{worker.id},
                order=OrderKind.Gather,target=sheep.id});
            Assert.IsTrue(gather.accepted,gather.reason);
            Vector2 position=sheep.position;
            float food=world.Players[0].gathered.food;
            for(int i=0;i<90;i++)world.Tick();
            Assert.AreEqual(position,sheep.position,"An animal already within the hunter's work area stays in place");
            Assert.Greater(world.Players[0].gathered.food,food);
        }
    }
}
