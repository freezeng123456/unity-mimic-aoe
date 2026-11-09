using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class ProductionCharter092UiTests : NativeInputFixture
    {
        [UnityTest] public IEnumerator BritishAgeChoiceShowsAndActivatesWatchtowerTraining()
        {
            var world=game.World;var player=world.Players[0];
            var town=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
            var longbow=world.Rules.Entity("longbow");
            var charter=world.Rules.productionCharters.Single(c=>c.unit=="longbow"&&c.producer=="tower");
            var choice=world.AgeChoices(0,2).Single(c=>c.tech==charter.technology);
            // Preplaced building and funds isolate the age reward. Both paid
            // commands still go through real InputSystem clicks and queues.
            var tower=SpawnHere("tower",0);
            player.resources=new Cost(2000,2000,2000);
            Button TrainingButton()=>session.GetComponentsInChildren<Button>().SingleOrDefault(b=>
                b.transform.parent.name=="Context actions"&&b.name.StartsWith(longbow.name,StringComparison.Ordinal));

            game.Controls.Select(tower);yield return Ready();
            Assert.IsNull(TrainingButton());
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            var ageChoice=FindButton(choice.name.ToUpperInvariant());
            StringAssert.Contains("Train "+longbow.name+" at "+tower.def.name+" from Age 2",ageChoice.GetComponentInChildren<Text>().text);
            yield return Click(ButtonCenter(ageChoice));
            Assert.AreEqual(choice.id,town.queue.Single().choice);
            Assert.IsFalse(player.technologies.Contains(charter.technology));

            game.Controls.Select(tower);yield return Ready();
            Assert.IsNull(TrainingButton(),"A pending age cannot unlock training.");
            world.Tick(world.Rules.Age(2).time+1);
            yield return Ready();
            Assert.AreEqual(2,player.age);
            Assert.IsTrue(player.technologies.Contains(charter.technology));
            var button=TrainingButton();Assert.IsNotNull(button);Assert.IsTrue(button.interactable);
            Cost before=player.resources,cost=world.UnitCost(0,longbow);
            yield return Click(ButtonCenter(button));
            var training=tower.queue.Single();
            Assert.AreEqual("Train",training.kind);Assert.AreEqual(longbow.id,training.item);
            Assert.AreEqual(cost.food,before.food-player.resources.food,.001f);
            Assert.AreEqual(cost.wood,before.wood-player.resources.wood,.001f);
            Assert.AreEqual(cost.coin,before.coin-player.resources.coin,.001f);
        }
    }
}
