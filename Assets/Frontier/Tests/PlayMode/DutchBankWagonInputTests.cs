using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class DutchBankWagonInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator HomeCityCardAndBankWagonUseTheOrdinaryBuildControls()
        {
            game.PlayerCivilization = "river";
            game.OpponentCivilization = "france";
            game.SelectedMap = MapTopology.Frontier;
            game.MatchSeed = 314159;
            game.DeckPreset = "economy";
            game.ResetDeckPreset();
            game.StartMatch();
            var world = game.World;
            world.Players[0].age = 2;
            world.Players[0].resources = new Cost(0,0,0);
            world.AwardXp(0,world.Rules.initialXp,0,"Native input test");
            yield return Ready();
            yield return Press(Key.H);
            var card = FindButton("BANK WAGON");
            Assert.IsTrue(card.interactable);
            yield return Click(ButtonCenter(card));
            Assert.AreEqual(World.BankWagonCard,world.Players[0].shipments.Single().card);
            yield return Press(Key.Escape);
            world.Tick(36);
            var wagon = world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.BankWagon);
            var town = world.OpeningTownPosition(0);
            var site = Enumerable.Range(0,16).Select(i=>i*Mathf.PI/8).Select(angle=>
                world.BuildPoint(0,"bank",town+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*12))
                .First(point=>world.BankWagonDeploymentReason(0,point,wagon.id)=="");
            game.Controls.Select(wagon);
            game.Controls.RestoreCamera(site,26);
            yield return Ready();
            yield return Press(Key.B);
            var deploy = FindButton("DEPLOY BANK");
            Assert.IsTrue(deploy.interactable);
            yield return Click(ButtonCenter(deploy));
            Assert.AreEqual("bank",game.Controls.BuildingToPlace);
            var pixel = ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(pixel);
            yield return Click(pixel);
            Assert.AreEqual(OrderKind.DeployBank,wagon.orders.Peek().kind,game.Notice);
            for (int i=0; i<450 && wagon.Alive; i++) world.Tick(.1f);
            Assert.IsFalse(wagon.Alive);
            var bank = world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="bank");
            Assert.IsTrue(bank.wagonFoundation);
            Assert.AreEqual(new Cost(0,0,0),world.Players[0].resources);
            world.Tick(73);
            Assert.IsTrue(bank.Complete);
            world.Tick(4);
            Assert.Greater(world.Players[0].resources.coin,0);
        }
    }
}
