using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class DanishCustomsUiTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator StartingCustomsHouseOrdersRealCargoAndShowsCopenhagen()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int page=Array.FindIndex(game.Rules.civs,civ=>civ.id==World.Denmark)/4;
            for(int i=0;i<page;i++)yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("DENMARK–NORWAY\n")));
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Winding;
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var p=world.Players[0];
            Assert.AreEqual(World.Denmark,p.civilization);
            var customs=world.Entities.Single(e=>e.owner==0&&e.def.id==World.DanishCustomsHouse);
            Assert.IsTrue(customs.Complete);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==World.DanishScout));
            world.AwardXp(1,1200,0,"Customs review rival shipment");
            Accept(new GameCommand{player=1,kind=CommandKind.Ship,item="france_coureurs_1"});
            StepUntil(()=>world.Players[1].shipments.Count==0,410);
            Assert.AreEqual(36,p.passiveIncome.coin,.001f);
            game.Controls.Select(customs);
            yield return Ready();
            float coin=p.resources.coin;
            yield return Click(ButtonCenter(FindButton("ORDER TIMBER")));
            Assert.AreEqual(coin-100,p.resources.coin,.01f);
            Assert.AreEqual(World.DanishTimberOrder,customs.queue.Single().item);
            StepUntil(()=>customs.queue.Count==0,280);
            Assert.IsTrue(world.Entities.Any(e=>e.owner==0&&e.def.id=="crate_wood"&&Mathf.Abs(e.remaining-180)<.01f));
            yield return Ready();
            Assert.IsFalse(FindButton("ORDER GRAIN").interactable);
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.That(session.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text.StartsWith("HOME CITY · COPENHAGEN")));
            game.Hud.CloseModal();

            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            p.resources+=new Cost(960,750,250);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("HARBOR COMPTROLLER")));
            Assert.AreEqual(720,town.queue.Single().paid.food,.01f);
            StepUntil(()=>p.age==2,930);
            game.Controls.Select(customs);
            yield return Ready();
            Assert.IsTrue(FindButton("ORDER GRAIN").interactable);

            var settlers=world.Entities.Where(e=>e.owner==0&&e.Worker).Take(3).ToArray();
            var churchSite=FindLand(World.DanishRoundChurch,customs.position+Vector2.left*7);
            Accept(new GameCommand{kind=CommandKind.Build,item=World.DanishRoundChurch,point=churchSite,
                actors=settlers.Select(e=>e.id).ToArray()});
            var church=world.Entities.Single(e=>e.owner==0&&e.def.id==World.DanishRoundChurch);
            StepUntil(()=>church.Complete,900);
            yield return Ready();
            Assert.That(game.View.GetComponentsInChildren<Transform>().Any(t=>t.name=="Customs receiving deck"));

            string folder=Environment.GetEnvironmentVariable("FRONTIER_DENMARK_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                var light=new GameObject("Danish review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(51,-27,0);
                light.type=LightType.Directional;
                light.intensity=1.53f;
                light.color=new Color(1,.96f,.87f);
                var camera=game.GameCamera;
                var center=(customs.position+church.position)*.5f;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+.65f,center.y);
                camera.aspect=1280f/720;
                camera.orthographicSize=Mathf.Max(4.8f,Vector2.Distance(church.position,customs.position)*.54f);
                camera.transform.position=focus+new Vector3(-5,9,-13);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"customs-and-church.png"));
            }

            void Accept(GameCommand command)
            {
                var result=world.Issue(command);
                Assert.IsTrue(result.accepted,result.reason);
            }
            void StepUntil(Func<bool> ready,int ticks)
            {
                for(int i=0;i<ticks&&!ready();i++)world.Tick();
                Assert.That(ready(),"Condition at "+world.Time.ToString("F1")+"s");
            }
            Vector2 FindLand(string building,Vector2 around)
            {
                for(int r=0;r<=11;r++)
                    for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++)
                    {
                        var point=around+new Vector2(x,y);
                        if(world.CanBuild(0,building,point)=="")return point;
                    }
                throw new InvalidOperationException("No legal site for "+building);
            }
        }
    }
}
