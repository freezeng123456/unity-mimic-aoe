using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HausaSkirmishAi121Tests
    {
        [Test]
        public void BuildsAPaidUniversityWithinAnOwnedCivicAnchor()
        {
            var world=Opening();
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(900,800,350);
            world.Spawn("barracks",0,world.OpeningTownPosition(0)+new Vector2(14,2));
            world.Fog.Tick(world.Entities);

            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);

            var university=world.Entities.Single(e=>e.owner==0&&e.def.id==World.HausaUniversity);
            Assert.IsFalse(university.Complete);
            Assert.AreEqual(new Cost(0,160,0),university.paidConstruction);
            Assert.IsTrue(world.HausaUniversityHasAnchor(0,university.position));
        }

        [TestCase(2,90,World.LeviedGunner)]
        [TestCase(3,190,World.Maigadi)]
        [TestCase(4,320,World.HausaCannon)]
        public void SpendsInfluenceAtThePalaceWithoutAnOrdinaryResourceBalance(int age,float influence,string expected)
        {
            var world=Opening();
            var player=world.Players[0];
            player.age=age;
            player.resources=new Cost();
            player.influence=influence;
            var palace=world.Spawn(World.HausaPalace,0,world.OpeningTownPosition(0)+new Vector2(13,2));
            world.Fog.Tick(world.Entities);

            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);

            Assert.AreEqual(expected,palace.queue.Single().item);
            Assert.AreEqual(0,player.influence);
            Assert.AreEqual(new Cost(),player.resources);
            Assert.AreEqual(new Cost(),palace.queue.Single().paid);
        }

        private static World Opening()=>new World(Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
    }
}
