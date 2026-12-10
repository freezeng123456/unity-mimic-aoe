using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class RecurringAllyAid248InputTests:NativeInputFixture
    {
        [UnityTest] public IEnumerator RequestsChangesAndCancelsRecurringAidFromTheBattleHud()
        {
            game.ReturnToMenu();
            game.SkirmishMode="teams";
            yield return BeginSkirmishFromMenu();
            game.World.Players[2].age=2;
            yield return Click(ButtonCenter(FindButton("ALLY AID")));
            yield return Click(ButtonCenter(FindButton("REPEAT AID")));
            yield return Click(ButtonCenter(FindButton("REPEAT FOOD")));
            var original=game.Simulation.CaptureState().recurringAllyAid.Single();
            Assert.AreEqual(0,original.recipient);
            Assert.AreEqual(2,original.donor);
            Assert.AreEqual(ResourceKind.Food,original.resource);
            yield return Click(ButtonCenter(FindButton("REPEAT COIN")));
            var changed=game.Simulation.CaptureState().recurringAllyAid.Single();
            Assert.AreEqual(ResourceKind.Coin,changed.resource);
            Assert.AreEqual(original.nextReviewStep,changed.nextReviewStep);
            yield return Click(ButtonCenter(FindButton("CANCEL RECURRING AID")));
            Assert.IsEmpty(game.Simulation.CaptureState().recurringAllyAid);
            yield return Click(ButtonCenter(FindButton("BACK TO ALLY AID")));
            Assert.NotNull(FindButton("ASK TO ATTACK"));
        }
    }
}
