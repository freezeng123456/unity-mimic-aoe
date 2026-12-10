using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class SpanishTrastamaraInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator AnOpenAgeMenuUpdatesThePriceAndProgressWhenASecondShipmentArrives()
        {
            game.PlayerCivilization=World.Spanish;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.DeckPreset="economy";
            game.ResetDeckPreset();
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(1180,0,980);
            world.AwardXp(0,world.Rules.initialXp*5,0,"Native Spanish age fixture");
            yield return Ready();
            yield return Press(Key.H);
            yield return Click(ButtonCenter(FindButton("HOUSE OF TRASTÁMARA")));
            Assert.AreEqual(World.SpanishTrastamaraCard,player.shipments.Single().card);
            yield return Click(ButtonCenter(FindButton("SWORD AND BUCKLER COMPANY")));
            Assert.AreEqual(2,player.shipments.Count);
            yield return Press(Key.Escape);
            world.Tick(5.1f);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            StringAssert.Contains("100.7s",FindButton("BISHOP").name);
            Assert.IsTrue(HasPrice("1156 F / 0 W / 964 C",1));
            world.Tick(39);
            yield return Ready();
            StringAssert.Contains("91.3s",FindButton("BISHOP").name);
            Assert.IsTrue(HasPrice("1113 F / 0 W / 927 C",2));
            yield return Click(ButtonCenter(FindButton("BISHOP")));
            Assert.AreEqual(2,town.queue.Single().spanishAgeQuote);
            Assert.AreEqual(91.3f,town.queue.Single().duration,.002f);
            world.Tick(93);
            Assert.AreEqual(3,player.age);
        }

        private bool HasPrice(string cost,int count)=>session.GetComponentsInChildren<Text>().Any(label=>
            label.text.Contains(cost)&&label.text.Contains("Trastámara shipments: "+count));
    }
}
