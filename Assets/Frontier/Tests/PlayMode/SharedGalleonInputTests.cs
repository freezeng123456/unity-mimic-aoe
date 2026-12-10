using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class SharedGalleonInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator RussiaOrdersACompleteFiveManCompanyAndThePaidBatchLands()
        {
            var world = Start(World.Russian);
            var dock = world.Spawn("dock", 0, new Vector2(55, 28));
            game.Controls.Select(dock);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Galleon")));
            Assert.AreEqual(World.Galleon, dock.queue.Single().item);
            var hull = world.Rules.Entity(World.Galleon);
            Until(() => world.Entities.Any(e => e.def.id == hull.id), hull.time + 3);
            var ship = world.Entities.Single(e => e.def.id == hull.id);
            var ordered = world.Issue(new GameCommand { player = 0, kind = CommandKind.Order, order = OrderKind.Move,
                actors = new[] { ship.id }, point = new Vector2(60, 18) });
            Assert.IsTrue(ordered.accepted, ordered.reason);
            Until(() => ship.orders.Count == 0, 45);
            game.Controls.Focus(ship.position);
            var point = ScreenPoint(ship.position, MapTopology.WaterHeight + 1.05f);
            AssertWorldPoint(point);
            yield return Click(point);
            Assert.AreEqual(ship.id, game.Controls.FirstSelected?.id);
            yield return Click(ButtonCenter(FindButton("RECRUIT TROOPS")));
            var batch = FindButton("Strelet ×5");
            Assert.IsTrue(batch.interactable, batch.name);
            yield return Click(ButtonCenter(batch));
            var job = ship.queue.Single();
            Assert.AreEqual(World.Strelet, job.item);
            Assert.AreEqual(5, job.count);
            Assert.AreEqual(world.Rules.Entity(World.Strelet).cost * 5, job.paid);
            yield return Click(ButtonCenter(FindButton("BACK TO FIELD")));
            Until(() => ship.queue.Count == 0, job.duration + 3);
            var company = world.Entities.Where(e => e.owner == 0 && e.def.id == World.Strelet).ToArray();
            Assert.AreEqual(5, company.Length);
            Assert.IsTrue(company.All(e => !world.IsWater(e.position)));
            TestContext.WriteLine($"GALLEON_UI_RUSSIA count=5 paid={job.paid} navy_to_land=true");
        }

        [UnityTest]
        public IEnumerator MexicanHomeCityShowsBothResourcesThenPaysOnceForTwoCapturedShips()
        {
            var world = Start(World.Mexico);
            var player = world.Players[0];
            var dock = world.Spawn("dock", 0, new Vector2(55, 28));
            game.Controls.Select(dock);
            yield return Ready();
            Assert.IsFalse(session.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b => b.name.StartsWith("Galleon")));
            var card = world.Rules.Card(World.CapturedGalleonsCommerce);
            if (!player.deck.Contains(card.id))
            {
                player.deck.RemoveAt(player.deck.FindLastIndex(id => !id.Contains("galleon")));
                player.deck.Add(card.id);
            }
            world.AwardXp(0, world.ShipmentXpThreshold(0), 0, "Mexican fleet input test");
            player.resources = new Cost(290, 700, 100);
            yield return Press(Key.H);
            var button = FindButton("2 CAPTURED GALLEONS");
            Assert.IsFalse(button.interactable);
            StringAssert.Contains("300F 300W", button.GetComponent<FrontierHover>().message);
            player.resources = new Cost(700, 700, 100);
            yield return Ready();
            Assert.IsTrue(button.interactable, button.name);
            yield return Click(ButtonCenter(button));
            Assert.AreEqual(card.id, player.shipments.Single().card);
            Assert.AreEqual(new Cost(400, 400, 100), player.resources);
            world.Tick(card.travel + .1f);
            Assert.IsEmpty(player.shipments);
            var fleet = world.Entities.Where(e => e.owner == 0 && e.def.id == World.Galleon).ToArray();
            Assert.AreEqual(2, fleet.Length);
            Assert.IsTrue(fleet.All(e => world.IsWater(e.position)));
            Assert.AreEqual(new Cost(400, 400, 100), player.resources);
            TestContext.WriteLine("GALLEON_UI_MEXICO cost_visible=300f300w denied_if_short paid_once delivered=2");
        }

        private World Start(string civilization)
        {
            game.PlayerCivilization = civilization;
            game.OpponentCivilization = "france";
            game.SelectedMap = MapTopology.River;
            game.MatchSeed = 314159;
            game.StartMatch();
            var world = game.World;
            world.Players[0].age = 2;
            world.Players[0].resources = new Cost(3800, 3800, 3800);
            world.Spawn("house", 0, world.OpeningTownPosition(0) + new Vector2(-7, 7));
            world.Spawn("house", 0, world.OpeningTownPosition(0) + new Vector2(-7, -7));
            return world;
        }

        private void Until(Func<bool> done, float timeout)
        {
            for (int step = 0; step < timeout * 10 && !done(); step++) game.World.Tick(.1f);
            Assert.IsTrue(done(), "Simulation timeout at " + game.World.Time);
        }
    }
}
