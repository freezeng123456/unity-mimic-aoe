using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class HausaBritishAllianceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator SelectBritishAllianceAndDeployItsArsenalThroughTheWorldMap()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;var owner=world.Players[0];
            owner.age=4;owner.resources=new Cost(6000,6000,6000);owner.influence=4000;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);yield return Ready();
            yield return ClickAction("ADVANCE AGE");
            yield return ClickAction("MORE ALLIANCES");
            yield return ClickAction("MORE ALLIANCES");
            yield return ClickAction("BRITISH ALLIANCE");
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasHausaBritishAlliance(0));
            Assert.AreEqual(1,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.HausaHeavyCannon));

            var wagon=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.HausaArsenalWagon);
            var point=FindArsenalSite(world,town,wagon);
            game.Controls.Select(wagon);game.Controls.Focus(point);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            yield return ClickAction("DEPLOY ARSENAL");
            var screen=ScreenPoint(point,world.SurfaceHeight(point,false));
            AssertWorldPoint(screen);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});yield return Ready();
            Assert.IsTrue(game.Controls.CaptureBuildPlacementPreview079().Valid);
            yield return Click(screen);
            Assert.AreEqual(OrderKind.DeployAlliance,wagon.orders.Single().kind);
            for(int i=0;i<300&&wagon.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(wagon.Alive,wagon.status);
            var arsenal=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.HausaArsenal);
            world.Tick(7);
            Assert.IsTrue(arsenal.Complete);
            game.Controls.Select(arsenal);yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
            yield return ClickAction("Infantry Breastplate");
            Assert.AreEqual(200,arsenal.queue.Single().paidInfluence);
            world.Tick(20.1f);
            Assert.IsTrue(owner.technologies.Contains(World.HausaInfantryBreastplate));

            var campus=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(12,-5));
            game.Controls.Select(campus);yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
            if(!session.GetComponentsInChildren<UnityEngine.UI.Button>()
                .Any(button=>button.name.StartsWith("British Artillery Engineers")))
                yield return ClickAction("NEXT");
            yield return ClickAction("British Artillery Engineers");
            Assert.AreEqual(1500,campus.queue.Single().paidInfluence);
            world.Tick(15.1f);
            Assert.IsTrue(owner.technologies.Contains(World.BritishArtilleryEngineers));
        }

        private IEnumerator ClickAction(string prefix)
        {
            var button=FindButton(prefix);
            Assert.IsTrue(button.interactable,prefix);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=ButtonCenter(button)});
            yield return Ready();
            yield return Click(ButtonCenter(FindButton(prefix)));
        }
        private static Vector2 FindArsenalSite(World world,EntityState town,EntityState wagon)
        {
            world.Fog.Reveal(0,town.position,26);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float angle=sector*Mathf.PI/8;
                var point=world.BuildPoint(0,World.HausaArsenal,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(8+ring*2));
                if(world.AllianceBuilderDeploymentReason(0,point,wagon.id,World.HausaArsenal)=="")return point;
            }
            throw new AssertionException("No clear Arsenal site");
        }
    }
}
