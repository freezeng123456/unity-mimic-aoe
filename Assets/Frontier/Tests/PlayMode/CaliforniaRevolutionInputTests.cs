using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class CaliforniaRevolutionInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator DeclaresCaliforniaAndOrdersRanchWorkWithNativeInput()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,4000,0,"California input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var estate=world.Spawn(World.MexicanHacienda,0,town.position+new Vector2(9,2));
            var rider=world.Entities.First(e=>e.owner==0&&e.Worker);
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(-10,-12+i*7));
            game.Controls.Focus(town.position);
            game.Controls.Select(town);
            yield return Ready();

            yield return Click(ButtonCenter(FindButton("INDUSTRIAL REVOLT")));
            Assert.IsTrue(FindButton("TEXAS REVOLT").interactable);
            yield return Click(ButtonCenter(FindButton("CALIFORNIA REVOLT")));
            yield return Click(ButtonCenter(FindButton("DECLARE CALIFORNIA")));
            Assert.AreEqual(World.CaliforniaRevolt,town.queue.Single().item);
            world.Tick(15.1f);
            Assert.AreEqual(World.Californio,rider.def.id);
            yield return Ready();

            game.Controls.Select(estate);
            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Settler")));
            Assert.AreEqual("villager",estate.queue.Single().item);

            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(label=>label.text.StartsWith("CALIFORNIA")));
            var ranchos=FindButton("RANCHOS");
            Assert.IsTrue(ranchos.interactable,world.ShipmentReason(0,World.CaliforniaRanchos));
            yield return Click(ButtonCenter(ranchos));
            Assert.IsTrue(player.shipments.Any(shipment=>shipment.card==World.CaliforniaRanchos),"Ranchos was not dispatched");
            world.Tick(world.Rules.Card(World.CaliforniaRanchos).travel+.1f);
            Assert.IsTrue(world.CanGather(rider,estate));
            yield return Press(Key.Escape);

            game.Controls.Focus(estate.position);
            game.Controls.Select(rider);
            // Let the modal-dismissal guard release the native world pointer.
            yield return new WaitForSecondsRealtime(.25f);
            yield return Ready();
            var screen=ScreenPoint(estate.position,world.SurfaceHeight(estate.position,false));
            AssertWorldPoint(screen);
            Assert.IsFalse(game.Hud.ModalVisible);
            Assert.IsTrue(game.CanSubmitOrders);
            yield return Click(screen,MouseButton.Right);
            Assert.IsNotEmpty(rider.orders,game.Notice);
            Assert.AreEqual(OrderKind.Gather,rider.orders.Peek().kind);
            Assert.AreEqual(estate.id,rider.orders.Peek().target);
            TestContext.WriteLine("CALIFORNIA_NATIVE declaration, Hacienda recruitment and ranch work");
        }
    }
}
