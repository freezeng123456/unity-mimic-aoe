using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SeededLandMapTests
    {
        [TestCase(MapTopology.Highlands,314159,2)]
        [TestCase(MapTopology.Highlands,int.MinValue,3)]
        [TestCase(MapTopology.Highlands,int.MaxValue,4)]
        [TestCase(MapTopology.Sahel,314159,2)]
        [TestCase(MapTopology.Sahel,int.MinValue,3)]
        [TestCase(MapTopology.Sahel,int.MaxValue,4)]
        public void NormalOpeningRoundTripsWithConnectedResourcesAndTrade(string map,int seed,int players)
        {
            var civilizations=new[]{"ethiopia","hausa","france","ottoman"}.Take(players).ToArray();
            var world=new World(Catalog.Load(),seed,civilizations,Enumerable.Range(0,players).ToArray(),5,map);
            Assert.AreEqual(map,world.MapId);
            Assert.IsTrue(world.Layout.Generated);
            Assert.IsTrue(world.Layout.HasLandRelief);
            Assert.IsFalse(world.Layout.HasWater);
            Assert.AreEqual(3,world.TradeSockets.Count);
            var startingTowns=world.Entities.Where(entity=>entity.def.id=="town").OrderBy(entity=>entity.owner).ToArray();
            var mines=world.Entities.Where(entity=>entity.def.id=="mine").ToArray();
            Assert.AreEqual(players*2+2,mines.Length);
            for(int player=0;player<players;player++)
            {
                var town=startingTowns[player];
                Assert.AreEqual(world.Layout.Starts[player].Town,town.position);
                var villager=world.Entities.First(entity=>entity.owner==player&&entity.Worker);
                foreach(var site in world.TradeSockets)
                    AssertPath(world.Navigation,villager.position,world.Get(site.entity).position,villager.def.radius);
                foreach(var mine in mines)
                    AssertPath(world.Navigation,villager.position,mine.position,villager.def.radius);
            }
            Assert.AreEqual("",world.MapObjectiveAvailability(World.TradeMonopolyMode));
            for(int i=1;i<world.TradeRoute.Length;i++)
                Assert.IsTrue(world.Navigation.ClearLine(world.TradeRoute[i-1],world.TradeRoute[i],.4f));
            var state=world.CaptureState();
            var restored=World.Restore(world.Rules,state);
            Assert.AreEqual(JsonUtility.ToJson(state),JsonUtility.ToJson(restored.CaptureState()));
            var different=MapLayout.Create(map,unchecked(seed+1),players);
            Assert.AreNotEqual(world.Layout.Starts[0].Town,different.Starts[0].Town);
        }

        [Test]
        public void HighlandsHaveThreeTraversablePassesAndTwoLevelSummitMines()
        {
            var world=new World(Catalog.Load(),314159,"ethiopia","hausa",5,MapTopology.Highlands);
            var plateauMines=world.Entities.Where(entity=>entity.def.id=="mine"&&world.SurfaceHeight(entity.position)>6).ToArray();
            Assert.AreEqual(2,plateauMines.Length);
            world.Players[0].resources=new Cost(1000,1000,1000);
            foreach(var mine in plateauMines)
            {
                Assert.LessOrEqual(world.Layout.FoundationHeightRange(mine.position,4,4),.25f);
                world.Fog.Reveal(0,mine.position,8);
                Assert.AreEqual("",world.CanBuild(0,World.MountainMonastery,mine.position));
            }
            foreach(float y in new[]{12f,64f,116f})
                Assert.IsTrue(world.Navigation.ClearLine(new Vector2(45,y),new Vector2(83,y),.75f),"Pass at "+y);
            Assert.IsFalse(world.Navigation.ClearLine(new Vector2(45,35),new Vector2(83,35),.75f));
        }

        [TestCase(MapTopology.Highlands)]
        [TestCase(MapTopology.Sahel)]
        public void WorkshopTemplatesKeepPlayableOpeningsAndTradeRoute(string map)
        {
            var rules=Catalog.Load();
            var scenario=ScenarioEditorSession.FromMap(rules,map,314159,4);
            var world=new World(rules,scenario,new[]{"coast","coast","coast","coast"},new[]{0,1,2,3},5);
            Assert.AreEqual(3,world.TradeSockets.Count);
            CollectionAssert.AreEqual(MapLayout.Create(map,314159,4).TradeRoute,world.TradeRoute);
        }

        private static void AssertPath(GridNavigation navigation,Vector2 from,Vector2 to,float radius)
        {
            var path=navigation.FindPath(from,to,radius);
            Assert.IsNotEmpty(path);
            Assert.That(Vector2.Distance(path.Last(),to),Is.LessThan(.01f),$"Partial route from {from} to {to}");
        }
    }
}
