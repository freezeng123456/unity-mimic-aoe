using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class FortressTempo093UiTests : NativeInputFixture
    {
        [UnityTest] public IEnumerator FourthFortressChoiceShowsItsTradeoffAndQueuesTheNamedRoute()
        {
            var world=game.World;var player=world.Players[0];
            player.civilization="france";player.age=2;player.resources=new Cost(3000,3000,3000);
            var town=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
            var choices=world.AgeChoices(0,3);
            Assert.AreEqual(4,choices.Count);
            var prince=choices[3];Assert.AreEqual("france_exiled_prince_3",prince.id);

            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            foreach(var choice in choices.Take(3))
                StringAssert.Contains("110s",FindButton(choice.name.ToUpperInvariant()).GetComponentInChildren<Text>().text);
            var button=FindButton("EXILED PRINCE");
            var description=button.GetComponentInChildren<Text>().text;
            StringAssert.Contains("80s",description);
            StringAssert.Contains("No bonus reward",description);
            Assert.IsTrue(button.interactable);
            yield return Click(ButtonCenter(button));

            Assert.IsFalse(game.Hud.ModalVisible);
            var job=town.queue.Single();
            Assert.AreEqual("Age",job.kind);Assert.AreEqual(prince.id,job.choice);
            Assert.AreEqual(80,job.duration);Assert.AreEqual(world.Rules.Age(3).cost,job.paid);
            var queueButton=session.GetComponentsInChildren<Button>().Single(b=>b.transform.parent.name=="Production queue");
            var queueLabels=queueButton.GetComponentsInChildren<Text>();
            Assert.IsTrue(queueLabels.Any(label=>label.text==prince.name));
            Assert.IsTrue(queueLabels.Any(label=>label.text=="80s"));
        }
    }
}
