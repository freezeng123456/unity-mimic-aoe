using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class IncaFortificationInputTests : NativeInputFixture
    {
        [UnityTest] public IEnumerator BuildRecruitShelterAndReleaseFromTheNormalCommandTray()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.StartMatch();game.enabled=false;
            yield return Ready();
            var world=game.World;
            var owner=world.Players[0];
            owner.age=3;
            owner.resources=new Cost(1800,1500,1000);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settler=world.Entities.First(e=>e.owner==0&&e.Worker);

            var hallPoint=Site(World.IncaReserveHall,town.position,10,17);
            yield return Place("Terrace Reserve Hall",hallPoint);
            var hall=world.Entities.Single(e=>e.def.id==World.IncaReserveHall);
            Until(()=>hall.Complete,800);
            var citadelPoint=Site(World.IncaRidgeCitadel,hallPoint,8,14);
            yield return Place("Ridge Citadel",citadelPoint);
            var citadel=world.Entities.Single(e=>e.def.id==World.IncaRidgeCitadel);
            Until(()=>citadel.Complete,1000);

            game.Controls.Focus(hall.position);
            game.Controls.Select(hall);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Ridgeline Slinger")));
            Assert.AreEqual(World.IncaSlinger,hall.queue.Single().item);
            Until(()=>world.Events.Any(e=>e.kind=="UnitTrained"&&e.entity==hall.id&&e.message==World.IncaSlinger),500);
            var slinger=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.IncaSlinger);
            game.Controls.Select(slinger);
            yield return Ready();
            int fieldPopulation=owner.usedPopulation;
            yield return Press(Key.G);
            yield return ClickBuilding(hall);
            Until(()=>slinger.garrisonedIn==hall.id,150);
            Assert.AreEqual(fieldPopulation-1,owner.usedPopulation);
            game.Controls.Select(hall);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(label=>label.text.Contains("1 population saved")));
            yield return Click(ButtonCenter(FindButton("UNGARRISON 1")));
            Assert.AreEqual(fieldPopulation,owner.usedPopulation);

            game.Controls.Focus(citadel.position);
            game.Controls.Select(slinger);
            yield return new WaitForSecondsRealtime(.24f);
            yield return Press(Key.G);
            yield return ClickBuilding(citadel);
            Until(()=>slinger.garrisonedIn==citadel.id,260);
            Assert.AreEqual(fieldPopulation,owner.usedPopulation);
            Assert.AreEqual(36,world.Attack(citadel),.01f);
            game.Controls.Select(citadel);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(label=>label.text.Contains("36 land attack")));
            yield return Click(ButtonCenter(FindButton("UNGARRISON 1")));
            Assert.AreEqual(0,slinger.garrisonedIn);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<UnitRig>().Any(rig=>rig.SlingThrow&&rig.Weapon!=null));

            string output=Environment.GetEnvironmentVariable("FRONTIER_FORTIFICATIONS_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                var light=new GameObject("Andean fortifications daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(46,-38,0);
                light.type=LightType.Directional;
                light.intensity=1.30f;
                light.color=new Color(1,.96f,.88f);
                game.Controls.Select(null);
                yield return Ready();
                game.Controls.enabled=false;
                var focus=(hall.position+citadel.position)*.5f;
                var camera=game.GameCamera;
                var lookAt=new Vector3(focus.x,.74f,focus.y);
                camera.transform.position=lookAt+new Vector3(7,11,-12);
                camera.transform.LookAt(lookAt);
                camera.orthographicSize=6.5f;
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"ridge-fortifications.png"));
            }

            IEnumerator Place(string name,Vector2 point)
            {
                game.Controls.Focus(point);game.Controls.Select(settler);
                yield return new WaitForSecondsRealtime(.24f);
                yield return Ready();
                yield return Press(Key.B);
                yield return Click(ButtonCenter(FindButton(name)));
                Vector2 screen=ScreenPoint(point,world.SurfaceHeight(point));
                AssertWorldPoint(screen);
                yield return Click(screen);
            }
            IEnumerator ClickBuilding(EntityState building)
            {
                Vector2 screen=ScreenPoint(building.position,world.SurfaceHeight(building.position)+1.05f);
                AssertWorldPoint(screen);
                yield return Click(screen,MouseButton.Left);
            }
            Vector2 Site(string id,Vector2 origin,int from,int to)=>
                Enumerable.Range(from,to-from+1).SelectMany(radius=>Enumerable.Range(0,32)
                    .Select(i=>origin+new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16))*radius))
                    .Select(point=>new Vector2(Mathf.Round(point.x),Mathf.Round(point.y)))
                    .First(point=>world.CanBuild(0,id,point)==""&&Vector2.Distance(point,town.position)<24);
            void Until(Func<bool> done,int limit)
            {
                for(int i=0;i<limit&&!done();i++)world.Tick();
                Assert.IsTrue(done(),"State was not reached by match time "+world.Time.ToString("0.0"));
            }
        }
    }
}
