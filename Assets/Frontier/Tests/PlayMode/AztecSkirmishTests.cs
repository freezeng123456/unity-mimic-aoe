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
    public sealed class AztecSkirmishTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator SkirmishTrainsLakeCompaniesAndGathersFromAnIrrigatedChinampa()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int page=Array.FindIndex(game.Rules.civs,c=>c.id==World.Aztec)/4;
            for(int i=0;i<page;i++)
                yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("AZTECS\n")));
            game.SelectedMap=MapTopology.Winding;
            game.OpponentCivilization=World.Italian;
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var p=world.Players[0];
            Assert.AreEqual(World.Aztec,p.civilization);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var guide=world.Entities.Single(e=>e.owner==0&&e.def.id==World.AztecLakeGuide);
            Assert.That(Model(guide).GetComponentInChildren<SkinnedTroopPose>(),Is.Not.Null);
            p.resources+=new Cost(1100,730,300);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("SHORE CAPTAIN")));
            Assert.AreEqual(world.Rules.Age(2).cost,town.queue.Single().paid);
            StepUntil(()=>p.age==2,102);
            var guards=world.Entities.Where(e=>e.owner==0&&e.def.id==World.AztecCausewayGuard).ToArray();
            Assert.AreEqual(3,guards.Length);

            Vector2 bank=world.Layout.DockSites[0][0];
            var approach=world.Navigation.NearestWalkable(bank,guide.def.radius);
            Accept(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{guide.id},point=approach});
            StepUntil(()=>Vector2.Distance(guide.position,approach)<2,80);
            var citizen=world.Entities.First(e=>e.owner==0&&e.Worker);
            Vector2 plot=BuildSite(World.AztecChinampa,bank,world.ChinampaIrrigated);
            game.Controls.Focus(plot);
            game.Controls.Select(citizen);
            yield return Ready();
            yield return Press(Key.B);
            var fieldButton=VisibleBuildButton();
            while(fieldButton==null)
            {
                var next=FindButton("NEXT");
                Assert.IsTrue(next.interactable,"An Aztec settler must be able to build a Chinampa");
                yield return Click(ButtonCenter(next));
                fieldButton=VisibleBuildButton();
            }
            yield return Click(ButtonCenter(fieldButton));
            var funds=p.resources.wood;
            var placement=ScreenPoint(plot,world.SurfaceHeight(plot));
            AssertWorldPoint(placement);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=placement});
            yield return Ready();
            StringAssert.Contains("irrigated +30%",game.Controls.CaptureBuildPlacementPreview079().Label);
            yield return Click(placement);
            var field=world.Entities.Single(e=>e.owner==0&&e.def.id==World.AztecChinampa);
            Assert.AreEqual(funds-245,p.resources.wood,.01f);
            Assert.IsTrue(world.ChinampaIrrigated(field.position));
            StepUntil(()=>field.Complete,110);
            game.Controls.Select(citizen);
            yield return Ready();
            var fieldClick=ScreenPoint(field.position,world.SurfaceHeight(field.position)+.4f);
            AssertWorldPoint(fieldClick);
            yield return Click(fieldClick,MouseButton.Right);
            StepUntil(()=>citizen.work.kind==WorkKind.Gather&&citizen.work.target==field.id,25);
            var originalFood=p.gathered.food;
            for(int i=0;i<100;i++)world.Tick();
            Assert.AreEqual(6.5,p.gathered.food-originalFood,.03);
            Assert.That(Model(field).GetComponentsInChildren<Transform>().Any(t=>t.name=="Irrigated raised beds"));

            var builder=world.Entities.First(e=>e.owner==0&&e.Worker&&e!=citizen);
            Vector2 lodgeSite=BuildSite(World.AztecCausewayLodge,plot+Vector2.left*6);
            Accept(new GameCommand{kind=CommandKind.Build,actors=new[]{builder.id},item=World.AztecCausewayLodge,point=lodgeSite});
            var lodge=world.Entities.Single(e=>e.owner==0&&e.def.id==World.AztecCausewayLodge);
            StepUntil(()=>lodge.Complete,115);
            game.Controls.Select(lodge);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Lake Bowman")));
            Assert.AreEqual(new Cost(55,45,0),lodge.queue.Single().paid);
            StepUntil(()=>lodge.queue.Count==0,32);
            var archer=world.Entities.Single(e=>e.owner==0&&e.def.id==World.AztecLakeBowman);
            yield return Ready();
            Assert.That(Model(archer).GetComponentInChildren<SkinnedTroopPose>(),Is.Not.Null);
            Assert.That(Model(archer).GetComponentInChildren<UnitRig>().Weapon.name,Is.EqualTo("Compact bow"));
            Move(guards.Append(archer).ToArray(),plot+Vector2.down*4);

            string folder=Environment.GetEnvironmentVariable("FRONTIER_AZTEC_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                var light=new GameObject("Aztec review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(48,-28,0);
                light.type=LightType.Directional;
                light.intensity=1.55f;
                light.color=new Color(1,.95f,.86f);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                var camera=game.GameCamera;
                var center=(plot+lodgeSite)*.5f;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+.8f,center.y);
                var between=(lodgeSite-plot).normalized;
                var viewingSide=new Vector2(between.y,-between.x);
                if(viewingSide.y>0)viewingSide=-viewingSide;
                camera.aspect=1280f/720;
                camera.orthographicSize=6.3f;
                camera.transform.position=focus+new Vector3(viewingSide.x*13,9.2f,viewingSide.y*13);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(game.GameCamera,Path.Combine(folder,"aztec-chinampa.png"));
            }

            Button VisibleBuildButton()=>session.GetComponentsInChildren<Button>()
                .FirstOrDefault(button=>button.isActiveAndEnabled&&button.name.StartsWith("Chinampa"));

            Transform Model(EntityState entity)=>game.View.GetComponentsInChildren<Transform>()
                .Single(t=>t.name=="Entity "+entity.id);

            Vector2 BuildSite(string definition,Vector2 center,Func<Vector2,bool> filter=null)
            {
                for(int radius=0;radius<=10;radius++)
                    for(int z=-radius;z<=radius;z++)
                        for(int x=-radius;x<=radius;x++)
                        {
                            var point=center+new Vector2(x,z);
                            if((filter==null||filter(point))&&world.CanBuild(0,definition,point)=="")return point;
                        }
                throw new InvalidOperationException("Could not find a surveyed site for "+definition);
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

            void Move(EntityState[] troops,Vector2 point)
            {
                var destination=world.Navigation.NearestWalkable(point,.5f);
                Accept(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,
                    actors=troops.Select(e=>e.id).ToArray(),point=destination});
                StepUntil(()=>troops.All(e=>e.orders.Count==0),70);
            }
        }
    }
}
