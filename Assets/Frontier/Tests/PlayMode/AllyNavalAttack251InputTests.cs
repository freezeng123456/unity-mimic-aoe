using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class AllyNavalAttack251InputTests:NativeInputFixture
    {
        [UnityTest] public IEnumerator WaterMarkerInTheWorldStartsANavalAttack()=>PlaceWaterMarker(false);
        [UnityTest] public IEnumerator WaterMarkerOnTheMinimapStartsANavalAttack()=>PlaceWaterMarker(true);

        IEnumerator PlaceWaterMarker(bool minimap)
        {
            game.ReturnToMenu();
            game.SkirmishMode="teams";
            game.SelectedMap=MapTopology.River;
            yield return BeginSkirmishFromMenu();
            var world=game.World;
            world.Players[2].age=2;
            var mark=new Vector2(64,64);
            var ship=SpawnHere("gunboat",2,mark+Vector2.down*14);
            world.Fog.Reveal(0,mark,8);
            game.Controls.Focus(mark);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ALLY AID")));
            yield return Click(ButtonCenter(FindButton("ASK TO ATTACK")));
            StringAssert.Contains("charted water",game.Notice);

            Vector2 cursor;
            if(minimap)
            {
                var map=session.GetComponentsInChildren<RawImage>().Single(i=>i.isActiveAndEnabled&&i.name=="Interactive minimap").rectTransform;
                var point=new Vector2(Mathf.Lerp(map.rect.xMin,map.rect.xMax,mark.x/128),
                    Mathf.Lerp(map.rect.yMin,map.rect.yMax,mark.y/128));
                cursor=RectTransformUtility.WorldToScreenPoint(null,map.TransformPoint(point));
                Assert.IsTrue(game.Hud.TryMinimapPoint(cursor,out var decoded));
                Assert.Less(Vector2.Distance(mark,decoded),.1f);
            }
            else
            {
                cursor=ScreenPoint(mark,world.SurfaceHeight(mark));
                AssertWorldPoint(cursor);
            }
            yield return Click(cursor);
            var mission=game.Simulation.CaptureState().controllers.Single(ai=>ai.player==2)
                .waterEconomy.allyNavalAttacks.SingleOrDefault();
            Assert.IsNotNull(mission,game.Notice);
            Assert.AreEqual(ship.id,mission.ships.Single().id);
            Assert.Less(Vector2.Distance(mark,mission.position),1.5f);
            Assert.IsTrue(game.Simulation.Step());
            Assert.That(ship.orders.Peek().kind,Is.EqualTo(OrderKind.AttackMove));
        }
    }
}
