using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class CommerceLeagueInputTests : NativeInputFixture
    {
        [UnityTest] public IEnumerator ChallengesAreVisibleFromTheOpeningWithoutAMarket()
        {
            yield return StartWithRule("10 MINUTES");
            Assert.AreEqual(1,game.World.Players[0].age);
            Assert.IsFalse(game.World.Entities.Any(e=>e.owner==0&&e.def.id=="market"));
            yield return Click(ButtonCenter(FindButton("ECONOMY CHALLENGES")));
            bool Shows(string text)=>session.GetComponentsInChildren<Text>().Any(label=>label.text.Contains(text));
            Assert.IsTrue(Shows("500 pts by 3:00"));
            Assert.IsTrue(Shows("125 pts by 10:00"));
            Assert.IsTrue(Shows("Up to 500 pts"));
            game.World.Players[0].gathered=new Cost(1200,0,0);
            Assert.IsTrue(game.Simulation.Step());
            yield return Ready();
            Assert.IsTrue(Shows("Place 1 · +500 pts"));
            yield return Click(ButtonCenter(FindButton("DONE")));
        }

        [UnityTest] public IEnumerator NewTimedRuleStartsWithTheSelectedClock()
        {
            yield return StartWithRule("10 MINUTES");
            Assert.IsTrue(game.World.CommerceLeagueActive);
            Assert.That(game.World.TreatyRemainingSeconds,Is.InRange(590f,600f));
            Assert.AreEqual("commerce_time_10",game.World.MapObjective.mode);
        }

        [UnityTest] public IEnumerator ScoreRuleShowsTheGoalDuringPlay()
        {
            yield return StartWithRule("10,000 POINTS");
            Assert.AreEqual("commerce_score_10000",game.World.MapObjective.mode);
            Assert.IsTrue(game.World.TreatyActive);
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(label=>label.text.Contains("10,000 pts to win")));
        }

        IEnumerator StartWithRule(string label)
        {
            game.ReturnToMenu();
            game.SelectedMap=MapTopology.Frontier;
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("MAP, SEED & OBJECTIVES")));
            yield return Click(ButtonCenter(FindButton(World.CommerceLeagueName)));
            yield return Click(ButtonCenter(FindButton("COMMERCE RULES")));
            yield return Click(ButtonCenter(FindButton(label)));
            yield return Click(ButtonCenter(FindButton("DONE")));
            yield return BeginSkirmishFromMenu();
            yield return Ready();
        }

        [UnityTest]
        public IEnumerator MenuStartsLeagueAndMarketButtonSpendsStockForPoints()
        {
            game.ReturnToMenu();
            game.SelectedMap=MapTopology.Frontier;
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("MAP, SEED & OBJECTIVES")));
            yield return Click(ButtonCenter(FindButton(World.CommerceLeagueName)));
            Assert.AreEqual(World.CommerceLeagueMode,game.SelectedObjective);
            yield return Click(ButtonCenter(FindButton("DONE")));
            yield return BeginSkirmishFromMenu();
            yield return Ready();
            var world=game.World;
            Assert.IsTrue(world.CommerceLeagueActive&&world.TreatyActive);
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(label=>label.text.Contains("COMMERCE LEAGUE")));
            var player=world.Players[0];
            player.resources=new Cost(800,600,500);
            var market=SpawnHere("market",0,new Vector2(26,40));
            game.Controls.Select(market);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("SUPPLY CONTRACTS")));
            var food=FindButton("FUND FOOD");
            Assert.IsFalse(food.interactable);
            player.age=2;
            yield return Ready();
            Assert.IsTrue(food.interactable);
            Assert.That(food.GetComponentInChildren<Text>().text,Does.Contain("+400 points"));
            yield return Click(ButtonCenter(food));
            Assert.AreEqual(400,player.resources.food);
            Assert.AreEqual(800,world.CommercePlayerScore(0));
            yield return Ready();
            Assert.That(food.GetComponentInChildren<Text>().text,Does.Contain("+315 points"));
        }
    }
}
