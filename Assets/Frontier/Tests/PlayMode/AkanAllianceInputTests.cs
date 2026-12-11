using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class AkanAllianceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator ChooseAkanRecruitFromTheEmbassyAndConvertFoodAtTheUniversity()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;var p=world.Players[0];
            p.age=2;p.influence=1000;p.resources=new Cost(2500,2500,2500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var campus=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(0,-10));
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("AKAN ALLIANCE")));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<6;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasAkanAlliance(0));
            Assert.AreEqual(6,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaAkanMusketeer));

            var builder=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.EmbassyBuilder);
            yield return Deploy(world,town,builder,World.NativeEmbassy,"DEPLOY NATIVE EMBASSY");
            var embassy=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.NativeEmbassy);
            world.Tick(embassy.def.time+.2f);
            Assert.IsTrue(embassy.Complete,embassy.status);
            game.Controls.Select(embassy);yield return Ready();
            yield return Click(ButtonCenter(FindButton("Akan Ankobia")));
            for(int i=0;i<12&&embassy.queue.Count==0;i++)yield return null;
            Assert.AreEqual(125,embassy.queue.Single().paidInfluence);
            Assert.AreEqual(World.HausaAkanMusketeer,embassy.queue.Single().item);

            world.Tick(world.Rules.Entity(World.HausaAkanMusketeer).time+.2f);
            Assert.AreEqual(7,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaAkanMusketeer));
            game.Controls.Select(campus);yield return Ready();
            yield return ClickResearchAction("TECHNOLOGIES");
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
            yield return ClickResearchAction("Akan Palm Oil Exports\nRESEARCH");
            for(int i=0;i<12&&campus.queue.Count==0;i++)yield return null;
            Assert.AreEqual(90,campus.queue.Single().paidInfluence);
            p.resources=new Cost(400,75,100);
            world.Tick(5.1f);
            Assert.AreEqual(new Cost(0,275,300),p.resources);

            yield return ClickResearchAction("Akan Gold Economy\nRESEARCH");
            for(int i=0;i<12&&campus.queue.Count==0;i++)yield return null;
            Assert.AreEqual(585,campus.queue.Single().paidInfluence);
            world.Tick(30.1f);world.Tick(.1f);
            var prospector=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.AkanProspector);
            yield return Deploy(world,town,prospector,"mine","OPEN GOLD MINE");
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.prospectedMine&&e.remaining==5000));
        }

        private IEnumerator ClickResearchAction(string label)
        {
            var button=FindButton(label);
            Assert.IsTrue(button.interactable,label);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=ButtonCenter(button)});
            yield return Ready();
            yield return Click(ButtonCenter(FindButton(label)));
        }

        private IEnumerator Deploy(World world,EntityState town,EntityState wagon,string project,string label)
        {
            var site=ClearSite(world,town,wagon,project);
            game.Controls.Select(wagon);game.Controls.Focus(site);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton(label)));
            var screen=ScreenPoint(site,world.SurfaceHeight(site,false));
            AssertWorldPoint(screen);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});
            yield return Ready();
            var preview=game.Controls.CaptureBuildPlacementPreview079();
            Assert.IsTrue(preview.Active&&preview.Valid,preview.Reason);
            yield return Click(screen);
            Assert.AreEqual(OrderKind.DeployAlliance,wagon.orders.Single().kind);
            for(int i=0;i<260&&wagon.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(wagon.Alive,wagon.status);
            yield return Ready();
        }

        private static Vector2 ClearSite(World world,EntityState town,EntityState wagon,string project)
        {
            world.Fog.Reveal(0,town.position,23);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float angle=sector*Mathf.PI/8;
                var point=world.BuildPoint(0,project,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(8+ring*2));
                if(world.AllianceBuilderDeploymentReason(0,point,wagon.id,project)=="")return point;
            }
            throw new AssertionException("No clear site for "+project);
        }
    }
}
