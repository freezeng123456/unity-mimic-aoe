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
        [UnityTest] public IEnumerator RidgeworksShipsAnAnimatedPackAnimalAndDeploysThroughBuildMode()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.SelectedDeck.Clear();
            game.SelectedDeck.Add(World.IncaRidgeworksCard);
            game.StartMatch();game.enabled=false;
            yield return Ready();
            var world=game.World;
            var owner=world.Players[0];
            owner.age=3;
            owner.resources=new Cost();
            owner.shipmentTokens=1;
            game.Hud.ShowHomeCity();
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("RIDGEWORKS")));
            game.Hud.CloseModal();
            for(int i=0;i<350&&owner.shipments.Count>0;i++)world.Tick();
            var train=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaRidgeworksTrain);
            var original=train.position;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var site=Enumerable.Range(12,9).SelectMany(radius=>Enumerable.Range(0,32)
                .Select(i=>town.position+new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16))*radius))
                .Select(p=>new Vector2(Mathf.Round(p.x),Mathf.Round(p.y)))
                .First(p=>Vector2.Distance(p,train.position)>12&&world.RidgeworksDeploymentReason(0,p,train.id)=="");
            game.Controls.Focus(Vector2.Lerp(site,train.position,.4f));
            game.Controls.Select(train);
            yield return new WaitForSecondsRealtime(.26f);
            yield return Ready();
            var gait=session.GetComponentsInChildren<QuadrupedWalk>().Single(g=>g.transform.parent.name=="Entity "+train.id);
            var knees=gait.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(" knee")).ToArray();
            Assert.AreEqual(4,knees.Length);
            Assert.IsTrue(gait.GetComponentsInChildren<Transform>().Any(t=>t.name=="Ridgeworks tool panniers"));
            yield return Press(Key.B);
            Assert.AreEqual(World.IncaRidgeCitadel,game.Controls.BuildingToPlace);
            var ground=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(ground);
            yield return Click(ground);
            Assert.AreEqual(OrderKind.DeployRidgeCitadel,train.orders.FirstOrDefault()?.kind,game.Notice);
            var flexed=new bool[4];
            for(int i=0;i<38&&train.Alive;i++)
            {
                world.Tick();
                yield return new WaitForSecondsRealtime(.022f);
                for(int k=0;k<knees.Length;k++)flexed[k]|=Quaternion.Angle(knees[k].localRotation,Quaternion.identity)>6;
                if(i==12)yield return CapturePack(world,train,town);
            }
            Assert.IsTrue(flexed.All(value=>value),"All four knees articulate while approaching the chosen site");
            Assert.Greater(Vector2.Distance(original,train.position),4f);
            for(int i=0;i<500&&!world.Entities.Exists(e=>e.Alive&&e.def.id==World.IncaRidgeCitadel&&e.Complete);i++)world.Tick();
            var fort=world.Entities.SingleOrDefault(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaRidgeCitadel);
            Assert.IsNotNull(fort,train.status);
            Assert.IsTrue(fort.Complete);
            Assert.AreEqual(site,fort.position);
            Assert.IsFalse(train.Alive);
            Assert.AreEqual(new Cost(),owner.resources);
        }

        private IEnumerator CapturePack(World world,EntityState train,EntityState town)
        {
            string output=Environment.GetEnvironmentVariable("FRONTIER_RIDGEWORKS_REVIEW");
            if(string.IsNullOrEmpty(output))yield break;
            Directory.CreateDirectory(output);
            var light=new GameObject("Pack llama daylight").AddComponent<Light>();
            light.transform.SetParent(session.transform,false);
            light.transform.rotation=Quaternion.Euler(46,-35,0);
            light.type=LightType.Directional;
            light.intensity=1.25f;
            light.color=new Color(1,.96f,.88f);
            game.Controls.Select(null);
            game.Controls.enabled=false;
            yield return null;
            var camera=game.GameCamera;
            var side=new Vector2(-train.facing.y,train.facing.x).normalized;
            if(Vector2.Dot(side,train.position-town.position)<0)side=-side;
            var eye=new Vector3(train.position.x,world.SurfaceHeight(train.position)+.91f,train.position.y);
            camera.transform.position=eye+new Vector3(side.x*4.5f,2.1f,side.y*4.5f);
            camera.transform.LookAt(eye);
            camera.orthographicSize=1.72f;
            CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"ridgeworks-pack.png"));
        }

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
