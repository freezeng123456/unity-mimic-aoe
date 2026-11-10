using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class RussianSkirmishAi120Tests
    {
        [TestCase(false,World.Strelet)]
        [TestCase(true,World.RussianMusketeer)]
        public void BlockhouseFundsTheOpeningCompanyAndCountersSeenCavalry(bool cavalry,string expectedUnit)
        {
            var world=new World(Catalog.Load(),314159,World.Russian,"france",5,MapTopology.Frontier);
            var owner=world.Players[0];
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var home=town.position;
            var blockhouse=world.Spawn(World.Blockhouse,0,home+new Vector2(8,6));
            for(int i=0;i<6;i++)world.Spawn("villager",0,home+new Vector2(5+i,1));
            owner.age=2;
            owner.populationCap=50;
            owner.resources=cavalry?new Cost(270,50,100):new Cost(240,50,0);
            if(cavalry)
            {
                var rider=world.Spawn("hussar",1,home+new Vector2(15,6));
                world.Fog.Tick(world.Entities);
                Assert.IsTrue(world.IsVisible(0,rider));
            }

            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);

            Assert.IsEmpty(town.queue,"The first infantry company should get the food before another settler batch.");
            var batch=blockhouse.queue.Single();
            Assert.AreEqual(expectedUnit,batch.item);
            Assert.AreEqual(5,batch.count);
            Assert.AreEqual(5,batch.population);
            Assert.AreEqual(world.UnitCost(0,world.Rules.Entity(expectedUnit))*5,batch.paid);
        }
    }
}
