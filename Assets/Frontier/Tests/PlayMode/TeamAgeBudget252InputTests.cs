using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class TeamAgeBudget252InputTests:NativeInputFixture
    {
        [UnityTest] public IEnumerator ReserveAndReleaseTheNextAgeFromTheTeamBudgetMenu()
        {
            game.ReturnToMenu();
            game.SkirmishMode="teams";
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("TEAM RESOURCES: OFF")));
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            yield return Click(ButtonCenter(FindButton("ALLY AID")));
            yield return Click(ButtonCenter(FindButton("TEAM BUDGET")));
            yield return Click(ButtonCenter(FindButton("RESERVE FOR NEXT AGE")));
            var plan=game.Simulation.CaptureState().teamAgeBudgets.Single();
            Assert.AreEqual(0,plan.player);
            Assert.AreEqual(2,plan.age);
            yield return Click(ButtonCenter(FindButton("RELEASE AGE FUNDS")));
            Assert.IsEmpty(game.Simulation.CaptureState().teamAgeBudgets);
        }
    }
}
