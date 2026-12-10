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
    public sealed class CaliforniaStatehoodInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator GoldRushAndStatehoodShipWagonsThatDeployThroughNativeGroundClicks()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,5000,0,"Statehood input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var declare=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.CaliforniaRevolt,actors=new[]{town.id}});
            Assert.IsTrue(declare.accepted,declare.reason);
            world.Tick(15.1f);

            yield return ShipAndDeploy(World.CaliforniaGoldRush,World.CaliforniaProspector,"CALIFORNIA GOLD RUSH","OPEN GOLD MINE");
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.prospectedMine&&e.remaining==World.ProspectedGold));
            yield return ShipAndDeploy(World.CaliforniaStatehoodCard,World.CaliforniaCapitolWagon,"CALIFORNIA STATEHOOD","DEPLOY STATE CAPITOL");
            var capitol=world.Entities.Single(e=>e.Alive&&e.def.id==World.CaliforniaCapitol);
            Assert.IsTrue(capitol.wagonFoundation);
            world.Tick(51);
            Assert.IsTrue(capitol.Complete);
            Assert.AreEqual("",world.ProductionReason(0,capitol,World.CaliforniaTrail,true));

            game.Controls.Select(capitol);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
            var spies=FindButton("Spies");
            Assert.IsTrue(spies.interactable);
            var paid=world.ResearchCost(world.Rules.Tech(World.CaliforniaSpies),0);
            yield return Click(ButtonCenter(spies));
            Assert.AreEqual(World.CaliforniaSpies,capitol.queue.Single().item);
            Assert.AreEqual(paid,capitol.queue.Single().paid);
            world.Tick(1.1f);
            Assert.IsTrue(player.technologies.Contains(World.CaliforniaSpies));

            yield return Ready();
            var blockade=FindButton("Blockade");
            Assert.IsTrue(blockade.interactable);
            yield return Click(ButtonCenter(blockade));
            Assert.AreEqual(World.CaliforniaBlockade,capitol.queue.Single().item);
            world.Tick(1.1f);
            Assert.IsTrue(world.IsShipmentBlockaded(1));

            IEnumerator ShipAndDeploy(string card,string unit,string shipmentButton,string orderButton)
            {
                yield return Press(Key.H);
                yield return new WaitForSecondsRealtime(.28f);
                yield return Click(ButtonCenter(FindButton(shipmentButton)));
                Assert.IsTrue(player.shipments.Any(job=>job.card==card),"The Home City button must dispatch the shipment");
                world.Tick(world.Rules.Card(card).travel+.1f);
                yield return Press(Key.Escape);
                var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==unit);
                var location=Site(world,town,wagon);
                game.Controls.Select(wagon);
                game.Controls.Focus(location);
                yield return new WaitForSecondsRealtime(.25f);
                yield return Ready();
                var build=FindButton(orderButton);
                Assert.IsTrue(build.interactable,world.CaliforniaWagonDeploymentReason(0,location,wagon.id));
                yield return Click(ButtonCenter(build));

                var screen=ScreenPoint(location,world.SurfaceHeight(location,false));
                AssertWorldPoint(screen);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});
                yield return Ready();
                var preview=game.Controls.CaptureBuildPlacementPreview079();
                Assert.IsTrue(preview.Active&&preview.Valid,preview.Reason);
                yield return Click(screen);
                Assert.IsNotEmpty(wagon.orders,game.Notice);
                Assert.AreEqual(OrderKind.DeployCaliforniaWagon,wagon.orders.Single().kind);
                for(int i=0;i<260&&wagon.Alive;i++)world.Tick(.1f);
                Assert.IsFalse(wagon.Alive,wagon.status);
                yield return Ready();
            }
        }

        [UnityTest]
        public IEnumerator EnemyBlockadeDisablesTheHomeCityAndLabelsTheHeldShipment()
        {
            game.PlayerCivilization="france";
            game.OpponentCivilization=World.Mexico;
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            world.Players[1].age=4;
            world.Players[1].resources=new Cost(12000,12000,12000);
            world.AwardXp(1,4000,0,"Enemy Statehood input");
            world.AwardXp(0,1000,0,"Shipment input");
            var enemyTown=world.Entities.Single(e=>e.owner==1&&e.def.id=="town");
            var declaration=world.Issue(new GameCommand{player=1,kind=CommandKind.Revolution,
                choice=World.CaliforniaRevolt,actors=new[]{enemyTown.id}});
            Assert.IsTrue(declaration.accepted,declaration.reason);
            world.Tick(15.1f);
            var statehood=world.Issue(new GameCommand{player=1,kind=CommandKind.Ship,item=World.CaliforniaStatehoodCard});
            Assert.IsTrue(statehood.accepted,statehood.reason);
            world.Tick(world.Rules.Card(World.CaliforniaStatehoodCard).travel+.1f);
            var capitol=world.Spawn(World.CaliforniaCapitol,1,enemyTown.position+new Vector2(10,0));
            var cards=world.ActiveShipmentCards(0).Where(id=>world.ShipmentReason(0,id)==""&&
                world.Rules.Card(id).travel>=8).Take(2).Select(world.Rules.Card).ToArray();
            Assert.AreEqual(2,cards.Length);
            string cardButton(CardDef card)=>world.ShipmentName(0,card).ToUpperInvariant()+"  ·  AGE ";
            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton(cardButton(cards[0]))));
            Assert.AreEqual(cards[0].id,world.Players[0].shipments.Single().card);
            Assert.IsTrue(FindButton(cardButton(cards[1])).interactable);

            var research=world.Issue(new GameCommand{player=1,kind=CommandKind.Research,
                actors=new[]{capitol.id},item=World.CaliforniaBlockade});
            Assert.IsTrue(research.accepted,research.reason);
            world.Tick(1.1f);
            yield return Ready();
            Assert.IsFalse(FindButton(cardButton(cards[1])).interactable);
            var labels=session.GetComponentsInChildren<Text>().Where(t=>t.isActiveAndEnabled).Select(t=>t.text);
            Assert.IsTrue(labels.Any(label=>label.Contains("BLOCKADED")));
            Assert.IsTrue(labels.Any(label=>label.Contains(World.BlockadeShipmentReason)));
        }

        [UnityTest]
        public IEnumerator StateCapitolTrainsAndDeploysTradingAndOutpostWagonsThroughTheHud()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            world.Players[0].age=4;
            world.Players[0].resources=new Cost(12000,12000,12000);
            world.AwardXp(0,4000,0,"Utility Wagon input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var revolt=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.CaliforniaRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolt.accepted,revolt.reason);
            world.Tick(15.1f);
            var statehood=world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.CaliforniaStatehoodCard});
            Assert.IsTrue(statehood.accepted,statehood.reason);
            world.Tick(world.Rules.Card(World.CaliforniaStatehoodCard).travel+.1f);
            var capitol=world.Spawn(World.CaliforniaCapitol,0,town.position+new Vector2(8,4));
            var socket=world.TradeSockets.Select(site=>world.Get(site.entity)).OrderBy(site=>(site.position-town.position).sqrMagnitude)
                .First(site=>
                {
                    world.Fog.Reveal(0,site.position,12);
                    return world.CanBuild(0,"trade_post",site.position)=="";
                });
            yield return Deploy(World.CaliforniaTradingPostWagon,"Trading Post Wagon","DEPLOY TRADING POST",socket.position);
            Assert.IsTrue(world.TradingPostAt(socket.id)?.wagonFoundation==true);
            yield return Deploy(World.CaliforniaOutpostWagon,"Outpost Wagon","DEPLOY WATCHTOWER",null);
            Assert.IsTrue(world.Entities.Any(e=>e.owner==0&&e.def.id=="tower"&&e.wagonFoundation));

            IEnumerator Deploy(string unit,string trainButton,string buildButton,Vector2? fixedSite)
            {
                game.Controls.Select(capitol);
                yield return Ready();
                yield return Click(ButtonCenter(FindButton(trainButton)));
                Assert.AreEqual(unit,capitol.queue.Single().item);
                world.Tick(10.1f);
                var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==unit);
                var location=fixedSite??Site(world,town,wagon);
                if(fixedSite.HasValue)world.Fog.Reveal(0,location,12);
                game.Controls.Select(wagon);
                game.Controls.Focus(location);
                yield return new WaitForSecondsRealtime(.25f);
                yield return Ready();
                yield return Click(ButtonCenter(FindButton(buildButton)));
                var screen=ScreenPoint(location,world.SurfaceHeight(location,false));
                AssertWorldPoint(screen);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});
                yield return Ready();
                var preview=game.Controls.CaptureBuildPlacementPreview079();
                Assert.IsTrue(preview.Active&&preview.Valid,preview.Reason);
                yield return Click(screen);
                Assert.AreEqual(OrderKind.DeployCaliforniaWagon,wagon.orders.Single().kind);
                for(int i=0;i<650&&wagon.Alive;i++)world.Tick(.1f);
                Assert.IsFalse(wagon.Alive,wagon.status);
                yield return Ready();
            }
        }

        internal static Vector2 Site(World world,EntityState town,EntityState wagon)
        {
            world.Fog.Reveal(0,town.position,24);
            string project=World.CaliforniaWagonProject(wagon.def.id);
            for(int radius=8;radius<=18;radius+=2)for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.PI/8;
                var point=world.BuildPoint(0,project,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius);
                if(world.CaliforniaWagonDeploymentReason(0,point,wagon.id)=="")return point;
            }
            throw new AssertionException("Could not find a legal "+project+" site");
        }
    }
}
