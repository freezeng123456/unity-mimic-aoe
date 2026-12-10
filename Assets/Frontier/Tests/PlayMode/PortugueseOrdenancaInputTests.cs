using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class PortugueseOrdenancaInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator HomeCityAndChurchModernizeTheVisibleSameSoldierAndBarracks()
        {
            game.PlayerCivilization=World.Portuguese;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.DeckPreset="military";
            game.ResetDeckPreset();
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            var home=world.OpeningTownPosition(0);
            player.age=4;
            player.resources=new Cost(2500,500,500);
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Portuguese reform input fixture");
            var church=world.Spawn("church",0,home+new Vector2(8,-6));
            var barracks=world.Spawn("barracks",0,home+new Vector2(-8,-6));
            var archer=world.Spawn(World.PortugueseCrossbowman,0,home+new Vector2(-5,7));
            game.Controls.Focus(archer.position);
            yield return Ready();

            yield return Press(Key.H);
            Assert.IsNotNull(FindButton("8 CROSSBOWMEN"));
            var treaty=FindButton("TREATY OF TORDESILLAS");
            yield return Click(ButtonCenter(treaty));
            Assert.AreEqual(World.PortugueseTordesillasCard,player.shipments.Single().card);
            yield return Press(Key.Escape);
            Assert.IsFalse(game.Hud.ModalVisible);
            yield return new WaitForSecondsRealtime(.25f);

            game.Controls.Select(church);
            yield return Ready();
            Assert.AreEqual(church.id,game.Controls.FirstSelected.id);
            var technologies=FindButton("TECHNOLOGIES");
            Assert.IsTrue(technologies.interactable);
            yield return Click(ButtonCenter(technologies));
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen,$"Selected {game.Controls.FirstSelected?.def.id}, modal {game.Hud.ModalVisible}");
            Button research=null;
            for(int page=0;page<6&&research==null;page++)
            {
                var buttons=session.GetComponentsInChildren<Button>();
                research=buttons.SingleOrDefault(button=>button.name=="Ordenança\nRESEARCH");
                if(research!=null)break;
                var next=buttons.SingleOrDefault(button=>button.name=="NEXT"&&button.interactable);
                Assert.IsNotNull(next,"Ordenança was not found in the Church research pages");
                yield return Click(ButtonCenter(next));
            }
            Assert.IsNotNull(research);
            Assert.IsFalse(research.interactable);
            world.Tick(35.1f);
            game.Hud.InvalidateActions();
            yield return Ready();
            research=FindButton("Ordenança\nRESEARCH");
            Assert.IsTrue(research.interactable);
            StringAssert.Contains("2000F · 15s",research.GetComponent<FrontierHover>().message);
            var before=GameObject.Find("Entity "+archer.id).GetComponentInChildren<UnitRig>();
            Assert.IsNotNull(before.GetComponentInChildren<SkinnedTroopPose>());
            Assert.AreEqual("Portuguese tiller crossbow",before.Weapon.name);
            yield return Click(ButtonCenter(research));
            Assert.AreEqual(new Cost(2000,0,0),church.queue.Single().paid);
            game.Hud.CloseResearchPalette();
            yield return Press(Key.H);
            Assert.IsNotNull(FindButton("8 CROSSBOWMEN"));
            world.Tick(15.1f);
            yield return Ready();
            Assert.IsNotNull(FindButton("8 ORDINANCE RIFLEMEN"));
            Assert.AreEqual(World.PortugueseOrdinanceRifleman,archer.def.id);
            var after=GameObject.Find("Entity "+archer.id).GetComponentInChildren<UnitRig>();
            Assert.AreNotSame(before,after);
            Assert.IsNotNull(after.GetComponentInChildren<SkinnedTroopPose>());
            Assert.AreEqual("Ordenança flintlock",after.Weapon.name);
            yield return Press(Key.Escape);
            Assert.IsFalse(game.Hud.ModalVisible);
            yield return new WaitForSecondsRealtime(.25f);

            game.Controls.Select(barracks);
            yield return Ready();
            var button=FindButton("Ordinance Rifleman");
            StringAssert.Contains("18.9s",button.GetComponent<FrontierHover>().message);
            Assert.IsFalse(session.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Crossbowman")));
            yield return Click(ButtonCenter(button));
            Assert.AreEqual(World.PortugueseOrdinanceRifleman,barracks.queue.Single().item);
            Assert.AreEqual(new Cost(40,40,0),barracks.queue.Single().paid);
            world.Tick(19);
            Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.PortugueseOrdinanceRifleman));
            TestContext.WriteLine("ORDENANCA_NATIVE shipment=retitled church=paid figure=converted rifle=trained");
        }
    }
}
