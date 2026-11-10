using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class LakotaCivilizationTests
    {
        [TestCase(MapTopology.Frontier)]
        [TestCase(MapTopology.Sahel)]
        [TestCase(MapTopology.GeneratedStrait)]
        public void OrdinaryOpeningHasMountedChiefFiniteBisonAndFullHousing(string map)
        {
            var world=new World(Catalog.Load(),314159,World.Lakota,"france",5,map);
            var player=world.Players[0];
            Assert.AreEqual(world.Rules.populationLimit,player.populationCap);
            Assert.AreEqual(20,world.Players[1].populationCap);
            var chief=world.Entities.Single(entity=>entity.owner==0&&entity.def.id==World.LakotaWarChief);
            Assert.IsTrue(World.CanClaimTreasure(chief));
            Assert.That(chief.def.tags&Tags.Cavalry,Is.EqualTo(Tags.Cavalry));
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity("house")));
            Assert.IsTrue(world.EntityAvailable(0,world.Rules.Entity(World.LakotaTeepee)));
            var worker=world.Entities.First(entity=>entity.owner==0&&entity.Worker);
            var herd=world.Entities.Where(entity=>entity.def.id==World.LakotaBison).ToArray();
            Assert.AreEqual(3,herd.Length);
            foreach(var bison in herd)
            {
                Assert.AreEqual(-1,bison.owner);
                Assert.That(bison.remaining,Is.GreaterThan(0));
                Assert.IsTrue(world.CanGather(worker,bison));
                var path=world.Navigation.FindPath(worker.position,bison.position,worker.def.radius);
                Assert.IsNotEmpty(path);
                Assert.That(Vector2.Distance(path.Last(),bison.position),Is.LessThan(.01f));
            }
            var snapshot=world.CaptureState();
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(snapshot));
            Assert.AreEqual(JsonUtility.ToJson(snapshot),JsonUtility.ToJson(restored.CaptureState()));
            restored.Remove(restored.Entities.Single(entity=>entity.owner==0&&entity.def.id=="town"));
            Assert.AreEqual(world.Rules.populationLimit,restored.Players[0].populationCap);
        }

        [Test]
        public void CorralConstructionAndCavalryUseOrdinaryPaidQueuesAndKeepFullCapacity()
        {
            var world=new World(Catalog.Load(),314159,World.Lakota,"ottoman",5);
            var state=world.Players[0];
            state.resources=new Cost(1500,1500,1500);
            state.age=3;
            var worker=world.Entities.First(entity=>entity.owner==0&&entity.Worker);
            var origin=world.OpeningTownPosition(0);
            Vector2 point=Enumerable.Range(6,13).SelectMany(y=>Enumerable.Range(-13,27).Select(x=>origin+new Vector2(x,y)))
                .First(candidate=>world.CanBuild(0,World.LakotaCorral,candidate)=="");
            var before=state.resources;
            var cost=world.EntityCost(0,world.Rules.Entity(World.LakotaCorral));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{worker.id},item=World.LakotaCorral,point=point}));
            Assert.AreEqual(before+cost*-1,state.resources);
            var corral=world.Entities.Single(entity=>entity.owner==0&&entity.def.id==World.LakotaCorral);
            Until(world,()=>corral.Complete,170);
            foreach(string id in new[]{World.LakotaBowRider,World.LakotaAxeRider,World.LakotaRifleRider})
            {
                before=state.resources;
                var rider=world.Rules.Entity(id);
                Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{corral.id},item=id}));
                Assert.AreEqual(before+world.UnitCost(0,rider)*-1,state.resources);
                Assert.AreEqual(rider.population,state.reservedPopulation);
                Until(world,()=>world.Entities.Any(entity=>entity.owner==0&&entity.def.id==id),rider.time+8);
                Assert.AreEqual(0,state.reservedPopulation);
            }
            Assert.AreEqual(world.Rules.populationLimit,state.populationCap);
        }

        [Test]
        public void BisonShipmentUsesOneOpportunityAndDeliversNeutralFiniteFoodWithoutPopulation()
        {
            var world=new World(Catalog.Load(),314159,World.Lakota,"france",5);
            var state=world.Players[0];
            state.age=4;state.shipmentTokens=1;
            var card=world.Rules.Card("lakota_bison_herd_4");
            Assert.Contains(card.id,state.deck);
            var before=world.Entities.Count(entity=>entity.def.id==World.LakotaBison);
            int population=state.usedPopulation;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=card.id}));
            Assert.AreEqual(0,state.shipmentTokens);
            Assert.AreEqual(0,world.ShipmentPopulation(0,card));
            Until(world,()=>state.shipments.Count==0,card.travel+8);
            var herd=world.Entities.Where(entity=>entity.def.id==World.LakotaBison).ToArray();
            Assert.AreEqual(before+card.count,herd.Length);
            Assert.IsTrue(herd.All(entity=>entity.owner==-1&&entity.remaining==entity.def.amount));
            Assert.AreEqual(population,state.usedPopulation);
        }

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static void Until(World world,Func<bool> done,float seconds)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds*10)&&!done();i++)world.Tick(.1f);
            Assert.IsTrue(done());
        }
    }
}
