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
    public sealed class SpanishUnctionInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator HomeCityUnctionShowsTheLiveRadiusAndUpdatesTheInfantrySelection()
        {
            game.PlayerCivilization=World.Spanish;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.DeckPreset="military";
            game.ResetDeckPreset();
            game.StartMatch();
            var world=game.World;
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Native Unction fixture");
            var core=world.Navigation.NearestWalkable(new Vector2(68,28),.6f);
            var missionary=SpawnHere("missionary",0,core);
            var soldier=SpawnHere("musketeer",0,core+Vector2.left*3);
            game.Controls.Select(missionary);
            yield return Ready();
            Assert.IsNull(GameObject.Find("Unction support radius"));
            yield return Press(Key.H);
            yield return Click(ButtonCenter(FindButton("UNCTION")));
            Assert.AreEqual(World.SpanishUnctionCard,world.Players[0].shipments.Single().card);
            yield return Press(Key.Escape);
            world.Tick(36);
            yield return Ready();
            var ring=GameObject.Find("Unction support radius")?.GetComponent<LineRenderer>();
            Assert.IsNotNull(ring);
            var edge=ring.GetPosition(0);
            Assert.AreEqual(World.SpanishUnctionRadius,Vector2.Distance(missionary.position,new Vector2(edge.x,edge.z)),.03f);

            var farther=world.Navigation.NearestWalkable(core+Vector2.right*26,missionary.def.radius);
            game.Controls.RestoreCamera(farther,26);
            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
            var destination=ScreenPoint(farther,world.SurfaceHeight(farther));
            AssertWorldPoint(destination);
            Assert.IsTrue(game.CanSubmitOrders,game.Notice);
            yield return Click(destination,MouseButton.Right);
            Assert.IsTrue(missionary.orders.Any(o=>o.kind==OrderKind.Move),game.Notice);
            game.Controls.Select(soldier);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(text=>text.text.Contains("Unction +2.5%")));
            for(int i=0;i<250&&world.SpanishUnctionSourceCount(soldier)>0;i++)world.Tick(.1f);
            Assert.AreEqual(0,world.SpanishUnctionSourceCount(soldier));
            yield return Ready();
            Assert.IsFalse(session.GetComponentsInChildren<Text>().Any(text=>text.text.Contains("Unction +2.5%")));
        }
    }
}
