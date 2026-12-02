using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Frontier.Tests
{
    // Actual InputSystem -> EventSystem -> UGUI Button path, not onClick.Invoke.
    public sealed class HomeCityUiTests
    {
        private InputSettings.BackgroundBehavior oldBackground;
        private InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
        private Mouse mouse;private GameObject session;private GameController game;
        [UnitySetUp] public IEnumerator Start()
        {
            // Batch-mode test runner has no focused native window. Only the fixture
            // routes synthetic devices to UGUI; restore both settings at teardown.
            oldBackground=InputSystem.settings.backgroundBehavior;oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            mouse=InputSystem.AddDevice<Mouse>();session=new GameObject("Home city native UI regression");
            game=session.AddComponent<GameController>();yield return null;
            game.StartMatch();game.enabled=false;game.World.Players[0].age=2;game.World.Players[0].shipmentTokens=3;
            game.Hud.ShowHomeCity();yield return null;Canvas.ForceUpdateCanvases();yield return null;

        }
        [UnityTearDown] public IEnumerator Finish(){Object.Destroy(session);yield return null;InputSystem.RemoveDevice(mouse);InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;}
        private Button Find(string prefix)=>session.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith(prefix));
        private Vector2 Center(Button b)=>RectTransformUtility.WorldToScreenPoint(null,((RectTransform)b.transform).TransformPoint(((RectTransform)b.transform).rect.center));
        private void Click(Vector2 point)
        {InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));InputSystem.QueueStateEvent(mouse,new MouseState{position=point});}
        private IEnumerator Hover(Button card)
        {InputSystem.QueueStateEvent(mouse,new MouseState{position=Center(card)});yield return null;Canvas.ForceUpdateCanvases();yield return null;}
        private bool DetailsContain(params string[] words)=>session.GetComponentsInChildren<Text>()
            .Any(text=>text.enabled&&text.transform.parent.name=="Home city card details"&&words.All(text.text.Contains));
        private int Ships()=>game.World.Events.Count(e=>e.kind=="ShipmentSent"&&e.player==0);
        private Button[] ShipmentButtons()=>session.GetComponentsInChildren<Button>()
            .Where(b=>b.transform.parent.name.StartsWith("HOME CITY")&&b.name.Contains("  ·  AGE ")).ToArray();
        private Vector2 HomeCityBackgroundPoint()=>RectTransformUtility.WorldToScreenPoint(null,
            ShipmentButtons()[0].transform.parent.TransformPoint(new Vector3(600,-125,0)));
        private IEnumerator PrepareShipmentCards()
        {
            // Keep two real, distinct Age II shipments in a legal full deck.
            // Pointer assertions use their current visible rectangles.
            var deck=game.World.Players[0].deck;deck.Remove("food_supply_2");deck.Remove("wood_supply_2");
            while(deck.Count>game.Rules.deckCapacity-2)deck.RemoveAt(deck.Count-1);
            deck.Add("food_supply_2");deck.Add("wood_supply_2");
            Assert.AreEqual(25,deck.Count);
            Assert.AreEqual("",DeckLibrary.Validate(game.Rules,game.World.Players[0].civilization,deck));
            game.Hud.ShowHomeCity();yield return null;Canvas.ForceUpdateCanvases();yield return null;
            Assert.IsTrue(Find("FOOD CONVOY 2").interactable);Assert.IsTrue(Find("WOOD CONVOY 2").interactable);
        }
        private IEnumerator FinishAutoplayFixture()
        {
            game.Hud.CloseModal();game.Autoplay=true;
            foreach(var e in game.World.Entities.ToArray())
                if(e.Alive&&e.owner==1&&e.def.kind!=EntityKind.Resource)
                    game.World.ApplyDamage(e,100000,DamageKind.Siege,0);
            game.World.Tick(.1f);Assert.AreEqual(0,game.World.Winner);
            game.enabled=true;yield return null;yield return null;
            Assert.IsTrue(game.Hud.ResultVisible);
        }
        [UnityTest] public IEnumerator AutoplayEliminationResultAcceptsMainMenuPointer()
        {
            yield return FinishAutoplayFixture();
            var point=Center(Find("MAIN MENU"));Click(point);yield return null;yield return null;
            Assert.IsTrue(game.InMenu);Assert.IsFalse(game.Hud.ResultVisible);
            Assert.IsNotNull(Find("SKIRMISH"));
        }
        [UnityTest] public IEnumerator AutoplayEliminationResultAcceptsPlayAgainPointer()
        {
            yield return FinishAutoplayFixture();var oldWorld=game.World;
            var point=Center(Find("PLAY AGAIN"));Click(point);yield return null;yield return null;
            Assert.AreNotSame(oldWorld,game.World);Assert.AreEqual(-1,game.World.Winner);
            Assert.IsFalse(game.Hud.ResultVisible);Assert.IsFalse(game.InMenu);
        }
        [UnityTest] public IEnumerator YeomenPointerShipmentUpdatesTheSelectedLongbowRangeOnArrival()
        {
            const string cardId="card_coast_yeomen";
            var world=game.World;var player=world.Players[0];
            player.deck.Clear();player.deck.AddRange(DeckLibrary.Preset(game.Rules,"coast","military"));
            game.Hud.CloseModal();
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var archer=world.Spawn("longbow",0,town.position+new Vector2(0,8));
            game.Controls.Select(archer);
            yield return null;yield return null;
            Assert.IsTrue(ShowsRange("21"));

            game.Hud.ShowHomeCity();yield return null;Canvas.ForceUpdateCanvases();yield return null;
            var card=Find("YEOMEN");
            Assert.IsFalse(card.interactable);
            yield return Hover(card);
            Assert.IsTrue(DetailsContain("+4","+0.25"));
            Click(Center(card));yield return null;yield return null;
            Assert.AreEqual(0,Ships());

            player.age=3;
            yield return null;yield return null;
            card=Find("YEOMEN");
            Assert.IsTrue(card.interactable);
            Click(Center(card));yield return null;yield return null;
            Assert.AreEqual(1,Ships());
            Assert.AreEqual(cardId,player.shipments.Single().card);
            Assert.AreEqual(21,world.WeaponRange(archer));
            Assert.IsTrue(Find("YEOMEN").GetComponentsInChildren<Text>().Any(t=>t.enabled&&t.text.Contains("TRANSIT")));

            world.Tick(game.Rules.Card(cardId).travel+.1f);
            game.Hud.CloseModal();
            yield return null;yield return null;
            Assert.IsTrue(ShowsRange("25"));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="ShipmentArrived"&&e.message=="Yeomen arrived"));

            bool ShowsRange(string value)=>session.GetComponentsInChildren<Text>()
                .Any(t=>t.enabled&&t.text.Contains("RNG "+value+" ·"));
        }

        [UnityTest] public IEnumerator SiegeArcheryCanBeSentFromTheFortressAgeWithTheMouse()
        {
            var world=game.World;var player=world.Players[0];
            player.deck.Clear();player.deck.AddRange(DeckLibrary.Preset(game.Rules,"coast","military"));
            game.Hud.ShowHomeCity();yield return null;Canvas.ForceUpdateCanvases();yield return null;
            var card=Find("SIEGE ARCHERY");
            Assert.IsFalse(card.interactable);
            yield return Hover(card);
            Assert.IsTrue(DetailsContain("fire arrows"));
            Click(Center(card));yield return null;yield return null;
            Assert.AreEqual(0,Ships());

            player.age=3;
            yield return null;yield return null;
            card=Find("SIEGE ARCHERY");Assert.IsTrue(card.interactable);
            Click(Center(card));yield return null;yield return null;
            Assert.AreEqual(1,Ships());
            Assert.AreEqual(World.SiegeArcheryCard,player.shipments.Single().card);
            Assert.IsFalse(player.technologies.Contains(World.SiegeArcheryTechnology));
            world.Tick(game.Rules.Card(World.SiegeArcheryCard).travel+.1f);
            Assert.IsTrue(player.technologies.Contains(World.SiegeArcheryTechnology));
        }

        [UnityTest] public IEnumerator RangersShipmentRefreshesLiveCardsAndSelectedUnit()
        {
            var world = game.World;
            var player = world.Players[0];
            player.deck.Clear();
            player.deck.AddRange(DeckLibrary.Preset(game.Rules, "coast", "military"));
            player.age = 3;
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var archer = world.Spawn("longbow", 0, town.position + new Vector2(0, 8));
            game.Controls.Select(archer);
            game.Hud.ShowHomeCity();
            yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            var card = Find("RANGERS  ·  AGE 4");
            Assert.IsFalse(card.interactable);
            player.age = 4;
            yield return null; yield return null;
            Assert.IsTrue(card.interactable);
            Click(Center(card)); yield return null; yield return null;
            Assert.AreEqual(World.BritishRangersCard, player.shipments.Single().card);
            Assert.AreEqual("longbow", archer.def.id);
            Assert.IsNotNull(Find("BOW PATROL"));

            world.Tick(game.Rules.Card(World.BritishRangersCard).travel + .1f);
            yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            Assert.AreEqual(World.BritishRanger, game.Controls.FirstSelected.def.id);
            Assert.IsNotNull(Find("BAKER RIFLES"));
            Assert.IsNotNull(Find("RANGER COMBAT"));
            Assert.IsNotNull(Find("3 RANGERS  ·  AGE 2"));
            var combat = Find("RANGER COMBAT");
            yield return Hover(combat);
            Assert.IsTrue(DetailsContain("15%"));
            Click(Center(combat)); yield return null; yield return null;
            Assert.AreEqual(World.SiegeArcheryCard, player.shipments.Single().card);
            Assert.AreEqual(180, world.MaxHp(archer), .001f);
            world.Tick(game.Rules.Card(World.SiegeArcheryCard).travel + .1f);
            Assert.AreEqual(198, world.MaxHp(archer), .001f);
            Assert.IsTrue(world.Events.Any(e => e.kind == "ShipmentArrived" && e.message == "Ranger Combat arrived"));
        }

        [UnityTest] public IEnumerator FullDeckShowsAllTwentyFiveCardsInsideModalWithoutPagination()
        {
            var cards=ShipmentButtons();Assert.AreEqual(25,cards.Length);
            var modal=(RectTransform)cards[0].transform.parent;var corners=new Vector3[4];var bounds=new Rect[cards.Length];
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                Assert.IsTrue(card.gameObject.activeInHierarchy,card.name);
                Assert.IsTrue(card.GetComponentsInChildren<Text>().Any(t=>t.enabled&&!string.IsNullOrEmpty(t.text)),card.name);
                ((RectTransform)card.transform).GetWorldCorners(corners);
                bounds[i]=Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);
                for(int j=0;j<i;j++)Assert.IsFalse(bounds[i].Overlaps(bounds[j]),card.name+" overlaps another shipment card");
                foreach(var corner in corners)
                {
                    var screen=RectTransformUtility.WorldToScreenPoint(null,corner);
                    Assert.IsTrue(RectTransformUtility.RectangleContainsScreenPoint(modal,screen),card.name+" extends beyond the modal");
                    Assert.That(screen.x,Is.InRange(0f,(float)Screen.width),card.name);
                    Assert.That(screen.y,Is.InRange(0f,(float)Screen.height),card.name);
                }
            }
            Assert.IsFalse(session.GetComponentsInChildren<Button>().Any(b=>b.transform.parent==modal&&(b.name.StartsWith("NEXT")||b.name.StartsWith("PREV"))));
            Click(HomeCityBackgroundPoint());yield return null;yield return null;
            Assert.AreEqual(0,Ships());Assert.AreEqual(3,game.World.Players[0].shipmentTokens);
        }
        [UnityTest] public IEnumerator UnlockingCardsUnderStationaryPointerDoesNotSendThem()
        {
            yield return PrepareShipmentCards();
            var player=game.World.Players[0];player.age=1;player.shipmentTokens=0;yield return null;
            var card=Find("FOOD CONVOY 2");InputSystem.QueueStateEvent(mouse,new MouseState{position=Center(card)});yield return null;
            Assert.IsFalse(card.interactable);player.age=2;player.shipmentTokens=1;yield return null;
            Assert.IsTrue(card.interactable);Assert.AreEqual(0,Ships());
            Click(HomeCityBackgroundPoint());yield return null;yield return null;
            Assert.AreEqual(0,Ships());Assert.AreEqual(1,player.shipmentTokens);
        }
        [UnityTest] public IEnumerator NativeCardClickRequestsOneShipmentAndRetainsFullDeck()
        {
            yield return PrepareShipmentCards();
            var cardPoint=Center(Find("FOOD CONVOY 2"));
            Assert.IsTrue(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)Find("FOOD CONVOY 2").transform,cardPoint));
            Click(cardPoint);yield return null;yield return null;
            Assert.AreEqual(1,Ships());Assert.IsTrue(game.World.Players[0].sentCards.Contains("food_supply_2"));
            Assert.AreEqual(25,ShipmentButtons().Length);Assert.IsFalse(Find("FOOD CONVOY 2").interactable);
            Click(HomeCityBackgroundPoint());yield return null;yield return null;
            Assert.AreEqual(1,Ships());Assert.AreEqual(2,game.World.Players[0].shipmentTokens);
        }
        [UnityTest] public IEnumerator PressOneCardReleaseOverAnotherDoesNotSendEither()
        {
            yield return PrepareShipmentCards();
            InputSystem.QueueStateEvent(mouse,new MouseState{position=Center(Find("FOOD CONVOY 2"))}.WithButton(MouseButton.Left));yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=Center(Find("WOOD CONVOY 2"))});yield return null;yield return null;
            Assert.AreEqual(0,Ships());Assert.AreEqual(3,game.World.Players[0].shipmentTokens);
        }

        private EntityState PrepareBarracks(Cost resources)
        {
            game.Hud.CloseModal();var building=game.World.Spawn("barracks",0,new Vector2(45,25));
            game.World.Players[0].resources=resources;game.Controls.Select(building);game.Hud.InvalidateActions();return building;
        }
        private Button ProductionButton()=>session.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Musketeer")&&b.transform.parent.name=="Context actions");
        [UnityTest] public IEnumerator VisibleBatchControlPaysReservesAndRefundsWholeBatch()
        {
            var building=PrepareBarracks(new Cost(400,0,150));yield return null;yield return null;
            Click(Center(Find("TRAIN: SINGLE")));yield return null;yield return null;
            Assert.IsNotNull(Find("TRAIN: BATCH"));var button=ProductionButton();
            Assert.IsTrue(button.name.Contains("×5"));Assert.IsTrue(button.name.Contains("375F"));Assert.IsTrue(button.name.Contains("125C"));
            Click(Center(button));yield return null;yield return null;
            Assert.AreEqual(1,building.queue.Count);Assert.AreEqual(5,building.queue[0].count);
            var player=game.World.Players[0];Assert.AreEqual(25,player.resources.food);Assert.AreEqual(25,player.resources.coin);Assert.AreEqual(5,player.reservedPopulation);
            var cancel=session.GetComponentsInChildren<Button>().Single(b=>b.transform.parent.name=="Production queue");
            Click(Center(cancel));yield return null;yield return null;
            Assert.IsEmpty(building.queue);Assert.AreEqual(400,player.resources.food);Assert.AreEqual(150,player.resources.coin);Assert.AreEqual(0,player.reservedPopulation);
        }
        [UnityTest] public IEnumerator BatchButtonDisablesForWholeCostAndPopulationThenSingleRemainsAvailable()
        {
            var building=PrepareBarracks(new Cost(300,0,100));yield return null;yield return null;
            Assert.IsTrue(ProductionButton().interactable);Click(Center(Find("TRAIN: SINGLE")));yield return null;yield return null;
            Assert.IsFalse(ProductionButton().interactable);Click(Center(ProductionButton()));yield return null;yield return null;Assert.IsEmpty(building.queue);
            var player=game.World.Players[0];player.resources=new Cost(1000,1000,1000);player.populationCap=player.usedPopulation+4;game.Hud.InvalidateActions();yield return null;yield return null;
            Assert.IsFalse(ProductionButton().interactable);
            Click(Center(Find("TRAIN: BATCH")));yield return null;yield return null;Assert.IsTrue(ProductionButton().interactable);
        }
        [UnityTest] public IEnumerator MultiBuildingSelectionCanTrainWhenFirstQueueIsFull()
        {
            var first=PrepareBarracks(new Cost(2000,2000,2000));
            var second=game.World.Spawn("barracks",0,new Vector2(45,38));
            // Real paid orders fill the first queue, then the UI must find the other producer.
            for(int i=0;i<6;i++)Assert.IsTrue(game.World.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{first.id},item="musketeer",count=1}).accepted);
            game.Controls.Selected.Add(second.id);game.Hud.InvalidateActions();yield return null;yield return null;
            Assert.IsTrue(ProductionButton().interactable);Click(Center(ProductionButton()));yield return null;yield return null;
            Assert.AreEqual(6,first.queue.Count);Assert.AreEqual(1,second.queue.Count);
        }

        [UnityTest] public IEnumerator ReleaseInsideCardThenMoveAwaySameUpdateStillSendsThatCard()
        {
            yield return PrepareShipmentCards();var point=Center(Find("FOOD CONVOY 2"));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(10,Screen.height-10)});
            yield return null;yield return null;
            Assert.AreEqual(1,Ships());Assert.IsTrue(game.World.Players[0].sentCards.Contains("food_supply_2"));
            Assert.IsFalse(game.World.Players[0].sentCards.Contains("wood_supply_2"));
        }
        [UnityTest] public IEnumerator CompletedBackgroundClickThenMoveToCardCannotSendThatCard()
        {
            yield return PrepareShipmentCards();
            Click(HomeCityBackgroundPoint());
            InputSystem.QueueStateEvent(mouse,new MouseState{position=Center(Find("FOOD CONVOY 2"))});
            yield return null;yield return null;
            Assert.AreEqual(0,Ships(),"A later hover position must not replace the completed click's coordinates");
            Assert.AreEqual(3,game.World.Players[0].shipmentTokens);
        }

        [UnityTest] public IEnumerator TwoIndependentCardClicksInOneUpdateSendBothShipmentsOnce()
        {
            yield return PrepareShipmentCards();
            var first=Center(Find("FOOD CONVOY 2"));var second=Center(Find("WOOD CONVOY 2"));
            Click(first);Click(second);
            // The first shipment rebuilds the modal before the second preserved gesture.
            yield return null;yield return null;yield return null;
            Assert.AreEqual(2,Ships());Assert.AreEqual(1,game.World.Players[0].shipmentTokens);
            Assert.IsTrue(game.World.Players[0].sentCards.Contains("food_supply_2"));
            Assert.IsTrue(game.World.Players[0].sentCards.Contains("wood_supply_2"));
        }
        [UnityTest] public IEnumerator HeldUiPressSurvivesPeriodicActionRefresh()
        {
            PrepareBarracks(new Cost(1000,1000,1000));yield return null;yield return null;
            var point=Center(Find("TRAIN: SINGLE"));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));yield return null;
            yield return new WaitForSecondsRealtime(1.1f);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
            Assert.IsNotNull(Find("TRAIN: BATCH"));Assert.IsTrue(ProductionButton().name.Contains("×5"));
        }
        [UnityTest] public IEnumerator ClickCoincidingWithPeriodicActionRebuildIsNotDropped()
        {
            PrepareBarracks(new Cost(1000,1000,1000));yield return null;yield return null;
            var point=Center(Find("TRAIN: SINGLE"));
            // A complete down/up may arrive before Hud.Update, with the physical
            // button already released. Force the real periodic-refresh branch.
            typeof(FrontierHud).GetField("refreshAt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(game.Hud,-1f);
            Click(point);yield return null;yield return null;yield return null;
            Assert.IsNotNull(Find("TRAIN: BATCH"),"A completed click must survive the action bar's same-frame rebuild");
        }
        [UnityTest] public IEnumerator GroupsRemainAtSamePointWhenLeadingSoldierDies()
        {
            game.Hud.CloseModal();var first=game.World.Spawn("musketeer",0,new Vector2(35,25));var survivor=game.World.Spawn("longbow",0,new Vector2(36,25));
            game.Controls.Select(first);game.Controls.Selected.Add(survivor.id);yield return null;yield return null;
            var originalPoint=Center(Find("GROUPS"));
            game.World.ApplyDamage(first,10000,DamageKind.Siege,1);yield return null;yield return null;
            Assert.AreEqual(survivor.id,game.Controls.FirstSelected.id);
            Assert.Less(Vector2.Distance(originalPoint,Center(Find("GROUPS"))),.01f,"Shared squad commands must not move when the leading soldier dies");
            Click(originalPoint);yield return null;yield return null;yield return null;
            Assert.IsNotNull(Find("SAVE 1"));
        }
        [UnityTest] public IEnumerator MinimapClickBeforeRebuiltUiCannotClearItsPendingLayout()
        {
            PrepareBarracks(new Cost(1000,1000,1000));yield return null;yield return null;
            var point=Center(Find("TRAIN: SINGLE"));var mini=(RectTransform)session.GetComponentInChildren<RawImage>().transform;
            var mapPoint=RectTransformUtility.WorldToScreenPoint(null,mini.TransformPoint(mini.rect.center));
            typeof(FrontierHud).GetField("refreshAt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(game.Hud,-1f);
            Click(mapPoint);Click(point);yield return null;yield return null;yield return null;
            Assert.IsNotNull(Find("TRAIN: BATCH"),"A minimap edge must not make not-yet-rendered UI appear ready");
        }
    }
}
