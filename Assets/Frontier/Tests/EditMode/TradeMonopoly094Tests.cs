using System.Linq;
using NUnit.Framework;

namespace Frontier.Tests
{
    public sealed class TradeMonopoly094Tests
    {
        [Test]
        public void ATeamMustPayAndContinuouslyHoldACompletedMajority()
        {
            var rules = Catalog.Load();
            var world = new World(rules, 314159, new[] { "france", "coast", "river", "ottoman" },
                new[] { 0, 1, 0, 1 }, 5, MapTopology.Frontier);
            Assert.IsTrue(world.ConfigureMapObjective(World.TradeMonopolyMode).accepted);
            Assert.AreEqual(2, world.TradeMonopolyRequiredPosts);
            var home = Post(world, 0, 0);
            var ally = Post(world, 1, 2);
            var unfinished = Post(world, 2, 2, false);
            var player = world.Players[0];
            var start = new GameCommand { player = 0, kind = CommandKind.StartTradeMonopoly };
            player.resources = World.TradeMonopolyCost;
            Assert.AreEqual(2, world.TradeMonopolyPosts(0));
            Assert.AreEqual(2, world.TradeMonopolyPosts(2));
            StringAssert.Contains("Age IV", world.Issue(start).reason);
            player.age = 4;
            StringAssert.Contains("foundations", world.Issue(start).reason);
            world.Remove(unfinished);
            player.resources.coin = 299.9995f;
            Assert.IsFalse(world.Issue(start).accepted);
            Assert.AreEqual(299.9995f, player.resources.coin);
            Assert.AreEqual(-1, world.MapObjective.player);
            Assert.AreEqual(0, world.Events.Count(e => e.kind == "MapTradeMonopolyStarted"));

            player.resources = World.TradeMonopolyCost;
            Assert.IsTrue(world.Issue(start).accepted);
            Assert.AreEqual(new Cost(), player.resources);
            Assert.IsFalse(world.Issue(start).accepted);
            StringAssert.Contains("cannot build trade posts", world.CanBuild(2, "trade_post",
                world.Get(world.TradeSockets[2].entity).position));
            world.Tick(100);
            Assert.AreEqual(100, world.MapObjective.progress);
            world.Remove(ally, 1);
            world.Tick(.1f);
            Assert.AreEqual(-1, world.MapObjective.player);
            Assert.AreEqual(0, world.MapObjective.progress);
            Assert.AreEqual(-1, world.Winner);
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "MapTradeMonopolyBroken"));
            Assert.IsFalse(world.Issue(start).accepted);
            Assert.IsTrue(home.Alive);

            Post(world, 1, 2);
            player.resources = World.TradeMonopolyCost;
            Assert.IsTrue(world.Issue(start).accepted);
            world.Tick(125);
            var restored = World.Restore(rules, world.CaptureState());
            restored.Tick(174);
            Assert.AreEqual(-1, restored.Winner);
            restored.Tick(1);
            Assert.AreEqual(0, restored.Winner);
            Assert.IsTrue(restored.IsPlayerWinner(2));
            Assert.AreEqual("won", restored.MapObjective.status);
            Assert.AreEqual(2, restored.Events.Count(e => e.kind == "MapTradeMonopolyStarted"));
            Assert.IsTrue(restored.Events.Where(e => e.kind.StartsWith("MapTradeMonopoly"))
                .All(e => e.visibilityMask == 15));
        }

        [Test]
        public void OpposingSlotCanClaimAndEliminationStillEndsTheMatch()
        {
            var rules = Catalog.Load();
            var world = new World(rules, 314159, "france", "coast", 5);
            Assert.IsTrue(world.ConfigureMapObjective(World.TradeMonopolyMode).accepted);
            Post(world, 0, 1);
            Post(world, 1, 1);
            world.Players[1].age = 4;
            world.Players[1].resources = World.TradeMonopolyCost;
            Assert.IsTrue(world.Issue(new GameCommand { player = 1, kind = CommandKind.StartTradeMonopoly }).accepted);
            Assert.AreEqual(1, world.MapObjective.player);
            Assert.IsTrue(world.Issue(new GameCommand { player = 0, kind = CommandKind.Resign }).accepted);
            Assert.AreEqual(1, world.Winner);
            Assert.AreEqual("ended", world.MapObjective.status);
            Assert.AreEqual(1, World.Restore(rules, world.CaptureState()).Winner);
        }

        [Test]
        public void AnAgeThreeCapCannotStartTheMode()
        {
            var world = new World(Catalog.Load(), 314159, "france", "coast", 3);
            StringAssert.Contains("Age IV", world.ConfigureMapObjective(World.TradeMonopolyMode).reason);
            Assert.AreEqual("elimination", world.MapObjective.mode);
            Assert.IsFalse(world.Issue(new GameCommand { player = 0, kind = CommandKind.StartTradeMonopoly }).accepted);
        }

        private static EntityState Post(World world, int slot, int owner, bool complete = true) =>
            world.Spawn("trade_post", owner, world.Get(world.TradeSockets[slot].entity).position, complete);
    }
}
