using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class MoroccanAllianceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator AdvanceFromTheTownCenterAndClickToDeployAndUseTheMosque()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;var owner=world.Players[0];
            owner.age=2;owner.resources=new Cost(3000,3000,3000);owner.influence=1800;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);yield return Ready();
            yield return ClickAction("ADVANCE AGE");
            yield return ClickAction("MORE ALLIANCES");
            yield return ClickAction("MOROCCAN ALLIANCE");
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<4;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasMoroccanAlliance(0));
            Assert.AreEqual(600,world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id==World.MoroccanBooks).Sum(e=>e.remaining));

            var wagon=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.MoroccanMosqueWagon);
            var point=FindMosqueSite(world,town,wagon);
            game.Controls.Select(wagon);game.Controls.Focus(point);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            yield return ClickAction("DEPLOY MOSQUE");
            var screen=ScreenPoint(point,world.SurfaceHeight(point,false));
            AssertWorldPoint(screen);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});yield return Ready();
            Assert.IsTrue(game.Controls.CaptureBuildPlacementPreview079().Valid);
            yield return Click(screen);
            Assert.AreEqual(OrderKind.DeployAlliance,wagon.orders.Single().kind);
            for(int i=0;i<300&&wagon.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(wagon.Alive,wagon.status);
            var mosque=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.HausaMosque);
            world.Tick(mosque.def.time+.2f);
            Assert.IsTrue(mosque.Complete);
            var art=ProceduralArt.BuildEntity(mosque,session.transform,World.Hausa,3);
            Assert.IsTrue(art.GetComponentsInChildren<MeshRenderer>().Length>3);
            game.Controls.Select(mosque);yield return Ready();
            yield return ClickAction("Imam");
            Assert.AreEqual(115,mosque.queue.Single().paid.food);
            world.Tick(30.1f);yield return Ready();
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id==World.MoroccanImam&&e.Healer));
            yield return ClickAction("TECHNOLOGIES");
            yield return ClickAction("Mission Fervor");
            Assert.AreEqual(225,mosque.queue.Single().paidInfluence);
        }

        private IEnumerator ClickAction(string prefix)
        {
            var button=FindButton(prefix);
            Assert.IsTrue(button.interactable,prefix);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=ButtonCenter(button)});
            yield return Ready();
            yield return Click(ButtonCenter(FindButton(prefix)));
        }

        private static Vector2 FindMosqueSite(World world,EntityState town,EntityState wagon)
        {
            world.Fog.Reveal(0,town.position,26);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float angle=sector*Mathf.PI/8;
                var point=world.BuildPoint(0,World.HausaMosque,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(8+ring*2));
                if(world.AllianceBuilderDeploymentReason(0,point,wagon.id,World.HausaMosque)=="")return point;
            }
            throw new AssertionException("No clear Mosque site");
        }
    }
}
