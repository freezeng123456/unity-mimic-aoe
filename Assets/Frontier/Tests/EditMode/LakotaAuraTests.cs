using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class LakotaAuraTests
    {
        [Test]
        public void ChiefSpeedsOnlyItsNearbyLandTroopsAndDoesNotStack()
        {
            var world=Opening();
            var origin=new Vector2(44,14);
            var chief=world.Spawn(World.LakotaWarChief,0,origin);
            var rider=world.Spawn("lakota_bow_rider",0,origin+Vector2.right*5);
            var distant=world.Spawn("lakota_bow_rider",0,origin+Vector2.up*(World.LakotaChiefAuraRadius+.25f));
            var enemy=world.Spawn("lakota_bow_rider",1,origin+Vector2.up*4);
            var villager=world.Spawn("villager",0,origin+Vector2.left*4);
            float buffed=rider.def.speed*(1+World.LakotaAuraBonus);

            Assert.AreEqual(buffed,world.Speed(rider),.0001f);
            Assert.AreEqual(chief.def.speed,world.Speed(chief),.0001f);
            Assert.AreEqual(distant.def.speed,world.Speed(distant),.0001f);
            Assert.AreEqual(enemy.def.speed,world.Speed(enemy),.0001f);
            Assert.AreEqual(villager.def.speed,world.Speed(villager),.0001f);

            var second=world.Spawn(World.LakotaWarChief,0,origin+Vector2.right*2);
            Assert.AreEqual(buffed,world.Speed(rider),.0001f);
            world.Remove(second,1);
            var cold=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(buffed,cold.Speed(cold.Get(rider.id)),.0001f);
            world.Remove(chief,1);
            Assert.AreEqual(rider.def.speed,world.Speed(rider),.0001f);
        }

        [Test]
        public void ChiefChangesActualDistanceCoveredByAnOrdinaryMove()
        {
            var world=Opening();
            var origin=new Vector2(40,14);
            var chief=world.Spawn(World.LakotaWarChief,0,new Vector2(43,22));
            var rider=world.Spawn("lakota_bow_rider",0,origin);
            var comparison=World.Restore(world.Rules,world.CaptureState());
            comparison.Remove(comparison.Get(chief.id),1);
            foreach(var match in new[]{world,comparison})
            {
                var move=match.Issue(new GameCommand
                {
                    player=0,kind=CommandKind.Order,order=OrderKind.Move,
                    actors=new[]{rider.id},point=new Vector2(55,14)
                });
                Assert.IsTrue(move.accepted,move.reason);
                for(int i=0;i<10;i++)match.Tick(.1f);
            }

            float ordinary=Vector2.Distance(origin,comparison.Get(rider.id).position);
            Assert.Greater(ordinary,2);
            Assert.Greater(Vector2.Distance(origin,rider.position),ordinary*1.05f);
        }

        [Test]
        public void CompletedTeepeeBoostsFiniteHuntButNotCratesOrOtherPlayers()
        {
            var world=Opening();
            var origin=new Vector2(46,14);
            var villager=world.Spawn("villager",0,origin+Vector2.right*3);
            var enemy=world.Spawn("villager",1,origin+Vector2.left*4);
            var herd=world.Spawn(World.LakotaBison,-1,origin+Vector2.right*4);
            var crate=world.Spawn("crate_food",0,origin+Vector2.up*3);
            var deer=world.Spawn("deer",-1,origin+Vector2.up*5);
            var distant=world.Spawn("deer",-1,origin+Vector2.right*(World.LakotaTeepeeAuraRadius+.25f));
            var unfinished=world.Spawn(World.LakotaTeepee,0,origin+Vector2.up*3,false);
            float baseRate=world.GatherRate(villager,herd),crateRate=world.GatherRate(villager,crate);
            float deerRate=world.GatherRate(villager,deer),distantRate=world.GatherRate(villager,distant);
            float enemyRate=world.GatherRate(enemy,herd);
            Assert.AreEqual(herd.def.gatherRate*villager.def.gatherMultiplier,baseRate,.0001f);
            world.Remove(unfinished);
            var teepee=world.Spawn(World.LakotaTeepee,0,origin);
            var second=world.Spawn(World.LakotaTeepee,0,origin+Vector2.left*4);
            float boosted=baseRate*(1+World.LakotaAuraBonus);

            Assert.AreEqual(boosted,world.GatherRate(villager,herd),.0001f);
            Assert.AreEqual(deerRate*(1+World.LakotaAuraBonus),world.GatherRate(villager,deer),.0001f);
            Assert.AreEqual(distantRate,world.GatherRate(villager,distant),.0001f);
            Assert.AreEqual(crateRate,world.GatherRate(villager,crate),.0001f);
            Assert.AreEqual(enemyRate,world.GatherRate(enemy,herd),.0001f);
            world.Remove(second);

            world.Fog.Tick(world.Entities);
            var gather=world.Issue(new GameCommand
            {
                player=0,kind=CommandKind.Order,order=OrderKind.Gather,
                actors=new[]{villager.id},target=herd.id,point=herd.position
            });
            Assert.IsTrue(gather.accepted,gather.reason);
            float stock=herd.remaining,food=world.Players[0].resources.food;
            world.Tick(.1f);
            Assert.AreEqual(boosted*.1f,stock-herd.remaining,.0002f);
            Assert.AreEqual(boosted*.1f,world.Players[0].resources.food-food,.0002f);
            var cold=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(boosted,cold.GatherRate(cold.Get(villager.id),cold.Get(herd.id)),.0001f);

            world.Remove(teepee);
            Assert.AreEqual(baseRate,world.GatherRate(villager,herd),.0001f);
        }

        [Test]
        public void TeepeeDoesNotBoostAHuntAcrossTheRiver()
        {
            var world=Opening(MapTopology.River);
            var shore=new Vector2(MapTopology.RiverMinX-.25f,20);
            var opposite=new Vector2(MapTopology.RiverMaxX+.25f,20);
            var hunter=world.Spawn("villager",0,opposite+Vector2.up);
            var herd=world.Spawn(World.LakotaBison,-1,opposite);
            float baseRate=world.GatherRate(hunter,herd);
            Assert.Less(Vector2.Distance(shore,hunter.position),World.LakotaTeepeeAuraRadius);
            Assert.IsTrue(world.IsWater((shore+opposite)*.5f));

            // Direct placement isolates the aura even at an unusually close
            // bank. The camp's line to its hunter crosses the channel.
            world.Spawn(World.LakotaTeepee,0,shore);
            Assert.AreEqual(baseRate,world.GatherRate(hunter,herd),.0001f);
        }

        private static World Opening(string map=MapTopology.Frontier)
        {
            var world=new World(Catalog.Load(),314159,World.Lakota,World.Lakota,5,map);
            foreach(var scout in world.Entities.Where(entity=>entity.def.id==World.LakotaWarChief).ToArray())
                world.Remove(scout);
            return world;
        }
    }
}
