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
    public sealed class ItalianSkirmishTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator SkirmishLoggiaPaysForContractsAndTrainsSkinnedGuildEscort()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int page=Array.FindIndex(game.Rules.civs,civ=>civ.id==World.Italian)/4;
            for(int i=0;i<page;i++)
                yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("ITALIANS\n")));
            game.OpponentCivilization="malta";
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var player=world.Players[0];
            Assert.AreEqual(World.Italian,player.civilization);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settlers=world.Entities.Where(e=>e.owner==0&&e.Worker).ToArray();
            Assert.AreEqual(6,settlers.Length);
            player.resources+=new Cost(1100,650,500);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("GUILD CAPTAIN")));
            Assert.AreEqual(world.Rules.Age(2).cost,town.queue.Single().paid);
            StepUntil(()=>player.age==2,100);
            var escorts=world.Entities.Where(e=>e.owner==0&&e.def.id==World.ItalianBillman).ToArray();
            Assert.AreEqual(3,escorts.Length);

            Vector2 site=BuildSite(World.ItalianLoggia,town.position+Vector2.right*11);
            game.Controls.Select(settlers[0]);
            game.Controls.Focus(site);
            yield return Ready();
            yield return Press(Key.B);
            var loggiaButton=VisibleBuildButton();
            while(loggiaButton==null)
            {
                var next=FindButton("NEXT");
                Assert.IsTrue(next.interactable,"The construction palette must contain a Mercantile Loggia");
                yield return Click(ButtonCenter(next));
                loggiaButton=VisibleBuildButton();
            }
            yield return Click(ButtonCenter(loggiaButton));
            var click=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(click);
            var wood=player.resources.wood;
            yield return Click(click);
            var loggia=world.Entities.Single(e=>e.owner==0&&e.def.id==World.ItalianLoggia);
            Assert.AreEqual(wood-185,player.resources.wood,.01f);
            StepUntil(()=>loggia.Complete,65);
            game.Controls.Select(loggia);
            yield return Ready();
            var food=player.resources.food;
            var coin=player.resources.coin;
            yield return Click(ButtonCenter(FindButton("Export grain")));
            Assert.AreEqual("grain_cargo",loggia.queue.Single().item);
            Assert.AreEqual(food-190,player.resources.food,.01f);
            Assert.AreEqual(coin,player.resources.coin,.01f);
            Assert.IsFalse(FindButton("Export timber").interactable);
            var contractUnit=world.ContractRoster(0).First();
            yield return Click(ButtonCenter(FindButton(contractUnit.name)));
            Assert.AreEqual(contractUnit.id,loggia.queue[0].item);
            Assert.AreEqual("grain_cargo",loggia.queue[1].item);
            StepUntil(()=>loggia.queue.Count==0,47);
            Assert.AreEqual(coin-contractUnit.cost.coin+145,player.resources.coin,.01f);
            Assert.IsTrue(world.Entities.Any(e=>e.owner==0&&e.def.id==contractUnit.id));

            var barracksPoint=BuildSite("barracks",town.position+Vector2.up*10);
            var result=world.Issue(new GameCommand{kind=CommandKind.Build,item="barracks",point=barracksPoint,
                actors=settlers.Select(e=>e.id).ToArray()});
            Assert.IsTrue(result.accepted,result.reason);
            var barracks=world.Entities.Single(e=>e.owner==0&&e.def.id=="barracks");
            StepUntil(()=>barracks.Complete,95);
            game.Controls.Select(barracks);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Guild Billman")));
            Assert.AreEqual(new Cost(70,35,15),barracks.queue.Single().paid);
            StepUntil(()=>barracks.queue.Count==0,35);
            var escort=world.Entities.Single(e=>e.owner==0&&e.def.id==World.ItalianBillman&&!escorts.Contains(e));
            yield return Ready();
            var rig=game.View.GetComponentsInChildren<Transform>()
                .Single(item=>item.name=="Entity "+escort.id).GetComponentInChildren<UnitRig>();
            Assert.IsNotNull(rig.GetComponent<SkinnedTroopPose>());
            Assert.AreEqual("Guild bill",rig.Weapon.name);

            var formation=escorts.Append(escort).Select(e=>e.id).ToArray();
            var screen=world.Navigation.NearestWalkable(loggia.position+Vector2.down*3,.5f);
            result=world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=formation,point=screen});
            Assert.IsTrue(result.accepted,result.reason);
            StepUntil(()=>formation.All(id=>world.Get(id).orders.Count==0),45);
            string capture=Environment.GetEnvironmentVariable("FRONTIER_ITALY_REVIEW");
            if(!string.IsNullOrEmpty(capture))
            {
                Directory.CreateDirectory(capture);
                var light=new GameObject("Italian review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(48,-28,0);
                light.type=LightType.Directional;
                light.intensity=1.55f;
                light.color=new Color(1,.95f,.86f);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                HumanoidArt172Tests.SetCamera(game,loggia.position,5.6f,1.70f);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(game.GameCamera,Path.Combine(capture,"italian-loggia.png"));
            }

            Button VisibleBuildButton()=>session.GetComponentsInChildren<Button>()
                .FirstOrDefault(button=>button.isActiveAndEnabled&&button.name.StartsWith("Mercantile Loggia"));

            void StepUntil(Func<bool> ready,int seconds)
            {
                for(int i=0;i<seconds*10&&!ready();i++)world.Tick();
                Assert.IsTrue(ready(),"Expected result by "+seconds+" simulation seconds.");
            }

            Vector2 BuildSite(string definition,Vector2 near)
            {
                for(int distance=0;distance<=8;distance++)
                    for(int z=-distance;z<=distance;z++)
                        for(int x=-distance;x<=distance;x++)
                        {
                            var point=near+new Vector2(x,z);
                            if(world.CanBuild(0,definition,point)=="")return point;
                        }
                throw new InvalidOperationException("Cannot find a legal placement for "+definition);
            }
        }
    }
}
