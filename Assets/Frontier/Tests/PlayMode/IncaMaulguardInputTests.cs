using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class IncaMaulguardInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator TrainMaulguardSwingWithBothHandsAndSelectTheStoneOath()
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
            owner.age=3;
            owner.resources=new Cost(900,500,500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Vector2 BuildSite(string id)=>Enumerable.Range(10,9).SelectMany(distance=>Enumerable.Range(0,24)
                .Select(i=>town.position+new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12))*distance))
                .First(point=>world.CanBuild(0,id,point)=="");
            var hall=SpawnHere(World.IncaReserveHall,0,BuildSite(World.IncaReserveHall));
            var court=SpawnHere(World.IncaPlaza,0,BuildSite(World.IncaPlaza));
            game.Controls.Select(court);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("STONE OATH")));
            Assert.AreEqual(IncaCeremonyMode.StoneOath,court.incaCeremony);

            game.Controls.Select(hall);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Terrace Maulguard")));
            Assert.AreEqual(World.IncaMaulguard,hall.queue.Single().item);
            for(int i=0;i<370&&hall.queue.Count>0;i++)world.Tick();
            var guard=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaMaulguard);
            var origin=guard.position;
            var forward=Enumerable.Range(0,32).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16)))
                .First(direction=>world.Navigation.ClearLine(origin,origin+direction*10,.8f));
            var side=new Vector2(-forward.y,forward.x);
            var primary=SpawnHere("pike",1,origin+forward*6);
            var nearby=SpawnHere("pike",1,primary.position+forward*.42f+side*1.32f);
            foreach(var soldier in new[]{primary,nearby})
            {
                soldier.hold=true;
                soldier.attackReadyAt=world.Time+10;
            }
            game.Controls.Focus(origin+forward*4);
            game.Controls.Select(guard);
            yield return new WaitForSecondsRealtime(.26f);
            yield return Ready();
            var rig=session.GetComponentsInChildren<UnitRig>().Single(unit=>unit.transform.parent.name=="Entity "+guard.id);
            var troopPose=rig.GetComponent<SkinnedTroopPose>();
            Assert.IsTrue(rig.HeavyMaul&&rig.TwoHandedBlade&&troopPose!=null);
            var target=ScreenPoint(primary.position,world.SurfaceHeight(primary.position)+.67f);
            AssertWorldPoint(target);
            yield return Click(target,MouseButton.Right);
            Assert.AreEqual(OrderKind.Attack,guard.orders.Single().kind,game.Notice);
            Assert.AreEqual(primary.id,guard.orders.Single().target);
            for(int i=0;i<45&&guard.fireAt<0;i++){world.Tick();yield return null;}
            Assert.Greater(guard.fireAt,world.Time);
            var startRotation=rig.WeaponPivot.rotation;
            for(int i=0;i<15&&!world.Events.Any(e=>e.kind=="MeleeAreaHit"&&e.entity==guard.id);i++)
            {
                world.Tick();
                yield return null;
            }
            Assert.IsTrue(world.Events.Any(e=>e.kind=="MeleeAreaHit"&&e.entity==guard.id&&e.target==primary.id));
            Assert.Less(nearby.hp,world.MaxHp(nearby));
            world.Tick();
            yield return null;
            Assert.Greater(Quaternion.Angle(startRotation,rig.WeaponPivot.rotation),18);
            Assert.Less(Vector3.Distance(troopPose.LeftGrip,rig.WeaponPivot.TransformPoint(Vector3.down*.28f)),.15f);
            Assert.Less(Vector3.Distance(troopPose.RightGrip,rig.WeaponPivot.position),.07f);

            string review=Environment.GetEnvironmentVariable("FRONTIER_MAUL_REVIEW");
            if(string.IsNullOrEmpty(review))yield break;
            Directory.CreateDirectory(review);
            var light=new GameObject("Combat daylight").AddComponent<Light>();
            light.transform.SetParent(session.transform,false);
            light.transform.rotation=Quaternion.Euler(47,-42,0);
            light.type=LightType.Directional;
            light.intensity=1.2f;
            game.Controls.Select(null);
            game.Controls.enabled=false;
            yield return null;
            var focus=(guard.position+primary.position)*.5f;
            var eye=new Vector3(focus.x,world.SurfaceHeight(focus)+.9f,focus.y);
            var camera=game.GameCamera;
            camera.transform.position=eye+new Vector3(-side.x*4.9f-forward.x*1.1f,2.25f,-side.y*4.9f-forward.y*1.1f);
            camera.transform.LookAt(eye);
            camera.orthographicSize=1.9f;
            CombatPresentationTests.CaptureCamera(camera,Path.Combine(review,"maulguard.png"));
        }
    }
}
