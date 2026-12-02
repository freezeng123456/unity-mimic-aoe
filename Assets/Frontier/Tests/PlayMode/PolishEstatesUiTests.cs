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
    public sealed class PolishEstatesUiTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator PastureButtonsTrainAndProcessLivestockAndWarsawKeepsItsQuotedCargo()
        {
            game.PlayerCivilization=World.Poland;
            game.OpponentCivilization=World.Denmark;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var owner=world.Players[0];
            owner.age=2;
            owner.resources=new Cost(1500,1300,1000);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var center=town.position+new Vector2(9,8);
            var point=Enumerable.Range(0,12).SelectMany(r=>Enumerable.Range(-r,r*2+1)
                .SelectMany(x=>Enumerable.Range(-r,r*2+1).Select(y=>center+new Vector2(x,y))))
                .First(p=>world.CanBuild(0,World.PolishFolwark,p)=="");
            var workers=world.Entities.Where(e=>e.owner==0&&e.Worker).Take(3).Select(e=>e.id).ToArray();
            Accept(new GameCommand{kind=CommandKind.Build,actors=workers,item=World.PolishFolwark,point=point});
            var estate=world.Entities.Single(e=>e.owner==0&&e.def.id==World.PolishFolwark);
            Until(()=>estate.Complete,620);

            game.Controls.Select(estate);
            yield return Ready();
            Assert.IsFalse(FindButton("Manor Pig").interactable);
            yield return Click(ButtonCenter(FindButton("PASTURE CHARTER")));
            Assert.AreEqual(FolwarkCharter.Pasture,estate.folwarkCharter);
            yield return Click(ButtonCenter(FindButton("Manor Pig")));
            Assert.AreEqual(new Cost(55,15,0),estate.queue.Single().paid);
            Until(()=>estate.queue.Count==0,250);
            var pig=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.PolishPig);
            game.Controls.Select(pig);
            yield return Ready();
            Assert.That(game.View.GetComponentsInChildren<Transform>().Any(t=>t.name=="Pig head pivot"));
            Until(()=>pig.polishPigFedSeconds>=World.PolishPigMaturity,860);
            yield return Ready();

            string output=Environment.GetEnvironmentVariable("FRONTIER_ESTATE_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                game.Controls.enabled=false;
                var light=new GameObject("Pasture review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(50,-27,0);
                light.type=LightType.Directional;
                light.intensity=1.5f;
                light.color=new Color(1,.96f,.87f);
                var camera=game.GameCamera;
                Vector2 midpoint=Vector2.Lerp(pig.position,estate.position,.42f);
                Vector3 focus=new Vector3(midpoint.x,.55f,midpoint.y);
                camera.aspect=16f/9;
                camera.orthographicSize=4.2f;
                camera.transform.position=focus+new Vector3(6,9,-13);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"pasture-and-pig.png"));
                game.Controls.enabled=true;
                yield return Ready();
            }

            yield return Click(ButtonCenter(FindButton("PROCESS PIG")));
            Assert.IsFalse(pig.Alive);
            Assert.That(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id=="crate_food"&&Mathf.Abs(e.remaining-155)<.01f));

            world.AwardXp(0,1500,0,"Review shipment opportunity");
            game.Hud.ShowHomeCity();
            yield return Ready();
            var before=FindButton("COUNTY STANDARDS");
            Assert.That(before.GetComponentsInChildren<Text>().Any(t=>t.text=="×4"));
            yield return Click(ButtonCenter(before));
            var quote=owner.shipments.Single();
            Assert.AreEqual(4,quote.quotedUnits);
            world.Remove(estate,1);
            yield return Ready();
            Assert.AreEqual(3,world.ShipmentCargoCount(0,world.Rules.Card(quote.card)));
            Assert.That(FindButton("COUNTY STANDARDS").GetComponentsInChildren<Text>().Any(t=>t.text=="×4"));
            Until(()=>owner.shipments.Count==0,410);
            Assert.AreEqual(4,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.PolishMarksman));

            void Accept(GameCommand command)
            {
                var result=world.Issue(command);
                Assert.IsTrue(result.accepted,result.reason);
            }
            void Until(Func<bool> done,int ticks)
            {
                for(int i=0;i<ticks&&!done();i++)world.Tick();
                Assert.IsTrue(done(),"Condition at "+world.Time.ToString("F1")+"s");
            }
        }
    }
}
