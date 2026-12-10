using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class SpanishPapalGuardInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator TownCenterChoiceAndBarracksShowRealGuardPricesAndRanks()
        {
            game.PlayerCivilization=World.Spanish;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=3;
            player.resources=new Cost(2000,300,1500);
            world.ApplyTechnology(0,"veteran_pike");
            world.ApplyTechnology(0,World.SpanishVeteranCrossbowmen);
            var home=world.OpeningTownPosition(0);
            var barracks=world.Spawn("barracks",0,home+new Vector2(-7,-6));
            var crossbow=world.Spawn(World.SpanishCrossbowman,0,home+new Vector2(-7,6));
            var pike=world.Spawn("pike",0,home+new Vector2(-9,4));

            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            var route=FindButton("THE PAPAL GUARD");
            StringAssert.Contains("90s",route.name);
            var alternatives=session.GetComponentsInChildren<Button>();
            Assert.IsTrue(alternatives.Any(b=>b.name.StartsWith("TRADE CONSUL")));
            Assert.IsTrue(alternatives.Any(b=>b.name.StartsWith("MASTER OF HORSE")));
            yield return Click(ButtonCenter(route));
            Assert.AreEqual(World.SpanishPapalGuardAge,town.queue.Single().choice);
            world.Tick(90.1f);
            Assert.IsTrue(world.HasSpanishPapalGuard(0));

            yield return OpenResearch(barracks);
            Button command=null;
            yield return FindResearch("Guard Crossbowmen",button=>command=button);
            StringAssert.Contains("Free · 35s",command.GetComponent<FrontierHover>().message);
            Assert.IsTrue(command.interactable);
            yield return Click(ButtonCenter(command));
            Assert.AreEqual(new Cost(),barracks.queue.Single().paid);
            world.Tick(35.1f);
            Assert.AreEqual(150,world.MaxHp(crossbow),.001f);

            game.Hud.CloseResearchPalette();
            yield return OpenResearch(barracks);
            yield return FindResearch("Tercio",button=>command=button);
            var quote=command.GetComponent<FrontierHover>().message;
            StringAssert.Contains("300W 300C · 15s",quote);
            StringAssert.Contains("40% base health and attack",quote);
            Assert.IsTrue(command.interactable);
            yield return Click(ButtonCenter(command));
            Assert.AreEqual(new Cost(0,300,300),barracks.queue.Single().paid);
            Assert.AreEqual(new Cost(),player.resources);
            world.Tick(15.1f);
            Assert.AreEqual(288,world.MaxHp(pike),.001f);
            game.Hud.CloseResearchPalette();
            game.Controls.Select(crossbow);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Guard Crossbowmen")));
            game.Controls.Select(pike);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Tercio")));
            TestContext.WriteLine("PAPAL_NATIVE choice=90s guard=free tercio=300w300c ranks=2");
        }

        private IEnumerator OpenResearch(EntityState barracks)
        {
            game.Controls.Select(barracks);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
        }

        private IEnumerator FindResearch(string name,System.Action<Button> found)
        {
            for(int page=0;page<8;page++)
            {
                var buttons=session.GetComponentsInChildren<Button>();
                var target=buttons.SingleOrDefault(button=>button.name==name+"\nRESEARCH");
                if(target!=null)
                {
                    found(target);
                    yield break;
                }
                var next=buttons.SingleOrDefault(button=>button.name=="NEXT"&&button.interactable);
                Assert.IsNotNull(next,name+" missing from the Barracks research palette");
                yield return Click(ButtonCenter(next));
            }
            Assert.Fail(name+" missing from the research pages");
        }
    }
}
