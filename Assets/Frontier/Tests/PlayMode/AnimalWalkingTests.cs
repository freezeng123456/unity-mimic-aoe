using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class AnimalWalkingTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator DeliveredPastureWagonDeploysAndBeefCattleUseAllFourKnees()
        {
            game.PlayerCivilization="coast";
            game.OpponentCivilization=World.Indian;
            game.SelectedMap=MapTopology.Winding;
            game.SelectedDeck.Clear();
            game.SelectedDeck.Add(World.DroversPassage);
            game.SelectedDeck.Add(World.CattleDrive);
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var owner=world.Players[0];
            owner.age=3;
            owner.resources=new Cost(450,0,150);
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Review sheep shipment");
            game.Hud.ShowHomeCity();
            yield return Ready();
            var card=FindButton("DROVERS' PASSAGE");
            StringAssert.Contains("Pasture Wagon",card.name);
            yield return Click(ButtonCenter(card));
            game.Hud.CloseModal();
            for(int i=0;i<400&&owner.shipments.Count>0;i++)world.Tick();
            var wagon=world.Entities.Single(e=>e.owner==0&&e.def.id==World.PastureWagon);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var sitePoint=Enumerable.Range(8,7).SelectMany(x=>Enumerable.Range(8,7)
                .Select(z=>town.position+new Vector2(x,z)))
                .First(point=>world.PastureWagonDeploymentReason(0,point,wagon.id)=="");
            game.Controls.Focus(sitePoint);
            game.Controls.Select(wagon);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("DEPLOY SHEEPFOLD")));
            Assert.AreEqual(World.Sheepfold,game.Controls.BuildingToPlace);
            var siteScreen=ScreenPoint(sitePoint,world.SurfaceHeight(sitePoint));
            AssertWorldPoint(siteScreen);
            yield return Click(siteScreen);
            Assert.AreEqual(OrderKind.DeployPasture,wagon.orders.Single().kind);
            for(int i=0;i<750&&!world.Entities.Exists(e=>e.owner==0&&e.def.id==World.Sheepfold&&e.Complete);i++)world.Tick();
            var fold=world.Entities.Single(e=>e.owner==0&&e.def.id==World.Sheepfold);
            Assert.IsTrue(fold.Complete);
            Assert.AreEqual(0,owner.resources.wood);
            Assert.IsFalse(wagon.Alive);

            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Review cattle shipment");
            game.Hud.ShowHomeCity();
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("VALLEY CATTLE DRIVE")));
            game.Hud.CloseModal();
            yield return new WaitForSecondsRealtime(.25f);
            for(int i=0;i<500&&owner.shipments.Count>0;i++)world.Tick();
            var cows=world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id==World.BeefCattle).ToArray();
            Assert.AreEqual(4,cows.Length);
            Assert.AreEqual(fold.id,world.Events.Last(e=>e.kind=="ShipmentArrived").entity);
            var cow=cows.OrderByDescending(e=>e.position.x).First();
            var start=cow.position;
            var target=Enumerable.Range(0,16).Select(i=>start+
                new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*6)
                .First(point=>world.Navigation.ClearLine(start,point,cow.def.radius)&&world.Layout.LandRegion(start)==world.Layout.LandRegion(point)&&
                    cows.All(other=>Vector2.Distance(other.position,point)>3));
            game.Controls.Focus(Vector2.Lerp(start,target,.4f));
            game.Controls.Select(cow);
            yield return Ready();
            var gait=session.GetComponentsInChildren<QuadrupedWalk>().Single(g=>g.transform.parent.name=="Entity "+cow.id);
            var knees=gait.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(" knee")).ToArray();
            Assert.AreEqual(4,knees.Length);
            var ground=ScreenPoint(target,world.SurfaceHeight(target));
            AssertWorldPoint(ground);
            yield return Click(ground,MouseButton.Right);
            Assert.IsTrue(cow.orders.Any(order=>order.kind==OrderKind.Move));
            var moved=new bool[knees.Length];
            var review=Environment.GetEnvironmentVariable("FRONTIER_CATTLE_REVIEW");
            for(int i=0;i<32;i++)
            {
                world.Tick();
                yield return new WaitForSecondsRealtime(.03f);
                for(int leg=0;leg<knees.Length;leg++)moved[leg]|=Quaternion.Angle(knees[leg].localRotation,Quaternion.identity)>7;
                if(i!=8||string.IsNullOrEmpty(review))continue;
                Directory.CreateDirectory(review);
                var light=new GameObject("Cattle daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(46,-22,0);
                light.type=LightType.Directional;
                light.color=new Color(1,.96f,.88f);
                light.intensity=1.25f;
                var camera=game.GameCamera;
                game.Controls.enabled=false;
                var focus=Vector2.Lerp(fold.position,cow.position,.48f);
                camera.orthographicSize=5;
                camera.transform.position=new Vector3(focus.x+7,8,focus.y-10);
                camera.transform.LookAt(new Vector3(focus.x,.35f,focus.y));
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(review,"cattle-and-sheepfold.png"));
            }
            Assert.Greater(Vector2.Distance(start,cow.position),3);
            Assert.IsTrue(moved.All(x=>x),"The beef cattle must bend all four knees while moving");
        }

        [UnityTest]
        public IEnumerator HomeCitySheepCardShowsCargoAndDeliversLiveAnimals()
        {
            game.PlayerCivilization="coast";
            game.OpponentCivilization=World.Indian;
            game.SelectedMap=MapTopology.Winding;
            game.SelectedDeck.Clear();
            game.SelectedDeck.Add(World.DroversPassage);
            game.SelectedDeck.Add(World.DownlandFlocks);
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var owner=world.Players[0];
            owner.age=2;
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Review livestock shipment");
            var fold=SpawnHere(World.Sheepfold,0,new Vector2(31,44));
            game.Hud.ShowHomeCity();
            yield return Ready();
            var early=FindButton("DROVERS' PASSAGE");
            var later=FindButton("DOWNLAND FLOCKS");
            Assert.IsTrue(early.interactable);
            Assert.IsFalse(later.interactable);
            Assert.IsTrue(early.GetComponentsInChildren<Text>().Any(label=>label.enabled&&label.text=="×5"));
            Assert.IsTrue(later.GetComponentsInChildren<Text>().Any(label=>label.enabled&&label.text=="×7"));
            yield return Click(ButtonCenter(early));
            Assert.AreEqual(World.DroversPassage,owner.shipments.Single().card);
            Assert.IsFalse(FindButton("DROVERS' PASSAGE").interactable);
            game.Hud.CloseModal();
            for(int i=0;i<400&&owner.shipments.Count>0;i++)world.Tick();
            Assert.IsEmpty(owner.shipments);
            Assert.AreEqual(fold.id,world.Events.Single(e=>e.kind=="ShipmentArrived"&&e.player==0).entity);
            var sheep=world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id==World.Sheep).ToArray();
            Assert.AreEqual(5,sheep.Length);
            Assert.IsTrue(sheep.All(e=>world.LivestockFatteningRate(e)==1.25f));
            game.Controls.Focus(fold.position);
            yield return Ready();
            Assert.That(session.GetComponentsInChildren<QuadrupedWalk>()
                .Count(gait=>sheep.Any(e=>gait.transform.parent.name=="Entity "+e.id)),Is.EqualTo(5));

            var output=Environment.GetEnvironmentVariable("FRONTIER_FLOCK_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                var light=new GameObject("Flock review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(48,-34,0);
                light.type=LightType.Directional;
                light.intensity=1.4f;
                light.color=new Color(1,.97f,.90f);
                var camera=game.GameCamera;
                game.Controls.enabled=false;
                camera.orthographicSize=5.2f;
                Vector3 focus=new Vector3(fold.position.x+1.5f,.3f,fold.position.y+.5f);
                camera.transform.position=focus+new Vector3(9,11,-14);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"landed-flock.png"));
            }
        }

        [UnityTest]
        public IEnumerator SheepfoldBuildsFromThePaletteAndClaimedSheepWalksToIt()
        {
            game.PlayerCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var town=world.Entities.First(e=>e.owner==0&&e.def.id=="town");
            world.Players[0].resources=new Cost(400,300,100);
            var foldPoint=Enumerable.Range(8,7).Select(x=>town.position+new Vector2(x,11))
                .First(point=>world.CanBuild(0,World.Sheepfold,point)=="");
            game.Controls.Focus(foldPoint);
            game.Controls.Select(worker);
            yield return Ready();
            yield return Press(Key.B);
            yield return Click(ButtonCenter(FindButton("Sheepfold")));
            var placement=ScreenPoint(foldPoint,world.SurfaceHeight(foldPoint));
            AssertWorldPoint(placement);
            yield return Click(placement);
            var fold=world.Entities.Single(e=>e.owner==0&&e.def.id==World.Sheepfold);
            Assert.AreEqual(150,world.Players[0].resources.wood);
            for(int i=0;i<1100&&!fold.Complete;i++)world.Tick();
            Assert.IsTrue(fold.Complete);

            game.Controls.Select(fold);
            yield return Ready();
            var production=FindButton("Sheep\n");
            Assert.IsTrue(production.interactable);
            yield return Click(ButtonCenter(production));
            Assert.AreEqual(World.Sheep,fold.queue.Single().item);
            Assert.AreEqual(330,world.Players[0].resources.food);

            var sheep=SpawnHere(World.Sheep,-1,worker.position+Vector2.right*3);
            for(int i=0;i<4&&sheep.owner<0;i++)world.Tick();
            Assert.AreEqual(0,sheep.owner);
            yield return Ready();
            var body=ScreenPoint(sheep.position,world.SurfaceHeight(sheep.position)+.68f);
            AssertWorldPoint(body);
            yield return Click(body);
            Assert.That(game.Controls.Selected,Is.EqualTo(new[]{sheep.id}));
            var destination=fold.position-Vector2.up*4;
            var ground=ScreenPoint(destination,world.SurfaceHeight(destination));
            AssertWorldPoint(ground);
            yield return Click(ground,MouseButton.Right);
            Assert.IsTrue(sheep.orders.Any(order=>order.kind==OrderKind.Move));
            for(int i=0;i<240&&sheep.orders.Count>0;i++)world.Tick();
            Assert.Less(Vector2.Distance(sheep.position,destination),1);
            Assert.AreEqual(1.25f,world.LivestockFatteningRate(sheep));
            yield return Ready();

            var review=Environment.GetEnvironmentVariable("FRONTIER_SHEEP_REVIEW");
            if(!string.IsNullOrEmpty(review))
            {
                Directory.CreateDirectory(review);
                var camera=game.GameCamera;
                camera.transform.position=new Vector3(fold.position.x+7,7,fold.position.y-9);
                camera.transform.LookAt(new Vector3(fold.position.x,.28f,fold.position.y-1.3f));
                camera.orthographicSize=4.5f;
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(review,"sheepfold.png"));
            }
        }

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
