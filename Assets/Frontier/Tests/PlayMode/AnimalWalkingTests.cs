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
    public sealed class AnimalWalkingTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator DeerSheepAndCattleArticulateThroughRealMovementAndSettleAtRest()
        {
            game.PlayerCivilization=World.Hausa;
            game.OpponentCivilization=World.Indian;
            game.SelectedMap=MapTopology.Winding;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var cow=FindEntity(World.HausaZebu);
            var deer=FindEntity("deer");
            var sheep=FindEntity(World.Sheep);
            var animals=new[]{deer,cow,sheep};
            var gaits=animals.Select(a=>session.GetComponentsInChildren<QuadrupedWalk>()
                .Single(g=>g.transform.parent.name=="Entity "+a.id)).ToArray();
            var hips=gaits.Select(g=>g.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(" hip")).ToArray()).ToArray();
            var knees=gaits.Select(g=>g.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(" knee")).ToArray()).ToArray();
            var hooves=gaits.Select(g=>g.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(" hoof")&&t.parent.name.EndsWith(" knee")).ToArray()).ToArray();
            var hoofHeight=hooves.Select((set,index)=>set.Select(hoof=>gaits[index].transform.InverseTransformPoint(hoof.position).y).ToArray()).ToArray();
            Assert.IsTrue(hips.All(legs=>legs.Length==4));
            Assert.IsTrue(knees.All(legs=>legs.Length==4));
            Assert.IsTrue(hooves.All(legs=>legs.Length==4));

            var destination=Enumerable.Range(0,16).Select(i=>cow.position+
                    new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*8)
                .First(goal=>world.Navigation.ClearLine(cow.position,goal,cow.def.radius)&&
                    world.Layout.LandRegion(goal)==world.Layout.LandRegion(cow.position));
            game.Controls.Focus(destination);
            game.Controls.Select(cow);
            yield return Ready();
            var pointer=ScreenPoint(destination);
            AssertWorldPoint(pointer);
            yield return Click(pointer,MouseButton.Right);
            Assert.IsTrue(cow.orders.Any(order=>order.kind==OrderKind.Move),"The cow must receive a real pointer movement order");

            var sawKneeMotion=new bool[animals.Length][];
            var sawLift=new bool[animals.Length];
            var first=animals.Select(a=>a.position).ToArray();
            var steps=new int[animals.Length];
            var capturedAt=new Vector3[animals.Length];
            for(int index=0;index<animals.Length;index++)sawKneeMotion[index]=new bool[4];
            string output=Environment.GetEnvironmentVariable("FRONTIER_ANIMAL_REVIEW");
            bool capture=!string.IsNullOrEmpty(output);
            if(capture)
            {
                Directory.CreateDirectory(output);
                var light=new GameObject("Animals review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(49,-27,0);
                light.type=LightType.Directional;
                light.intensity=1.55f;
                light.color=new Color(1,.96f,.87f);
            }

            for(int i=0;i<200;i++)
            {
                world.Tick();
                yield return new WaitForSecondsRealtime(.025f);
                for(int index=0;index<animals.Length;index++)
                {
                    var gait=gaits[index];
                    for(int leg=0;leg<4;leg++)
                    {
                        sawKneeMotion[index][leg]|=Quaternion.Angle(knees[index][leg].localRotation,Quaternion.identity)>7;
                        sawLift[index]|=gait.transform.InverseTransformPoint(hooves[index][leg].position).y>hoofHeight[index][leg]+.045f;
                    }
                    bool moving=(animals[index].position-animals[index].previousPosition).sqrMagnitude>.002f;
                    if(!capture||!moving||steps[index]>=5||
                        index==1&&(animals[index].position-first[index]).sqrMagnitude<3*3||
                        steps[index]>0&&(gait.transform.position-capturedAt[index]).sqrMagnitude<.16f*.16f)continue;
                    var camera=game.GameCamera;
                    var focus=gait.transform.position+Vector3.up*.62f;
                    camera.aspect=16f/9;
                    camera.orthographicSize=1.50f;
                    camera.transform.position=focus+gait.transform.TransformDirection(new Vector3(4.6f,3.4f,-2.4f));
                    camera.transform.LookAt(focus);
                    CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,$"{animals[index].def.id}-{steps[index]:00}.png"));
                    capturedAt[index]=gait.transform.position;
                    steps[index]++;
                }
                bool tested=sawKneeMotion.All(legs=>legs.All(x=>x))&&sawLift.All(x=>x);
                if(tested&&(!capture||steps.All(count=>count==5)))break;
            }
            for(int index=0;index<animals.Length;index++)
            {
                string name=animals[index].def.id;
                Assert.Greater(Vector2.Distance(first[index],animals[index].position),.2f,name);
                Assert.IsTrue(sawKneeMotion[index].All(x=>x),name+" must flex all four knee joints");
                Assert.IsTrue(sawLift[index],name+" must lift a hoof through its swing");
                if(capture)Assert.AreEqual(5,steps[index],name);
            }

            var stop=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{cow.id},order=OrderKind.Stop});
            Assert.IsTrue(stop.accepted,stop.reason);
            world.Tick();
            for(int i=0;i<20;i++)yield return new WaitForSecondsRealtime(.025f);
            Assert.IsTrue(hips[1].Concat(knees[1]).All(joint=>Quaternion.Angle(joint.localRotation,Quaternion.identity)<.2f),
                "The cow must return to a planted stance after the movement stops");

            EntityState FindEntity(string id)=>world.Entities.First(e=>e.def.id==id&&world.IsVisible(0,e));
        }
    }
}
