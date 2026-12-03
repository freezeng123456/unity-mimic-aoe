using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class AllyAid246InputTests:NativeInputFixture
    {
        [UnityTest] public IEnumerator CompactAidPanelSendsWoodAndRequestsCoinFromTheSelectedAiAlly()
        {
            game.ReturnToMenu();
            game.SkirmishMode="teams";
            yield return BeginSkirmishFromMenu();
            var world=game.World;
            var sender=world.Players[0];
            var ally=world.Players[2];
            sender.resources=new Cost(3000,3000,3000);
            ally.resources=new Cost(3000,3000,3000);
            yield return Click(ButtonCenter(FindButton("ALLY AID")));
            yield return Click(ButtonCenter(FindButton("Wood SEND 100 · 80 ARRIVES")));
            Assert.AreEqual(2900,sender.resources.wood);
            Assert.AreEqual(3080,ally.resources.wood);
            yield return Click(ButtonCenter(FindButton("Coin ASK 100 · 80 ARRIVES")));
            Assert.AreEqual(3080,sender.resources.coin);
            Assert.AreEqual(2900,ally.resources.coin);
            StringAssert.Contains("sent 80 coin",game.Notice);
        }
    }
}
