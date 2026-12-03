using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class IncaTrailWardenInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator AgeUpUnlocksTheWardensPointerJavelinAndDamagesAFrenchGroup()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();
            var world=game.World;
            var owner=world.Players[0];
            var warden=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaRunner);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(warden);
            yield return Ready();
            Assert.IsFalse(FindButton("RIDGE JAVELIN").interactable);

            owner.resources=new Cost(1200,850,650);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("HIGHLAND DISPATCH")));
            for(int tick=0;tick<760&&owner.age<2;tick++)world.Tick();
            Assert.AreEqual(2,owner.age);
            foreach(var bystander in world.Entities.Where(e=>e.def.damage>0))bystander.attackReadyAt=world.Time+25;
            var origin=warden.position;
            var direction=Enumerable.Range(0,32).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16)))
                .First(forward=>world.Navigation.ClearLine(origin,origin+forward*16,.85f));
            var side=new Vector2(-direction.y,direction.x);
            var primary=SpawnHere("musketeer",1,origin+direction*13);
            var second=SpawnHere("pike",1,primary.position+side*1.65f);
            var friend=SpawnHere(World.IncaGuard,0,primary.position-side*1.6f);
            foreach(var unit in new[]{primary,second,friend})unit.attackReadyAt=world.Time+25;
            game.Controls.Focus(origin+direction*7);
            game.Controls.Select(warden);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Ready();
            Assert.IsTrue(FindButton("RIDGE JAVELIN").interactable);
            yield return Click(ButtonCenter(FindButton("RIDGE JAVELIN")));
            Assert.IsTrue(game.Controls.RidgeJavelinMode);
            var pointer=ScreenPoint(primary.position,world.SurfaceHeight(primary.position)+.68f);
            AssertWorldPoint(pointer);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});
            yield return Ready();
            var aim=session.GetComponentsInChildren<LineRenderer>().Single(ring=>ring.name=="Ridge javelin impact aim");
            var firstMark=aim.GetPosition(0);
            Assert.That(Vector2.Distance(new Vector2(firstMark.x,firstMark.z),primary.position),
                Is.EqualTo(World.RidgeJavelinRadius).Within(.02f));
            yield return new WaitForSecondsRealtime(.24f);
            yield return Click(pointer);
            Assert.IsFalse(game.Controls.RidgeJavelinMode,game.Notice);
            Assert.IsFalse(FindButton("RIDGE JAVELIN").interactable);
            var flight=world.Projectiles.Single(p=>p.ridgeJavelin);
            Assert.AreEqual(primary.id,flight.target);
            Assert.AreEqual(primary.position,flight.end);
            var rig=session.GetComponentsInChildren<UnitRig>().Single(unit=>unit.transform.parent.name=="Entity "+warden.id);
            Assert.IsTrue(rig.JavelinThrow&&rig.GetComponentInChildren<SkinnedMeshRenderer>()!=null);
            for(int tick=0;tick<2;tick++){world.Tick();yield return null;}

            string folder=Environment.GetEnvironmentVariable("FRONTIER_WARDEN_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                var light=new GameObject("Javelin daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(45,-42,0);
                light.type=LightType.Directional;
                light.intensity=1.2f;
                game.Controls.Select(null);
                game.Controls.enabled=false;
                yield return null;
                var focus=(origin+primary.position)*.5f;
                var eye=new Vector3(focus.x,world.SurfaceHeight(focus)+.85f,focus.y);
                var camera=game.GameCamera;
                camera.transform.position=eye+new Vector3(side.x*9-direction.x*2,4.4f,side.y*9-direction.y*2);
                camera.transform.LookAt(eye);
                camera.orthographicSize=4.4f;
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"warden-javelin.png"));
            }
            for(int tick=0;tick<15&&!world.Events.Any(e=>e.kind=="RidgeJavelinImpact");tick++)world.Tick();
            Assert.AreEqual(2,world.Events.Single(e=>e.kind=="RidgeJavelinImpact").amount);
            Assert.Less(primary.hp,world.MaxHp(primary));
            Assert.Less(second.hp,world.MaxHp(second));
            Assert.AreEqual(world.MaxHp(friend),friend.hp);
        }
    }
}
