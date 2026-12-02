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
    public sealed class ClassicCivilizationUiTests : NativeInputFixture
    {
        private IEnumerator PrepareCivilization(string civilization)
        {
            game.PlayerCivilization=civilization;game.AgeLimit=5;game.StartMatch();game.enabled=false;
            game.Controls.Select(Town());yield return Ready();
        }
        private EntityState Town()=>game.World.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
        private int Workers()=>game.World.Entities.Count(e=>e.Alive&&e.owner==0&&e.Worker);
        private void Tick(float seconds){for(int i=0;i<Mathf.CeilToInt(seconds/.1f);i++)game.World.Tick(.1f);}
        private bool HasText(string text)=>session.GetComponentsInChildren<Text>().Any(t=>t.isActiveAndEnabled&&t.text.Contains(text));
        private string[] Actions()=>session.GetComponentsInChildren<Button>().Where(b=>b.transform.parent.name=="Context actions").Select(b=>b.name).ToArray();
        private IEnumerator HoverSelectionDetails()
        {
            var hover=session.GetComponentsInChildren<FrontierHover>().Single(h=>h.name=="Selection details hover");
            var rect=(RectTransform)hover.transform;
            var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return Ready();
            Assert.AreEqual(hover.message,game.Hud.Help,"The actual pointer must expose the current selected-object details");
        }
        private Button CivilizationButton(string id)
        {
            string name=game.Rules.Civ(id).name.ToUpperInvariant()+"\n";
            return session.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith(name)||b.name.StartsWith("[SELECTED] "+name));
        }
        private static Rect ScreenBounds(Button button)
        {
            var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
            var lower=RectTransformUtility.WorldToScreenPoint(null,corners[0]);var upper=RectTransformUtility.WorldToScreenPoint(null,corners[2]);
            return Rect.MinMaxRect(lower.x,lower.y,upper.x,upper.y);
        }

        [UnityTest] public IEnumerator EveryCivilizationSummaryFitsFullyAboveDeckButtons()
        {
            game.ReturnToMenu();yield return Ready();yield return OpenSkirmishSetup();
            foreach(string map in new[]{MapTopology.Frontier,MapTopology.River})foreach(var civilization in game.Rules.civs)
            {
                game.SelectedMap=map;
                game.PlayerCivilization=civilization.id;game.Hud.ShowMenu();yield return Ready();
                var summary=session.GetComponentsInChildren<Text>().Single(t=>t.name=="Civilization summary");
                StringAssert.EndsWith(civilization.description,summary.text);
                // UGUI passes pixelsPerUnit as scaleFactor and divides generated
                // vertices by it. Best-fit returns a pixel size, not the logical
                // fontSize: a small batch GameView can legitimately return 6.
                // Check both that GameView scale and native 1600-wide scale 1.
                foreach(float pixelScale in new[]{summary.pixelsPerUnit,1f}.Distinct())
                {
                    var settings=summary.GetGenerationSettings(summary.rectTransform.rect.size);settings.scaleFactor=pixelScale;
                    string context=civilization.id+" at pixel scale "+pixelScale;
                    using(var fittedText=new TextGenerator())using(var completeText=new TextGenerator())
                    {
                        Assert.IsTrue(fittedText.Populate(summary.text,settings),context);
                        int fittedPixels=fittedText.fontSizeUsedForBestFit;
                        // Integer pixel rasterization rounds the logical bounds.
                        Assert.That(fittedPixels,Is.InRange(Mathf.Max(1,Mathf.FloorToInt(14*pixelScale)),Mathf.CeilToInt(17*pixelScale)),context);
                        // Reproduce the chosen pixel font at scale 1 so it is not
                        // scaled twice, then remove clipping to expose hidden text.
                        settings.resizeTextForBestFit=false;settings.fontSize=fittedPixels;
                        settings.generationExtents*=pixelScale;settings.scaleFactor=1;settings.verticalOverflow=VerticalWrapMode.Overflow;
                        Assert.IsTrue(completeText.Populate(summary.text,settings),context);
                        Assert.AreEqual(completeText.characterCountVisible,fittedText.characterCountVisible,context+" truncates the description");
                        Assert.Greater(completeText.lineCount,1,context);
                        var vertices=completeText.verts;Assert.Greater(vertices.Count,0,context);
                        float bottom=float.PositiveInfinity,top=float.NegativeInfinity;
                        foreach(var vertex in vertices){float y=vertex.position.y/pixelScale;bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
                        Assert.GreaterOrEqual(bottom,summary.rectTransform.rect.yMin-.5f,context+" complete description exceeds its "+summary.rectTransform.rect.height+"-unit region");
                        Assert.LessOrEqual(top,summary.rectTransform.rect.yMax+.5f,context);
                        float renderedBottom=summary.rectTransform.TransformPoint(new Vector3(0,bottom,0)).y;
                        foreach(string button in new[]{"PRESET:","EDIT DECK"})
                        {
                            var buttonRect=(RectTransform)FindButton(button).transform;
                            float buttonTop=buttonRect.TransformPoint(new Vector3(0,buttonRect.rect.yMax,0)).y;
                            Assert.Greater(renderedBottom,buttonTop,context+" overlaps "+button);
                        }
                    }
                }
            }
        }
        [UnityTest] public IEnumerator ClassicCivilizationsOccupyFirstPageAndOriginalCivsRemainReachable()
        {
            game.ReturnToMenu();yield return Ready();yield return OpenSkirmishSetup();yield return Click(ButtonCenter(FindButton("YOU:")));
            CollectionAssert.AreEqual(new[]{"coast","river","france","ottoman"},game.Rules.civs.Take(4).Select(c=>c.id));
            int pages=Mathf.CeilToInt(game.Rules.civs.Length/4f);bool wayfarer=false,highland=false;
            for(int page=0;page<pages;page++)
            {
                foreach(var civ in game.Rules.civs.Skip(page*4).Take(4))Assert.IsNotNull(CivilizationButton(civ.id));
                wayfarer|=HasText("WAYFARER CITIES");highland|=HasText("HIGHLAND GUILD");
                var next=FindButton("NEXT "+(page+1)+"/"+pages);Assert.AreEqual(page+1<pages,next.interactable);
                if(next.interactable)yield return Click(ButtonCenter(next));
            }
            Assert.IsTrue(wayfarer);Assert.IsTrue(highland);
            for(int page=pages-1;page>0;page--)
            {yield return Click(ButtonCenter(FindButton("PREVIOUS")));Assert.IsNotNull(FindButton("NEXT "+page+"/"+pages));}
            yield return Click(ButtonCenter(CivilizationButton("france")));Assert.AreEqual("france",game.PlayerCivilization);
        }
        [UnityTest] public IEnumerator FrenchTownProducesCoureurForItsActualFoodCost()
        {
            yield return PrepareCivilization("france");var worker=game.World.WorkerDefinition(0);Assert.AreEqual("coureur",worker.id);
            Assert.IsTrue(game.World.Entities.Where(e=>e.owner==0&&e.Worker).All(e=>e.def.id=="coureur"));
            Assert.IsFalse(Actions().Any(t=>t.StartsWith(game.Rules.Entity("villager").name+"\n")));
            var button=FindButton(worker.name+"\n");StringAssert.Contains("120F",button.name);float before=game.World.Players[0].resources.food;
            yield return Click(ButtonCenter(button));var job=Town().queue.Single();Assert.AreEqual("coureur",job.item);Assert.AreEqual(120,job.paid.food);Assert.AreEqual(before-120,game.World.Players[0].resources.food);
        }
        [UnityTest] public IEnumerator OttomanTogglePausesAndResumesActualFreeRecruitment()
        {
            yield return PrepareCivilization("ottoman");var town=Town();int initial=Workers();var resources=game.World.Players[0].resources;Tick(5);
            yield return Ready();yield return HoverSelectionDetails();Assert.IsTrue(HasText("Free Yörüks:"));Assert.IsTrue(HasText("Workers "+initial+"/"+game.World.WorkerLimit(0)));
            yield return Click(ButtonCenter(FindButton("AUTO YÖRÜKS: ON")));Assert.IsTrue(town.autoRecruitPaused);float elapsed=town.autoRecruitElapsed;
            Tick(game.World.AutoRecruitSeconds(0)+1);yield return Ready();yield return HoverSelectionDetails();Assert.AreEqual(initial,Workers());Assert.AreEqual(elapsed,town.autoRecruitElapsed,.001f);Assert.IsTrue(HasText("Paused by player"));
            yield return Click(ButtonCenter(FindButton("AUTO YÖRÜKS: OFF")));Assert.IsFalse(town.autoRecruitPaused);
            Tick(game.World.AutoRecruitSeconds(0)-elapsed+.2f);yield return Ready();Assert.AreEqual(initial+1,Workers());Assert.IsEmpty(town.queue);
            Assert.AreEqual(resources.food,game.World.Players[0].resources.food);Assert.AreEqual(resources.wood,game.World.Players[0].resources.wood);Assert.AreEqual(resources.coin,game.World.Players[0].resources.coin);
            Assert.AreEqual(1,game.World.Events.Count(e=>e.kind=="AutomaticWorkerProduced"&&e.player==0));
            Assert.IsFalse(Actions().Any(t=>t.StartsWith(game.World.WorkerDefinition(0).name+"\n")),"Automatic recruitment must not expose a misleading paid settler button");
        }
        [UnityTest] public IEnumerator TownButtonsPayForLevyAndCityDefenseUnlocksTheSecondMuster()
        {
            yield return PrepareCivilization("ottoman");
            var world=game.World;var town=Town();var player=world.Players[0];
            player.resources=new Cost(2000,2000,2000);
            SpawnHere("house",0,site+Vector2.left*3);
            SpawnHere("house",0,site+Vector2.right*3);
            player.shipmentTokens=1;player.deck.Clear();player.deck.Add(World.OttomanCityDefenseCard);
            game.Hud.InvalidateActions();yield return Ready();
            Assert.IsFalse(Actions().Any(name=>name.StartsWith("City Defense ×12")));
            yield return Click(ButtonCenter(FindButton("Levy ×6")));
            Assert.AreEqual(World.TownLevy,town.queue.Single().item);
            Assert.AreEqual(1850,player.resources.food);
            Assert.AreEqual(1850,player.resources.coin);
            Tick(5.2f);yield return Ready();
            Assert.AreEqual(6,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.Bashibozuk));

            game.Hud.ShowHomeCity();yield return Ready();
            yield return Click(ButtonCenter(FindButton("CITY DEFENSE  ·  AGE 1")));
            Assert.AreEqual(World.OttomanCityDefenseCard,player.shipments.Single().card);
            game.Hud.CloseModal();Tick(35.2f);yield return Ready();
            yield return Click(ButtonCenter(FindButton("City Defense ×12")));
            Assert.AreEqual(World.OttomanCityLevy,town.queue.Single().item);
            Assert.AreEqual(1450,player.resources.food);
            Assert.AreEqual(1450,player.resources.coin);
            Tick(5.2f);yield return Ready();
            Assert.AreEqual(18,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.Bashibozuk));
        }

        [UnityTest] public IEnumerator CoureurMeleeControlDoesNotOverlapDetailsOrLoseBuildAndRepair()
        {
            yield return PrepareCivilization("france");var worker=game.World.Entities.First(e=>e.owner==0&&e.Worker);game.Controls.Select(worker);yield return Ready();
            var mode=FindButton("MELEE MODE");var details=FindButton("DETAILS");Assert.IsFalse(ScreenBounds(mode).Overlaps(ScreenBounds(details)),"Melee and Details must have separate pointer hit regions");
            Assert.IsNotNull(FindButton("BUILD [B]"));Assert.IsNotNull(FindButton("REPAIR [R]"));yield return Click(ButtonCenter(mode));
            Assert.IsTrue(worker.forceMelee);Assert.IsFalse(game.Hud.ModalVisible);yield return Click(ButtonCenter(FindButton("DETAILS")));Assert.IsTrue(game.Hud.ModalVisible);
        }
        [UnityTest] public IEnumerator OttomanHousingBlockAppearsAndCannotAccumulateHiddenRecruits()
        {
            yield return PrepareCivilization("ottoman");var p=game.World.Players[0];var town=Town();
            while(p.usedPopulation<p.populationCap)SpawnHere("janissary",0,site+Vector2.right*8);
            var count=Workers();Tick(game.World.AutoRecruitSeconds(0)*2);yield return Ready();yield return HoverSelectionDetails();
            Assert.AreEqual("Need more housing",game.World.AutoRecruitReason(town));Assert.IsTrue(HasText("Need more housing"));Assert.AreEqual(count,Workers());Assert.AreEqual(0,town.autoRecruitElapsed,.001f);
            SpawnHere("house",0,site);Tick(.1f);yield return Ready();Assert.AreEqual("",game.World.AutoRecruitReason(town));Assert.Greater(town.autoRecruitElapsed,0);Assert.AreEqual(count,Workers());
        }
        [UnityTest] public IEnumerator OttomanWorkerLimitIsVisibleDespiteAvailableHousing()
        {
            yield return PrepareCivilization("ottoman");var limit=game.World.WorkerLimit(0);
            for(int i=0;i<3;i++)SpawnHere("house",0,site+new Vector2(i*8,0));
            while(Workers()<limit)SpawnHere("villager",0,site+Vector2.up*9);
            var town=Town();Assert.Greater(game.World.Players[0].populationCap,game.World.Players[0].usedPopulation);Tick(.2f);yield return Ready();yield return HoverSelectionDetails();
            StringAssert.Contains("limit reached",game.World.AutoRecruitReason(town));Assert.IsTrue(HasText("Workers "+limit+"/"+limit));Assert.IsTrue(HasText(game.World.AutoRecruitReason(town)));
        }
        [UnityTest] public IEnumerator MosqueResearchUpdatesDisplayedAutomaticCycle()
        {
            yield return PrepareCivilization("ottoman");game.World.Players[0].resources=new Cost(5000,5000,5000);var mosque=SpawnHere("mosque",0);
            var technology=game.Rules.techs.First(t=>t.building=="mosque"&&t.autoVillagerSecondsSaved>0&&string.IsNullOrEmpty(t.requires));
            float before=game.World.AutoRecruitSeconds(0);game.Controls.Select(mosque);yield return Ready();yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            var button=FindButton(technology.name+"\nRESEARCH");StringAssert.Contains("Yörük arrival −4s",button.GetComponent<FrontierHover>().message);yield return Click(ButtonCenter(button));
            Assert.AreEqual(technology.id,mosque.queue.Single().item);Tick(technology.time+.2f);Assert.IsTrue(game.World.Players[0].technologies.Contains(technology.id));
            yield return Press(Key.Escape);game.Controls.Select(Town());yield return Ready();yield return HoverSelectionDetails();var after=game.World.AutoRecruitSeconds(0);Assert.Less(after,before);Assert.IsTrue(HasText("/"+after.ToString("0.0")+"s"));
        }
        [UnityTest] public IEnumerator DutchSkirmisherUsesAgeTwoAndExcludedMusketeerIsAbsent()
        {
            yield return PrepareCivilization("river");game.World.Players[0].age=2;game.World.Players[0].resources=new Cost(5000,5000,5000);
            var barracks=SpawnHere("barracks",0);game.Controls.Select(barracks);yield return Ready();
            var skirmisher=FindButton(game.Rules.Entity("skirmisher").name+"\n");Assert.IsTrue(skirmisher.interactable);Assert.AreEqual(2,game.World.UnitAge(0,game.Rules.Entity("skirmisher")));
            Assert.IsFalse(Actions().Any(t=>t.StartsWith(game.Rules.Entity("musketeer").name+"\n")));yield return Click(ButtonCenter(skirmisher));Assert.AreEqual("skirmisher",barracks.queue.Single().item);
        }
        [UnityTest] public IEnumerator OttomanFoundryIsAvailableInAgeTwoButSpahiHasNoPaidProducer()
        {
            yield return PrepareCivilization("ottoman");game.World.Players[0].age=2;game.World.Players[0].resources=new Cost(5000,5000,5000);
            game.Controls.Select(game.World.Entities.First(e=>e.owner==0&&e.Worker));yield return Ready();yield return Press(Key.B);
            var building=FindButton(game.Rules.Entity("foundry").name);Assert.IsTrue(building.interactable);StringAssert.Contains("Age 2",building.GetComponent<FrontierHover>().message);
            yield return Press(Key.Escape);var foundry=SpawnHere("foundry",0);game.Controls.Select(foundry);yield return Ready();
            var gunner=FindButton("Abus Gunner\n");Assert.IsTrue(gunner.interactable);yield return Click(ButtonCenter(gunner));Assert.AreEqual("abus",foundry.queue.Single().item);
            var stable=SpawnHere("stable",0,site+Vector2.up*9);game.Controls.Select(stable);yield return Ready();Assert.IsFalse(Actions().Any(t=>t.StartsWith("Spahi")));
        }
    }
}
