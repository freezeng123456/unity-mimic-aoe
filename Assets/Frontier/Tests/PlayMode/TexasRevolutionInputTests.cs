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
    public sealed class TexasRevolutionInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator OpeningDeckEditorPreviewsTexasAndSierraWithoutChangingTheDraft()
        {
            game.ReturnToMenu();
            game.SetRosterCivilization(0,World.Mexico);
            game.Hud.ShowMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            string[] opening=game.SelectedDeck.ToArray();

            yield return Click(ButtonCenter(FindButton("EDIT DECK")));
            yield return Click(ButtonCenter(FindButton("REVOLUTION DECKS")));
            yield return Click(ButtonCenter(FindButton("TEXAS · AGE 4")));
            var texas=game.Rules.revolutions.Single(route=>route.id==World.TexasRevolt);
            CollectionAssert.AreEquivalent(texas.cards,PreviewedCards());
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(label=>label.text.Contains("24 settlers")));
            Assert.IsFalse(session.GetComponentsInChildren<Button>().Any(button=>button.name.StartsWith("[ADD]")));
            CollectionAssert.AreEqual(opening,game.SelectedDeck);

            yield return Press(Key.Escape);
            yield return Click(ButtonCenter(FindButton("SIERRA COUNCIL · AGE 2")));
            var sierra=game.Rules.regionalRevolts.Single(route=>route.id=="mx_sierra_council");
            CollectionAssert.AreEquivalent(sierra.cards,PreviewedCards());
            yield return Click(ButtonCenter(FindButton("BACK TO REVOLUTIONS")));
            yield return Click(ButtonCenter(FindButton("BACK TO DECK")));
            CollectionAssert.AreEqual(opening,game.SelectedDeck);
            Assert.IsTrue(FindButton("REVOLUTION DECKS").isActiveAndEnabled);
            TestContext.WriteLine($"TEXAS_DECK_PREVIEW permanent={texas.cards.Length} regional={sierra.cards.Length} opening={opening.Length}");

            string[] PreviewedCards()=>session.GetComponentsInChildren<RectTransform>()
                .Where(card=>card.name.StartsWith("Preview "))
                .Select(card=>card.name.Substring("Preview ".Length)).ToArray();
        }

        [UnityTest]
        public IEnumerator TexasNavyShipsAnIroncladAndAimsAtAShoreBuildingThroughTheHud()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.SelectedMap=MapTopology.River;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,3000,0,"Texas Navy input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            for(int i=0;i<2;i++)world.Spawn("house",0,town.position+new Vector2(-9,-12+i*7));
            var dock=world.Spawn("dock",0,new Vector2(55,28));
            var revolt=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolt.accepted,revolt.reason);
            world.Tick(15.1f);

            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("TEXAS NAVY")));
            Assert.AreEqual(World.TexasNavyCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasNavyCard).travel+.1f);
            yield return Press(Key.Escape);
            game.Controls.Select(dock);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            yield return Click(ButtonCenter(FindButton("Imperial Floating Batteries")));
            Assert.AreEqual(World.TexasImperialIronclads,dock.queue.Single().item);
            Assert.AreEqual(default(Cost),dock.queue.Single().paid);
            world.Tick(60.1f);

            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("1 IRONCLAD  ·  AGE")));
            Assert.AreEqual(World.TexasIroncladCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasIroncladCard).travel+.1f);
            yield return Press(Key.Escape);
            var ship=world.Entities.Single(e=>e.Alive&&e.def.id==World.TexasIronclad);
            Assert.IsTrue(world.IsWater(ship.position));
            Assert.AreEqual(2175,ship.hp,.01f);
            var target=world.Spawn("tower",1,new Vector2(88,32));
            game.Controls.RestoreCamera(target.position,14);
            world.Fog.Reveal(0,target.position,15);
            game.Controls.Select(ship);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("COASTAL BOMBARDMENT")));
            yield return new WaitForSecondsRealtime(.25f);
            var point=ScreenPoint(target.position,world.SurfaceHeight(target.position,false));
            AssertWorldPoint(point);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
            yield return Ready();
            Assert.IsTrue(game.Controls.TryIroncladBombardAim(out Vector2 aim));
            Assert.AreEqual(target.position,aim);
            yield return Click(point);
            Assert.IsFalse(game.Controls.IroncladBombardMode);
            Assert.AreEqual(target.id,world.Projectiles.Single(p=>p.ironcladBombard).target);
            Assert.IsFalse(FindButton("COASTAL BOMBARDMENT").interactable);
            world.Tick(2.1f);
            Assert.AreEqual(world.MaxHp(target)-600,target.hp,.01f);
        }

        [UnityTest]
        public IEnumerator PairedFleetCardDeliversBothShipsAndSteamerRecruitsFromTheHud()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.SelectedMap=MapTopology.River;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,3000,0,"Texas fleet input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            for(int i=0;i<3;i++)world.Spawn("house",0,town.position+new Vector2(-9,-12+i*7));
            world.Spawn("dock",0,new Vector2(55,28));
            var revolt=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolt.accepted,revolt.reason);
            world.Tick(15.1f);

            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            var card=FindButton("1 IRONCLAD + 1 STEAMER");
            Assert.IsTrue(card.name.Contains("10 population"));
            Assert.IsTrue(card.GetComponentsInChildren<Text>().Any(label=>label.text=="2 SHIPS"));
            yield return Click(ButtonCenter(card));
            Assert.AreEqual(World.TexasDualFleetCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasDualFleetCard).travel+.1f);
            yield return Press(Key.Escape);
            var ship=world.Entities.Single(e=>e.Alive&&e.def.id==World.TexasSteamer);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.def.id==World.TexasIronclad));
            ship.position=new Vector2(61.8f,34);
            world.Fog.Tick(world.Entities);
            game.Controls.Select(ship);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("RECRUIT TROOPS")));
            var regular=FindButton(world.Rules.Entity(World.TexasRegular).name+" ×");
            Assert.IsTrue(regular.interactable,regular.name);
            yield return Click(ButtonCenter(regular));
            Assert.AreEqual(World.TexasRegular,ship.queue.Single().item);
            world.Tick(world.Rules.Entity(World.TexasRegular).time+.1f);
            var recruit=world.Entities.Single(e=>e.owner==0&&e.def.id==World.TexasRegular);
            Assert.IsFalse(world.IsWater(recruit.position));
        }

        [UnityTest]
        public IEnumerator RobberBaronsAndFortifiedHaciendasUseTheNativeEconomicCommands()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,3000,0,"Texas economy input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var revolt=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolt.accepted,revolt.reason);
            world.Tick(15.1f);
            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("FORTIFIED HACIENDAS")));
            Assert.AreEqual(World.TexasFortifiedHaciendasCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasFortifiedHaciendasCard).travel+.1f);
            yield return Press(Key.Escape);
            var estateWagon=world.Entities.Single(e=>e.Alive&&e.def.id==World.TexasHaciendaWagon);
            game.Controls.Select(estateWagon);
            yield return Ready();
            Assert.IsTrue(FindButton("DEPLOY HACIENDA").interactable);

            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("ROBBER BARONS")));
            Assert.AreEqual(World.TexasRobberBaronsCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasRobberBaronsCard).travel+.1f);
            yield return Press(Key.Escape);
            var factoryWagon=world.Entities.Single(e=>e.Alive&&e.def.id=="factory_wagon");
            var site=Enumerable.Range(-11,23).SelectMany(y=>Enumerable.Range(-11,23)
                .Select(x=>town.position+new Vector2(x,y))).OrderBy(p=>(p-factoryWagon.position).sqrMagnitude)
                .First(p=>world.CanBuild(0,"factory",p)=="");
            game.Controls.RestoreCamera(site,14);
            game.Controls.Select(factoryWagon);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BUILD FACTORY")));
            var pointer=ScreenPoint(site);
            AssertWorldPoint(pointer);
            yield return Click(pointer);
            Assert.AreEqual(OrderKind.DeployFactory,factoryWagon.orders.Single().kind);
            for(int i=0;i<500&&factoryWagon.Alive;i++)world.Tick(.1f);
            var factory=world.Entities.Single(e=>e.Alive&&e.def.id=="factory");
            world.Tick(factory.def.time+.1f);
            Assert.IsTrue(factory.Complete);
            game.Controls.Select(factory);
            yield return Ready();
            Assert.IsFalse(session.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("ARTILLERY")));
            yield return Click(ButtonCenter(FindButton("COIN")));
            Assert.AreEqual("coin",factory.factoryMode);
        }

        [UnityTest]
        public IEnumerator GonzalesAndTheAlamoShipThroughTheHudAndDeliverAtTheBattleSites()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,4000,0,"Texas fortification input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(-9,-12+i*7));
            var fort=world.Spawn(World.IndependenceFort,0,town.position+new Vector2(16,17));
            world.Fog.Reveal(0,town.position,28);
            var line=Enumerable.Range(-8,17).Select(x=>town.position+new Vector2(x,13))
                .Select(point=>world.PreviewPalisadeLine(0,point,point)).First(preview=>preview.Valid);
            var wall=world.Spawn(line.Wall,0,line.Center(0));
            var revolt=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolt.accepted,revolt.reason);
            world.Tick(15.1f);

            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("GONZALES GUNS")));
            Assert.AreEqual(World.TexasGonzalesCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasGonzalesCard).travel+.1f);
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasNapoleonGun));
            Assert.IsTrue(world.Entities.Any(e=>e.def.id==World.TexasNapoleonGun&&Vector2.Distance(e.position,fort.position)<9));
            yield return Press(Key.Escape);

            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("THE ALAMO")));
            Assert.AreEqual(World.TexasAlamoCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasAlamoCard).travel+.1f);
            yield return Press(Key.Escape);
            Assert.AreEqual(16,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMinuteman));
            world.ApplyDamage(wall,10000,DamageKind.Siege,1);
            yield return Ready();
            Assert.AreEqual(17,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMinuteman));
            Assert.AreEqual(wall.id,world.Events.Last(e=>e.kind=="TexasAlamoMustered").entity);
        }

        [UnityTest]
        public IEnumerator TexasMarinesShipThroughTheHudAndShareLevyAvailability()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,3000,0,"Texas Marines input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var outpost=world.Spawn("tower",0,town.position+new Vector2(12,12));
            var fort=world.Spawn(World.IndependenceFort,0,town.position+new Vector2(0,17));
            var revolt=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolt.accepted,revolt.reason);
            world.Tick(15.1f);
            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("TEXAS MARINES")));
            Assert.AreEqual(World.TexasMarinesCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasMarinesCard).travel+.1f);
            yield return Press(Key.Escape);

            game.Controls.Select(outpost);
            yield return Ready();
            var muster=FindButton("Levy Marines");
            Assert.IsTrue(muster.interactable);
            yield return Click(ButtonCenter(muster));
            Assert.AreEqual(World.TexasLevy,outpost.queue.Single().item);
            world.Tick(5.1f);
            Assert.AreEqual(6,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.TexasMarine));

            game.Controls.Select(fort);
            yield return Ready();
            Assert.IsFalse(FindButton("Levy Marines").interactable);
            world.Tick(World.TexasLevyCooldown+.1f);
            yield return Ready();
            Assert.IsTrue(FindButton("Levy Marines").interactable);
        }

        [UnityTest]
        public IEnumerator TexasStatehoodShipsAndDeploysTheCapitolAndResearchesSantaFeThroughTheHud()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,3000,0,"Texas Statehood input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var revolt=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolt.accepted,revolt.reason);
            world.Tick(15.1f);

            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("TEXAS STATEHOOD")));
            Assert.AreEqual(World.TexasStatehoodCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasStatehoodCard).travel+.1f);
            yield return Press(Key.Escape);
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.CaliforniaCapitolWagon);
            var site=CaliforniaStatehoodInputTests.Site(world,town,wagon);
            game.Controls.Select(wagon);
            game.Controls.Focus(site);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("DEPLOY STATE CAPITOL")));
            var screen=ScreenPoint(site,world.SurfaceHeight(site,false));
            AssertWorldPoint(screen);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});
            yield return Ready();
            var preview=game.Controls.CaptureBuildPlacementPreview079();
            Assert.IsTrue(preview.Active&&preview.Valid,preview.Reason);
            yield return Click(screen);
            Assert.AreEqual(OrderKind.DeployCaliforniaWagon,wagon.orders.Single().kind);
            for(int i=0;i<400&&wagon.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(wagon.Alive,wagon.status);
            world.Tick(world.Rules.Entity(World.CaliforniaCapitol).time+.1f);
            var capitol=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.CaliforniaCapitol);
            Assert.IsTrue(capitol.Complete);

            game.Controls.Select(capitol);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            Assert.IsTrue(FindButton("Blockade").interactable);
            Assert.IsTrue(FindButton("Spies").interactable);
            Assert.IsFalse(session.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Mountain State Gold Rush")));
            var trail=FindButton("Santa Fe Trail");
            Assert.IsTrue(trail.interactable);
            yield return Click(ButtonCenter(trail));
            Assert.AreEqual(new Cost(0,1000,0),capitol.queue.Single().paid);
            world.Tick(10.1f);
            Assert.AreEqual(new Cost(0,150,0),world.UnitCost(0,world.Rules.Entity(World.CaliforniaTradingPostWagon)));
            Assert.IsTrue(world.WorkerSourcesClosed(0));

            yield return Ready();
            Assert.IsFalse(FindButton("Brigadier General").interactable);
            yield return Click(ButtonCenter(FindButton("Cadets")));
            Assert.AreEqual(World.TexasCadets,capitol.queue.Single().item);
            world.Tick(30.1f);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Brigadier General")));
            Assert.AreEqual(World.TexasBrigadier,capitol.queue.Single().item);
            world.Tick(30.1f);
            var commander=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.TexasGeneral);
            Assert.AreEqual(2500,world.MaxHp(commander));
        }

        [UnityTest]
        public IEnumerator TheTexasGeneralPlantsASelectableInspiringFlagWithNativeInput()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            world.Players[0].age=4;
            world.Players[0].resources=new Cost(6500,6500,6500);
            world.AwardXp(0,3000,0,"Texas flag shipment input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            int scout=world.Entities.Single(e=>e.owner==0&&e.def.id==World.MexicanSurveyor).id;
            var revolt=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolt.accepted,revolt.reason);
            world.Tick(15.1f);
            var commander=world.Get(scout);
            Assert.AreEqual(World.TexasGeneral,commander.def.id);
            world.Fog.Reveal(0,commander.position,21);
            var site=Enumerable.Range(0,160).Select(i=>
            {
                float angle=(i%32)*Mathf.PI/16;
                return commander.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(7+i/32*2);
            }).First(p=>world.TexasFlagTargetReason(0,commander,p)=="");
            game.Controls.Select(commander);
            game.Controls.Focus(site);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("PLANT INSPIRING FLAG")));
            Assert.IsTrue(game.Controls.TexasFlagMode);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Ready();
            var screen=ScreenPoint(site,world.SurfaceHeight(site,false));
            AssertWorldPoint(screen);
            var ground=game.Controls.GroundPoint(screen);
            Assert.AreEqual("",world.TexasFlagTargetReason(0,commander,ground));
            yield return Click(screen);
            Assert.IsFalse(game.Controls.TexasFlagMode,game.Notice);
            var flag=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.TexasInspiringFlag);
            Assert.That(Vector2.Distance(site,flag.position),Is.LessThan(1f));
            Assert.IsFalse(FindButton("PLANT INSPIRING FLAG").interactable);
            game.Controls.Select(flag);
            yield return Ready();
            var ring=session.GetComponentsInChildren<LineRenderer>().Single(r=>r.name=="Inspiring Flag support radius");
            Assert.That(Vector3.Distance(ring.GetPosition(0),new Vector3(flag.position.x,ring.GetPosition(0).y,flag.position.y)),
                Is.EqualTo(World.TexasFlagRadius).Within(.05f));
            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("LAND OF BURNET")));
            Assert.AreEqual(World.TexasBurnetCard,world.Players[0].shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasBurnetCard).travel+.1f);
            yield return Press(Key.Escape);
            game.Controls.Select(flag);
            yield return Ready();
            Assert.That(Vector3.Distance(ring.GetPosition(0),new Vector3(flag.position.x,ring.GetPosition(0).y,flag.position.y)),
                Is.EqualTo(World.TexasBurnetRadius).Within(.05f));
        }

        [UnityTest]
        public IEnumerator TheTexasGeneralAutomaticallyStrikesFromAnAttackMove()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            world.Players[0].age=4;
            world.Players[0].resources=new Cost(6500,6500,6500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var revolt=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolt.accepted,revolt.reason);
            world.Tick(15.1f);
            var general=world.Entities.Single(e=>e.owner==0&&e.def.id==World.TexasGeneral);
            general.position=world.Navigation.NearestWalkable(new Vector2(56,86),general.def.radius);
            var target=world.Spawn("pike",1,general.position+new Vector2(2.8f,0));
            world.Spawn(world.WorkerDefinition(1).id,1,target.position+new Vector2(0,1.5f));
            world.Fog.Reveal(0,target.position,17);
            game.Controls.Select(general);
            game.Controls.Focus(target.position);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Ready();
            yield return Press(Key.A);
            Assert.IsTrue(game.Controls.AttackMode);
            var screen=ScreenPoint(target.position,world.SurfaceHeight(target.position,false));
            AssertWorldPoint(screen);
            yield return Click(screen);
            Assert.IsTrue(general.orders.Single().kind is OrderKind.Attack or OrderKind.AttackMove);
            for(int i=0;i<45&&!world.Events.Any(e=>e.kind=="TexasSaberStrike");i++)world.Tick(.1f);
            Assert.That(world.Events.Count(e=>e.kind=="TexasSaberStrike"&&e.entity==general.id),Is.EqualTo(1));
            Assert.Greater(world.TexasSaberCooldownRemaining(general),0);
        }

        [UnityTest]
        public IEnumerator MexicoDeclaresTexasAndChoosesAFortCompanyThroughNativeInput()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6000,6000,6000);
            world.AwardXp(0,3000,0,"Texas native test");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(-8,-9+i*6));

            game.Controls.Focus(town.position);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("INDUSTRIAL REVOLT")));
            yield return Click(ButtonCenter(FindButton("TEXAS REVOLT")));
            yield return Click(ButtonCenter(FindButton("DECLARE TEXAS")));
            Assert.AreEqual(World.TexasRevolt,town.queue.Single().item);
            Assert.AreEqual(new Cost(1000,1000,1000),town.queue.Single().paid);
            world.Tick(15.1f);
            Assert.IsTrue(world.HasTexasRevolt(0));
            Assert.That(world.Entities,Has.Some.Matches<EntityState>(e=>e.owner==0&&e.Alive&&e.def.id==World.TexasVolunteer));
            yield return Ready();
            Assert.IsFalse(FindButton("ADVANCE AGE").interactable);

            game.Hud.ShowHomeCity();
            yield return Ready();
            var charter=FindButton("SETTLEMENT CHARTER");
            Assert.IsTrue(charter.GetComponentsInChildren<Text>().Any(label=>label.text=="×5"));
            world.Spawn("house",0,town.position+new Vector2(-8,15));
            yield return Ready();
            Assert.IsTrue(charter.GetComponentsInChildren<Text>().Any(label=>label.text=="×6"));
            yield return Click(ButtonCenter(charter));
            Assert.AreEqual(World.TexasSettlementCard,player.shipments.Single().card);
            int settlers=player.shipments.Single().quotedUnits;
            world.Tick(world.Rules.Card(World.TexasSettlementCard).travel+.1f);
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt,player.politicalPhase);
            Assert.AreEqual(settlers,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id=="villager"));

            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("FRONTIER FORTS")));
            Assert.AreEqual(World.TexasFortCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasFortCard).travel+.1f);
            Assert.IsTrue(world.HasTexasFortDrill(0));
            game.Hud.CloseModal();
            var site=world.Navigation.NearestWalkable(town.position+new Vector2(16,10),3);
            var fort=world.Spawn(World.IndependenceFort,0,site);
            game.Controls.Focus(fort.position);
            game.Controls.Select(fort);
            yield return Ready();
            yield return new WaitForSecondsRealtime(.24f);
            yield return Click(ButtonCenter(FindButton("FORT MUSTER")));
            yield return Click(ButtonCenter(FindButton("Texas Regular ×2")));
            Assert.AreEqual(World.TexasRegular,fort.texasMusterUnit);

            game.Controls.Select(town);
            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
            var musterTile=session.GetComponentsInChildren<Button>().Single(button=>button.name=="Production item"&&
                button.GetComponent<FrontierHover>().message.Contains("Texas Regular ×2"));
            StringAssert.Contains("78s",musterTile.GetComponent<FrontierHover>().message);
            yield return Click(ButtonCenter(musterTile));
            Assert.AreEqual(fort.id,game.Controls.FirstSelected?.id);

            var paid=world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{fort.id},item=World.TexasSharpshooter,count=1});
            Assert.IsTrue(paid.accepted,paid.reason);
            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
            StringAssert.Contains("Texas Regular ×2 · Paused for paid orders",musterTile.GetComponent<FrontierHover>().message);
            world.Tick(fort.queue.Single().duration+.1f);
            Assert.AreEqual(0,fort.texasMusterElapsed);
            world.Tick(World.TexasMusterSeconds(World.TexasRegular)+.1f);
            Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.TexasRegular));
            Assert.AreEqual(4,player.age);
            TestContext.WriteLine($"TEXAS_NATIVE settlers={settlers} fort={fort.id} regular_company=2 age={player.age}");
        }
    }
}
