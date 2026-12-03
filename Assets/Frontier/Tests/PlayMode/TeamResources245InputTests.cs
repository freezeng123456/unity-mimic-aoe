using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class TeamResources245InputTests:NativeInputFixture
    {
        [UnityTest] public IEnumerator SkirmishToggleStartsWithSharedFundsAndHudReflectsAllySpending()
        {
            game.ReturnToMenu();
            game.SkirmishMode="teams";
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("TEAM RESOURCES: OFF")));
            Assert.That(game.SelectedTeamResources,Is.True);
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            var world=game.World;
            Assert.That(world.SharedTeamResources,Is.True);
            Assert.That(world.Players[0].resources,Is.EqualTo(world.Players[2].resources));

            var town=world.Entities.Single(e=>e.owner==2&&e.def.id=="town");
            var worker=world.WorkerDefinition(2);
            var order=game.Command(new GameCommand{player=2,kind=CommandKind.Train,actors=new[]{town.id},item=worker.id});
            Assert.That(order.accepted,Is.True,order.reason);
            yield return Ready();
            Assert.That(world.Players[0].resources,Is.EqualTo(world.Players[2].resources));
            StringAssert.Contains($"FOOD  {world.Players[2].resources.food:0}",game.Hud.ResourceSummary);
            Assert.That(world.Players[0].reservedPopulation,Is.Zero);
            Assert.That(world.Players[2].reservedPopulation,Is.GreaterThan(0));
        }
    }
}
