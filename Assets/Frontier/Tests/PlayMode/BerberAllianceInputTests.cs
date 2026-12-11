using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class BerberAllianceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator ChooseBerbersTrainNomadsAndOpenTheSaltMineWithMouseInput()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;
            var player=world.Players[0];
            player.age=2;player.influence=1500;player.resources=new Cost(2600,2600,2600);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var university=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(1,-11));
            world.Spawn("house",0,town.position+new Vector2(-12,-6));
            game.Controls.Select(town);yield return Ready();
            yield return ClickAction("ADVANCE AGE");
            yield return ClickAction("BERBER ALLIANCE");
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasBerberAlliance(0));
            Assert.AreEqual(4,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaBerberCamel));

            yield return Ready();
            yield return ClickAction("Berber Nomad");
            Assert.AreEqual(120,town.queue.Single().paidInfluence);
            world.Tick(35.1f);yield return Ready();
            var nomad=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.BerberNomad);
            var nomadModel=ProceduralArt.BuildEntity(nomad,session.transform,World.Hausa,3);
            Assert.IsNotEmpty(nomadModel.GetComponentsInChildren<SkinnedMeshRenderer>());
            yield return ClickAction("Berber Salt Camel");
            Assert.AreEqual(200,town.queue.Single().paid.wood);
            world.Tick(2.6f);yield return Ready();
            var camel=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.BerberSaltCamel);
            var model=ProceduralArt.BuildEntity(camel,session.transform,World.Hausa,3);
            var rig=model.GetComponent<UnitRig>();
            Assert.IsNotNull(rig.LeftHorseLeg);
            Assert.IsNotNull(rig.RightHorseLeg);
            Assert.IsNotNull(rig.RearLeftHorseLeg);
            Assert.IsNotNull(rig.RearRightHorseLeg);
            Assert.AreEqual(2,model.GetComponentsInChildren<Transform>().Count(t=>t.name=="Woven salt pannier"));

            var site=ClearSite(world,town,camel);
            game.Controls.Select(camel);game.Controls.Focus(site);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            yield return ClickAction("OPEN SALT MINE");
            var screen=ScreenPoint(site,world.SurfaceHeight(site,false));
            AssertWorldPoint(screen);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});yield return Ready();
            var preview=game.Controls.CaptureBuildPlacementPreview079();
            Assert.IsTrue(preview.Active&&preview.Valid,preview.Reason);
            yield return Click(screen);
            Assert.AreEqual(OrderKind.DeployAlliance,camel.orders.Single().kind);
            for(int i=0;i<280&&camel.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(camel.Alive,camel.status);
            var mine=world.Entities.Single(e=>e.Alive&&e.def.id==World.BerberSaltMine);
            Assert.AreEqual(10000,mine.remaining);

            game.Controls.Select(university);yield return Ready();
            yield return ClickAction("TECHNOLOGIES");
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
            yield return ClickAction("Berber Ghorfas\nRESEARCH");
            Assert.AreEqual(620,university.queue.Single().paidInfluence);
            world.Tick(50.1f);
            Assert.IsTrue(player.technologies.Contains(World.BerberGhorfas));
        }

        private IEnumerator ClickAction(string prefix)
        {
            var button=FindButton(prefix);
            Assert.IsTrue(button.interactable,prefix);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=ButtonCenter(button)});
            yield return Ready();
            yield return Click(ButtonCenter(FindButton(prefix)));
        }

        private static Vector2 ClearSite(World world,EntityState town,EntityState camel)
        {
            world.Fog.Reveal(0,town.position,23);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float a=sector*Mathf.PI/8;
                var point=world.BuildPoint(0,World.BerberSaltMine,town.position+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(8+ring*2));
                if(world.AllianceBuilderDeploymentReason(0,point,camel.id)=="")return point;
            }
            throw new AssertionException("No clear site for a Salt Mine");
        }
    }
}
