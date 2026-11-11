using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class WorkContactTests
    {
        [TestCase("tree", 1.02f)]
        [TestCase("mine", 1.50f)]
        [TestCase("berry", 1.30f)]
        public void FrenchWorkerApproachesBeforeEarningResources(string resource, float maximumDistance)
        {
            var world = new World(Catalog.Load(), 42, "france", "ottoman", 5);
            var site = world.Spawn(resource, -1, new Vector2(32, 94));
            var worker = world.Spawn("coureur", 0, new Vector2(32, 90));
            OrderGather(world, worker, site);
            float initial = site.remaining;

            for (int i = 0; i < 25 && site.remaining == initial; i++)
            {
                world.Tick(.1f);
                Assert.That(world.Navigation.IsWalkable(worker.position, worker.def.radius), Is.True);
            }
            Assert.That(site.remaining, Is.LessThan(initial));
            Assert.That(worker.IsWorkingAt(world.Time), Is.True);
            Assert.That(Vector2.Distance(worker.position, site.position), Is.LessThanOrEqualTo(maximumDistance));
            Assert.That(worker.position, Is.EqualTo(worker.previousPosition));
            Assert.That(Vector2.Dot(worker.facing, (site.position - worker.position).normalized), Is.GreaterThan(.999f));
        }

        [Test]
        public void OccupiedContactAllowsGatheringAndColdRestoreKeepsApproach()
        {
            var world = new World(Catalog.Load(), 42, "france", "ottoman", 5);
            var site = world.Spawn("tree", -1, new Vector2(23, 94));
            var blocker = world.Spawn("coureur", 0, new Vector2(23, 93));
            var worker = world.Spawn("coureur", 0, new Vector2(23, 90));
            OrderGather(world, worker, site);
            world.Tick(.1f);
            var restored = World.Restore(world.Rules, SnapshotCodec.Clone(world.CaptureState()));
            float initial = site.remaining;
            for (int i = 0; i < 25; i++)
            {
                world.Tick(.1f);
                restored.Tick(.1f);
                Assert.That(Vector2.Distance(worker.position, blocker.position),
                    Is.GreaterThanOrEqualTo(worker.def.radius + blocker.def.radius - .0001f));
            }
            Assert.That(worker.IsWorkingAt(world.Time), Is.True);
            Assert.That(site.remaining, Is.LessThan(initial));
            Assert.That(restored.Get(worker.id).position, Is.EqualTo(worker.position));
            Assert.That(restored.Get(site.id).remaining, Is.EqualTo(site.remaining));
        }

        private static void OrderGather(World world, EntityState worker, EntityState site)
        {
            world.Fog.Tick(world.Entities);
            var result = world.Issue(new GameCommand
            {
                player = worker.owner,
                kind = CommandKind.Order,
                order = OrderKind.Gather,
                target = site.id,
                actors = new[] { worker.id }
            });
            Assert.That(result.accepted, Is.True, result.reason);
        }
    }
}
