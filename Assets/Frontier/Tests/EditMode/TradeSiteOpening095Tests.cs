using System.Linq;
using NUnit.Framework;

namespace Frontier.Tests
{
    public sealed class TradeSiteOpening095Tests
    {
        [TestCase(MapTopology.Frontier)]
        [TestCase(MapTopology.River)]
        [TestCase(MapTopology.Tributaries)]
        [TestCase(MapTopology.Estuary)]
        [TestCase(MapTopology.Winding)]
        public void EachOpeningTradeSocketAcceptsAVisibleTradingPost(string map)
        {
            var world = new World(Catalog.Load(), 314159, new[] { "coast", "river", "france", "ottoman" },
                new[] { 0, 1, 0, 1 }, 5, map);
            var post = world.Rules.Entity("trade_post");
            Assert.AreEqual(3, world.TradeSockets.Count);
            if (map == MapTopology.Tributaries)
                CollectionAssert.AreEqual(new[] { 1, 6, 8 }, world.TradeSockets.Select(socket => socket.waypoint));

            for (int player = 0; player < world.Players.Length; player++)
            {
                world.Players[player].resources = world.UnitCost(player, post);
                foreach (var socket in world.TradeSockets)
                {
                    var site = world.Get(socket.entity);
                    world.Fog.Reveal(player, site.position, 6);
                    Assert.AreEqual("", world.CanBuild(player, post.id, site.position),
                        $"{map}, player {player + 1}, trade waypoint {socket.waypoint} at {site.position}");
                }
            }
        }

        [Test]
        public void PreparedTradeSocketStillRejectsAResourcePlacedOnItDuringPlay()
        {
            var world = new World(Catalog.Load(), 42, "coast", "coast", 5, MapTopology.Tributaries);
            var post = world.Rules.Entity("trade_post");
            var site = world.Get(world.TradeSockets[0].entity);
            world.Players[0].resources = world.UnitCost(0, post);
            world.Fog.Reveal(0, site.position, 6);
            Assert.AreEqual("", world.CanBuild(0, post.id, site.position));

            world.Spawn("deer", -1, site.position);

            Assert.AreEqual("Footprint occupied by units or resources", world.CanBuild(0, post.id, site.position));
        }
    }
}
