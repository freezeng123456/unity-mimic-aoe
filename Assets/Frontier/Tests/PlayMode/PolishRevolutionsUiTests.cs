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
    }
}
