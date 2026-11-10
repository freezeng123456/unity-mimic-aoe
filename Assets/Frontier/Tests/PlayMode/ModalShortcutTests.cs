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
    // Regression coverage for the boundary between UGUI modal transitions and
    // the discrete keyboard/world-input stream. These tests deliberately use
    // real InputSystem state events and UGUI pointer paths.
    public sealed class ModalShortcutTests : NativeInputFixture
    {
        private EntityState Town()=>game.World.Entities.First(e=>e.owner==0&&e.def.id=="town");
        private EntityState Worker()=>game.World.Entities.First(e=>e.owner==0&&e.Worker);
        private int Commands()=>game.World.Events.Count(e=>e.kind=="Command"&&e.player==0);
        private void QueueKey(Key key)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        }
        private void QueueRight(Vector2 point)
        {
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Right));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
        }

        [UnityTest] public IEnumerator HomeCityEscapeThenTownShortcutUsesFreshKeyboardEdge()
        {
            game.Controls.Select(Worker());game.Hud.ShowHomeCity();yield return Ready();
            Assert.IsTrue(game.Hud.ModalVisible,"Fixture requires an open Home City modal");
            QueueKey(Key.Escape);QueueKey(Key.T);yield return Ready();
            Assert.IsFalse(game.Hud.ModalVisible);
            Assert.AreEqual("town",game.Controls.FirstSelected.def.id);
        }

        [UnityTest] public IEnumerator BuildPaletteEscapeThenIdleVillagerShortcutUsesFreshKeyboardEdge()
        {
            game.Controls.Select(Worker());game.Hud.ShowBuildMenu();yield return Ready();
            Assert.IsTrue(game.Hud.IsConstructionPaletteOpen,"Fixture requires the construction command palette");
            Assert.IsFalse(game.Hud.ModalVisible,"Construction must leave the world viewport available");
            QueueKey(Key.Escape);QueueKey(Key.V);yield return Ready();
            Assert.IsFalse(game.Hud.IsConstructionPaletteOpen);
            Assert.IsFalse(game.Hud.ModalVisible);
            Assert.IsFalse(game.IsPaused,"Escape should return to unit commands before opening Pause");
            Assert.IsTrue(game.Controls.FirstSelected.Worker);
            Assert.AreNotEqual(Worker().id,game.Controls.FirstSelected.id,"The fresh idle-worker shortcut must advance the selection cycle");
        }

        [UnityTest] public IEnumerator BuildPaletteAllowsCommandHotkeysAndClosesOnSelectionChange()
        {
            game.Controls.Select(Worker());QueueKey(Key.B);yield return Ready();
            Assert.IsTrue(game.Hud.IsConstructionPaletteOpen);
            QueueKey(Key.G);yield return Ready();
            Assert.IsTrue(game.Controls.GarrisonMode,"The palette must not block command shortcuts");
            Assert.IsTrue(game.Hud.IsConstructionPaletteOpen);
            QueueKey(Key.T);yield return Ready();
            Assert.AreEqual(Town().id,game.Controls.FirstSelected.id);
            Assert.IsFalse(game.Hud.IsConstructionPaletteOpen,"Changing selection restores its own commands");
            Assert.IsFalse(game.Hud.ModalVisible);
        }

        [UnityTest] public IEnumerator BuildPaletteBackTileReturnsToUnitCommands()
        {
            game.Controls.Select(Worker());game.Hud.ShowBuildMenu();yield return Ready();
            yield return Click(ButtonCenter(FindButton("BACK")));
            Assert.IsFalse(game.Hud.IsConstructionPaletteOpen);
            Assert.IsFalse(game.Hud.ModalVisible);
            Assert.IsTrue(FindButton("BUILD").interactable);
        }

        [UnityTest] public IEnumerator InlineConstructionTileThenTerrainClickPlacesAndPaysOnce()
        {
            var worker=Worker();var world=game.World;Vector2? position=null;
            for(int z=-10;z<=10&&!position.HasValue;z+=3)
            for(int x=-10;x<=10&&!position.HasValue;x+=3)
            {
                var candidate=worker.position+new Vector2(x,z);
                if(world.CanBuild(0,"house",candidate)=="")position=candidate;
            }
            Assert.IsTrue(position.HasValue,"Fixture requires a legal visible house site");
            game.Controls.Select(worker);game.Controls.Focus(position.Value);yield return Ready();
            game.Hud.ShowBuildMenu();yield return Ready();
            int houses=world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="house");
            var before=world.Players[0].resources;var cost=world.EntityCost(0,world.Rules.Entity("house"));
            yield return Click(ButtonCenter(FindButton(world.Rules.Entity("house").name)));
            Assert.AreEqual(houses,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="house"),"Tile gesture must not also place on terrain");
            Assert.IsFalse(game.Hud.ModalVisible);Assert.IsFalse(game.Hud.IsConstructionPaletteOpen);
            var point=ScreenPoint(position.Value,world.SurfaceHeight(position.Value));AssertWorldPoint(point);
            yield return Click(point);
            var foundation=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="house"&&!e.Complete);
            Assert.AreEqual(houses+1,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="house"));
            Assert.AreEqual(before.food-cost.food,world.Players[0].resources.food,.001f);
            Assert.AreEqual(before.wood-cost.wood,world.Players[0].resources.wood,.001f);
            Assert.AreEqual(before.coin-cost.coin,world.Players[0].resources.coin,.001f);
            Assert.IsTrue(worker.orders.Any(order=>order.kind==OrderKind.Build&&order.target==foundation.id));
        }

        [UnityTest] public IEnumerator NativeCloseButtonThenTownShortcutWorksDuringPointerBarrier()
        {
            game.Controls.Select(Worker());game.Hud.ShowHomeCity();yield return Ready();
            var close=session.GetComponentsInChildren<Button>().Single(b=>b.name=="X");
            yield return Click(ButtonCenter(close));
            QueueKey(Key.T);yield return Ready();
            Assert.IsFalse(game.Hud.ModalVisible);
            Assert.AreEqual("town",game.Controls.FirstSelected.def.id);
        }

        [UnityTest] public IEnumerator RealBuildButtonThenFreshGCanEnterGarrisonMode()
        {
            game.Controls.Select(Worker());yield return Ready();
            var build=FindButton("BUILD");yield return Click(ButtonCenter(build));
            Assert.IsTrue(game.Hud.IsConstructionPaletteOpen);Assert.IsFalse(game.Hud.ModalVisible);
            var manor=session.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Manor"));
            yield return Click(ButtonCenter(manor));
            Assert.IsFalse(game.Hud.IsConstructionPaletteOpen);
            Assert.AreEqual("house",game.Controls.BuildingToPlace,"Fixture requires the real Manor button to enter placement");
            QueueKey(Key.G);yield return Ready();
            Assert.IsTrue(game.Controls.GarrisonMode,"A fresh keyboard shortcut must not be lost by the build-button pointer suppression barrier");
            Assert.IsEmpty(game.Controls.BuildingToPlace,"Garrison mode must replace placement");
        }

        [UnityTest] public IEnumerator KeyboardShortcutRemainsIgnoredWhileModalIsOpen()
        {
            game.Hud.ShowHomeCity();yield return Ready();
            game.Controls.Select(Worker());QueueKey(Key.T);yield return Ready();
            Assert.IsTrue(game.Hud.ModalVisible);
            Assert.AreEqual(Worker().id,game.Controls.FirstSelected.id);
        }

        [UnityTest] public IEnumerator EscapeAndQueuedRightPointerCannotIssueWorldMove()
        {
            var worker=Worker();game.Controls.Select(worker);game.Hud.ShowHomeCity();yield return Ready();
            var destination=ScreenPoint(new Vector2(40,37),1);QueueKey(Key.Escape);QueueRight(destination);yield return Ready();
            Assert.IsFalse(game.Hud.ModalVisible);
            Assert.AreEqual(0,worker.orders.Count);
            Assert.AreEqual(0,Commands());
        }

        [UnityTest] public IEnumerator ShortcutConsumedByOpenModalCannotReviveWhenItCloses()
        {
            var worker=Worker();game.Controls.Select(worker);game.Hud.ShowHomeCity();yield return Ready();
            QueueKey(Key.T);yield return Ready();
            Assert.IsTrue(game.Hud.ModalVisible);Assert.AreEqual(worker.id,game.Controls.FirstSelected.id);
            QueueKey(Key.Escape);yield return Ready();
            Assert.IsFalse(game.Hud.ModalVisible);Assert.AreEqual(worker.id,game.Controls.FirstSelected.id);
        }

        [UnityTest] public IEnumerator RealResumeButtonAcceptsFreshKeyButRejectsQueuedRightPointer()
        {
            var worker=Worker();game.Controls.Select(worker);game.TogglePause();yield return Ready();
            Assert.IsTrue(game.IsPaused);
            var point=ButtonCenter(FindButton("RESUME"));
            yield return Click(point);
            QueueRight(ScreenPoint(new Vector2(40,37),1));QueueKey(Key.T);yield return Ready();
            Assert.IsFalse(game.IsPaused);Assert.AreEqual(Town().id,game.Controls.FirstSelected.id);
            Assert.AreEqual(0,worker.orders.Count);Assert.AreEqual(0,Commands());
        }

        [UnityTest] public IEnumerator SameUpdateResumeClickThenKeyRetainsOrderAcrossCanvasRebuild()
        {
            var worker=Worker();game.Controls.Select(worker);game.TogglePause();yield return Ready();
            var point=ButtonCenter(FindButton("RESUME"));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
            QueueRight(ScreenPoint(new Vector2(40,37),1));QueueKey(Key.T);
            // Closing the real modal invalidates canvas raycasts. The FIFO may
            // span another render pass before dispatching events behind the click.
            yield return Ready();yield return Ready();
            Assert.IsFalse(game.IsPaused);Assert.AreEqual(Town().id,game.Controls.FirstSelected.id);
            Assert.AreEqual(0,worker.orders.Count);Assert.AreEqual(0,Commands());
        }
    }
}
