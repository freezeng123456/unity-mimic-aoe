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
        public IEnumerator LlamaWalksToAnAssemblyCourtAndReturnsFromTimberDuty()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Winding;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var owner=world.Players[0];
            owner.resources=new Cost(500,400,200);
            owner.age=2;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settler=world.Entities.First(e=>e.owner==0&&e.Worker);
            var llama=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaLlama);
            var center=Enumerable.Range(7,9).SelectMany(x=>Enumerable.Range(8,8)
                .Select(z=>town.position+new Vector2(x,z)))
                .First(point=>world.CanBuild(0,World.IncaPlaza,point)=="");
            game.Controls.Focus(center);
            game.Controls.Select(settler);
            yield return Ready();
            yield return Press(Key.B);
            var choice=FindButton("Andean Assembly Court");
            Assert.IsTrue(choice.interactable);
            yield return Click(ButtonCenter(choice));
            var pointOnScreen=ScreenPoint(center,world.SurfaceHeight(center));
            AssertWorldPoint(pointOnScreen);
            yield return Click(pointOnScreen);
            var court=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaPlaza);
            Assert.AreEqual(235,owner.resources.wood);
            for(int i=0;i<700&&!court.Complete;i++)world.Tick();
            Assert.IsTrue(court.Complete);
            yield return Ready();

            game.Controls.Select(llama);
            yield return Ready();
            var gait=session.GetComponentsInChildren<QuadrupedWalk>().Single(g=>g.transform.parent.name=="Entity "+llama.id);
            var knees=gait.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(" knee")).ToArray();
            Assert.AreEqual(4,knees.Length);
            var origin=llama.position;
            var pasture=Enumerable.Range(0,16).Select(i=>origin+
                new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*7)
                .First(point=>world.Navigation.ClearLine(origin,point,llama.def.radius)&&
                    world.Layout.LandRegion(origin)==world.Layout.LandRegion(point)&&
                    world.Entities.All(other=>!other.Alive||Vector2.Distance(other.position,point)>2.5f));
            game.Controls.Focus(Vector2.Lerp(origin,pasture,.5f));
            yield return Ready();
            var meadow=ScreenPoint(pasture,world.SurfaceHeight(pasture));
            AssertWorldPoint(meadow);
            yield return Click(meadow,MouseButton.Right);
            Assert.AreEqual(OrderKind.Move,llama.orders.Single().kind);
            var moved=new bool[knees.Length];
            for(int i=0;i<34;i++)
            {
                world.Tick();
                yield return new WaitForSecondsRealtime(.03f);
                for(int leg=0;leg<knees.Length;leg++)moved[leg]|=Quaternion.Angle(knees[leg].localRotation,Quaternion.identity)>7;
            }
            Assert.Greater(Vector2.Distance(origin,llama.position),4);
            Assert.IsTrue(moved.All(x=>x),"The llama must move each knee during a right-click march");
            game.Controls.Focus(court.position);
            yield return Ready();
            var courtyard=ScreenPoint(court.position,world.SurfaceHeight(court.position)+.4f);
            AssertWorldPoint(courtyard);
            yield return Click(courtyard,MouseButton.Right);
            Assert.AreEqual(OrderKind.Garrison,llama.orders.Single().kind);
            for(int i=0;i<300&&llama.garrisonedIn==0;i++)world.Tick();
            Assert.AreEqual(court.id,llama.garrisonedIn);

            game.Controls.Select(court);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TIMBER RITE")));
            Assert.AreEqual(IncaCeremonyMode.Timber,court.incaCeremony);
            Assert.That(world.IncaCeremonyRoster(court),Is.EqualTo((0,1)));
            float stock=llama.remaining;
            float wallet=owner.resources.wood;
            for(int i=0;i<125;i++)world.Tick();
            Assert.That(owner.resources.wood-wallet,Is.EqualTo(1).Within(.02f));
            Assert.AreEqual(stock,llama.remaining);
            yield return Click(ButtonCenter(FindButton("RETURN PARTICIPANTS")));
            Assert.AreEqual(0,llama.garrisonedIn);
            float releasedWallet=owner.resources.wood;
            for(int i=0;i<35;i++)world.Tick();
            Assert.AreEqual(releasedWallet,owner.resources.wood);
            yield return Ready();

            string output=Environment.GetEnvironmentVariable("FRONTIER_ASSEMBLY_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                var light=new GameObject("Highland plaza daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(47,-33,0);
                light.type=LightType.Directional;
                light.intensity=1.35f;
                light.color=new Color(1,.97f,.88f);
                var camera=game.GameCamera;
                game.Controls.enabled=false;
                var focus=Vector2.Lerp(court.position,llama.position,.35f);
                camera.orthographicSize=5.6f;
                camera.transform.position=new Vector3(focus.x+8,9,focus.y-12);
                camera.transform.LookAt(new Vector3(focus.x,.45f,focus.y));
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"llama-and-assembly-court.png"));
            }
        }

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
