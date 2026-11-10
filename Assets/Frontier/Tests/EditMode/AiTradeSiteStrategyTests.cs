using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AiTradeSiteStrategyTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly MethodInfo TacticalReview = typeof(SkirmishAI).GetMethod("InvestInTacticalAlliance", PrivateInstance);
        private static readonly MethodInfo EconomyReview = typeof(SkirmishAI).GetMethod("InvestInRoute", PrivateInstance);

        [Test]
        public void VisibleHeavyCavalryJustifiesOnePaidBerberFoundationAfterAnEconomicPost()
        {
            var world = Opening();
            var site = Site(world, 1);
            var threats = PlaceThreats(world, "hussar", site.position + new Vector2(0, 26), reveal: true);
            Assert.That(threats.All(unit => world.IsVisible(0, unit)), Is.True);
            Assert.That(world.CanBuild(0, "trade_post", site.position), Is.Empty);
            var before = world.Players[0].resources;
            var postCost = world.EntityCost(0, world.Rules.Entity("trade_post"));

            Assert.That(ReviewTactical(world, threats), Is.True);
            var foundation = world.TradingPostAt(site.id);
            Assert.That(foundation, Is.Not.Null);
            Assert.That(foundation.owner, Is.EqualTo(0));
            Assert.That(foundation.Complete, Is.False);
            Assert.That(world.TradingPostAt(Site(world, 0).id).Complete, Is.True);
            Assert.That(world.Players[0].resources, Is.EqualTo(before + postCost * -1));
            Assert.That(world.Events.Count(record => record.player == 0 && record.kind == "Payment" &&
                record.economy != null && record.economy.actualDelta.wood == -postCost.wood), Is.EqualTo(1));
            Assert.That(world.Entities.Any(worker => worker.owner == 0 && worker.Worker &&
                worker.orders.Any(order => order.kind == OrderKind.Build && order.target == foundation.id)), Is.True);

            var after = world.Players[0].resources;
            Assert.That(ReviewTactical(world, threats), Is.False);
            Assert.That(world.Players[0].resources, Is.EqualTo(after));
        }

        [TestCase("hidden heavy cavalry")]
        [TestCase("irrelevant infantry")]
        [TestCase("age II")]
        [TestCase("contested foundation")]
        [TestCase("no available builder")]
        [TestCase("post affordable but treaty and recruit unaffordable")]
        [TestCase("reserved construction budget")]
        [TestCase("existing pending post")]
        [TestCase("two completed posts")]
        public void OptionalSecondPostDoesNotSpendWithoutAUsableTacticalOpportunity(string condition)
        {
            var world = Opening();
            var site = Site(world, 1);
            var threats = PlaceThreats(world, condition == "irrelevant infantry" ? "musketeer" : "hussar",
                site.position + new Vector2(0, condition == "contested foundation" ? 8 : 26),
                reveal: condition != "hidden heavy cavalry");
            Assert.That(threats.All(unit => world.IsVisible(0, unit)), Is.EqualTo(condition != "hidden heavy cavalry"));
            var reserve = new Cost();
            switch (condition)
            {
                case "age II":
                    world.Players[0].age = 2;
                    break;
                case "no available builder":
                    foreach (var worker in world.Entities.Where(entity => entity.owner == 0 && entity.Worker))
                        worker.hold = true;
                    break;
                case "post affordable but treaty and recruit unaffordable":
                    world.Players[0].resources = new Cost(1500, 1500, 100);
                    break;
                case "reserved construction budget":
                    reserve = new Cost(0, 1400, 0);
                    break;
                case "existing pending post":
                    world.Spawn("trade_post", 0, Site(world, 2).position, complete: false);
                    break;
                case "two completed posts":
                    world.Spawn("trade_post", 0, Site(world, 2).position);
                    break;
            }

            var before = world.Players[0].resources;
            var paymentCount = world.Events.Count(record => record.kind == "Payment");
            Assert.That(ReviewTactical(world, threats, reserve), Is.False);
            Assert.That(world.TradingPostAt(site.id), Is.Null);
            Assert.That(world.Players[0].resources, Is.EqualTo(before));
            Assert.That(world.Events.Count(record => record.kind == "Payment"), Is.EqualTo(paymentCount));
        }

        [Test]
        public void NoVisibleCounterDemandStillPermitsANearbyEconomicFirstPost()
        {
            const int player = 1;
            var world = Opening(player, addFirstPost: false);
            foreach (var socket in world.TradeSockets)
                world.Fog.Reveal(player, world.Get(socket.entity).position, 4);
            var home = world.OpeningTownPosition(player);
            var nearest = world.TradeSockets.OrderBy(socket => Vector2.Distance(home, world.Get(socket.entity).position)).First();
            Assert.That(nearest.entity, Is.EqualTo(Site(world, 2).id), "The east-side player can see the western socket too.");
            var own = world.Entities.Where(entity => entity.Alive && entity.owner == player).ToList();
            var before = world.Players[player].resources;
            var postCost = world.EntityCost(player, world.Rules.Entity("trade_post"));

            Assert.That(EconomyReview, Is.Not.Null);
            EconomyReview.Invoke(new SkirmishAI(world, player), new object[]
            {
                own, own.FindAll(entity => entity.Worker), new List<EntityState>(), false, null
            });

            Assert.That(world.TradingPostAt(nearest.entity), Is.Not.Null);
            Assert.That(world.Players[player].resources, Is.EqualTo(before + postCost * -1));
        }

        private static World Opening(int player = 0, bool addFirstPost = true)
        {
            var world = new World(Catalog.Load(), 314159, "coast", "france", 5, MapTopology.Sahel);
            var home = world.OpeningTownPosition(player);
            var side = player == 0 ? 1 : -1;
            world.Players[player].age = 3;
            world.Players[player].resources = new Cost(1500, 1500, 1500);
            world.Spawn("house", player, home + new Vector2(-7, 10) * side);
            world.Spawn("house", player, home + new Vector2(-7, 15) * side);
            for (int i = 0; i < 15; i++)
                world.Spawn(world.WorkerDefinition(player).id, player, home + new Vector2(4 + i % 5 * 1.2f, 7 + i / 5 * 1.2f) * side);
            for (int i = 0; i < 6; i++)
                world.Spawn("musketeer", player, home + new Vector2(11 + i % 3 * 1.3f, 13 + i / 3 * 1.3f) * side);
            if (addFirstPost)
                world.Spawn("trade_post", player, Site(world, player == 0 ? 0 : 2).position);
            world.Fog.Tick(world.Entities);
            world.Fog.Reveal(player, Site(world, 1).position, 4);
            return world;
        }

        private static EntityState Site(World world, int index) => world.Get(world.TradeSockets[index].entity);

        private static List<EntityState> PlaceThreats(World world, string unit, Vector2 position, bool reveal)
        {
            var threats = new List<EntityState>();
            for (int i = 0; i < 4; i++)
                threats.Add(world.Spawn(unit, 1, position + Vector2.right * (i * 1.8f - 2.7f)));
            if (reveal)
                world.Fog.Reveal(0, position, 6);
            return threats;
        }

        private static bool ReviewTactical(World world, List<EntityState> threats, Cost reserve = default)
        {
            Assert.That(TacticalReview, Is.Not.Null);
            var own = world.Entities.Where(entity => entity.Alive && entity.owner == 0).ToList();
            return (bool)TacticalReview.Invoke(new SkirmishAI(world, 0), new object[]
            {
                own, own.FindAll(entity => entity.Worker), threats, reserve
            });
        }
    }
}
