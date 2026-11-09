using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Frontier.Tests
{
    public sealed class SavedDeckLibraryTests
    {
        private string directory;
        private RuleCatalog rules;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "frontier-decks-" + Guid.NewGuid().ToString("N"));
            rules = Catalog.Load();
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void OrderedDecksSurviveReloadAndNamesAreScopedToCivilization()
        {
            var library = SavedDeckLibrary.Load(rules, directory);
            var first = new[] { "river_coin", "bankers" };
            var second = new[] { "bankers", "river_coin" };
            Assert.IsTrue(library.TrySave("river", "  渡口经济  ", first, false, out string error), error);
            Assert.IsTrue(library.TrySave("river", "Expansion", second, false, out error), error);
            Assert.IsTrue(library.TrySave("coast", "Expansion", new[] { "settlers" }, false, out error), error);
            first[0] = "settlers";

            library = SavedDeckLibrary.Load(rules, directory);
            Assert.AreEqual("", library.LoadError);
            var river = library.ForCivilization("river");
            CollectionAssert.AreEqual(new[] { "渡口经济", "Expansion" }, river.Select(d => d.Name));
            CollectionAssert.AreEqual(new[] { "river_coin", "bankers" }, river[0].Cards);
            CollectionAssert.AreEqual(second, river[1].Cards);
            CollectionAssert.AreEqual(new[] { "settlers" }, library.ForCivilization("coast").Single().Cards);

            Assert.IsFalse(library.TrySave("river", "EXPANSION", new[] { "bankers" }, false, out _));
            Assert.IsFalse(library.TrySave("river", "Expansion", new[] { "coast_bow_patrol" }, true, out _));
            Assert.IsTrue(library.TrySave("river", "Expansion", new[] { "bankers" }, true, out error), error);
            Assert.IsTrue(library.TryDelete("river", "渡口经济", out error), error);

            library = SavedDeckLibrary.Load(rules, directory);
            CollectionAssert.AreEqual(new[] { "bankers" }, library.ForCivilization("river").Single().Cards);
            Assert.AreEqual("Expansion", library.ForCivilization("coast").Single().Name);
        }

        [Test]
        public void DamagedFileIsPreservedAndCannotSilentlyTurnIntoAnEmptyLibrary()
        {
            Directory.CreateDirectory(directory);
            var file = Path.Combine(directory, "shipment-decks.json");
            File.WriteAllText(file, "{\"schema\":2,\"decks\":[]}");
            var library = SavedDeckLibrary.Load(rules, directory);
            Assert.IsNotEmpty(library.LoadError);
            Assert.IsFalse(library.TrySave("coast", "Opening", new[] { "settlers" }, false, out string error));
            Assert.AreEqual(library.LoadError, error);
            Assert.AreEqual("{\"schema\":2,\"decks\":[]}", File.ReadAllText(file));
        }

        [Test]
        public void TwoClientsCannotOverwriteEachOthersDecksFromStaleMemory()
        {
            var first = SavedDeckLibrary.Load(rules, directory);
            var second = SavedDeckLibrary.Load(rules, directory);
            Assert.IsTrue(first.TrySave("coast", "Opening", new[] { "settlers" }, false, out string error), error);
            Assert.IsFalse(second.TrySave("river", "Trade", new[] { "bankers" }, false, out error));
            StringAssert.Contains("changed on disk", error);
            Assert.IsEmpty(second.ForCivilization("river"));
            Assert.AreEqual("Opening", SavedDeckLibrary.Load(rules, directory).ForCivilization("coast").Single().Name);
        }
    }
}
