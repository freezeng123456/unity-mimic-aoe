using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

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
    }
}
