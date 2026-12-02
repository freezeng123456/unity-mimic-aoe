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
    public sealed class MexicanRevoltsUiTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator PaidSierraRevoltSwapsTheDeckAndReunificationRestoresMexicoCity()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int page=Array.FindIndex(game.Rules.civs,civ=>civ.id==World.Mexico)/4;
            for(int i=0;i<page;i++)yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("MEXICO\n")));
            game.OpponentCivilization=World.UnitedStates;
            game.SelectedMap=MapTopology.Winding;
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var player=world.Players[0];
            Assert.AreEqual(World.Mexico,player.civilization);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==World.MexicanSurveyor));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settlers=world.Entities.Where(e=>e.owner==0&&e.Worker).Take(3).ToArray();
            player.resources+=new Cost(2550,1300,1550);
            world.AwardXp(0,900,0,"Regional review");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("DURANGO")));
            Until(()=>player.age==2,920);

            var site=HaciendaSite(town.position+Vector2.left*9);
            game.Controls.Focus(site);
            game.Controls.Select(settlers[0]);
            game.Controls.Select(settlers[1],true);
            game.Controls.Select(settlers[2],true);
            yield return Ready();
            yield return Press(Key.B);
            var build=Card("Hacienda");
            while(build==null)
            {
                var next=FindButton("NEXT");
                Assert.IsTrue(next.interactable);
                yield return Click(ButtonCenter(next));
                build=Card("Hacienda");
            }
            yield return Click(ButtonCenter(build));
            var placement=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(placement);
            yield return Click(placement);
            var estate=world.Entities.Single(e=>e.owner==0&&e.def.id==World.MexicanHacienda);
            Until(()=>estate.Complete,920);
            yield return Ready();
            Assert.IsNotNull(game.View.GetComponentsInChildren<Transform>().SingleOrDefault(t=>t.name=="Cantera courtyard arcade"));

            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("REGIONAL REVOLT")));
            yield return Click(ButtonCenter(FindButton("SIERRA COUNCIL")));
            Assert.AreEqual(World.RegionalRevoltJob,town.queue.Single().kind);
            Assert.AreEqual(new Cost(300,0,180),town.queue.Single().paid);
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.That(HasText("HOME CITY · MEXICO CITY"));
            Assert.IsNotNull(Card("DURANGO TIMBER HAUL"));
            Assert.IsNull(Card("SIERRA GRAIN AND SILVER"));
            Until(()=>world.MexicanRevolt(0)!=null,340);
            yield return Ready();
            Assert.AreEqual(2,player.age);
            Assert.That(HasText("SIERRA COUNCIL"));
            Assert.IsNull(Card("DURANGO TIMBER HAUL"));
            var grain=Card("SIERRA GRAIN AND SILVER");
            Assert.IsNotNull(grain);
            int tokens=player.shipmentTokens;
            yield return Click(ButtonCenter(grain));
            Assert.AreEqual(tokens-1,player.shipmentTokens);
            Assert.AreEqual("mx_sierra_council_shipment_2",player.shipments.Single().card);
            Until(()=>player.shipments.Count==0,390);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id=="crate_food"&&Mathf.Abs(e.remaining-460)<.01f));

            game.Hud.CloseModal();
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("REUNIFY")));
            yield return Click(ButtonCenter(FindButton("TABASCO")));
            Assert.AreEqual(new Cost(950,0,850),town.queue.Single().paid);
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.That(HasText("SIERRA COUNCIL"));
            Until(()=>player.age==3,1140);
            yield return Ready();
            Assert.That(HasText("HOME CITY · MEXICO CITY"));
            Assert.IsNotNull(Card("DURANGO TIMBER HAUL"));
            Assert.IsNotNull(Card("TABASCO RIVER CARGO"));
            Assert.IsNull(Card("SIERRA GRAIN AND SILVER"));

            string folder=Environment.GetEnvironmentVariable("FRONTIER_MEXICO_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                game.Hud.CloseModal();
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                var light=new GameObject("Hacienda review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(51,-27,0);
                light.type=LightType.Directional;
                light.intensity=1.53f;
                light.color=new Color(1,.96f,.87f);
                var camera=game.GameCamera;
                var p=estate.position;
                var focus=new Vector3(p.x,world.SurfaceHeight(p)+.55f,p.y);
                camera.aspect=1280f/720;
                camera.orthographicSize=4.15f;
                camera.transform.position=focus+new Vector3(-7,10,-12);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"hacienda.png"));
            }

            bool HasText(string label)=>session.GetComponentsInChildren<Text>().Any(t=>t.text.StartsWith(label));
            Button Card(string label)=>session.GetComponentsInChildren<Button>()
                .FirstOrDefault(b=>b.isActiveAndEnabled&&b.name.StartsWith(label));
            void Until(Func<bool> condition,int ticks)
            {
                for(int tick=0;tick<ticks&&!condition();tick++)world.Tick();
                Assert.IsTrue(condition(),"Condition at "+world.Time.ToString("F1")+"s");
            }
            Vector2 HaciendaSite(Vector2 around)
            {
                for(int radius=0;radius<=11;radius++)
                    for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++)
                    {
                        var candidate=around+new Vector2(x,y);
                        if(world.CanBuild(0,World.MexicanHacienda,candidate)=="")return candidate;
                    }
                throw new InvalidOperationException("No legal Hacienda site");
            }
        }
    }
}
