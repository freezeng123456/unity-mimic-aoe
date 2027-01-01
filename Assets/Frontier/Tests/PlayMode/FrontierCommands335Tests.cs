using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class FrontierCommands335Tests : NativeInputFixture
    {
        [UnityTest] public IEnumerator LastMapAndLastModeOpenThroughTheSetupMenu()
        {
            game.ReturnToMenu();
            game.SelectedMap=MapTopology.Frontier;game.SelectedObjective="elimination";
            var options=game.Settings.Current;
            options.language="zh-Hans";
            Assert.IsTrue(game.Settings.TryUpdate(options,out var reason),reason);
            game.Hud.ApplyPreferences();game.Hud.ShowMainMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("MAP, SEED & OBJECTIVES")));
            yield return Click(ButtonCenter(FindButton("MAP LIST")));
            var last=FindButton(MapTopology.Name(MapTopology.PearlSound));
            StringAssert.Contains("珍珠湾",last.GetComponentInChildren<Text>().text);
            yield return Click(ButtonCenter(last));
            Assert.AreEqual(MapTopology.PearlSound,game.SelectedMap);
            var mode=FindButton(World.GrandMobilizationName);
            StringAssert.Contains("总动员",mode.GetComponentInChildren<Text>().text);
            yield return Click(ButtonCenter(mode));
            Assert.AreEqual(World.GrandMobilizationMode,game.SelectedObjective);
            yield return Click(ButtonCenter(FindButton("DONE")));
            yield return BeginSkirmishFromMenu();
            Assert.IsTrue(game.World.MobilizationActive);
            Assert.AreEqual(MapTopology.PearlSound,game.World.MapId);
            Assert.AreEqual(3,game.World.Players[0].age);
        }

        [UnityTest] public IEnumerator FifthStateCanBeSelectedAndPaidFor()
        {
            game.ReturnToMenu();
            game.PlayerCivilization=World.UnitedStates;game.OpponentCivilization=World.Inca;
            game.ResetDeckPreset();game.StartMatch();game.enabled=false;
            var player=game.World.Players[0];
            player.resources=new Cost(3000,3000,3000);
            var town=game.World.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("NEW HAMPSHIRE")));
            Assert.AreEqual("usa_new_hampshire_2",town.queue.Single().choice);
            Assert.Less(player.resources.food,3000);
        }

        [UnityTest] public IEnumerator CityPlatesRespondToPlayerCommandsOnlyAndNeverSendCargo()
        {
            var p=game.World.Players[0];
            p.age=2;p.shipmentTokens=3;
            p.deck.Clear();
            foreach(string card in new[]{"food_supply_2","wood_supply_2","coin_supply_2"})
            {
                p.deck.Add(card);
                var reply=game.Command(new GameCommand{player=0,kind=CommandKind.Ship,item=card});
                Assert.IsTrue(reply.accepted,reply.reason);
            }
            for(int i=0;i<1080;i++)game.World.Tick();
            Assert.AreEqual(0,p.shipments.Count);
            game.Autoplay=true;
            game.Hud.ShowHomeCity();yield return Ready();
            Assert.IsFalse(game.CityCollection.Owns(p.civilization,CityPlate.Trade));
            Assert.IsFalse(FindButton("City plate Trade").interactable);
            game.Hud.CloseModal();game.Autoplay=false;
            game.Hud.ShowHomeCity();yield return Ready();
            Assert.IsFalse(FindButton("City plate Guard").interactable);
            Assert.IsTrue(FindButton("City plate Trade").interactable);
            yield return Click(ButtonCenter(FindButton("City plate Trade")));
            Assert.AreEqual(CityPlate.Trade,game.CityCollection.Selected(p.civilization));
            var view=session.GetComponentsInChildren<RawImage>().Single(x=>x.name=="City painting");
            StringAssert.StartsWith("TradeVista",view.texture.name);
            Assert.AreEqual(3,p.shipsSent);
            game.Hud.CloseModal();game.Hud.ShowHomeCity();yield return Ready();
            StringAssert.StartsWith("TradeVista",session.GetComponentsInChildren<RawImage>().Single(x=>x.name=="City painting").texture.name);
        }

        [UnityTest] public IEnumerator FireDisciplineUsesTheBoundKeyAndTheCommandTray()
        {
            var rifle=SpawnHere("musketeer",0);
            game.Controls.Select(rifle);
            yield return Ready();
            yield return Press(Key.X);
            Assert.AreEqual(FireDiscipline.Counter,rifle.fireDiscipline,game.Notice);
            yield return Click(ButtonCenter(FindButton("COUNTER FIRE")));
            Assert.AreEqual(FireDiscipline.ArtilleryFirst,rifle.fireDiscipline,game.Notice);
            Assert.IsTrue(game.Settings.TryRebind(PlayerAction.FireDiscipline,Key.Q,out var reason),reason);
            yield return Ready();
            yield return Press(Key.Q);
            Assert.AreEqual(FireDiscipline.Silent,rifle.fireDiscipline);
            Assert.IsTrue(FindButton("HOLD FIRE [Q]").interactable);
            yield return Press(Key.Q);
            Assert.AreEqual(FireDiscipline.Automatic,rifle.fireDiscipline);
        }

        [UnityTest] public IEnumerator SoloWatchOpensFromCampaignAndRestoresThePriorSkirmish()
        {
            game.ReturnToMenu();yield return Ready();
            game.AgeLimit=2;game.SelectedMap=MapTopology.BisonRange;
            yield return Click(ButtonCenter(FindButton("RIVER CAMPAIGN")));
            yield return Click(ButtonCenter(FindButton("TWIN WATCH")));
            yield return Click(ButtonCenter(FindButton("PLAY WITH AI")));
            Assert.IsNotNull(game.World,game.Notice);
            Assert.IsTrue(TwinWatch.IsMission(game.World.ScenarioDocument));
            Assert.AreEqual(3,game.Simulation.CaptureState().controllers.Length);
            Assert.IsTrue(game.World.AreAllies(0,2));
            game.Simulation.Step();yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(x=>x.text.Contains("Next wave")));
            game.ReturnToMenu();yield return Ready();
            Assert.AreEqual(2,game.AgeLimit);Assert.AreEqual(MapTopology.BisonRange,game.SelectedMap);
            Assert.IsNull(game.SelectedScenario);
        }

        [UnityTest] public IEnumerator CampaignMenuPartyAndProgressUseRealPlayerOrders()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("RIVER CAMPAIGN")));
            yield return Click(ButtonCenter(FindButton("FOUR PORTS")));
            Assert.AreEqual(3,session.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("[LOCKED] ")&&!b.interactable));
            yield return Click(ButtonCenter(FindButton(GuidedPlayCatalog.Find(FourPortsCampaign.Pelts).Title)));
            yield return Ready();
            Assert.AreEqual(FourPortsCampaign.Pelts,game.Guided.Definition.Id);
            yield return Click(ButtonCenter(FindButton("SELECT PARTY")));
            var guide=game.Guided;
            CollectionAssert.AreEquivalent(guide.SuggestedActors,game.Controls.Selected);
            yield return Click(ButtonCenter(FindButton("FIND OBJECTIVE")));
            Assert.AreEqual(0,guide.CaptureState().commands.Length);
            Assert.AreEqual(0,guide.CaptureState().stageIndex);
            Assert.IsTrue(game.Command(new GameCommand{kind=CommandKind.Order,actors=game.Controls.Selected.ToArray(),
                order=OrderKind.Gather,point=guide.ObjectivePoint,target=guide.SuggestedTarget}).accepted);
            for(int i=0;i<800&&guide.Stage.Id=="hunt";i++)game.Simulation.Step();
            Assert.AreEqual("post",guide.Stage.Id);
            yield return Click(ButtonCenter(FindButton("SELECT PARTY")));
            Assert.IsTrue(game.Command(new GameCommand{kind=CommandKind.Build,actors=game.Controls.Selected.ToArray(),
                item="trade_post",point=guide.ObjectivePoint}).accepted);
            for(int i=0;i<2200&&guide.Status==GuidedPlayStatus.Running;i++)game.Simulation.Step();
            Assert.AreEqual(GuidedPlayStatus.Completed,guide.Status);
            Assert.IsTrue(game.SaveLearningProgress(),game.Progress.LastError);
            Assert.IsTrue(game.Progress.IsUnlocked(FourPortsCampaign.Pass));
            Assert.IsFalse(game.Progress.IsUnlocked(FourPortsCampaign.Bridge));
            game.Hud.ShowGuidedResult();
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("NEXT")));
            Assert.AreEqual(FourPortsCampaign.Pass,game.Guided.Definition.Id);
            Assert.AreEqual(MapTopology.CedarPass,game.World.MapId);
        }

        [UnityTest] public IEnumerator ResultHasVisibleGeometryAndScrubsBackToTheSelectedBattle()
        {
            game.SelectedObjective=World.GrandMobilizationMode;
            game.SelectedMap=MapTopology.ThreeBridges;
            game.PlayerCivilization="chinese";game.OpponentCivilization="indian";
            game.ResetDeckPreset();game.StartMatch();
            Assert.IsTrue(game.World.MobilizationActive);
            for(int i=0;i<450;i++)game.Simulation.Step();
            Assert.IsTrue(game.Command(new GameCommand{player=0,kind=CommandKind.Resign}).accepted);
            game.SaveReport("match_finished");
            game.Hud.ShowResult();
            yield return Ready();
            var chart=session.GetComponentsInChildren<Graphic>().Single(g=>g.name=="Battle history");
            var mesh=chart.canvasRenderer.GetMesh();
            Assert.IsFalse(chart.canvasRenderer.cull);
            Assert.Greater(mesh?.vertexCount??0,40,"Axis text alone must never count as a chart");
            var rect=chart.rectTransform;
            yield return Click(ButtonCenter(FindButton("EARNED RESOURCES")));
            var point=rect.rect.min+Vector2.Scale(rect.rect.size,new Vector2(.45f,.55f));
            yield return Click(RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(point)));
            yield return Click(ButtonCenter(FindButton("REVIEW FROM 10s EARLIER")));
            Assert.IsTrue(game.IsWatching,game.ReplayFileError);
            while(game.Playback.IsSeeking)game.Playback.AdvanceSeek(100);
            Assert.IsEmpty(game.Playback.Error);
            Assert.That(game.Playback.CurrentStep,Is.InRange(99,101));
            Assert.IsTrue(game.ReplayPaused);
        }
    }
}
