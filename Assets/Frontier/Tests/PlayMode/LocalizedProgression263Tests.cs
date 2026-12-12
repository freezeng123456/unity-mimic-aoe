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
    public sealed class LocalizedProgression263Tests : NativeInputFixture
    {
        const string PatrolCard="france_lancer_patrol_2";
        const string ExiledPrince="france_exiled_prince_3";

        [UnityTest]
        public IEnumerator ChineseDeckEditorAndHomeCityUseTheSamePaidShipment()
        {
            game.ReturnToMenu();
            game.SetRosterCivilization(0,"france");
            game.SetRosterCivilization(1,"ottoman");
            SelectChinese();

            var draft=game.SelectedDeck;
            draft.Remove(PatrolCard);
            if(draft.Count==game.Rules.deckCapacity)draft.RemoveAt(draft.Count-1);
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("EDIT DECK")));
            int page=DeckLibrary.Available(game.Rules,"france").FindIndex(card=>card.id==PatrolCard)/8;
            for(int i=0;i<page;i++)yield return Click(ButtonCenter(FindButton("NEXT ")));
            var cardButton=FindButton("[ADD] Royal Hussar Patrol");
            StringAssert.Contains("皇家轻骑兵巡逻队 · 时代 2",Caption(cardButton));
            StringAssert.Contains("120 钱币",Caption(cardButton));
            yield return Click(ButtonCenter(cardButton));
            Assert.Contains(PatrolCard,draft);
            StringAssert.StartsWith("已加入",Caption(FindButton("[IN DECK] Royal Hussar Patrol")));
            yield return Click(ButtonCenter(FindButton("DONE")));
            yield return BeginSkirmishFromMenu();

            var world=game.World;
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(2000,2000,119);
            player.shipmentTokens=1;
            Assert.Contains(PatrolCard,player.deck);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Press(Key.H);
            Assert.IsTrue(game.Hud.ModalVisible,game.Notice);
            var shipment=FindButton("ROYAL HUSSAR PATROL  ·  AGE 2");
            yield return Hover(shipment);
            AssertVisible("皇家轻骑兵巡逻队 · 第二时代");
            AssertVisible("支付 120 钱币，送来 3 名轻骑兵");
            AssertVisible("运输 45 秒");
            AssertVisible("剩余 1 次");
            AssertVisible("消耗 1 次船运机会及 120 钱币");
            AssertVisible("这笔船运需要 120 钱币");
            Assert.IsFalse(shipment.interactable);
            player.resources.coin=120;
            yield return Ready();
            Assert.IsTrue(shipment.interactable);
            yield return Click(ButtonCenter(shipment));
            yield return WaitForInteraction(()=>player.shipments.Count>0,"Sending the paid Home City shipment");
            Assert.AreEqual(0,player.resources.coin,.01f);
            Assert.AreEqual(0,player.shipmentTokens);
            Assert.AreEqual(PatrolCard,player.shipments.Single().card);
            AssertVisible("运输中\n皇家轻骑兵巡逻队 · 45 秒");
        }

        [UnityTest]
        public IEnumerator ChineseResearchAndAgeChoicesShowLiveCostsAndQueueTheOriginalRules()
        {
            game.ReturnToMenu();
            game.SetRosterCivilization(0,"france");
            game.SetRosterCivilization(1,"ottoman");
            SelectChinese();
            yield return Ready();
            yield return BeginSkirmishFromMenu();

            var world=game.World;
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(5000,5000,5000);
            var market=SpawnHere("market",0);
            game.Controls.Select(market);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            var research=FindButton("Foraging Tools\nRESEARCH");
            StringAssert.Contains("采集工具\n研究",Caption(research));
            yield return Hover(research);
            AssertVisible("75 木材");
            AssertVisible("食物采集速率 +10%");
            AssertVisible("研究用时 30 秒");
            yield return Click(ButtonCenter(research));
            Assert.AreEqual("survival",market.queue.Single().item);
            Assert.AreEqual(4925,player.resources.wood,.01f);

            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return WaitForInteraction(()=>game.Hud.ModalVisible,"Opening the age choice panel");
            var prince=FindButton("EXILED PRINCE");
            AssertVisible("升至时代 3");
            AssertVisible("1200 食物");
            StringAssert.Contains("流亡王子 · 80 秒",Caption(prince));
            StringAssert.Contains("无额外奖励",Caption(prince));
            yield return Click(ButtonCenter(prince));
            yield return WaitForInteraction(()=>town.queue.Count>0,"Queuing the age choice");
            Assert.AreEqual(ExiledPrince,town.queue.Single().choice);
            Assert.AreEqual(80,town.queue.Single().duration,.01f);
            Assert.AreEqual(3800,player.resources.food,.01f);
            Assert.AreEqual(4000,player.resources.coin,.01f);
        }

        [UnityTest]
        public IEnumerator ItalianContractsKeepBothRecruitmentLinesInChinese()
        {
            game.ReturnToMenu();
            game.SetRosterCivilization(0,"italian");
            SelectChinese();
            yield return Ready();
            yield return BeginSkirmishFromMenu();
            var world=game.World;
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(5000,5000,5000);
            game.Controls.Select(world.Entities.Single(e=>e.owner==0&&e.def.id=="town"));
            yield return Ready();
            game.Hud.ShowAgeChoices();
            yield return Ready();
            var text=Caption(FindButton("MERCENARY CONTRACTOR"));
            StringAssert.Contains("佣兵承包商",text);
            StringAssert.Contains("商业会馆训练骑乘步枪兵</color>",text);
            StringAssert.Contains("商业会馆训练皇家骑兵</color>",text);
            StringAssert.DoesNotContain("Train ",text);
        }

        private static IEnumerator WaitForInteraction(System.Func<bool> completed, string description)
        {
            // Pointer edges can wait for newly rebuilt UGUI hit regions.
            float deadline=Time.realtimeSinceStartup+1;
            while(!completed()&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsTrue(completed(),description);
        }

        [UnityTest] public IEnumerator ChineseTownShowsLivePathChoiceAndTradeIncome()
        {
            game.ReturnToMenu();game.SetRosterCivilization(0,"france");game.SelectedMap=MapTopology.TwinTrails;
            SelectChinese();yield return Ready();yield return BeginSkirmishFromMenu();
            var w=game.World;var player=w.Players[0];player.age=3;player.resources=new Cost(2000,2000,2000);
            var town=w.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            var economic=FindButton("Fur Exchanges\nRESEARCH");
            StringAssert.Contains("皮货集市",Caption(economic));
            yield return Hover(FindButton("Flying Columns\nRESEARCH"));
            AssertVisible("距初始城镇中心至少 48 格");
            yield return Click(ButtonCenter(economic));
            w.Tick(37);player.age=4;
            w.Spawn("trade_post",0,w.Get(w.TradeSockets[0].entity).position);
            yield return Ready();AssertVisible("皮货集市 · 钱币 +0.5/s");
        }

        private void SelectChinese()
        {
            var draft=game.Settings.Current;
            draft.language="zh-Hans";
            Assert.IsTrue(game.Settings.TryUpdate(draft,out var error),error);
        }

        private IEnumerator Hover(Button button)
        {
            InputSystem.QueueStateEvent(mouse,new MouseState{position=ButtonCenter(button)});
            yield return Ready();
        }

        private void AssertVisible(string substring)
        {
            var text=session.GetComponentsInChildren<Text>().Where(label=>label.isActiveAndEnabled).Select(label=>label.text);
            Assert.IsTrue(text.Any(line=>line.Contains(substring)),substring+" not found in "+string.Join("\n",text));
        }

        private static string Caption(Button button)=>button.GetComponentInChildren<Text>().text;
    }
}
