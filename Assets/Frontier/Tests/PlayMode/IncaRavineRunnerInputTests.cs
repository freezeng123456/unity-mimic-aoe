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
    public sealed class IncaRavineRunnerInputTests : NativeInputFixture
    {
        [UnityTest] public IEnumerator TrainSprintAndTargetAFieldCannonThroughPointerOrders()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.StartMatch();game.enabled=false;
            yield return Ready();
            var world=game.World;
            var owner=world.Players[0];
            owner.age=2;
            owner.resources=new Cost(900,500,500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var site=Enumerable.Range(10,8).SelectMany(distance=>Enumerable.Range(0,24)
                .Select(i=>town.position+new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12))*distance))
                .First(point=>world.CanBuild(0,World.IncaLodge,point)=="");
            var lodge=SpawnHere(World.IncaLodge,0,site);
            game.Controls.Select(lodge);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Ravine Runner")));
            Assert.AreEqual(World.IncaRavineRunner,lodge.queue.Single().item);
            for(int i=0;i<300&&lodge.queue.Count>0;i++)world.Tick();
            var runner=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaRavineRunner);
            Vector2 origin=runner.position;
            var firingLine=Enumerable.Range(0,32)
                .Select(i=>origin+new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16))*12)
                .First(point=>world.Navigation.ClearLine(origin,point,.75f));
            var cannon=SpawnHere("cannon",1,firingLine);
            world.Issue(new GameCommand{player=1,kind=CommandKind.Order,actors=new[]{cannon.id},order=OrderKind.Hold});
            game.Controls.Focus(Vector2.Lerp(origin,firingLine,.54f));
            game.Controls.Select(runner);
            yield return new WaitForSecondsRealtime(.26f);
            yield return Ready();
            var rig=session.GetComponentsInChildren<SkinnedTroopPose>()
                .Single(unit=>unit.transform.parent.name=="Entity "+runner.id);
            var knee=rig.GetComponentsInChildren<Transform>().First(bone=>bone.name=="calf_l");
            Quaternion restingKnee=knee.localRotation;
            yield return Click(ButtonCenter(FindButton("SPRINT")));
            Assert.IsTrue(World.RavineSprintActive(runner,world.Time),game.Notice);
            var target=ScreenPoint(cannon.position,world.SurfaceHeight(cannon.position)+.59f);
            AssertWorldPoint(target);
            yield return Click(target,MouseButton.Right);
            Assert.AreEqual(OrderKind.Attack,runner.orders.Single().kind,game.Notice);
            Assert.AreEqual(cannon.id,runner.orders.Single().target);

            bool runningAnimation=false;
            for(int i=0;i<12;i++)
            {
                world.Tick();
                yield return new WaitForSecondsRealtime(.025f);
                runningAnimation|=Quaternion.Angle(restingKnee,knee.localRotation)>5;
            }
            Assert.Greater(Vector2.Distance(origin,runner.position),5,runner.status);
            Assert.IsTrue(runningAnimation,"The moving skinned knee must flex while sprinting");
            SimEvent strike=null;
            for(int i=0;i<50&&strike==null;i++)
            {
                world.Tick();
                strike=world.Events.FirstOrDefault(e=>e.kind=="Fire"&&e.entity==runner.id&&e.target==cannon.id);
            }
            Assert.IsNotNull(strike);
            Assert.IsTrue(strike.fireMelee);
            Assert.AreEqual(32.4f,strike.amount,.01f);
            yield return Ready();
            string output=Environment.GetEnvironmentVariable("FRONTIER_RAVINE_REVIEW");
            if(string.IsNullOrEmpty(output))yield break;
            Directory.CreateDirectory(output);
            var light=new GameObject("Ravine Runner daylight").AddComponent<Light>();
            light.transform.SetParent(session.transform,false);
            light.transform.rotation=Quaternion.Euler(47,-42,0);
            light.type=LightType.Directional;light.intensity=1.25f;light.color=new Color(1,.96f,.88f);
            game.Controls.Select(null);game.Controls.enabled=false;
            yield return null;
            var focus=(runner.position+cannon.position)*.5f;
            Vector2 side=new Vector2(cannon.position.y-runner.position.y,runner.position.x-cannon.position.x).normalized;
            if(Vector2.Dot(side,focus-lodge.position)<0)side=-side;
            var eye=new Vector3(focus.x,world.SurfaceHeight(focus)+.7f,focus.y);
            var camera=game.GameCamera;
            camera.transform.position=eye+new Vector3(side.x*4.8f,2.8f,side.y*4.8f);
            camera.transform.LookAt(eye);
            camera.orthographicSize=2.0f;
            CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"ravine-runner.png"));
        }
    }
}
