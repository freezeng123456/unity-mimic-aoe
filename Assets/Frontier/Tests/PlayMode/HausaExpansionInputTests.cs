using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class HausaExpansionInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator ResearchBakwaiAndDeployTownWithMouse()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;var player=world.Players[0];
            player.age=2;player.influence=4000;player.resources=new Cost(600,410,800);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var campus=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(10,4));

            game.Controls.Select(campus);yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            Assert.IsFalse(FindButton("Banza Bakwai\nRESEARCH").interactable);
            yield return Click(ButtonCenter(FindButton("Hausa Bakwai\nRESEARCH")));
            for(int frame=0;frame<12&&campus.queue.Count==0;frame++)yield return null;
            Assert.AreEqual(500,campus.queue.Single().paidInfluence);
            world.Tick(world.Rules.Tech(World.HausaBakwai).time+.1f);yield return Ready();

            Assert.AreEqual(4,world.HausaTownLimit(0));
            yield return Click(ButtonCenter(FindButton("Banza Bakwai\nRESEARCH")));
            for(int frame=0;frame<12&&campus.queue.Count==0;frame++)yield return null;
            Assert.AreEqual(3000,campus.queue.Single().paidInfluence);
            world.Tick(world.Rules.Tech(World.BanzaBakwai).time+.1f);world.Tick(.1f);
            var builders=world.Entities.Where(unit=>unit.owner==0&&unit.def.id==World.KingdomBuilder).ToArray();
            Assert.AreEqual(3,builders.Length);
            Assert.AreEqual(7,world.UniversityLimit(0));

            var builder=builders[0];
            var point=Enumerable.Range(0,24).Select(index=>index*Mathf.PI/12).Select(angle=>
                world.BuildPoint(0,"town",town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*12))
                .First(candidate=>world.AllianceBuilderDeploymentReason(0,candidate,builder.id,"town")=="");
            game.Hud.CloseResearchPalette();
            game.Controls.Select(builder);game.Controls.RestoreCamera(point,16);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            Assert.IsNotNull(FindButton("DEPLOY PALACE"));
            Assert.IsNotNull(FindButton("DEPLOY UNIVERSITY"));
            yield return Click(ButtonCenter(FindButton("DEPLOY TOWN CENTER")));
            var pointer=ScreenPoint(point,world.SurfaceHeight(point));
            AssertWorldPoint(pointer);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});yield return Ready();
            var preview=game.Controls.CaptureBuildPlacementPreview079();
            Assert.IsTrue(preview.Valid,preview.Reason);
            StringAssert.Contains("no resource cost",preview.Label);
            var ordinary=player.resources;
            yield return Click(pointer);
            Assert.AreEqual(OrderKind.DeployAlliance,builder.orders.Single().kind,game.Notice);
            Assert.AreEqual(1,builder.orders.Single().target);
            for(int i=0;i<600&&builder.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(builder.Alive,builder.status);
            world.Tick(world.Rules.Entity("town").time+1);
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.Complete&&e.owner==0&&e.def.id=="town"));
            Assert.AreEqual(ordinary,player.resources);
        }
    }
}
