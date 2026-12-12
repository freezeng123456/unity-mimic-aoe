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
    public sealed class InterfaceLanguage262Tests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator LanguageSelectionReachesFrenchOttomanBattleAndLiveArmyOrders()
        {
            game.ReturnToMenu();
            yield return Ready();
            Assert.AreEqual("Skirmish", Caption("SKIRMISH"));
            yield return Click(ButtonCenter(FindButton("SETTINGS")));
            yield return Click(ButtonCenter(FindButton("语言 / Language")));
            yield return Click(ButtonCenter(FindButton("简体中文")));
            Assert.AreEqual("en", game.Settings.Current.language);
            yield return Click(ButtonCenter(FindButton("SAVE SETTINGS")));

            Assert.AreEqual("zh-Hans", game.Settings.Current.language);
            Assert.AreEqual("遭遇战", Caption("SKIRMISH"));
            var chineseFont=Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");
            Assert.IsNotNull(chineseFont);
            Assert.AreSame(chineseFont, FindButton("SKIRMISH").GetComponentInChildren<Text>().font);
            yield return OpenSkirmishSetup();
            Assert.AreEqual("开始遭遇战", Caption("BEGIN SKIRMISH"));
            StringAssert.Contains("参战名单", Caption("1 VS 1 DUEL"));
            StringAssert.StartsWith("地图：", Caption("MAP: "));
            yield return Click(ButtonCenter(FindButton("YOU: ")));
            yield return Click(ButtonCenter(FindButton("FRENCH")));
            yield return Click(ButtonCenter(FindButton("AI: ")));
            yield return Click(ButtonCenter(FindButton("OTTOMANS")));
            Assert.AreEqual("你：法国", Caption("YOU: "));
            Assert.AreEqual("电脑：奥斯曼", Caption("AI: "));
            StringAssert.Contains("森林游侠", session.GetComponentsInChildren<Text>().Single(t=>t.name=="Civilization summary").text);

            yield return Click(ButtonCenter(FindButton("SAVED DECKS")));
            var input = session.GetComponentsInChildren<InputField>().Single();
            input.text = "Food";
            Assert.AreEqual("Food", input.textComponent.text);
            yield return Click(ButtonCenter(FindButton("X")));
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            Assert.IsFalse(game.InMenu);
            Assert.AreEqual("france", game.World.Players[0].civilization);
            Assert.AreEqual("ottoman", game.World.Players[1].civilization);
            yield return HoverReadout("FOOD");
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(t=>t.isActiveAndEnabled&&t.text=="食物"));
            yield return HoverReadout("POPULATION");
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(t=>t.isActiveAndEnabled&&t.text=="人口"));

            game.Controls.Focus(site);
            var unit=SpawnHere("musketeer",0);
            game.Controls.Select(unit);
            yield return Ready();
            Assert.AreEqual("攻击移动 [A]", Caption("ATTACK MOVE [A]"));
            // Match events remain in their recorded language. Only the visible notice is translated.
            var feedback=session.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Command feedback");
            foreach(var (message,translated) in new[]{
                ("Sheep exhausted","羊肉已采完"),("Reached age 3","已进入第三时代"),
                ("Ashigaru Company arrived","足轻火枪兵队已送达"),
                ("Repeating Crossbow Detachment arrived","诸葛弩兵分队已送达"),
                ("Treasure secured; collect any reward crates","宝藏已找到，请收取奖励箱")})
            {
                game.Notify(message);
                yield return Ready();
                Assert.AreEqual(message,game.Notice);
                Assert.IsTrue(feedback.isActiveAndEnabled);
                Assert.AreEqual(translated,feedback.text);
                Assert.AreSame(chineseFont,feedback.font);
            }
            var attack=FindButton("ATTACK MOVE [A]");
            InputSystem.QueueStateEvent(mouse,new MouseState{position=ButtonCenter(attack)});
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(t=>t.enabled&&t.text.Contains("行进途中攻击")));
            yield return Click(ButtonCenter(attack));
            Assert.IsTrue(game.Controls.AttackMode);
            StringAssert.Contains("点击目的地", game.Hud.OrderSummary);
            var destination=site+Vector2.up*6;
            var point=ScreenPoint(destination);
            AssertWorldPoint(point);
            yield return Click(point);
            Assert.AreEqual(OrderKind.AttackMove, unit.orders.Peek().kind);
            Assert.That(Vector2.Distance(destination, unit.orders.Peek().point), Is.LessThan(.2f));

            var world=game.World;
            game.TogglePause();
            yield return Ready();
            Assert.AreEqual("继续游戏", Caption("RESUME"));
            yield return Click(ButtonCenter(FindButton("SETTINGS")));
            yield return Click(ButtonCenter(FindButton("语言 / Language")));
            yield return Click(ButtonCenter(FindButton("English")));
            yield return Click(ButtonCenter(FindButton("SAVE SETTINGS")));
            Assert.AreSame(world, game.World);
            Assert.AreEqual("en", game.Settings.Current.language);
            Assert.AreEqual("RESUME", Caption("RESUME"));
            yield return Click(ButtonCenter(FindButton("RESUME")));
            yield return Ready();
            Assert.AreEqual("ATTACK MOVE [A]", Caption("ATTACK MOVE [A]"));
            game.Notify("Sheep exhausted");
            yield return Ready();
            Assert.AreEqual("Sheep exhausted",session.GetComponentsInChildren<Text>().Single(t=>t.name=="Command feedback").text);
        }

        private IEnumerator HoverReadout(string title)
        {
            var readout=session.GetComponentsInChildren<RectTransform>().Single(t=>t.name==title+" readout");
            var point=RectTransformUtility.WorldToScreenPoint(null,readout.TransformPoint(readout.rect.center));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
            yield return Ready();
        }

        private string Caption(string button)=>FindButton(button).GetComponentInChildren<Text>().text;
    }
}
