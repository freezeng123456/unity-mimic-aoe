using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class PolishCommonwealthUiTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator NormalSkirmishGivesPaidCharterPolicyAndWingedLancer()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int page=Array.FindIndex(game.Rules.civs,civ=>civ.id==World.Poland)/4;
            for(int index=0;index<page;index++)yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("POLAND–LITHUANIA\n")));
            game.OpponentCivilization=World.Denmark;
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var owner=world.Players[0];
            Assert.AreEqual(World.Poland,owner.civilization);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==World.PolishHetman));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            owner.resources=new Cost(2200,1700,1700);
            var workers=world.Entities.Where(e=>e.owner==0&&e.Worker).ToArray();
            var estate=Build(World.PolishFolwark,town.position+new Vector2(9,8),workers.Take(3).ToArray());
            Until(()=>estate.Complete,520);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("VISTULA FACTOR")));
            Assert.AreEqual(800,town.queue.Single().paid.food,.01f);
            Until(()=>owner.age==2,1000);

            game.Controls.Select(estate);
            yield return Ready();
            float wood=owner.resources.wood;
            yield return Click(ButtonCenter(FindButton("GRAIN CHARTER")));
            Assert.AreEqual(FolwarkCharter.Grain,estate.folwarkCharter);
            Assert.AreEqual(wood-65,owner.resources.wood,.01f);

            var sejm=Build(World.PolishSejm,estate.position+Vector2.right*7,workers.Take(3).ToArray());
            var stable=Build("stable",town.position+new Vector2(6,-9),workers.Skip(3).ToArray());
            Until(()=>sejm.Complete&&stable.Complete,650);
            game.Controls.Select(sejm);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("COIN")));
            Assert.AreEqual(ResourceKind.Coin,World.SejmResource(sejm));
            float coin=owner.passiveIncome.coin;
            for(int i=0;i<100;i++)world.Tick();
            Assert.That(owner.passiveIncome.coin-coin,Is.EqualTo(world.SejmPolicyRate(0)*10).Within(.02));

            game.Controls.Select(stable);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Winged Lancer")));
            Assert.AreEqual(new Cost(155,0,110),stable.queue.Single().paid);
            Until(()=>stable.queue.Count==0,550);
            var lancer=world.Entities.Single(e=>e.owner==0&&e.def.id==World.PolishLancer);
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{lancer.id},
                point=world.Navigation.NearestWalkable(sejm.position+Vector2.down*5,lancer.def.radius)}).accepted);
            Until(()=>lancer.orders.Count==0,300);
            yield return Ready();
            Assert.IsTrue(game.View.GetComponentsInChildren<Transform>().Any(e=>e.name=="Lancer wing harness"));

            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.That(session.GetComponentsInChildren<Text>().Any(t=>t.text.StartsWith("HOME CITY · WARSAW")));
            game.Hud.CloseModal();
            string output=Environment.GetEnvironmentVariable("FRONTIER_POLAND_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                var light=new GameObject("Review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(49,-27,0);
                light.type=LightType.Directional;
                light.intensity=1.48f;
                light.color=new Color(1,.96f,.87f);
                var camera=game.GameCamera;
                Vector3 focus=new Vector3(sejm.position.x*.67f+estate.position.x*.33f,.8f,
                    sejm.position.y*.67f+estate.position.y*.33f-1.8f);
                camera.aspect=16f/9;
                camera.orthographicSize=6.7f;
                camera.transform.position=focus+new Vector3(4,9,-13);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"sejm-and-lancer.png"));
            }

            EntityState Build(string definition,Vector2 near,EntityState[] crew)
            {
                var position=Enumerable.Range(0,14).SelectMany(r=>Enumerable.Range(-r,r*2+1)
                    .SelectMany(x=>Enumerable.Range(-r,r*2+1).Select(y=>near+new Vector2(x,y))))
                    .First(p=>world.CanBuild(0,definition,p)=="");
                var result=world.Issue(new GameCommand{kind=CommandKind.Build,item=definition,
                    point=position,actors=crew.Select(e=>e.id).ToArray()});
                Assert.IsTrue(result.accepted,result.reason);
                return world.Entities.Single(e=>e.owner==0&&e.def.id==definition&&e.position==position);
            }
            void Until(Func<bool> condition,int ticks)
            {
                for(int i=0;i<ticks&&!condition();i++)world.Tick();
                Assert.IsTrue(condition(),"Condition at "+world.Time.ToString("F1")+" seconds");
            }
        }
    }
}
