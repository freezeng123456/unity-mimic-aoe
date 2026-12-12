using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Frontier.Tests
{
    public sealed class TraditionInputTests : NativeInputFixture
    {
        IEnumerator Hover(Button button,string expected)
        {
            InputSystem.QueueStateEvent(mouse,new MouseState{position=ButtonCenter(button)});
            yield return Ready();
            var text=session.GetComponentsInChildren<Text>().Where(t=>t.isActiveAndEnabled).Select(t=>t.text);
            Assert.IsTrue(text.Any(t=>t.Contains(expected)),expected+" not in "+string.Join("\n",text));
        }

        [UnityTest] public IEnumerator TownNavigatesWithoutBuyingAndBankChargesOnceInChinese()
        {
            game.ReturnToMenu();
            game.SetRosterCivilization(0,"river");game.SetRosterCivilization(1,"france");
            var settings=game.Settings.Current;settings.language="zh-Hans";
            Assert.IsTrue(game.Settings.TryUpdate(settings,out var error),error);
            yield return Ready();yield return BeginSkirmishFromMenu();
            game.enabled=false;
            var world=game.World;var p=world.Players[0];p.age=4;
            var town=world.Entities.First(e=>e.owner==0&&e.def.id=="town");
            var bank=SpawnHere("bank",0,town.position+Vector2.right*10);
            game.Controls.Select(town);yield return Ready();
            float before=p.resources.coin;
            var find=FindButton("Locate civic site");
            yield return Hover(find,"银行预支");
            yield return Click(ButtonCenter(find));
            Assert.AreEqual(bank.id,game.Controls.FirstSelected.id);
            Assert.AreEqual(before,p.resources.coin);
            var advance=FindButton("Bank advance");
            Assert.IsTrue(advance.interactable);
            Assert.IsNotNull(advance.transform.Find("Tradition seal"));
            yield return Hover(advance,"拆掉银行也不会免债");
            yield return Click(ButtonCenter(advance));
            Assert.AreEqual(before+400,p.resources.coin,.001);
            Assert.AreEqual(480,p.tradition.debt,.001);
            Assert.IsFalse(FindButton("Bank advance").interactable);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="TraditionUsed"&&e.player==0));
        }

        [UnityTest] public IEnumerator EachCivilizationShowsItsActionAtTheMatchingBuilding()
        {
            var world=game.World;var p=world.Players[0];p.age=4;
            p.resources=new Cost(2000,2000,2000);
            foreach(var civ in game.Rules.civs)
            {
                p.civilization=civ.id;
                var rule=World.TraditionFor(civ.id);
                var building=SpawnHere(World.DevelopmentFor(civ.id).building,0);
                game.Controls.Select(building);yield return Ready();
                var action=FindButton(rule.name);
                StringAssert.Contains(rule.description,action.GetComponent<FrontierHover>().message,civ.id);
                Assert.AreEqual(world.TraditionReason(0,building)=="",action.interactable,civ.id);
                game.Controls.ResetSelection();world.Remove(building);
            }
        }

        [UnityTest] public IEnumerator CanalRangeShowsReachableNeighboursAndDropsTheBrokenLink()
        {
            game.ReturnToMenu();game.SelectedMap=MapTopology.TwinTrails;
            game.SetRosterCivilization(0,World.Aztec);
            game.StartMatch();game.enabled=false;
            var w=game.World;var p=w.Players[0];p.age=4;p.resources=new Cost(1000,1000,1000);
            var center=new Vector2(47,87);
            var left=SpawnHere(World.AztecChinampa,0,center-Vector2.right*12);
            var pump=SpawnHere(World.AztecChinampa,0,center);
            var right=SpawnHere(World.AztecChinampa,0,center+Vector2.right*12);
            game.Controls.RestoreCamera(center,17);
            game.Controls.Select(pump);
            yield return Ready();
            LineRenderer[] Lines(string id)=>session.GetComponentsInChildren<LineRenderer>().Where(l=>l.name==id&&l.enabled).ToArray();
            var ring=Lines("Civilization action radius").Single();
            Assert.AreEqual(14,ring.GetPosition(0).z-center.y,.01);
            Assert.AreEqual(2,Lines("Linked district").Length);
            yield return Click(ButtonCenter(FindButton("Canal head")));
            Assert.AreEqual(pump.id,p.tradition.site,"The paid command was not applied");
            Assert.AreEqual(1.4f,w.CanalFactor(left),.001);
            // The view renders in LateUpdate after the HUD accepts the click.
            yield return Ready();
            Assert.AreSame(pump,game.Controls.FirstSelected);
            Assert.Greater(ring.startColor.g,ring.startColor.r);
            var capture=System.Environment.GetEnvironmentVariable("FRONTIER_TRADITION_CAPTURE");
            if(!string.IsNullOrEmpty(capture))
            {
                var previous=RenderTexture.active;
                var frame=new RenderTexture(864,486,24);
                var read=new Texture2D(864,486,TextureFormat.RGB24,false);
                try
                {
                    RenderPipeline.SubmitRenderRequest(game.GameCamera,new UniversalRenderPipeline.SingleCameraRequest{destination=frame});
                    yield return null;
                    RenderTexture.active=frame;read.ReadPixels(new Rect(0,0,864,486),0,0);read.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(capture,"canal.jpg"),read.EncodeToJPG(87));
                }
                finally
                {
                    RenderTexture.active=previous;frame.Release();Object.Destroy(frame);Object.Destroy(read);
                }
            }
            w.Remove(right,1);yield return Ready();
            Assert.AreEqual(1,Lines("Linked district").Length);
            game.Controls.ResetSelection();yield return Ready();
            Assert.IsEmpty(Lines("Linked district"));
            Assert.IsEmpty(Lines("Civilization action radius"));
        }

        [UnityTest] public IEnumerator SwitchingSchoolOffReturnsToAutomaticSettlers()
        {
            game.ReturnToMenu();
            game.SetRosterCivilization(0,"ottoman");game.SetRosterCivilization(1,"france");
            yield return Ready();yield return BeginSkirmishFromMenu();
            game.enabled=false;
            var world=game.World;var p=world.Players[0];
            var mosque=SpawnHere("mosque",0);
            game.Controls.Select(mosque);yield return Ready();
            Assert.IsFalse(FindButton("School intake").interactable);
            p.age=3;game.Hud.InvalidateActions();yield return Ready();
            yield return Click(ButtonCenter(FindButton("School intake")));
            Assert.AreEqual("azap",world.AutoRecruitUnit(0).id);
            world.Time=p.tradition.readyAt;game.Hud.InvalidateActions();yield return Ready();
            yield return Click(ButtonCenter(FindButton("School intake")));
            Assert.AreEqual("yoruk",world.AutoRecruitUnit(0).id);
        }
    }
}
