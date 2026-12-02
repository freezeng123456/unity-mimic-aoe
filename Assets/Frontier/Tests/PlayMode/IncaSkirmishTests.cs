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
    public sealed class IncaSkirmishTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator PaysForAWaystationAndMarchesAcrossItsRenderedRoad()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int page=Array.FindIndex(game.Rules.civs,civ=>civ.id==World.Inca)/4;
            for(int i=0;i<page;i++)yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("INCA\n")));
            game.OpponentCivilization=World.Haudenosaunee;
            game.SelectedMap=MapTopology.Winding;
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var player=world.Players[0];
            Assert.AreEqual(World.Inca,player.civilization);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==World.IncaRunner));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settlers=world.Entities.Where(e=>e.owner==0&&e.Worker).ToArray();
            player.resources+=new Cost(1000,650,400);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("PASS CAPTAIN")));
            StepUntil(()=>player.age==2,105);

            var site=FindRoadSite();
            game.Controls.Focus(site);
            game.Controls.Select(settlers[0]);
            game.Controls.Select(settlers[1],true);
            game.Controls.Select(settlers[2],true);
            yield return Ready();
            yield return Press(Key.B);
            var choice=VisibleWaystation();
            while(choice==null)
            {
                var next=FindButton("NEXT");
                Assert.IsTrue(next.interactable);
                yield return Click(ButtonCenter(next));
                choice=VisibleWaystation();
            }
            yield return Click(ButtonCenter(choice));
            var placement=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(placement);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=placement});
            yield return Ready();
            var preview=game.Controls.CaptureBuildPlacementPreview079();
            Assert.IsTrue(preview.Valid,preview.Reason);
            StringAssert.Contains("road link",preview.Label);
            var before=player.resources;
            yield return Click(placement);
            var station=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaTambo);
            Assert.AreEqual(before,player.resources+new Cost(0,145,35));
            Assert.IsEmpty(world.IncaRoads);
            for(int tick=0;tick<900&&!station.Complete;tick++)world.Tick();
            Assert.IsTrue(station.Complete,$"Tambo {station.position} at {station.construction:P}: "+
                string.Join(", ",settlers.Take(3).Select(settler=>$"{settler.position} {settler.status}")));
            yield return new WaitForSecondsRealtime(.42f);
            var road=world.IncaRoads.Single();
            var roadModel=RoadModel();
            Assert.IsNotNull(roadModel);
            Assert.That(roadModel.GetComponent<Renderer>().sharedMaterial.name,Is.EqualTo("Andean stone paving"));
            var guards=world.Entities.Where(e=>e.owner==0&&e.def.id==World.IncaGuard).ToArray();
            Assert.AreEqual(3,guards.Length);
            var goal=Vector2.Lerp(road.Start,road.End,.62f);
            game.Controls.Focus(goal);
            game.Controls.Select(guards[0]);
            yield return Ready();
            var movement=ScreenPoint(goal,world.SurfaceHeight(goal));
            AssertWorldPoint(movement);
            yield return Click(movement,MouseButton.Right);
            Assert.AreEqual(OrderKind.Move,guards[0].orders.Peek().kind);
            StepUntil(()=>Vector2.Distance(guards[0].position,goal)<1f,24);
            Assert.AreEqual(1.25f,world.IncaRoadSpeedFactor(guards[0]));
            yield return Ready();
            var model=game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+guards[0].id);
            Assert.IsNotNull(model.GetComponentInChildren<SkinnedTroopPose>());

            string folder=Environment.GetEnvironmentVariable("FRONTIER_INCA_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                var light=new GameObject("Highland review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(48,-28,0);
                light.type=LightType.Directional;
                light.intensity=1.55f;
                light.color=new Color(1,.95f,.86f);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                for(int tick=0;tick<18;tick++)world.Tick();
                var center=(town.position+station.position)*.5f;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+.65f,center.y);
                var axis=(station.position-town.position).normalized;
                var side=new Vector2(axis.y,-axis.x);
                if(side.y>0)side=-side;
                var camera=game.GameCamera;
                camera.aspect=1280f/720;
                camera.orthographicSize=Mathf.Max(6.5f,Vector2.Distance(town.position,station.position)*.38f);
                camera.transform.position=focus+new Vector3(side.x*15,11,side.y*15);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"inca-road.png"));
            }

            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Demolish,actors=new[]{station.id}}).accepted);
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(guards[0]));
            yield return new WaitForSecondsRealtime(.42f);
            Assert.IsNull(RoadModel());

            Vector2 FindRoadSite()
            {
                for(int radius=18;radius>=10;radius--)
                    for(int direction=0;direction<24;direction++)
                    {
                        float angle=direction*Mathf.PI/12;
                        var point=town.position+new Vector2(Mathf.Round(radius*Mathf.Cos(angle)),
                            Mathf.Round(radius*Mathf.Sin(angle)));
                        if(world.CanBuild(0,World.IncaTambo,point)=="")return point;
                    }
                throw new InvalidOperationException("No legal visible Tambo site in the opening settlement");
            }

            Button VisibleWaystation()=>session.GetComponentsInChildren<Button>()
                .FirstOrDefault(button=>button.isActiveAndEnabled&&button.name.StartsWith("Tambo Waystation"));

            MeshFilter RoadModel()=>game.View.GetComponentsInChildren<MeshFilter>()
                .SingleOrDefault(mesh=>mesh.name=="Inca waystation roads");

            void StepUntil(Func<bool> ready,int seconds)
            {
                for(int tick=0;tick<seconds*10&&!ready();tick++)world.Tick();
                Assert.IsTrue(ready(),"Expected result by "+seconds+" simulation seconds.");
            }
        }
    }
}
