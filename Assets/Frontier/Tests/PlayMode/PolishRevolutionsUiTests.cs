using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class PolishRevolutionsUiTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator LivonianChoiceSwitchesWarsawAndFinishesABastionWithCivilianBuilders()
        {
            game.PlayerCivilization=World.Poland;
            game.OpponentCivilization=World.Denmark;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var p=world.Players[0];
            p.age=3;
            p.resources=new Cost(2400,1800,1500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var workers=world.Entities.Where(e=>e.owner==0&&e.Worker).ToArray();
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("REVOLUTION")));
            Assert.IsTrue(FindButton("JOIN FRONTIER HOST").interactable);
            yield return Click(ButtonCenter(FindButton("JOIN LIVONIAN LEAGUE")));
            var job=town.queue.Single();
            Assert.AreEqual(World.PolishLivonianLeague,job.item);
            Assert.AreEqual(new Cost(400,230,300),job.paid);
            Until(()=>world.HasPolishLivonianLeague(0),530);
            Assert.IsTrue(workers.All(e=>e.Alive&&e.Worker));
            Assert.AreEqual(3,p.age);

            world.AwardXp(0,1200,0,"Livonian shipment review");
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.That(session.GetComponentsInChildren<Text>().Any(t=>t.text.StartsWith("WARSAW · LIVONIAN LEAGUE")));
            Assert.IsFalse(session.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("BORDER BOWS")));
            var order=FindButton("ORDER REINFORCEMENTS");
            yield return Click(ButtonCenter(order));
            Assert.AreEqual("pl_league_order",p.shipments.Single().card);
            game.Hud.CloseModal();
            Until(()=>p.shipments.Count==0,440);
            Assert.AreEqual(7,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.PolishOrderFootman));

            var bastion=Build(World.PolishCharterBastion,town.position+new Vector2(9,8),workers.Take(3));
            var house=Build("house",town.position+new Vector2(6,-9),workers.Skip(3));
            Until(()=>bastion.Complete&&house.Complete,730);
            game.Controls.Select(bastion);
            yield return Ready();
            Assert.IsTrue(FindButton("Order Footman").interactable);
            yield return Click(ButtonCenter(FindButton("Order Footman")));
            Assert.AreEqual(World.PolishOrderFootman,bastion.queue.Single().item);
            Until(()=>bastion.queue.Count==0,370);

            string folder=Environment.GetEnvironmentVariable("FRONTIER_POLISH_REVOLUTION_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                var light=new GameObject("Bastion review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(49,-27,0);
                light.type=LightType.Directional;
                light.intensity=1.5f;
                light.color=new Color(1,.96f,.87f);
                var camera=game.GameCamera;
                var focus=new Vector3(bastion.position.x,.8f,bastion.position.y-1.12f);
                camera.aspect=16f/9;
                camera.orthographicSize=5.5f;
                camera.transform.position=focus+new Vector3(4,9,-13);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"charter-bastion.png"));
            }

            EntityState Build(string definition,Vector2 center,System.Collections.Generic.IEnumerable<EntityState> crew)
            {
                var point=Enumerable.Range(0,12).SelectMany(r=>Enumerable.Range(-r,r*2+1)
                    .SelectMany(x=>Enumerable.Range(-r,r*2+1).Select(y=>center+new Vector2(x,y))))
                    .First(candidate=>world.CanBuild(0,definition,candidate)=="");
                var built=world.Issue(new GameCommand{kind=CommandKind.Build,item=definition,point=point,
                    actors=crew.Select(e=>e.id).ToArray()});
                Assert.IsTrue(built.accepted,built.reason);
                return world.Entities.Single(e=>e.owner==0&&e.def.id==definition&&e.position==point);
            }

            void Until(Func<bool> predicate,int limit)
            {
                for(int i=0;i<limit&&!predicate();i++)world.Tick();
                Assert.IsTrue(predicate(),"Condition at "+world.Time.ToString("F1")+"s");
            }
        }

        [UnityTest]
        public IEnumerator HungarianChoiceConvertsSettlersAndDeliversDanubianCavalry()
        {
            yield return IndustrialChoice(World.PolishHungarianUprising,"HUNGARIAN UPRISING",World.PolishGrenzer,
                "DANUBIAN CAVALRY","pl_hungary_hussars",World.PolishMagyarHussar);
        }

        [UnityTest]
        public IEnumerator AmericanChoiceConvertsSettlersAndDeliversPulaskiCavalry()
        {
            yield return IndustrialChoice(World.PolishAmericanVolunteers,"AMERICAN VOLUNTEERS",World.PolishContinentalMilitia,
                "PULASKI CAVALRY LEGION","pl_america_legion",World.PolishPulaskiUhlan);
        }

        IEnumerator IndustrialChoice(string route,string title,string levy,string cardName,string card,string unit)
        {
            game.PlayerCivilization=World.Poland;
            game.OpponentCivilization=World.Denmark;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(2600,1800,1700);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var crew=world.Entities.Where(e=>e.owner==0&&e.Worker).ToArray();
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("REVOLUTION")));
            Assert.IsTrue(FindButton("JOIN WARSAW DIRECTORATE").interactable);
            Assert.IsTrue(FindButton("JOIN HUNGARIAN UPRISING").interactable);
            Assert.IsTrue(FindButton("JOIN AMERICAN VOLUNTEERS").interactable);
            yield return Click(ButtonCenter(FindButton("JOIN "+title)));
            Assert.AreEqual(route,town.queue.Single().item);
            for(int i=0;i<650&&player.revolutionId!=route;i++)world.Tick();
            Assert.AreEqual(route,player.revolutionId);
            Assert.IsTrue(crew.All(e=>e.def.id==levy));
            world.AwardXp(0,1200,town.id,"Polish industrial route review");
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(t=>t.text.StartsWith("WARSAW · "+title)));
            yield return Click(ButtonCenter(FindButton(cardName)));
            Assert.AreEqual(card,player.shipments.Single().card);
            game.Hud.CloseModal();
            for(int i=0;i<450&&player.shipments.Count>0;i++)world.Tick();
            Assert.AreEqual(world.Rules.Card(card).count,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==unit));
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("CIVILIAN GOVERNMENT")));
            Assert.IsTrue(FindButton("REBUILD CIVILIAN GOVERNMENT").interactable);
        }

        [UnityTest]
        public IEnumerator WarsawFactoryWagonDeploysAndProducesAnArsenalGunThroughHud()
        {
            game.PlayerCivilization=World.Poland;
            game.OpponentCivilization=World.Denmark;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(2400,1800,1500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("REVOLUTION")));
            Assert.IsFalse(session.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("JOIN FRONTIER HOST")));
            yield return Click(ButtonCenter(FindButton("JOIN WARSAW DIRECTORATE")));
            Assert.AreEqual(World.PolishWarsawDirectorate,town.queue.Single().item);
            Until(()=>world.HasPolishWarsawDirectorate(0),610);

            world.AwardXp(0,1500,0,"Warsaw industry review");
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(t=>t.text.StartsWith("WARSAW DIRECTORATE")));
            yield return Click(ButtonCenter(FindButton("ARSENAL GRANT")));
            Assert.AreEqual("pl_warsaw_arsenal",player.shipments.Single().card);
            game.Hud.CloseModal();
            Until(()=>player.shipments.Count==0,460);

            var wagon=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id=="factory_wagon");
            var target=Enumerable.Range(-9,19).SelectMany(y=>Enumerable.Range(-9,19)
                .Select(x=>town.position+new Vector2(x,y))).OrderBy(p=>(p-wagon.position).sqrMagnitude)
                .First(p=>world.CanBuild(0,"factory",p)=="");
            game.Controls.RestoreCamera(target,14);
            game.Controls.Select(wagon);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BUILD FACTORY")));
            var pointer=ScreenPoint(target);
            AssertWorldPoint(pointer);
            yield return Click(pointer);
            Assert.AreEqual(1,wagon.orders.Count,game.Notice);
            Assert.AreEqual(OrderKind.DeployFactory,wagon.orders.Single().kind);
            Until(()=>!wagon.Alive,450);
            var factory=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id=="factory");
            Until(()=>factory.Complete,650);

            world.Spawn("house",0,town.position+new Vector2(12,8));
            world.Spawn("house",0,town.position+new Vector2(12,-8));
            game.Controls.Select(factory);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ARTILLERY")));
            Assert.AreEqual("artillery",factory.factoryMode);
            Until(()=>world.Events.Any(e=>e.kind=="FactoryArtilleryProduced"&&e.message==World.PolishArsenalGun),820);
            var gun=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.PolishArsenalGun);
            Assert.AreEqual(6,gun.def.population);

            var targetPosition=Enumerable.Range(-14,29).SelectMany(y=>Enumerable.Range(-14,29)
                .Select(x=>gun.position+new Vector2(x,y)))
                .First(p=>Vector2.Distance(p,gun.position)>12&&world.Navigation.IsWalkable(p,2.5f));
            var targetBarracks=world.Spawn("barracks",1,targetPosition);
            game.Controls.RestoreCamera(targetBarracks.position,15);
            game.Controls.Select(gun);
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0,targetBarracks));
            yield return Ready();
            var buildingPointer=ScreenPoint(targetBarracks.position);
            AssertWorldPoint(buildingPointer);
            yield return Click(buildingPointer,MouseButton.Right);
            Assert.AreEqual(OrderKind.Attack,gun.orders.Single().kind);
            Assert.AreEqual(targetBarracks.id,gun.orders.Single().target);
            Until(()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==gun.id&&e.target==targetBarracks.id),175);
            var hit=world.Events.First(e=>e.kind=="Damage"&&e.entity==gun.id&&e.target==targetBarracks.id);
            TestContext.WriteLine($"Arsenal gun {gun.id} damaged the selected barracks {targetBarracks.id} for {hit.amount:0.#} at {hit.time:0.0}s.");

            string folder=Environment.GetEnvironmentVariable("FRONTIER_WARSAW_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                var light=new GameObject("Arsenal review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(49,-27,0);
                light.type=LightType.Directional;
                light.intensity=1.5f;
                light.color=new Color(1,.96f,.87f);
                var camera=game.GameCamera;
                var middle=Vector2.Lerp(factory.position,gun.position,.64f);
                var focus=new Vector3(middle.x,.8f,middle.y);
                var awayFromTown=(gun.position-town.position).normalized;
                camera.aspect=16f/9;
                camera.orthographicSize=5.4f;
                camera.transform.position=focus+new Vector3(awayFromTown.x*12,10,awayFromTown.y*12);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"warsaw-arsenal.png"));
            }

            void Until(Func<bool> ready,int ticks)
            {
                for(int i=0;i<ticks&&!ready();i++)world.Tick();
                Assert.IsTrue(ready(),"Condition at "+world.Time.ToString("F1")+" seconds");
            }
        }
    }
}
