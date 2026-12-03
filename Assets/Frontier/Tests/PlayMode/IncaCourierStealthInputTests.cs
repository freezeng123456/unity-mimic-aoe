using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class IncaCourierStealthInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator AgeUpCourierUsesTheStealthAndAutoScoutButtonsToPassAnArmedSentry()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="river";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=7501;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();
            var world=game.World;
            var owner=world.Players[0];
            owner.resources=new Cost(1200,850,650);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("HIGHLAND DISPATCH")));
            for(int tick=0;tick<760&&owner.age<2;tick++)world.Tick();
            var courier=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaCourier);
            Assert.AreEqual(2,owner.age);
            var anchor=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            foreach(var entity in world.Entities.Where(e=>e.Alive&&e.def.id!="town"&&e.id!=courier.id&&e.id!=anchor.id).ToArray())
                world.Remove(entity);
            var sentry=SpawnHere("musketeer",1,new Vector2(60,33));
            var hold=world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{sentry.id}});
            Assert.IsTrue(hold.accepted,hold.reason);
            var start=new Vector2(40,26);
            var route=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{courier.id},point=start});
            Assert.IsTrue(route.accepted,route.reason);
            for(int tick=0;tick<500&&courier.orders.Count>0;tick++)world.Tick();
            Assert.That(Vector2.Distance(courier.position,start),Is.LessThan(.25f));
            var across=new Vector2(78,26);
            var alternate=new Vector2(42,70);
            var fog=Enumerable.Repeat((int)VisibilityState.Explored,128*128*world.Players.Length).ToArray();
            fog[(int)across.x*128+(int)across.y]=(int)VisibilityState.Unexplored;
            fog[(int)alternate.x*128+(int)alternate.y]=(int)VisibilityState.Unexplored;
            world.Fog.RestoreState(fog);
            world.Fog.Tick(world.Entities);
            game.Controls.Focus(courier.position);
            game.Controls.Select(courier);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("AUTO SCOUT")));
            world.Tick();
            Assert.AreEqual(alternate,courier.orders.Single().resolvedPoint);
            yield return Click(ButtonCenter(FindButton("STOP SCOUTING")));
            yield return Click(ButtonCenter(FindButton("ENTER STEALTH")));
            Assert.IsTrue(courier.stealth);
            yield return Click(ButtonCenter(FindButton("AUTO SCOUT")));
            world.Tick();
            Assert.AreEqual(across,courier.orders.Single().resolvedPoint);

            for(int tick=0;tick<100&&courier.position.x<56;tick++)world.Tick();
            Assert.GreaterOrEqual(courier.position.x,56);
            Assert.That(Vector2.Distance(courier.position,sentry.position),Is.LessThan(sentry.def.range));
            Assert.AreEqual(VisibilityState.Visible,world.Fog.At(1,courier.position));
            Assert.IsFalse(world.IsVisible(1,courier));
            Assert.IsFalse(world.Events.Any(e=>e.kind=="Fire"&&e.entity==sentry.id&&e.target==courier.id));
            game.Controls.Focus(courier.position);
            yield return Ready();
            var rig=session.GetComponentsInChildren<UnitRig>().Single(unit=>unit.transform.parent.name=="Entity "+courier.id);
            var skinned=rig.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.IsNotNull(skinned,"The courier should use a visible skinned body");
            Assert.IsTrue(skinned.enabled);
            var knee=rig.GetComponentsInChildren<Transform>().Single(bone=>bone.name=="calf_l");
            Quaternion initialKnee=knee.localRotation;
            bool bent=false;
            for(int tick=0;tick<7;tick++)
            {
                world.Tick();
                yield return null;
                bent|=Quaternion.Angle(initialKnee,knee.localRotation)>5;
            }
            Assert.IsTrue(bent,"A skinned calf articulates as the concealed courier advances");
            Assert.Less(rig.ScoutBody.localPosition.y,-.1f,"The locally visible courier uses the concealed posture");

            string folder=Environment.GetEnvironmentVariable("FRONTIER_COURIER_STEALTH_REVIEW");
            if(string.IsNullOrEmpty(folder))yield break;
            Directory.CreateDirectory(folder);
            var light=new GameObject("Scout daylight").AddComponent<Light>();
            light.transform.SetParent(session.transform,false);
            light.type=LightType.Directional;
            light.transform.rotation=Quaternion.Euler(45,-42,0);
            light.intensity=1.2f;
            game.Controls.Select(null);
            game.Controls.enabled=false;
            yield return null;
            var focus=(courier.position+sentry.position)*.5f;
            var eye=new Vector3(focus.x,world.SurfaceHeight(focus)+.8f,focus.y);
            var camera=game.GameCamera;
            camera.transform.position=eye+new Vector3(-6,4,4.1f);
            camera.transform.LookAt(eye);
            camera.orthographicSize=3.4f;
            CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"courier-stealth.png"));
        }
    }
}
