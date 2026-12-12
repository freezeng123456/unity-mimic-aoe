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
    public sealed class ResearchPaletteUiTests : NativeInputFixture
    {
        private EntityState Market(int age=1)
        {
            var player=game.World.Players[0];player.civilization="coast";player.age=age;player.resources=new Cost(5000,5000,5000);
            return SpawnHere("market",0);
        }
        private IEnumerator Open(EntityState producer)
        {
            game.Controls.Select(producer);yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen);Assert.IsFalse(game.Hud.ModalVisible);
        }
        private Button Research(string technology)=>FindButton(game.Rules.Tech(technology).name+"\nRESEARCH");
        private string Tooltip(Button button)=>button.GetComponent<FrontierHover>().message;
        private Button[] Commands()=>session.GetComponentsInChildren<Button>().Where(b=>b.transform.parent.name=="Context actions").ToArray();
        private int Payments()=>game.World.Events.Count(e=>e.kind=="Payment"&&e.player==0);
        private static void EqualCost(Cost expected,Cost actual)
        {
            Assert.AreEqual(expected.food,actual.food,.001f,"food");
            Assert.AreEqual(expected.wood,actual.wood,.001f,"wood");
            Assert.AreEqual(expected.coin,actual.coin,.001f,"coin");
        }

        [UnityTest] public IEnumerator AgeFourTradePostPlacesPaidOrderFromItsOwnCommandBar()
        {
            var w=game.World;var p=w.Players[0];p.civilization="france";p.age=4;
            p.resources=new Cost(2000,2000,2000);p.technologies.Add("prosperity_france");
            var site=SpawnHere("trade_post",0);game.Controls.Select(site);yield return Ready();
            var order=w.CivicOrderFor(0);
            var button=Commands().Single(b=>Tooltip(b)?.Contains(order.description)==true);
            Assert.IsTrue(button.interactable);
            int before=Payments();yield return Click(ButtonCenter(button));
            Assert.AreEqual(order.id,site.queue.Single().item);
            Assert.AreEqual(before+1,Payments());
            Assert.IsFalse(game.Hud.IsResearchPaletteOpen);
        }

        [UnityTest] public IEnumerator TownOffersBothDevelopmentPathsThenLocksTheAlternative()
        {
            var w=game.World;var p=w.Players[0];p.age=3;p.resources=new Cost(2000,2000,2000);
            var town=w.Entities.First(e=>e.owner==0&&e.def.id=="town");
            var path=World.DevelopmentFor(p.civilization);
            yield return Open(town);
            Assert.IsTrue(Research(path.economy).interactable);
            Assert.IsTrue(Research(path.military).interactable);
            StringAssert.Contains("IV/V",Tooltip(Research(path.military)));
            yield return Click(ButtonCenter(Research(path.economy)));
            Assert.AreEqual(path.economy,town.queue.Single().item);
            w.Tick(37);
            game.Hud.InvalidateActions();yield return Ready();
            if(!game.Hud.IsResearchPaletteOpen)yield return Open(town);
            Assert.IsTrue(p.technologies.Contains(path.economy));
            Assert.IsFalse(Commands().Any(button=>button.name.StartsWith(game.Rules.Tech(path.military).name)));
        }

        [UnityTest] public IEnumerator ChurchReformsUnlockOnlyAfterTheGloriousRevolutionArrives()
        {
            var world=game.World;
            var player=world.Players[0];player.age=2;player.resources=new Cost(2500,1000,2000);player.shipmentTokens=1;
            player.deck.Clear();player.deck.AddRange(DeckLibrary.Preset(world.Rules,"coast","technology"));
            var church=SpawnHere("church",0);
            var bow=SpawnHere("longbow",0,site+Vector2.up*4);
            yield return Open(church);
            Assert.IsFalse(Research(World.RogersRangersTechnology).interactable);
            StringAssert.Contains("Glorious Revolution",Tooltip(Research(World.RogersRangersTechnology)));
            Assert.IsTrue(game.Hud.CloseResearchPalette());
            game.Hud.ShowHomeCity();yield return Ready();
            yield return Click(ButtonCenter(FindButton("THE GLORIOUS REVOLUTION  ·  AGE 2")));
            Assert.AreEqual(World.GloriousRevolutionCard,player.shipments.Single().card);
            game.Hud.CloseModal();
            yield return Open(church);
            Assert.IsFalse(Research(World.RogersRangersTechnology).interactable);
            world.Tick(game.Rules.Card(World.GloriousRevolutionCard).travel+.1f);
            game.Hud.InvalidateActions();yield return Ready();
            Assert.IsTrue(Research(World.RogersRangersTechnology).interactable);
            Assert.IsFalse(Research(World.QueensRangersTechnology).interactable);
            float food=player.resources.food;
            yield return Click(ButtonCenter(Research(World.RogersRangersTechnology)));
            Assert.AreEqual(World.RogersRangersTechnology,church.queue.Single().item);
            Assert.AreEqual(800,food-player.resources.food);
            world.Tick(world.Rules.Tech(World.RogersRangersTechnology).time+.1f);
            yield return Ready();
            Assert.AreEqual(World.BritishRanger,bow.def.id);
            Assert.IsFalse(world.CanTrainBritishRangers(0));
            Assert.AreEqual("Bow Patrol",world.ShipmentName(0,world.Rules.Card("coast_bow_patrol")));
        }

        [UnityTest] public IEnumerator PalaceIntrigueUpdatesTheMosqueHomeCityAndFusilierCommands()
        {
            var world=game.World;
            var player=world.Players[0];player.civilization="ottoman";player.age=3;
            player.resources=new Cost(4500,4500,4500);player.shipmentTokens=2;
            player.deck.Clear();player.deck.AddRange(DeckLibrary.Preset(world.Rules,"ottoman","military"));
            var mosque=SpawnHere("mosque",0);
            yield return Open(mosque);
            Assert.IsFalse(Research(World.NewOrderInfantryTechnology).interactable);
            StringAssert.Contains("Palace Intrigue",Tooltip(Research(World.NewOrderInfantryTechnology)));
            game.Hud.CloseResearchPalette();
            game.Hud.ShowHomeCity();yield return Ready();
            yield return Click(ButtonCenter(FindButton("PALACE INTRIGUE  ·  AGE 2")));
            for(int frame=0;frame<12&&!player.shipments.Any(job=>job.card==World.PalaceIntrigueCard);frame++)
                yield return null;
            Assert.IsTrue(player.shipments.Any(job=>job.card==World.PalaceIntrigueCard),game.Notice);
            world.Tick(world.Rules.Card(World.PalaceIntrigueCard).travel+.1f);
            yield return Ready();
            Assert.IsTrue(world.HasPalaceIntrigue(0));
            Assert.IsNotNull(FindButton("4 JANISSARIES  ·  AGE 2"));
            game.Hud.CloseModal();
            yield return Open(mosque);
            yield return Click(ButtonCenter(Research(World.NewOrderInfantryTechnology)));
            Assert.AreEqual(2200,mosque.queue.Single().paid.wood);
            game.Hud.CloseResearchPalette();
            game.Hud.ShowHomeCity();yield return Ready();
            world.Tick(world.Rules.Tech(World.NewOrderInfantryTechnology).time+.1f);
            yield return Ready();
            Assert.IsNotNull(FindButton("4 NIZAM FUSILIERS  ·  AGE 2"));
            game.Hud.CloseModal();
            var fusilier=SpawnHere(World.NizamFusilier,0,site+Vector2.up*8);
            game.Controls.Select(fusilier);yield return Ready();
            yield return Click(ButtonCenter(FindButton("FUSILIER STANCE · Volley")));
            Assert.AreEqual(NizamStance.Stagger,fusilier.nizamStance);
            yield return Click(ButtonCenter(FindButton("FUSILIER STANCE · Stagger")));
            Assert.AreEqual(NizamStance.Defend,fusilier.nizamStance);
            yield return Click(ButtonCenter(FindButton("SÜRAT ASSAULT")));
            Assert.IsTrue(world.NizamAssaultActive(fusilier));
            Assert.IsFalse(FindButton("SÜRAT ASSAULT").interactable);
            Assert.IsFalse(FindButton("FUSILIER STANCE").interactable);
        }

        [UnityTest] public IEnumerator OttomanMilitaryCardsUnlockFieldConstructionAndFoundryResearch()
        {
            var world=game.World;
            var player=world.Players[0];player.civilization="ottoman";player.age=3;
            player.resources=new Cost(5000,5000,5000);player.shipmentTokens=2;
            player.deck.Clear();player.deck.Add("card_"+World.DerbentlerTechnology);player.deck.Add("card_"+World.GrenadeLaunchersTechnology);
            var azap=SpawnHere("azap",0);
            var foundry=SpawnHere("foundry",0,site+Vector2.up*5);
            game.Controls.Select(azap);yield return Ready();
            Assert.IsFalse(Commands().Any(b=>b.name.StartsWith("BUILD [B]")));

            game.Hud.ShowHomeCity();yield return Ready();
            yield return Click(ButtonCenter(FindButton("DERBENTLER  ·  AGE 2")));
            yield return Click(ButtonCenter(FindButton("GRENADE LAUNCHERS  ·  AGE 3")));
            Assert.AreEqual(2,player.shipments.Count);
            game.Hud.CloseModal();world.Tick(35.2f);yield return Ready();
            if(player.shipments.Count>0){world.Tick(35.2f);yield return Ready();}

            game.Controls.Select(azap);yield return Ready();
            yield return Click(ButtonCenter(FindButton("BUILD [B]")));
            Assert.IsTrue(game.Hud.IsConstructionPaletteOpen);
            foreach(string building in new[]{"barracks","stable","foundry"})
                Assert.IsTrue(Commands().Any(b=>b.name.StartsWith(world.Rules.Entity(building).name)));
            Assert.IsFalse(Commands().Any(b=>b.name.StartsWith("Town Center")));
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(.25f);

            yield return Open(foundry);
            var research=Research(World.IncendiaryGrenadesTechnology);
            Assert.IsTrue(research.interactable);
            yield return Click(ButtonCenter(research));
            Assert.AreEqual(World.IncendiaryGrenadesTechnology,foundry.queue.Single().item);
            Assert.AreEqual(400,foundry.queue.Single().paid.wood);
            Assert.AreEqual(300,foundry.queue.Single().paid.coin);
        }

        [UnityTest] public IEnumerator CompactResearchLeavesTheFieldVisibleAndEscapeReturnsToBuildingCommands()
        {
            var market=Market();yield return Open(market);
            Assert.IsFalse(game.Hud.IsConstructionPaletteOpen);
            Assert.That(Commands().Length,Is.InRange(2,18));
            var research=Research("survival");var rect=(RectTransform)research.transform;
            Assert.LessOrEqual(rect.rect.width,48);Assert.LessOrEqual(rect.rect.height,48);
            Assert.IsFalse(research.GetComponentsInChildren<Text>().Single(t=>t.text==research.name).enabled,
                "The research name belongs in hover text rather than a large text tile");
            AssertWorldPoint(new Vector2(Screen.width*.5f,Screen.height*.5f));
            Assert.IsFalse(game.IsPaused);yield return Press(Key.Escape);
            Assert.IsFalse(game.Hud.IsResearchPaletteOpen);Assert.IsFalse(game.Hud.ModalVisible);Assert.IsFalse(game.IsPaused);
            Assert.IsNotNull(FindButton("TECHNOLOGIES"));
        }

        [UnityTest] public IEnumerator ChangingSelectedBuildingCancelsAHeldResearchClickAndClosesThePalette()
        {
            var market=Market();var other=SpawnHere("market",0,site+Vector2.up*14);yield return Open(market);
            var button=Research("survival");var staleClick=button.onClick;var point=ButtonCenter(button);
            var resources=game.World.Players[0].resources;int payments=Payments();
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));yield return Ready();
            game.Controls.Select(other);yield return Ready();
            Assert.IsFalse(game.Hud.IsResearchPaletteOpen);Assert.AreEqual(other.id,game.Controls.FirstSelected.id);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return Ready();
            staleClick.Invoke();yield return Ready();
            Assert.IsEmpty(market.queue);Assert.IsEmpty(other.queue);EqualCost(resources,game.World.Players[0].resources);
            Assert.AreEqual(payments,Payments());Assert.IsNotNull(FindButton("TECHNOLOGIES"));
            yield return Open(other);Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
            var worker=game.World.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            game.Controls.Select(worker);yield return Ready();yield return Press(Key.B);
            Assert.IsTrue(game.Hud.IsConstructionPaletteOpen);Assert.IsFalse(game.Hud.IsResearchPaletteOpen);
            yield return Open(other);Assert.IsFalse(game.Hud.IsConstructionPaletteOpen);
        }

        [UnityTest] public IEnumerator HeldResearchClickPaysOnceAndTheQueuedTechnologyRejectsRepeatedSubmission()
        {
            var market=Market();yield return Open(market);
            var technology=game.Rules.Tech("survival");var price=game.World.ResearchCost(technology);
            var resources=game.World.Players[0].resources;var spent=game.World.Players[0].spent;int payments=Payments();
            var expectedResources=new Cost(resources.food-price.food,resources.wood-price.wood,resources.coin-price.coin);
            var button=Research(technology.id);var staleClick=button.onClick;var point=ButtonCenter(button);
            StringAssert.Contains(technology.time.ToString("0.#")+"s research",Tooltip(button));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));yield return Ready();
            game.Hud.InvalidateActions();yield return Ready();
            Assert.AreSame(button,Research(technology.id),"A same-context refresh must retain a held research gesture");
            Assert.IsEmpty(market.queue);EqualCost(resources,game.World.Players[0].resources);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return Ready();
            var job=market.queue.Single();Assert.AreEqual("Research",job.kind);Assert.AreEqual(technology.id,job.item);
            EqualCost(price,job.paid);EqualCost(expectedResources,game.World.Players[0].resources);
            EqualCost(spent+price,game.World.Players[0].spent);Assert.AreEqual(payments+1,Payments());
            Assert.IsFalse(Research(technology.id).interactable);StringAssert.Contains("Already completed or queued",Tooltip(Research(technology.id)));
            yield return Click(ButtonCenter(Research(technology.id)));staleClick.Invoke();yield return Ready();
            Assert.AreEqual(1,market.queue.Count);Assert.AreEqual(payments+1,Payments());EqualCost(expectedResources,game.World.Players[0].resources);
            for(int i=0;i<Mathf.CeilToInt(technology.time/.1f)+2;i++)game.World.Tick(.1f);
            yield return Ready();Assert.IsEmpty(market.queue);Assert.IsTrue(game.World.Players[0].technologies.Contains(technology.id));
            Assert.IsFalse(Research(technology.id).interactable);StringAssert.Contains("Already completed or queued",Tooltip(Research(technology.id)));
        }

        [UnityTest] public IEnumerator DisabledResearchExplainsCostAgeAndPrerequisitesAndRefreshesWhenTheyChange()
        {
            var market=Market();var player=game.World.Players[0];player.resources=new Cost();yield return Open(market);
            var foraging=Research("survival");Assert.IsFalse(foraging.interactable);StringAssert.Contains("Need ",Tooltip(foraging));
            Assert.IsFalse(Research("steel").interactable);StringAssert.Contains("Requires age 2",Tooltip(Research("steel")));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=ButtonCenter(foraging)});yield return Ready();
            StringAssert.Contains("Need ",game.Hud.Help,"Disabled research still needs readable hover feedback");
            player.age=3;player.resources=new Cost(5000,5000,5000);game.Hud.InvalidateActions();yield return Ready();
            Assert.IsTrue(Research("survival").interactable);Assert.IsTrue(Research("steel").interactable);
            var crop=Research("crop_rotation");Assert.IsFalse(crop.interactable);
            StringAssert.Contains("Requires "+game.Rules.Tech("survival").name,Tooltip(crop));
            player.technologies.Add("survival");game.Hud.InvalidateActions();yield return Ready();
            Assert.IsTrue(Research("crop_rotation").interactable);Assert.IsFalse(Research("survival").interactable);
            Assert.IsFalse(Commands().Any(b=>b.name.StartsWith(game.Rules.Tech("bank_charter").name+"\n")),
                "Civilization-specific technology must stay outside another civilization's palette");
            player.resources=new Cost();game.Hud.InvalidateActions();yield return Ready();
            Assert.IsFalse(Research("crop_rotation").interactable);StringAssert.Contains("Need ",Tooltip(Research("crop_rotation")));
            Assert.IsEmpty(market.queue);Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
        }
    }
}
