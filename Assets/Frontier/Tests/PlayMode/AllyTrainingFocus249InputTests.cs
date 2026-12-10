using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class AllyTrainingFocus249InputTests:NativeInputFixture
    {
        [UnityTest] public IEnumerator ArmyFocusCanBeChangedAndClearedFromTheSharedResourcesHud()
        {
            game.ReturnToMenu();
            game.SkirmishMode="teams";
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("TEAM RESOURCES: OFF")));
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            Assert.IsTrue(game.World.SharedTeamResources);
            game.World.Players[2].age=2;

            AllyTrainingFocus Current()=>game.Simulation.CaptureState().controllers.Single(ai=>ai.player==2).trainingFocus;
            yield return Click(ButtonCenter(FindButton("ALLY AID")));
            yield return Click(ButtonCenter(FindButton("ARMY FOCUS")));
            yield return Click(ButtonCenter(FindButton("CAVALRY")));
            Assert.AreEqual(AllyTrainingFocus.Cavalry,Current());
            yield return Click(ButtonCenter(FindButton("BACK TO ALLY AID")));
            yield return Click(ButtonCenter(FindButton("FOCUS · CAVALRY")));
            yield return Click(ButtonCenter(FindButton("ARTILLERY")));
            Assert.AreEqual(AllyTrainingFocus.Artillery,Current());
            yield return Click(ButtonCenter(FindButton("BALANCED TRAINING")));
            Assert.AreEqual(AllyTrainingFocus.Balanced,Current());
        }
    }
}
