using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AztecEconomyTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void ReservoirGardensImproveOnlyDryBedsAfterDelivery(bool wet)
        {
            var world=new World(Catalog.Load(),42,World.Aztec,World.Italian,5,MapTopology.Winding);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(2000,2000,1000);
            var site=FindFieldSite(world,wet);
            Assert.AreEqual(wet?1.30f:1,world.ChinampaTerrainFactor(site,0),.001f);
            world=RegionalShipmentTests.DeliverEconomyUpgrade(world,"dry_beds");
            Assert.AreEqual(wet?1.30f:1.25f,world.ChinampaTerrainFactor(site,0),.001f);
            var field=world.Spawn(World.AztecChinampa,0,site);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            worker.position=world.Navigation.NearestWalkable(site+Vector2.left*4,worker.def.radius);
            world.Fog.Reveal(0,site,12);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{worker.id},target=field.id});
            Until(world,()=>worker.work.kind==WorkKind.Gather,25);
            float food=world.Players[0].gathered.food;
            for(int i=0;i<100;i++)world.Tick();
            Assert.AreEqual(wet?6.5f:6.25f,world.Players[0].gathered.food-food,.03f);
        }

        [TestCase(MapTopology.Winding,true)]
        [TestCase(MapTopology.Tributaries,true)]
        [TestCase(MapTopology.Frontier,false)]
        public void RaisedBedsYieldTheExpectedFoodInActualWorkAndAfterRestore(string map,bool irrigated)
        {
            var world=new World(Catalog.Load(),42,World.Aztec,World.Italian,5,map);
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(2000,2000,1000);
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity("farm")));
            var fieldDefinition=world.FoodFieldDefinition(0);
            Assert.AreEqual(World.AztecChinampa,fieldDefinition.id);
            Vector2 site=FindFieldSite(world,irrigated);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            worker.position=world.Navigation.NearestWalkable(site+Vector2.left*4,worker.def.radius);
            world.Fog.Reveal(0,site,12);
            var wood=player.resources.wood;
            Accept(world,new GameCommand{kind=CommandKind.Build,actors=new[]{worker.id},item=fieldDefinition.id,point=site});
            var field=world.Entities.Single(e=>e.owner==0&&e.def.id==fieldDefinition.id);
            Assert.AreEqual(wood-245,player.resources.wood,.01f);
            Until(world,()=>field.Complete,70);
            Assert.IsTrue(World.Sustainable(field));
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{worker.id},target=field.id});
            Until(world,()=>worker.work.kind==WorkKind.Gather,25);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual(irrigated,restored.ChinampaIrrigated(restored.Get(field.id).position));
            var food=restored.Players[0].gathered.food;
            for(int i=0;i<100;i++)restored.Tick();
            Assert.AreEqual(irrigated?6.5f:5f,restored.Players[0].gathered.food-food,.03f);
        }

        [Test]
        public void SiegeCourtPaysForAnInfantrySapperThatDamagesAnEnemyBuilding()
        {
            var world=new World(Catalog.Load(),42,World.Aztec,World.Italian,5,MapTopology.Frontier);
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(2000,2000,2000);
            foreach(string id in new[]{"musketeer","hussar","cannon","mortar","factory_wagon"})
                Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(id)),id);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==World.AztecLakeGuide));
            foreach(string preset in new[]{"economy","military","technology"})
                CollectionAssert.Contains(DeckLibrary.Preset(world.Rules,World.Aztec,preset),"aztec_sappers_3");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var choice=world.AgeChoices(0,3).First(c=>c.id=="aztec_shore_commander_3");
            Accept(world,new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=choice.id});
            Until(world,()=>player.age==3,120);
            Assert.AreEqual(4,world.Entities.Count(e=>e.owner==0&&e.def.id==World.AztecLakeBowman));
            var court=world.Spawn(World.AztecSiegeHouse,0,new Vector2(61,26));
            Accept(world,new GameCommand{kind=CommandKind.Train,item=World.AztecSapper,actors=new[]{court.id}});
            Assert.AreEqual(new Cost(110,75,50),court.queue.Single().paid);
            Until(world,()=>court.queue.Count==0,42);
            var sapper=world.Entities.Single(e=>e.owner==0&&e.def.id==World.AztecSapper);
            var target=world.Spawn("house",1,sapper.position+Vector2.right*6);
            world.Fog.Tick(world.Entities);
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{sapper.id},
                target=target.id,point=target.position});
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==sapper.id&&e.target==target.id),18);
            Assert.AreEqual(52,world.MaxHp(target)-target.hp,.01f);
        }

        static Vector2 FindFieldSite(World world,bool irrigated)
        {
            for(int x=14;x<=60;x++)for(int z=17;z<=95;z++)
            {
                var site=new Vector2(x,z);
                if(world.ChinampaIrrigated(site)!=irrigated)continue;
                world.Fog.Reveal(0,site,12);
                if(world.CanBuild(0,World.AztecChinampa,site)=="")return site;
            }
            throw new InvalidOperationException("No legal test site along the selected bank.");
        }

        static void Accept(World world,GameCommand c)
        {
            var result=world.Issue(c);
            Assert.IsTrue(result.accepted,result.reason);
        }

        static void Until(World world,Func<bool> ready,int seconds)
        {
            for(int i=0;i<seconds*10&&!ready();i++)world.Tick();
            Assert.IsTrue(ready(),"Expected result within "+seconds+" game seconds.");
        }
    }
}
