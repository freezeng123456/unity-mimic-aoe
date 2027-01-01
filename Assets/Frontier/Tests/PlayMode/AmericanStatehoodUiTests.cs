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
    public sealed class AmericanStatehoodUiTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator FederalFleetShipmentAndFullSteamWorkThroughTheNativeHud()
        {
            game.PlayerCivilization=World.UnitedStates;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.SelectedMap=MapTopology.River;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(4500,4500,4500);
            player.deck.Clear();
            player.deck.Add(World.AmericanDualFleetCard);
            player.deck.Add(World.MississippiSteamersCard);
            world.AwardXp(0,3000,0,"Federal fleet input");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            for(int i=0;i<2;i++)world.Spawn("house",0,town.position+new Vector2(-9,-12+i*7));
            world.Spawn("dock",0,new Vector2(55,28));
            yield return Ready();

            game.Hud.ShowHomeCity();
            yield return Ready();
            var pair=FindButton("1 IRONCLAD + 1 STEAMER");
            Assert.IsTrue(pair.name.Contains("10 population"));
            yield return Click(ButtonCenter(pair));
            Assert.AreEqual(World.AmericanDualFleetCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.AmericanDualFleetCard).travel+.1f);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("MISSISSIPPI STEAMERS")));
            Assert.AreEqual(World.MississippiSteamersCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.MississippiSteamersCard).travel+.1f);
            game.Hud.CloseModal();
            var ship=world.Entities.Single(e=>e.Alive&&e.def.id==World.AmericanSteamer);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.def.id==World.AmericanIronclad));
            Assert.AreEqual(ship.def.hp*1.35f,ship.hp,.001f);
            game.Controls.Select(ship);
            yield return Ready();
            float speed=world.Speed(ship);
            yield return Click(ButtonCenter(FindButton("FULL STEAM")));
            Assert.IsTrue(World.FullSteamActive(ship,world.Time));
            Assert.AreEqual(speed*1.4f,world.Speed(ship),.001f);
            Assert.IsFalse(FindButton("FULL STEAM").interactable);
            world.Tick(World.FullSteamCooldown+.1f);
            yield return Ready();
            Assert.IsTrue(FindButton("FULL STEAM").interactable);
        }

        [UnityTest]
        public IEnumerator StatehoodRevealsItsTwoPhiladelphiaCardsAndThePlayerCanSendOne()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int page=Array.FindIndex(game.Rules.civs,civ=>civ.id==World.UnitedStates)/4;
            for(int i=0;i<page;i++)yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("UNITED STATES\n")));
            game.OpponentCivilization=World.Inca;
            game.SelectedMap=MapTopology.Winding;
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var player=world.Players[0];
            Assert.AreEqual(World.UnitedStates,player.civilization);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var surveyor=world.Entities.Single(e=>e.owner==0&&e.def.id==World.AmericanSurveyor);
            Assert.IsNotNull(Model(surveyor).GetComponentInChildren<SkinnedTroopPose>());
            player.resources+=new Cost(2300,1100,1500);
            world.AwardXp(0,1000,0,"Federal card review");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            Assert.AreEqual(5,session.GetComponentsInChildren<RawImage>().Count(i=>i.name=="State landscape"&&i.texture!=null));
            Assert.IsTrue(FindButton("NEW HAMPSHIRE").interactable);
            yield return Click(ButtonCenter(FindButton("NEW YORK")));
            Assert.AreEqual("usa_new_york_2",town.queue.Single().choice);
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.IsNull(Card("NEW YORK FLOUR CONTRACTS"));
            Assert.IsNull(Card("HUDSON WHARF TIMBER"));
            StepUntil(()=>player.age==2,930);
            yield return Ready();
            Assert.That(session.GetComponentsInChildren<Text>().Any(label=>label.text.StartsWith("HOME CITY · PHILADELPHIA")));
            var flour=Card("NEW YORK FLOUR CONTRACTS");
            Assert.IsNotNull(flour);
            Assert.IsTrue(flour.interactable);
            Assert.IsNotNull(Card("HUDSON WHARF TIMBER"));
            Assert.IsNull(Card("COUNTY MUSTER ROLLS"));
            int opportunities=player.shipmentTokens;
            yield return Click(ButtonCenter(flour));
            Assert.AreEqual(opportunities-1,player.shipmentTokens);
            Assert.AreEqual("usa_new_york_flour_2",player.shipments.Single().card);
            StepUntil(()=>player.shipments.Count==0,400);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id=="crate_food"&&Mathf.Abs(e.remaining-360)<.01f));

            game.Hud.CloseModal();
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("PENNSYLVANIA")));
            StepUntil(()=>player.age==3,1130);

            var settlers=world.Entities.Where(e=>e.owner==0&&e.Worker).Take(3).ToArray();
            var armorySite=BuildSite(town.position+Vector2.left*9);
            var build=world.Issue(new GameCommand{kind=CommandKind.Build,item=World.AmericanArmory,point=armorySite,
                actors=settlers.Select(e=>e.id).ToArray()});
            Assert.IsTrue(build.accepted,build.reason);
            var armory=world.Entities.Single(e=>e.owner==0&&e.def.id==World.AmericanArmory);
            StepUntil(()=>armory.Complete,880);
            yield return Ready();
            Assert.IsNotNull(Model(armory).GetComponentsInChildren<Transform>().SingleOrDefault(t=>t.name=="Masonry arch 0"));
            game.Controls.Select(armory);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            Assert.IsTrue(game.Hud.IsResearchPaletteOpen);
            yield return Click(ButtonCenter(FindButton("Rifle Sighting")));
            Assert.AreEqual(new Cost(0,95,150),armory.queue.Single().paid);
            StringAssert.Contains("active or pending",world.ShipmentReason(0,"usa_pennsylvania_sighting_3"));
            StepUntil(()=>player.technologies.Contains("usa_rifle_sighting"),380);
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.IsNotNull(Card("LANCASTER RIFLE SIGHTS"));
            Assert.IsFalse(Card("LANCASTER RIFLE SIGHTS").interactable,"The shipment and armory provide the same upgrade once");

            string folder=Environment.GetEnvironmentVariable("FRONTIER_USA_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                game.Hud.CloseModal();
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                Directory.CreateDirectory(folder);
                var light=new GameObject("Federal Armory review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(48,-28,0);
                light.type=LightType.Directional;
                light.intensity=1.5f;
                light.color=new Color(1,.95f,.86f);
                var camera=game.GameCamera;
                var center=armory.position+new Vector2(0,-1);
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+.7f,center.y);
                camera.aspect=1280f/720;
                camera.orthographicSize=4.5f;
                camera.transform.position=focus+new Vector3(-6,8,-13);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"federal-armory.png"));
            }

            Button Card(string prefix)=>session.GetComponentsInChildren<Button>()
                .SingleOrDefault(button=>button.isActiveAndEnabled&&button.name.StartsWith(prefix));
            Transform Model(EntityState entity)=>game.View.GetComponentsInChildren<Transform>()
                .Single(t=>t.name=="Entity "+entity.id);
            void StepUntil(Func<bool> ready,int ticks)
            {
                for(int step=0;step<ticks&&!ready();step++)world.Tick();
                Assert.IsTrue(ready(),"Condition unmet at "+world.Time.ToString("F1")+" seconds");
            }
            Vector2 BuildSite(Vector2 near)
            {
                for(int r=0;r<=11;r++)
                    for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++)
                    {
                        var point=near+new Vector2(x,y);
                        if(world.CanBuild(0,World.AmericanArmory,point)=="")return point;
                    }
                throw new InvalidOperationException("No legal visible armory site");
            }
        }
    }
}
