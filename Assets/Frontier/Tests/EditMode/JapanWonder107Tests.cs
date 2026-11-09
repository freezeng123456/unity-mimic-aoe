using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class JapanWonder107Tests
    {
        private static readonly Vector2 Site = new Vector2(42, 25);

        [Test]
        public void PaidWonderHoldsTheAgeUntilWorkersFinishAndResumesFromSave()
        {
            var world = Arena(World.Japanese);
            var simulation = new MatchSimulation(world);
            var town = Town(world);
            var worker = Worker(world);
            var player = world.Players[0];
            var route = world.AgeChoices(0, 2).Single(choice => choice.wonder == "torii_gates");
            var ageCost = world.Rules.Age(2).cost;
            player.resources = ageCost;
            Assert.IsFalse(world.Issue(Advance(town, "economic", Site)).accepted);
            Assert.IsFalse(world.Issue(Advance(town, route.id, town.position)).accepted);
            Assert.IsFalse(world.Issue(new GameCommand { kind = CommandKind.Build, actors = new[] { worker.id },
                item = route.wonder, point = Site }).accepted);
            Assert.AreEqual(ageCost, player.resources);

            Accept(world.Issue(Advance(town, route.id, Site)));
            var wonder = world.PendingAgeWonder(0);
            Assert.IsNotNull(wonder);
            Assert.AreEqual(route.wonder, wonder.def.id);
            Assert.AreEqual(route.id, wonder.ageWonderChoice);
            Assert.AreEqual(ageCost, wonder.paidConstruction);
            Assert.AreEqual(ageCost, player.spent);
            Assert.AreEqual(new Cost(), player.resources);
            Assert.IsEmpty(town.queue);
            Assert.AreEqual(wonder.id, worker.orders.Peek().target);
            Assert.IsFalse(world.Issue(Advance(town, route.id, Site + new Vector2(0, 9))).accepted);
            for (int i = 0; i < 100 && wonder.construction <= .05f; i++) simulation.Step();
            Assert.Greater(wonder.construction, .05f);
            Accept(world.Issue(new GameCommand { kind = CommandKind.Order, actors = new[] { worker.id }, order = OrderKind.Stop }));
            float progress = wonder.construction;
            for (int i = 0; i < 20; i++) simulation.Step();
            Assert.AreEqual(progress, wonder.construction);
            Assert.AreEqual(1, player.age);
            Assert.IsFalse(world.Events.Any(e => e.kind == "AgeRouteChosen" && e.player == 0));
            Accept(world.Issue(new GameCommand { kind = CommandKind.Order, actors = new[] { worker.id },
                order = OrderKind.Build, target = wonder.id }));

            var snapshot = world.CaptureState();
            var invalid = SnapshotCodec.Clone(snapshot);
            invalid.entities.Single(e => e.state.id == wonder.id).state.paidConstruction = new Cost();
            Assert.Throws<ArgumentException>(() => World.Restore(world.Rules, invalid));
            var save = ReadBackSave(simulation, snapshot);
            var restored = World.Restore(world.Rules, save.world);
            var resumed = MatchSimulation.Restore(restored, save.simulation);
            Assert.AreEqual(simulation.StepCount, resumed.StepCount);
            Assert.AreEqual(progress, restored.PendingAgeWonder(0).construction);
            Assert.AreEqual(route.id, restored.PendingAgeWonder(0).ageWonderChoice);
            for (int i = 0; i < 1500 && player.age < 2; i++)
            {
                simulation.Step();
                resumed.Step();
            }
            Assert.AreEqual(2, player.age);
            Assert.AreEqual(2, restored.Players[0].age);
            Assert.IsTrue(wonder.Complete);
            Assert.IsNull(world.PendingAgeWonder(0));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "AgeAdvanced" && e.entity == wonder.id));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "AgeRouteChosen" && e.entity == wonder.id && e.message == route.id));
            Assert.AreEqual(route.count, world.Entities.Count(e => e.Alive && e.owner == 0 && e.def.id == route.unit));
            if (!string.IsNullOrEmpty(route.tech)) Assert.IsTrue(player.technologies.Contains(route.tech));
            Assert.AreEqual(JsonUtility.ToJson(world.CaptureState()), JsonUtility.ToJson(restored.CaptureState()));
        }

        [Test]
        public void CancelAndEnemyDestructionReleaseTheAgeCommitmentAndOnlyCancelRefunds()
        {
            var world = Arena(World.Japanese);
            var town = Town(world);
            var worker = Worker(world);
            var player = world.Players[0];
            var ageCost = world.Rules.Age(2).cost;
            player.resources = ageCost * 3;
            var choices = world.AgeChoices(0, 2);

            Accept(world.Issue(Advance(town, choices[0].id, Site, worker)));
            var cancelled = world.PendingAgeWonder(0);
            Accept(world.Issue(new GameCommand { kind = CommandKind.CancelBuilding, actors = new[] { cancelled.id } }));
            Assert.IsFalse(cancelled.Alive);
            Assert.IsNull(world.PendingAgeWonder(0));
            Assert.AreEqual(ageCost * world.Rules.constructionRefund, player.refunded);

            Accept(world.Issue(Advance(town, choices[1].id, Site, worker)));
            var destroyed = world.PendingAgeWonder(0);
            world.Remove(destroyed, 1);
            Assert.IsFalse(destroyed.Alive);
            Assert.IsNull(world.PendingAgeWonder(0));
            Assert.AreEqual(ageCost * world.Rules.constructionRefund, player.refunded);
            Assert.AreEqual(1, player.age);
            Assert.IsFalse(world.Events.Any(e => e.kind == "AgeRouteChosen" && e.player == 0));

            Accept(world.Issue(Advance(town, choices[0].id, Site, worker)));
            Until(world, () => player.age == 2);
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "AgeAdvanced" && e.player == 0));
            Assert.DoesNotThrow(() => World.Restore(world.Rules, world.CaptureState()));
        }

        [Test]
        public void OrdinaryAgeRouteStillPaysAndCompletesInTheTownCenterQueue()
        {
            var world = Arena("coast");
            var town = Town(world);
            var player = world.Players[0];
            var route = world.AgeChoices(0, 2).First();
            var ageCost = world.Rules.Age(2).cost;
            player.resources = ageCost;
            Assert.IsFalse(world.UsesWonderAges(0));
            Assert.IsTrue(string.IsNullOrEmpty(route.wonder));

            Accept(world.Issue(Advance(town, route.id, Vector2.zero)));
            var job = town.queue.Single();
            Assert.AreEqual("Age", job.kind);
            Assert.AreEqual(route.id, job.choice);
            Assert.AreEqual(ageCost, job.paid);
            Assert.IsNull(world.PendingAgeWonder(0));
            Until(world, () => player.age == 2);
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "AgeAdvanced" && e.entity == town.id));
            Assert.AreEqual(1, world.Events.Count(e => e.kind == "AgeRouteChosen" && e.entity == town.id && e.message == route.id));
        }

        [Test]
        public void AiChoosesLegalWonderRoutesThroughTheImperialAge()
        {
            var world = Arena(World.Japanese);
            var town = Town(world);
            var worker = Worker(world);
            var player = world.Players[0];
            var plan = new AiAgePlan(world, 0);
            player.resources = new Cost(15000, 15000, 15000);
            var sites = new[] { Site, Site + new Vector2(0, 9), Site + new Vector2(-9, 9), Site + new Vector2(-9, 0) };

            for (int age = 2; age <= world.MaxAge; age++)
            {
                string route = plan.ChooseBranch(underAttack: false);
                Assert.IsTrue(world.AgeChoices(0, age).Any(choice => choice.id == route && World.IsAgeWonder(choice.wonder)), "Age " + age);
                Accept(world.Issue(Advance(town, route, sites[age - 2], worker)));
                Until(world, () => player.age == age);
                world.Tick();
            }

            Assert.AreEqual(4, world.Events.Count(e => e.kind == "AgeAdvanced" && e.player == 0));
            Assert.DoesNotThrow(() => World.Restore(world.Rules, world.CaptureState()));
        }

        private static World Arena(string civilization)
        {
            var world = new World(Catalog.Load(), 314159, civilization, "france", 5, MapTopology.Frontier);
            foreach (var entity in world.Entities.Where(e => e.def.id != "town")) world.Remove(entity);
            return world;
        }

        private static EntityState Town(World world) => world.Entities.Single(e => e.def.id == "town" && e.owner == 0);

        private static EntityState Worker(World world)
        {
            var worker = world.Spawn(world.WorkerDefinition(0).id, 0, Site - new Vector2(5, 0));
            world.Fog.Tick(world.Entities);
            return worker;
        }

        private static GameCommand Advance(EntityState town, string route, Vector2 point, EntityState worker = null) =>
            new GameCommand { kind = CommandKind.AdvanceAge, choice = route, point = point,
                actors = worker == null ? new[] { town.id } : new[] { town.id, worker.id } };

        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

        private static SavedMatch ReadBackSave(MatchSimulation simulation, WorldSnapshot snapshot)
        {
            const string version = "1.0.7";
            string directory = Path.Combine(Path.GetTempPath(), "frontier-wonder-" + Guid.NewGuid().ToString("N"));
            try
            {
                string path = MatchSaveStore.SlotPath(directory, 1);
                MatchSaveStore.Write(path, new SavedMatch { matchId = "japanese-wonder", appVersion = version,
                    world = snapshot, simulation = simulation.CaptureState() });
                Assert.AreEqual("gzip-base64", JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path)).encoding);
                return MatchSaveStore.Read(path, version);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private static void Until(World world, Func<bool> predicate)
        {
            for (int i = 0; i < 1500 && !predicate(); i++) world.Tick();
            Assert.IsTrue(predicate(), "The expected result did not occur before the simulation deadline");
        }
    }
}
