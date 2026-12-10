using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem.LowLevel;

namespace Frontier.Tests
{
    public sealed class ScoutingCoordinationInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator AutoScoutShowsAndRemovesTheSelectedDestinationOnTheMinimap()
        {
            var world=game.World;
            var scout=SpawnHere("native_scout",0,site);
            game.Controls.Select(scout);
            yield return Ready();

            yield return Click(ButtonCenter(FindButton("AUTO SCOUT")));
            world.Tick();
            yield return Ready();
            Assert.AreEqual(OrderKind.Scout,scout.orders.Peek().kind);
            Assert.IsTrue(scout.orders.Peek().hasResolvedPoint);
            Vector2 goal=scout.orders.Peek().resolvedPoint;
            yield return new WaitForSecondsRealtime(.45f);
            int x=Mathf.RoundToInt(goal.x*2),y=Mathf.RoundToInt(goal.y*2);
            Color32 explorationMarker=new Color32(111,233,220,255);
            Assert.AreEqual(explorationMarker,(Color32)game.View.Minimap.GetPixel(x,y));

            yield return Click(ButtonCenter(FindButton("STOP SCOUTING")));
            yield return new WaitForSecondsRealtime(.45f);
            Assert.IsEmpty(scout.orders);
            Assert.AreNotEqual(explorationMarker,(Color32)game.View.Minimap.GetPixel(x,y));
        }
        [UnityTest]
        public IEnumerator NavalScoutButtonChartsWaterAndRightClickTransfersControl()
        {
            game.SelectedMap=MapTopology.Winding;
            game.StartMatch();
            var world=game.World;
            var gunboat=world.Rules.Entity("gunboat");
            var water=world.WaterNavigation.NearestWalkable(new Vector2(64,22),gunboat.radius);
            var boat=SpawnHere(gunboat.id,0,water);
            game.Controls.Select(boat);
            game.Controls.Focus(boat.position);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Ready();

            yield return Click(ButtonCenter(FindButton("AUTO SCOUT")));
            world.Tick();
            yield return Ready();
            Assert.AreEqual(OrderKind.Scout,boat.orders.Peek().kind);
            Vector2 leg=boat.orders.Peek().resolvedPoint;
            Assert.IsTrue(boat.orders.Peek().hasResolvedPoint);
            Assert.IsTrue(world.WaterNavigation.IsWalkable(leg,boat.def.radius));
            yield return new WaitForSecondsRealtime(.45f);
            int x=Mathf.RoundToInt(leg.x*2),y=Mathf.RoundToInt(leg.y*2);
            var marker=new Color32(111,233,220,255);
            Assert.AreEqual(marker,(Color32)game.View.Minimap.GetPixel(x,y));

            var destination=world.WaterNavigation.NearestWalkable(boat.position+Vector2.up*7,boat.def.radius);
            var point=ScreenPoint(destination,world.SurfaceHeight(destination,true));
            AssertWorldPoint(point);
            yield return Click(point,MouseButton.Right);
            Assert.AreEqual(OrderKind.Move,boat.orders.Single().kind);
            yield return new WaitForSecondsRealtime(.45f);
            Assert.AreNotEqual(marker,(Color32)game.View.Minimap.GetPixel(x,y));
        }

    }
}
