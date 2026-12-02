using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class TradeMonopoly094UiTests : NativeInputFixture
    {
        [UnityTest] public IEnumerator MenuAndMatchButtonsStartThePaidPublicCountdown()
        {
            game.ReturnToMenu();yield return Ready();
            Assert.AreEqual("elimination",game.SelectedObjective);
            yield return Click(ButtonCenter(FindButton("MAP, SEED & OBJECTIVES")));
            var mission=game.Rules.mapObjectives.Single(definition=>definition.id==World.TradeMonopolyMode);
            var option=FindButton(mission.name);Assert.IsTrue(option.interactable);
            Color32[] PreviewPixels()=>((Texture2D)session.GetComponentsInChildren<RawImage>().Single(image=>image.name=="Terrain preview").texture).GetPixels32();
            var orange=new Color32(238,144,69,255);
            Assert.IsFalse(PreviewPixels().Any(pixel=>pixel.Equals(orange)));
            yield return Click(ButtonCenter(option));
            var preview=PreviewPixels();
            int previewWidth=Mathf.RoundToInt(Mathf.Sqrt(preview.Length));
            float previewScale=previewWidth/128f;
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(label=>label.text.Contains("Orange: trade route sites")));
            yield return Click(ButtonCenter(FindButton("DONE")));
            yield return BeginSkirmishFromMenu();
            var world=game.World;Assert.AreEqual(World.TradeMonopolyMode,world.MapObjective.mode);
            foreach(var socket in world.TradeSockets)
            {
                var position=world.Get(socket.entity).position;
                Assert.AreEqual(orange,preview[Mathf.RoundToInt(position.x*previewScale)+previewWidth*Mathf.RoundToInt(position.y*previewScale)]);
            }

            string Summary()=>session.GetComponentsInChildren<Text>().Single(label=>label.text.StartsWith("TRADE MONOPOLY · Team posts")).text;
            Button Start()=>FindButton("START TRADE MONOPOLY");
            string empty=Summary();
            int required=world.TradeMonopolyRequiredPosts;
            StringAssert.Contains("Team posts 0 / "+required,empty);
            StringAssert.Contains("Requires Age IV",empty);
            Assert.IsFalse(Start().interactable);

            // A real enemy post in unexplored fog cannot change the player's HUD.
            var hidden=world.TradeSockets.Select(socket=>world.Get(socket.entity)).First(site=>!world.IsVisible(0,site));
            var enemy=world.Spawn("trade_post",1,hidden.position);
            Assert.IsFalse(world.IsVisible(0,enemy));
            yield return Ready();
            Assert.AreEqual(empty,Summary());
            world.Remove(enemy);

            // Place completed posts to isolate the HUD's eligibility refresh
            // from construction. Declaring still uses the actual paid order.
            var player=world.Players[0];player.age=4;player.resources=new Cost();
            var posts=world.TradeSockets.Take(required).Select(socket=>world.Spawn("trade_post",0,world.Get(socket.entity).position)).ToArray();
            yield return Ready();
            StringAssert.Contains("Team posts "+required+" / "+required,Summary());
            Assert.IsFalse(Start().interactable);

            player.resources=World.TradeMonopolyCost;
            game.Autoplay=true;yield return Ready();
            Assert.IsFalse(session.GetComponentsInChildren<Button>().Any(button=>button.name.StartsWith("START TRADE MONOPOLY")));
            game.Autoplay=false;yield return Ready();
            Assert.IsTrue(Start().interactable);
            yield return Click(ButtonCenter(Start()));
            Assert.AreEqual(0,world.MapObjective.player);
            Assert.AreEqual(new Cost(),player.resources);
            StringAssert.Contains("5:00 remaining",Summary());

            world.Tick(30);yield return Ready();
            StringAssert.Contains("4:30 remaining",Summary());
            world.Remove(posts[0]);world.Tick(.1f);yield return Ready();
            Assert.AreEqual(-1,world.MapObjective.player);
            StringAssert.Contains("Team posts "+(required-1)+" / "+required,Summary());
            Assert.IsFalse(Start().interactable);

            foreach(var post in posts.Skip(1))world.Remove(post);
            foreach(var socket in world.TradeSockets.Take(required))world.Spawn("trade_post",1,world.Get(socket.entity).position);
            var opponent=world.Players[1];opponent.age=4;opponent.resources=World.TradeMonopolyCost;
            var announcement=world.Issue(new GameCommand{player=1,kind=CommandKind.StartTradeMonopoly});
            Assert.IsTrue(announcement.accepted,announcement.reason);
            yield return Ready();
            StringAssert.Contains("Team posts 0 / "+required,Summary());
            StringAssert.Contains("P2's team declared a monopoly · 5:00 remaining",Summary());
        }
    }
}
