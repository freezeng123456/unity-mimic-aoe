using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class HausaHomeAllianceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator AdvanceWithHausaTrainBuildersAndDeployAWatchtowerFromAShipment()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;
            var owner=world.Players[0];
            owner.age=2;owner.influence=2200;owner.resources=new Cost(2600,2600,2600);
            owner.deck.Clear();owner.deck.Add("wood_supply_2");owner.shipmentTokens=2;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            float startingWood=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id=="crate_wood").Sum(e=>e.remaining);
            var campus=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(11,4));

            game.Controls.Select(town);yield return Ready();
            yield return ClickAction("ADVANCE AGE");
            yield return ClickAction("MORE ALLIANCES");
            yield return ClickAction("HAUSA ALLIANCE");
            world.Tick(town.queue.Single().duration+.1f);world.Tick(.2f);
            Assert.IsTrue(world.HasHausaHomeAlliance(0));
            Assert.AreEqual(startingWood+700,world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id=="crate_wood").Sum(e=>e.remaining));
            yield return Ready();
            yield return ClickAction("Hausa Builder");
            Assert.AreEqual(200,town.queue.Single().paidInfluence);
            world.Tick(2.6f);yield return Ready();
            var paidBuilder=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaBuilder);
            Assert.IsFalse(world.CanConstruct(paidBuilder,"tower"));

            game.Controls.Select(campus);yield return Ready();
            // Exercise a command refresh on the same frame as the click.
            game.Hud.InvalidateActions();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
            Assert.IsFalse(session.GetComponentsInChildren<UnityEngine.UI.Button>().Any(button=>
                button.name.StartsWith("British Artillery Engineers")||button.name.StartsWith("British Army")||button.name=="NEXT"),
                "An unavailable alliance must not displace existing University choices.");
            yield return ClickAction("Kano Chronicle\nRESEARCH");
            Assert.AreEqual(600,campus.queue.Single().paidInfluence);
            world.Tick(5.1f);yield return Ready();
            yield return ClickAction("Arewa\nRESEARCH");
            Assert.AreEqual(250,campus.queue.Single().paidInfluence);
            world.Tick(5.1f);yield return Ready();
            Assert.IsTrue(world.CanConstruct(paidBuilder,"tower"));

            game.Hud.ShowHomeCity();yield return Ready();
            yield return ClickAction("WOOD CONVOY 2");
            Assert.IsTrue(owner.shipments.Single().kanoBuilder);
            world.Tick(world.Rules.Card("wood_supply_2").travel+.1f);
            for(int i=0;i<4;i++)world.Tick(.1f);
            var delivered=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaBuilder&&e.id!=paidBuilder.id);
            yield return Press(Key.Escape);

            var point=FindSite(world,town,delivered);
            game.Controls.Select(delivered);game.Controls.Focus(point);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            yield return ClickAction("DEPLOY WATCHTOWER");
            var screen=ScreenPoint(point,world.SurfaceHeight(point,false));
            AssertWorldPoint(screen);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});yield return Ready();
            Assert.IsTrue(game.Controls.CaptureBuildPlacementPreview079().Valid);
            yield return Click(screen);
            Assert.AreEqual(OrderKind.DeployAlliance,delivered.orders.Single().kind);
            for(int i=0;i<280&&delivered.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(delivered.Alive,delivered.status);
            var foundation=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="tower");
            world.Tick(foundation.def.time+.2f);
            Assert.IsTrue(foundation.Complete);
            Assert.AreEqual(default(Cost),foundation.paidConstruction);
        }

        private IEnumerator ClickAction(string prefix)
        {
            var buttons=session.GetComponentsInChildren<UnityEngine.UI.Button>();
            var button=buttons.SingleOrDefault(candidate=>candidate.name.StartsWith(prefix));
            Assert.IsNotNull(button,$"{prefix} was not visible. Research open: {game.Hud.IsResearchPaletteOpen}. Commands: "+
                string.Join(", ",buttons.Select(candidate=>candidate.name.Replace('\n',' '))));
            Assert.IsTrue(button.interactable,prefix);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=ButtonCenter(button)});
            yield return Ready();
            yield return Click(ButtonCenter(FindButton(prefix)));
        }

        private static Vector2 FindSite(World world,EntityState town,EntityState builder)
        {
            world.Fog.Reveal(0,town.position,24);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float angle=sector*Mathf.PI/8;
                var point=world.BuildPoint(0,"tower",town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(8+ring*2));
                if(world.AllianceBuilderDeploymentReason(0,point,builder.id,"tower")=="")return point;
            }
            throw new AssertionException("No clear Watchtower site");
        }
    }
}
