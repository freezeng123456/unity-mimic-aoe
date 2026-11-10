using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class EthiopianSkirmishAi122Tests
    {
        [Test]
        public void StandardOpeningBuildsAndWorksAPaidMonasteryWithAnAbun()
        {
            var world=Opening();
            var simulation=new MatchSimulation(world,0);
            for(int i=0;i<1500;i++)
            {
                Assert.IsTrue(simulation.Step());
                if(world.Players[0].influence>5&&world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id==World.Abun&&
                    e.orders.Count>0&&e.orders.Peek().kind==OrderKind.Gather))break;
            }

            var site=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.MountainMonastery);
            var mine=world.MonasteryMine(site);
            Assert.IsTrue(site.Complete);
            Assert.AreEqual(new Cost(0,150,0),site.paidConstruction);
            Assert.AreEqual(mine.position,site.position);
            Assert.Less(mine.remaining,mine.def.amount);
            Assert.Greater(world.Players[0].influence,5);
            var abun=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.Abun);
            Assert.AreEqual(OrderKind.Gather,abun.orders.Peek().kind);
            Assert.AreEqual(mine.id,abun.orders.Peek().target);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.Worker&&e.orders.Count>0&&
                e.orders.Peek().kind==OrderKind.Gather&&e.orders.Peek().target==mine.id));
        }

        [TestCase(3,115,World.EthiopianSomaliJavelin)]
        [TestCase(4,360,World.SebastopolMortar)]
        public void FundsPalaceArmyFromInfluenceWithoutOrdinaryResources(int age,int influence,string expected)
        {
            var world=Opening();
            var player=world.Players[0];
            player.age=age;
            player.resources=new Cost();
            player.influence=influence;
            world.ApplyTechnology(0,World.EthiopianSomaliAlliance);
            var palace=world.Spawn(World.EthiopianPalace,0,world.OpeningTownPosition(0)+new Vector2(13,2));
            world.Fog.Tick(world.Entities);

            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);

            var order=palace.queue.Single();
            Assert.AreEqual(expected,order.item);
            Assert.AreEqual(influence,order.paidInfluence);
            Assert.AreEqual(0,player.influence);
            Assert.AreEqual(new Cost(),player.resources);
        }

        private static World Opening()=>new World(Catalog.Load(),314159,World.Ethiopian,"france",5,MapTopology.Frontier);
    }
}
