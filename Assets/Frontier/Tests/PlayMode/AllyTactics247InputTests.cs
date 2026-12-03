using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class AllyTactics247InputTests:NativeInputFixture
    {
        [UnityTest] public IEnumerator SharedResourcesMatchStillAllowsMapClickAttackSupport()
        {
            game.ReturnToMenu();
            game.SkirmishMode="teams";
            game.SelectedTeamResources=true;
            yield return BeginSkirmishFromMenu();
            var world=game.World;
            world.Players[2].age=2;
            var site=new Vector2(66,62);
            var building=SpawnHere("house",1,site);
            foreach(var point in world.Navigation.FormationSlots(site+new Vector2(-9,0),6,2f))SpawnHere("musketeer",2,point);
            game.Controls.Focus(site);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ALLY AID")));
            yield return Click(ButtonCenter(FindButton("ASK TO ATTACK")));
            StringAssert.Contains("Mark an enemy building",game.Notice);
            var screen=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(screen);
            yield return Click(screen);
            var accepted=world.Events.SingleOrDefault(e=>e.kind=="AllyTacticAccepted");
            Assert.IsNotNull(accepted,game.Notice);
            Assert.AreEqual(building.id,accepted.target);
            Assert.AreEqual(4,accepted.amount);
            Assert.IsTrue(game.Simulation.Step());
            Assert.IsTrue(world.Entities.Any(e=>e.owner==2&&e.orders.Any(o=>o.kind==OrderKind.Attack&&o.target==building.id)));
        }

        [UnityTest] public IEnumerator EscapeCancelsADefenseMarkerAndTheMinimapCanPlaceANewOne()
        {
            game.ReturnToMenu();
            game.SkirmishMode="teams";
            yield return BeginSkirmishFromMenu();
            var world=game.World;
            world.Players[2].age=2;
            var site=new Vector2(66,62);
            var building=SpawnHere("house",0,site);
            foreach(var point in world.Navigation.FormationSlots(site+new Vector2(-9,0),6,2f))SpawnHere("musketeer",2,point);
            yield return Ready();
            var map=session.GetComponentsInChildren<RawImage>().Single(i=>i.isActiveAndEnabled&&i.name=="Interactive minimap").rectTransform;
            var pointOnMap=new Vector2(Mathf.Lerp(map.rect.xMin,map.rect.xMax,site.x/128),
                Mathf.Lerp(map.rect.yMin,map.rect.yMax,site.y/128));
            var cursor=RectTransformUtility.WorldToScreenPoint(null,map.TransformPoint(pointOnMap));
            Assert.IsTrue(game.Hud.TryMinimapPoint(cursor,out var decoded));
            Assert.Less(Vector2.Distance(decoded,site),.1f);

            yield return Click(ButtonCenter(FindButton("ALLY AID")));
            yield return Click(ButtonCenter(FindButton("ASK TO DEFEND")));
            yield return Press(Key.Escape);
            yield return Click(cursor);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="AllyTacticAccepted"));

            yield return Click(ButtonCenter(FindButton("ALLY AID")));
            yield return Click(ButtonCenter(FindButton("ASK TO DEFEND")));
            StringAssert.Contains("Mark an allied building",game.Notice);
            yield return Click(cursor);
            var accepted=world.Events.SingleOrDefault(e=>e.kind=="AllyTacticAccepted");
            Assert.IsNotNull(accepted,game.Notice);
            Assert.AreEqual(building.id,accepted.target);
        }
    }
}
