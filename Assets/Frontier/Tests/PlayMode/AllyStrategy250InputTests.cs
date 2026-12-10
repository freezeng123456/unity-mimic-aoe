using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class AllyStrategy250InputTests:NativeInputFixture
    {
        [UnityTest] public IEnumerator SetsAndResetsTheAlliedStrategyFromAnOrdinaryTeamMatch()
        {
            game.ReturnToMenu();
            game.SkirmishMode="teams";
            yield return BeginSkirmishFromMenu();
            game.World.Players[2].age=2;

            AllyStrategy Current()=>game.Simulation.CaptureState().controllers.Single(ai=>ai.player==2).armyPlan.allyStrategy;
            yield return Click(ButtonCenter(FindButton("ALLY AID")));
            yield return Click(ButtonCenter(FindButton("STRATEGY")));
            yield return Click(ButtonCenter(FindButton("RUSH")));
            Assert.AreEqual(AllyStrategy.Rush,Current());
            yield return Click(ButtonCenter(FindButton("BACK TO ALLY AID")));
            yield return Click(ButtonCenter(FindButton("STRATEGY · RUSH")));
            yield return Click(ButtonCenter(FindButton("TURTLE")));
            Assert.AreEqual(AllyStrategy.Turtle,Current());
            yield return Click(ButtonCenter(FindButton("BALANCED STRATEGY")));
            Assert.AreEqual(AllyStrategy.Balanced,Current());
        }
    }
}
