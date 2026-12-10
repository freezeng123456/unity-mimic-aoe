using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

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

        private static Vector2 Site(World world,EntityState town,EntityState wagon)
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
