using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AiTradeRoute096Tests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void FundsStagecoachWhenItsTeamHoldsTheTradeMajority(bool alliedMajority)
        {
            var world = new World(Catalog.Load(), 314159, new[] { "coast", "coast", "coast", "coast" },
                new[] { 0, 1, 0, 1 }, 2, MapTopology.Frontier);
            world.Players[0].age = 2;
            world.Players[0].resources = new Cost(2500, 2500, 2500);
            world.ApplyTechnology(0, "cargo_ledgers");

            var town = world.OpeningTownPosition(0);
            for (int i = 0; i < 10; i++)
                world.Spawn(world.WorkerDefinition(0).id, 0, town + new Vector2(5 + i % 5 * 1.1f, 8 + i / 5 * 1.3f));
            for (int i = 0; i < 6; i++)
                world.Spawn("musketeer", 0, town + new Vector2(15 + i % 3 * 1.1f, -8 + i / 3 * 1.3f));

            int[] owners = alliedMajority ? new[] { 0, 2, 3 } : new[] { 0, 1, 3 };
            for (int i = 0; i < owners.Length; i++)
                world.Spawn("trade_post", owners[i], world.Get(world.TradeSockets[i].entity).position);

            var stagecoach = World.TradeRouteUpgradeFor(1);
            Assert.IsTrue(new MatchSimulation(world, 0).Step());

            var payments = world.Events.Where(e => e.kind == "Payment" && e.player == 0 && e.message == stagecoach.name + ": " + stagecoach.cost).ToArray();
            Assert.AreEqual(alliedMajority ? 1 : 0, payments.Length);
            if (alliedMajority)
            {
                Assert.AreEqual(-stagecoach.cost.food, payments[0].economy.actualDelta.food);
                Assert.AreEqual(-stagecoach.cost.wood, payments[0].economy.actualDelta.wood);
                Assert.AreEqual(0, world.TradeRouteUpgradePost.owner);
                Assert.AreEqual(0, world.TradeRouteTier, "Paying queues construction before the route changes");
            }
            else Assert.IsNull(world.TradeRouteUpgradePost);
        }
    }
}
