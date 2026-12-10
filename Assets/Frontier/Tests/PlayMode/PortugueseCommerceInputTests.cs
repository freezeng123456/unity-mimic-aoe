using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class PortugueseCommerceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator HomeCityCommerceCardsShowTownIncomeAndFreeEarlyRailroad()
        {
            game.PlayerCivilization=World.Portuguese;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.DeckPreset="economy";
            game.ResetDeckPreset();
            game.StartMatch();
            var world=game.World;
            var p=world.Players[0];
            p.age=2;
            p.resources=new Cost();
            world.AwardXp(0,world.Rules.initialXp*4,0,"Native commerce fixture");
            yield return Ready();
            yield return Press(Key.H);
            yield return Click(ButtonCenter(FindButton("FEITORIAS")));
            Assert.AreEqual(World.PortugueseFeitoriasCard,p.shipments.Single().card);
            yield return Click(ButtonCenter(FindButton("TEAM ROAD CHARTER")));
            Assert.IsTrue(p.shipments.Any(job=>job.card==World.PortugueseRoadCharterCard));
            yield return Press(Key.Escape);

            world.Tick(36);
            world.Tick(36);
            Assert.IsTrue(world.HasPortugueseRoadCharter(0));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(text=>text.text.Contains("Feitorias · income per second")));
            var post=world.Spawn("trade_post",0,world.Get(world.TradeSockets[0].entity).position);
            game.Controls.Select(post);
            yield return Ready();
            var stagecoach=FindButton("STAGECOACH");
            StringAssert.Contains("FREE",stagecoach.name);
            Assert.IsTrue(stagecoach.interactable);
            yield return Click(ButtonCenter(stagecoach));
            Assert.AreEqual(new Cost(),post.queue.Single().paid);
            world.Tick(36);
            yield return Ready();
            Assert.AreEqual(1,world.TradeRouteTier);
            var railroad=FindButton("RAILROAD");
            StringAssert.Contains("FREE",railroad.name);
            Assert.IsTrue(railroad.interactable);
            yield return Click(ButtonCenter(railroad));
            Assert.AreEqual(new Cost(),post.queue.Single().paid);
            world.Tick(56);
            Assert.AreEqual(2,world.TradeRouteTier);
            Assert.AreEqual(2,p.age);
            Assert.AreEqual(new Cost(),p.spent);
        }
    }
}
