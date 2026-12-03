using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class BeaconHoldInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator MissionMenuStartsBeaconModeAndHudShowsTheOccupyingTeam()
        {
            game.ReturnToMenu();
            game.SelectedMap=MapTopology.Frontier;
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("MAP, SEED & OBJECTIVES")));
            yield return Click(ButtonCenter(FindButton(World.BeaconHoldName)));
            Assert.AreEqual(World.BeaconHoldMode,game.SelectedObjective);
            yield return Click(ButtonCenter(FindButton("DONE")));
            yield return BeginSkirmishFromMenu();
            yield return Ready();

            var world=game.World;
            Assert.AreEqual(World.BeaconHoldMode,world.MapObjective.mode);
            var site=world.MapObjective.center;
            var beacon=session.transform.Find("Authored Frontier Terrain/Signal beacon");
            Assert.IsNotNull(beacon);
            var ring=beacon.GetComponentInChildren<LineRenderer>();
            Color neutral=ring.startColor;
            SpawnHere("pike",0,site+Vector2.left*3);
            world.Tick(2);
            yield return Ready();
            Assert.AreNotEqual(neutral,ring.startColor);
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(label=>label.text.Contains("Your team holds · 4:58")));
            yield return new WaitForSecondsRealtime(.4f);
            var pixel=game.View.Minimap.GetPixel(Mathf.RoundToInt(site.x*2),Mathf.RoundToInt(site.y*2));
            Assert.Greater(pixel.b,pixel.r,"The public minimap marker follows the controlling team's color.");
        }
    }
}
