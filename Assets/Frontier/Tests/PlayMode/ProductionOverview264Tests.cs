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
    public sealed class ProductionOverview264Tests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator OverviewFollowsPaidProductionAndShipmentsWithoutChangingTheQueue()
        {
            const string shipment="food_supply_2";
            var world=game.World;
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(6000,6000,6000);
            player.shipmentTokens=1;
            Assert.IsFalse(Overview().activeSelf);
            if(!player.deck.Contains(shipment))
            {
                if(player.deck.Count==game.Rules.deckCapacity)player.deck.RemoveAt(player.deck.Count-1);
                player.deck.Add(shipment);
            }
            var barracks=SpawnHere("barracks",0,site+Vector2.up*10);
            var market=SpawnHere("market",0,site+Vector2.left*10);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var enemy=SpawnHere("stable",1,site+Vector2.right*10);
            world.Players[1].age=2;
            world.Players[1].resources=new Cost(6000,6000,6000);
            Accept(new GameCommand{kind=CommandKind.Train,actors=new[]{barracks.id},item="musketeer",count=2});
            Accept(new GameCommand{kind=CommandKind.Train,actors=new[]{barracks.id},item="pike"});
            Accept(new GameCommand{kind=CommandKind.Research,actors=new[]{market.id},item="survival"});
            Accept(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice="coast_homestead_3"});
            Accept(new GameCommand{kind=CommandKind.Ship,item=shipment});
            Accept(new GameCommand{kind=CommandKind.Train,player=1,actors=new[]{enemy.id},item="hussar"});
            Assert.IsTrue(world.IsVisible(0,enemy));
            yield return RefreshOverview();

            Assert.AreEqual(4,Tiles().Length);
            var barracksTile=Tile("Barracks");
            StringAssert.Contains("Musketeer ×2",Help(barracksTile));
            StringAssert.Contains("Pikeman · Queued",Help(barracksTile));
            StringAssert.Contains("Foraging Tools",Help(Tile("Market")));
            StringAssert.Contains("Homestead Expansion",Help(Tile("Town Center")));
            StringAssert.Contains("Food Convoy 2",Help(Tile("Shipments in transit")));
            Assert.IsFalse(Tiles().Any(tile=>Help(tile).Contains("Hussar")));

            float food=player.resources.food;
            var order=barracks.queue[0];
            yield return Click(ButtonCenter(barracksTile));
            Assert.AreSame(barracks,game.Controls.FirstSelected);
            Assert.AreEqual(barracks.position,game.Controls.CameraFocus);
            Assert.AreEqual(food,player.resources.food);
            Assert.AreSame(order,barracks.queue[0]);

            var cancel=session.GetComponentsInChildren<Button>().Single(button=>button.transform.parent.name=="Production queue"&&button.name.StartsWith("Musketeer"));
            yield return Click(ButtonCenter(cancel));
            Assert.AreEqual(food+order.paid.food,player.resources.food,.01f);
            Assert.AreEqual("pike",barracks.queue.Single().item);
            yield return RefreshOverview();
            StringAssert.DoesNotContain("Musketeer",Help(Tile("Barracks")));

            yield return Click(ButtonCenter(Tile("Shipments in transit")));
            Assert.IsTrue(game.Hud.ModalVisible);
            Assert.AreEqual(shipment,player.shipments.Single().card);
            Assert.AreEqual(0,player.shipmentTokens);
        }

        [UnityTest]
        public IEnumerator PagedStripStaysOnScreenAndIgnoresAProducerCancelledDuringPointerPress()
        {
            var draft=game.Settings.Current;
            draft.uiScale=1.25f;
            Assert.IsTrue(game.Settings.TryUpdate(draft,out var error),error);
            var world=game.World;
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(6000,6000,6000);
            world.Players[0].populationCap=100;
            for(int i=0;i<6;i++)
            {
                var producer=SpawnHere("barracks",0,new Vector2(40+10*i,40));
                Accept(new GameCommand{kind=CommandKind.Train,actors=new[]{producer.id},item="pike"});
            }
            var market=SpawnHere("market",0,new Vector2(90,50));
            Accept(new GameCommand{kind=CommandKind.Research,actors=new[]{market.id},item="survival"});
            yield return RefreshOverview();
            Assert.AreEqual(5,Tiles().Length);
            var next=FindButton("Next production page");
            yield return Click(ButtonCenter(next));
            Assert.AreEqual(2,Tiles().Length);
            Assert.IsFalse(next.interactable);
            foreach(var tile in Tiles())
            {
                var point=ButtonCenter(tile);
                Assert.That(point.x,Is.InRange(1,Screen.width-1));
                Assert.That(point.y,Is.InRange(1,Screen.height-1));
                Assert.IsTrue(game.Hud.BlocksWorldInput(point));
            }
            var cursor=ButtonCenter(Tile("Market"));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Left));
            yield return Ready();
            Accept(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{market.id},index=0});
            yield return RefreshOverview();
            InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});
            yield return RefreshOverview();
            Assert.IsNull(game.Controls.FirstSelected);
            Assert.AreEqual(1,Tiles().Length);
            StringAssert.StartsWith("Barracks",Help(Tiles().Single()));
        }

        [UnityTest]
        public IEnumerator AutomaticRecruitmentSharesTheStripAndKeepsItsPausedTimer()
        {
            game.ReturnToMenu();
            game.SetRosterCivilization(0,"ottoman");
            game.StartMatch();
            yield return RefreshOverview();
            var tile=Tile("Town Center");
            StringAssert.Contains("Yörük",Help(tile));
            yield return Click(ButtonCenter(tile));
            var town=game.Controls.FirstSelected;
            Assert.IsNotNull(town);
            Assert.AreEqual("town",town.def.id);
            game.World.Tick(5);
            float previous=town.autoRecruitElapsed;
            Assert.Greater(previous,0);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("AUTO YÖRÜKS: ON")));
            Assert.IsTrue(town.autoRecruitPaused);
            game.World.Tick(5);
            Assert.AreEqual(previous,town.autoRecruitElapsed);
            yield return RefreshOverview();
            StringAssert.Contains("Paused by player",Help(Tile("Town Center")));
            Assert.IsTrue(Tile("Town Center").GetComponentsInChildren<Text>().Any(label=>label.enabled&&label.text=="…"));
        }

        private GameObject Overview()=>session.GetComponentsInChildren<RectTransform>(true).Single(t=>t.name=="Production overview").gameObject;
        private Button[] Tiles()=>Overview().GetComponentsInChildren<Button>().Where(button=>button.name=="Production item").ToArray();
        private static string Help(Button button)=>button.GetComponent<FrontierHover>().message;
        private Button Tile(string name)=>Tiles().Single(button=>Help(button).StartsWith(name+"\n"));
        private IEnumerator RefreshOverview()
        {
            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
        }
        private void Accept(GameCommand command)
        {
            var result=game.World.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
    }
}
