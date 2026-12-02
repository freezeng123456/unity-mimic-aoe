using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class HaudenosauneeSkirmishTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator BuildsALinkedRelayAndCallsInTroopsThroughTheHomeCity()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int page=Array.FindIndex(game.Rules.civs,civ=>civ.id==World.Haudenosaunee)/4;
            for(int i=0;i<page;i++)
                yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("HAUDENOSAUNEE\n")));
            game.OpponentCivilization=World.Italian;
            game.SelectedMap=MapTopology.Winding;
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var player=world.Players[0];
            Assert.AreEqual(World.Haudenosaunee,player.civilization);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==World.HaudGuide));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settlers=world.Entities.Where(e=>e.owner==0&&e.Worker).ToArray();
            player.resources+=new Cost(1050,800,550);
            var housePoint=BuildSite(World.HaudLonghouse,town.position+Vector2.right*9);
            var house=PaidBuild(World.HaudLonghouse,housePoint,settlers[0]);
            StepUntil(()=>house.Complete,65);
            Assert.AreEqual(35,player.populationCap);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("STOCKADE CAPTAIN")));
            StepUntil(()=>player.age==2,105);

            var relayPoint=BuildSite(World.HaudRelay,housePoint+Vector2.right*8);
            game.Controls.Focus(relayPoint);
            game.Controls.Select(settlers[0]);
            yield return Ready();
            yield return Press(Key.B);
            var choice=VisibleBuildButton();
            while(choice==null)
            {
                var next=FindButton("NEXT");
                Assert.IsTrue(next.interactable);
                yield return Click(ButtonCenter(next));
                choice=VisibleBuildButton();
            }
            yield return Click(ButtonCenter(choice));
            var currentWood=player.resources.wood;
            var placement=ScreenPoint(relayPoint,world.SurfaceHeight(relayPoint));
            AssertWorldPoint(placement);
            yield return Click(placement);
            var relay=world.Entities.Single(e=>e.owner==0&&e.def.id==World.HaudRelay);
            Assert.AreEqual(currentWood-160,player.resources.wood,.01f);
            StepUntil(()=>relay.Complete,78);
            game.Controls.Select(relay);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("RECEIVE LAND SHIPMENTS")));
            Assert.AreEqual(relay.id,world.LandShipmentRelay(0)?.id);

            world.AwardXp(0,1100,0,"Relay review");
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.That(session.GetComponentsInChildren<Text>().Any(label=>label.text.StartsWith("HOME CITY · ONONDAGA")));
            Assert.That(session.GetComponentsInChildren<Text>().Any(label=>label.text.StartsWith("LAND SHIPMENTS · RELAY STOREHOUSE")));
            yield return Click(ButtonCenter(FindButton("FOREST ARCHERS")));
            game.Hud.CloseModal();
            Assert.IsTrue(player.shipments.Any(job=>job.card=="haud_forest_bows_2"));
            StepUntil(()=>player.shipments.Count==0,53);
            Assert.AreEqual(relay.id,world.Events.Last(e=>e.player==0&&e.kind=="ShipmentArrived").entity);
            var archers=world.Entities.Where(e=>e.owner==0&&e.def.id==World.HaudArcher).ToArray();
            Assert.AreEqual(5,archers.Length);
            Assert.That(archers.All(e=>Vector2.Distance(e.position,relay.position)<12));
            yield return Ready();
            var model=game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+archers[0].id);
            Assert.IsNotNull(model.GetComponentInChildren<SkinnedTroopPose>());

            var destination=world.Navigation.NearestWalkable((house.position+relay.position)*.5f+Vector2.down*4,.55f);
            Accept(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=archers.Select(e=>e.id).ToArray(),point=destination});
            StepUntil(()=>archers.All(e=>e.orders.Count==0),35);
            string folder=Environment.GetEnvironmentVariable("FRONTIER_HAUD_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                var light=new GameObject("Woodland review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(48,-28,0);
                light.type=LightType.Directional;
                light.intensity=1.55f;
                light.color=new Color(1,.95f,.86f);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                var center=(house.position+relay.position)*.5f;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+.8f,center.y);
                var between=(relay.position-house.position).normalized;
                var viewingSide=new Vector2(between.y,-between.x);
                if(viewingSide.y>0)viewingSide=-viewingSide;
                var camera=game.GameCamera;
                camera.aspect=1280f/720;
                camera.orthographicSize=6.2f;
                camera.transform.position=focus+new Vector3(viewingSide.x*13,9,viewingSide.y*13);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"haud-relay.png"));
            }

            Button VisibleBuildButton()=>session.GetComponentsInChildren<Button>()
                .FirstOrDefault(button=>button.isActiveAndEnabled&&button.name.StartsWith("Relay Storehouse"));

            EntityState PaidBuild(string id,Vector2 point,EntityState builder)
            {
                Accept(new GameCommand{kind=CommandKind.Build,item=id,point=point,actors=new[]{builder.id}});
                return world.Entities.Single(e=>e.owner==0&&e.def.id==id);
            }

            Vector2 BuildSite(string id,Vector2 near)
            {
                for(int r=0;r<=9;r++)
                    for(int z=-r;z<=r;z++)
                        for(int x=-r;x<=r;x++)
                        {
                            var point=near+new Vector2(x,z);
                            if(world.CanBuild(0,id,point)=="")return point;
                        }
                throw new InvalidOperationException("Could not place "+id);
            }

            void Accept(GameCommand command)
            {
                var result=world.Issue(command);
                Assert.IsTrue(result.accepted,result.reason);
            }

            void StepUntil(Func<bool> ready,int seconds)
            {
                for(int i=0;i<seconds*10&&!ready();i++)world.Tick();
                Assert.IsTrue(ready(),"Expected result by "+seconds+" simulation seconds.");
            }
        }
    }
}
