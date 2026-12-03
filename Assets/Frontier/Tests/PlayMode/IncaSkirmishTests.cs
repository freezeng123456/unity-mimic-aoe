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
    public sealed class IncaSkirmishTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator RoadCourierBuildsTheTamboAndTheHomeCityDeliversThere()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.SelectedDeck.Clear();
            game.SelectedDeck.Add("inca_valley_timber_1");
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var player=world.Players[0];
            player.resources=new Cost(1200,850,650);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("HIGHLAND DISPATCH")));
            Assert.AreEqual(72,town.queue.Single().duration);
            for(int i=0;i<760&&player.age<2;i++)world.Tick();
            var courier=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.IncaCourier);
            var spot=Enumerable.Range(11,10).SelectMany(distance=>Enumerable.Range(0,24)
                .Select(i=>town.position+new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12))*distance))
                .Select(point=>new Vector2(Mathf.Round(point.x),Mathf.Round(point.y)))
                .First(point=>world.CanBuild(0,World.IncaTambo,point)=="");
            game.Controls.Focus(spot);
            game.Controls.Select(courier);
            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
            yield return Press(Key.B);
            yield return Click(ButtonCenter(FindButton("Tambo Waystation")));
            var ground=ScreenPoint(spot,world.SurfaceHeight(spot));
            AssertWorldPoint(ground);
            yield return Click(ground);
            var station=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaTambo);
            Assert.AreEqual(courier.orders.Single().target,station.id);
            for(int i=0;i<680&&!station.Complete;i++)world.Tick();
            Assert.IsTrue(station.Complete);
            Assert.IsTrue(world.IncaRoadToTown(station.id));

            game.Controls.Select(station);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("RECEIVE LAND SHIPMENTS")));
            Assert.AreEqual(station.id,player.LandShipmentReceiverId);
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Review forward drop-off");
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(text=>text.text.Contains("LAND SHIPMENTS · TAMBO WAYSTATION")));
            yield return Click(ButtonCenter(FindButton("VALLEY TIMBER")));
            game.Hud.CloseModal();
            for(int i=0;i<410&&player.shipments.Count>0;i++)world.Tick();
            Assert.AreEqual(station.id,world.Events.Last(eventState=>eventState.kind=="ShipmentArrived").entity);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id=="crate_wood"&&
                Mathf.Abs(e.remaining-230)<.01f&&Vector2.Distance(e.position,station.position)<6));

            string output=Environment.GetEnvironmentVariable("FRONTIER_COURIER_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                var light=new GameObject("Courier and waystation daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(45,-36,0);
                light.type=LightType.Directional;
                light.intensity=1.30f;
                light.color=new Color(1,.96f,.88f);
                game.Controls.Select(null);
                yield return Ready();
                game.Controls.enabled=false;
                var camera=game.GameCamera;
                var focus=new Vector3(station.position.x,.56f,station.position.y);
                camera.transform.position=focus+new Vector3(6,6.7f,-9);
                camera.transform.LookAt(focus);
                camera.orthographicSize=4.0f;
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"courier-waystation.png"));
            }
        }

        [UnityTest]
        public IEnumerator CourtPriestessEntersThroughTheRiteHealsAndConvertsThroughPointerOrders()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(210,320,100);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var courtSite=Enumerable.Range(0,16).Select(i=>town.position+
                new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*10)
                .First(point=>world.CanBuild(0,World.IncaPlaza,point)==""&&
                    world.Entities.Where(World.Guardian).All(guardian=>(guardian.position-point).sqrMagnitude>27*27));
            var court=SpawnHere(World.IncaPlaza,0,courtSite);
            var villagers=Enumerable.Range(-1,3).Select(offset=>
                SpawnHere(world.WorkerDefinition(0).id,0,court.position+new Vector2(offset*1.5f,-6))).ToArray();
            game.Controls.Focus(court.position);
            game.Controls.Select(villagers[0]);
            foreach(var villager in villagers.Skip(1))game.Controls.Select(villager,true);
            yield return Ready();
            yield return Press(Key.G);
            var courtPointer=ScreenPoint(court.position,world.SurfaceHeight(court.position)+.55f);
            AssertWorldPoint(courtPointer);
            yield return Click(courtPointer);
            for(int i=0;i<260&&court.occupants.Count<3;i++)world.Tick();
            Assert.AreEqual((3,0,0),world.IncaCeremonyRoster(court));
            game.Controls.Select(court);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("HEALERS' RITE")));
            Assert.AreEqual(IncaCeremonyMode.Healers,court.incaCeremony);
            for(int i=0;i<495&&!world.Events.Any(e=>e.kind=="IncaPriestessReady");i++)world.Tick();
            var priestess=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaPriestess);
            Assert.AreEqual("",priestess.def.producer);
            var buildings=world.Entities.Where(e=>e.Alive&&e.def.kind==EntityKind.Building).ToArray();
            var trees=world.Entities.Where(e=>e.Alive&&e.def.id=="tree").ToArray();
            var guardians=world.Entities.Where(World.Guardian).ToArray();
            var meadow=Enumerable.Range(-12,25).SelectMany(x=>Enumerable.Range(-12,25).Select(z=>town.position+new Vector2(x*2,z*2)))
                .Where(point=>point.x>=8&&point.y>=8&&Vector2.Distance(town.position,point)<24&&world.Navigation.IsWalkable(point,1)&&
                    buildings.All(e=>(e.position-point).sqrMagnitude>13*13)&&guardians.All(e=>(e.position-point).sqrMagnitude>22*22))
                .OrderByDescending(point=>trees.Min(tree=>(tree.position-point).sqrMagnitude)).First();
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{priestess.id},point=meadow}).accepted);
            for(int i=0;i<150&&priestess.orders.Count>0;i++)world.Tick();
            Assert.Less(Vector2.Distance(meadow,priestess.position),1);
            var medicalSite=priestess.position;
            var patient=SpawnHere(World.IncaGuard,0,ClearGround(3));
            patient.hp-=48;
            patient.hold=true;
            game.Controls.Focus(Vector2.Lerp(priestess.position,patient.position,.5f));
            game.Controls.Select(priestess);
            yield return Ready();
            var rig=game.View.GetComponentsInChildren<UnitRig>().Single(r=>r.transform.parent.name=="Entity "+priestess.id);
            Assert.AreEqual("Medicine bowl pivot",rig.HealerBook.name);
            yield return Click(ButtonCenter(FindButton("HEAL")));
            Assert.IsTrue(game.Controls.HealMode);
            yield return new WaitForSecondsRealtime(.24f);
            var patientPointer=ScreenPoint(patient.position,world.SurfaceHeight(patient.position)+.85f);
            AssertWorldPoint(patientPointer);
            yield return Click(patientPointer);
            Assert.AreEqual(OrderKind.Heal,priestess.orders.Peek().kind);
            for(int i=0;i<85&&priestess.orders.Count>0;i++)world.Tick();
            Assert.AreEqual(world.MaxHp(patient),patient.hp);

            var enemy=SpawnHere("pike",1,ClearGround(6));
            enemy.hold=true;
            game.Controls.Focus(Vector2.Lerp(priestess.position,enemy.position,.5f));
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("CONVERT")));
            Assert.IsTrue(game.Controls.IncaConvertMode);
            yield return new WaitForSecondsRealtime(.24f);
            var target=ScreenPoint(enemy.position,world.SurfaceHeight(enemy.position)+.81f);
            AssertWorldPoint(target);
            yield return Click(target);
            Assert.AreEqual(OrderKind.Convert,priestess.orders.Single().kind);
            for(int i=0;i<16;i++)world.Tick();
            Assert.AreEqual(1,enemy.owner);
            Assert.AreEqual(WorkKind.Convert,priestess.work.kind);
            yield return Ready();

            string output=Environment.GetEnvironmentVariable("FRONTIER_PRIESTESS_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                var light=new GameObject("Court healer review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(46,-34,0);
                light.type=LightType.Directional;
                light.color=new Color(1,.96f,.88f);
                light.intensity=1.35f;
                game.Controls.enabled=false;
                var camera=game.GameCamera;
                var middle=Vector2.Lerp(priestess.position,enemy.position,.43f);
                var focus=new Vector3(middle.x,1,middle.y);
                var forward=new Vector3(priestess.facing.x,0,priestess.facing.y);
                camera.transform.position=focus+forward*2.8f+Vector3.Cross(Vector3.up,forward)*5+Vector3.up*3.4f;
                camera.transform.LookAt(focus);
                camera.orthographicSize=2.7f;
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"conversion-in-progress.png"));
            }

            for(int i=0;i<70&&enemy.owner==1;i++)world.Tick();
            yield return Ready();
            Assert.AreEqual(0,enemy.owner);
            Assert.IsFalse(game.Controls.IncaConvertMode);
            Assert.IsFalse(FindButton("CONVERT").interactable);
            Assert.AreEqual(enemy.id,world.Events.Single(e=>e.kind=="IncaConvertedUnit").target);
            if(!string.IsNullOrEmpty(output))
                CombatPresentationTests.CaptureCamera(game.GameCamera,Path.Combine(output,"conversion-complete.png"));

            Vector2 ClearGround(float distance)=>Enumerable.Range(0,16).Select(i=>medicalSite+
                new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*distance)
                .First(point=>world.Navigation.ClearLine(medicalSite,point,.40f)&&
                    world.Entities.Where(e=>e.Alive&&e.def.kind!=EntityKind.Building)
                        .All(e=>(e.position-point).sqrMagnitude>1.5f*1.5f));
        }

        [UnityTest]
        public IEnumerator TerraceHouseBuildsHostsAFestivalAndSwitchesToTimberThroughTheHud()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.SelectedDeck.Clear();
            game.SelectedDeck.Add(World.IncaTimberWorkshopsCard);
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var owner=world.Players[0];
            owner.age=2;
            owner.resources=new Cost(600,650,380);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var site=Enumerable.Range(7,8).SelectMany(x=>Enumerable.Range(4,7)
                .Select(z=>town.position+new Vector2(x,z)))
                .First(point=>world.CanBuild(0,World.IncaHouse,point)=="");
            var settler=world.Entities.Where(e=>e.owner==0&&e.Worker)
                .OrderBy(e=>(e.position-site).sqrMagnitude).First();
            game.Controls.Focus(site);
            game.Controls.Select(settler);
            yield return Ready();
            yield return Press(Key.B);
            yield return Click(ButtonCenter(FindButton("Terrace House")));
            var ground=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(ground);
            yield return Click(ground);
            var house=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaHouse);
            Assert.AreEqual(530,owner.resources.wood);
            for(int i=0;i<870&&!house.Complete;i++)world.Tick();
            Assert.IsTrue(house.Complete);
            float food=owner.resources.food;
            for(int i=0;i<50;i++)world.Tick();
            Assert.That(owner.resources.food-food,Is.EqualTo(2.1f).Within(.02f));

            game.Controls.Select(house);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(text=>text.text.Contains("+0.42 food/s")));
            Assert.IsTrue(game.View.GetComponentsInChildren<Transform>()
                .Any(part=>part.name=="Terrace jars and hanging maize"&&part.gameObject.activeInHierarchy));
            int workers=world.WorkerCountIncludingProduction(0);
            var festival=FindButton("TERRACE FESTIVAL");
            Assert.IsTrue(festival.interactable);
            yield return Click(ButtonCenter(festival));
            Assert.AreEqual(World.IncaTerraceFestival,house.queue.Single().item);
            Assert.AreEqual(4,owner.reservedPopulation);
            for(int i=0;i<500&&house.queue.Count>0;i++)world.Tick();
            Assert.AreEqual(0,owner.reservedPopulation);
            Assert.AreEqual(workers+4,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.Worker));
            Assert.AreEqual(4,world.Events.Single(e=>e.kind=="IncaFestivalSettled").amount);

            string output=Environment.GetEnvironmentVariable("FRONTIER_TERRACE_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                var light=new GameObject("Terrace review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(47,-31,0);
                light.type=LightType.Directional;
                light.color=new Color(1,.96f,.87f);
                light.intensity=1.35f;
                game.Controls.Select(null);
                yield return Ready();
                game.Controls.enabled=false;
                var camera=game.GameCamera;
                var focus=new Vector3(house.position.x,.56f,house.position.y);
                var originalPosition=camera.transform.position;
                var originalRotation=camera.transform.rotation;
                var originalSize=camera.orthographicSize;
                camera.transform.position=focus+new Vector3(5,6,-8.5f);
                camera.transform.LookAt(focus);
                camera.orthographicSize=3.9f;
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"terrace-house.png"));
                camera.transform.SetPositionAndRotation(originalPosition,originalRotation);
                camera.orthographicSize=originalSize;
                game.Controls.enabled=true;
                game.Controls.Select(house);
                yield return Ready();
            }

            owner.age=4;
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Review timber workshops");
            game.Hud.ShowHomeCity();
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TIMBER WORKSHOPS")));
            game.Hud.CloseModal();
            for(int i=0;i<500&&owner.shipments.Count>0;i++)world.Tick();
            Assert.IsTrue(owner.technologies.Contains(World.IncaTimberWorkshops));
            yield return new WaitForSecondsRealtime(.26f);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("SUPPLY WOOD")));
            Assert.AreEqual(ResourceKind.Wood,World.IncaHouseResource(house));
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(text=>text.text.Contains("+0.5 wood/s")));
            float timber=owner.resources.wood;
            for(int i=0;i<50;i++)world.Tick();
            Assert.That(owner.resources.wood-timber,Is.EqualTo(2.5f).Within(.02f));
        }

        [UnityTest]
        public IEnumerator RaftWorksItsNetAndFiresThreeVisibleArrowsAfterRetargeting()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.River;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var owner=world.Players[0];
            owner.age=2;
            owner.resources=new Cost(450,700,500);
            var dock=SpawnHere("dock",0,new Vector2(55,28));
            game.Controls.Focus(dock.position+Vector2.right*5);
            game.Controls.Select(dock);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Reed Guard Raft")));
            Assert.AreEqual(World.IncaRaft,dock.queue.Single().item);
            Assert.AreEqual(new Cost(450,545,395),owner.resources);
            for(int i=0;i<410&&dock.queue.Count>0;i++)world.Tick();
            var raft=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaRaft);
            var fish=SpawnHere("fish",-1,new Vector2(64,25));
            game.Controls.Focus(new Vector2(64,26));
            game.Controls.Select(raft);
            yield return Ready();
            var water=world.Layout.WaterHeight;
            var gatherPoint=ScreenPoint(fish.position,water+.10f);
            AssertWorldPoint(gatherPoint);
            yield return Click(gatherPoint,MouseButton.Right);
            Assert.AreEqual(OrderKind.Gather,raft.orders.Peek().kind);
            Assert.AreEqual(fish.id,raft.orders.Peek().target);
            var motion=game.View.GetComponentsInChildren<BoatPresentationMotion>()
                .Single(e=>e.transform.parent.name=="Entity "+raft.id);
            var net=motion.FishingGear;
            Assert.IsNotNull(net);
            var netRest=net.localRotation;
            bool netMoves=false;
            for(int i=0;i<100&&!netMoves;i++)
            {
                world.Tick();
                yield return null;
                netMoves=Quaternion.Angle(netRest,net.localRotation)>1;
            }
            Assert.IsTrue(netMoves,"The net must move during an actual Gather action");
            Assert.Greater(owner.gathered.food,0);

            var enemy=SpawnHere("transport_ship",1,new Vector2(69,27));
            yield return Ready();
            var target=ScreenPoint(enemy.position,water+.8f);
            AssertWorldPoint(target);
            yield return Click(target,MouseButton.Right);
            Assert.AreEqual(OrderKind.Attack,raft.orders.Peek().kind);
            Assert.AreEqual(enemy.id,raft.orders.Peek().target);
            for(int i=0;i<90&&!world.Projectiles.Any(shot=>shot.source==raft.id&&shot.target==enemy.id);i++)world.Tick();
            Assert.IsTrue(world.Projectiles.Any(shot=>shot.source==raft.id&&shot.target==enemy.id));
            for(int i=0;i<2;i++)world.Tick();
            yield return Ready();
            Assert.AreEqual(3,game.View.GetComponentsInChildren<LineRenderer>()
                .Count(line=>line.name=="Projectile"&&line.gameObject.activeInHierarchy));

            string output=Environment.GetEnvironmentVariable("FRONTIER_REED_RAFT_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                var light=new GameObject("Andean river daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(47,-34,0);
                light.type=LightType.Directional;
                light.intensity=1.45f;
                light.color=new Color(1,.96f,.87f);
                game.Controls.enabled=false;
                var camera=game.GameCamera;
                var center=Vector2.Lerp(dock.position,enemy.position,.49f);
                camera.orthographicSize=6.3f;
                camera.transform.position=new Vector3(center.x+5,12,center.y-13);
                camera.transform.LookAt(new Vector3(center.x,water+.3f,center.y));
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"andean-raft-volley.png"));
            }
            float hp=enemy.hp;
            for(int i=0;i<14;i++)world.Tick();
            Assert.Less(enemy.hp,hp);
            Assert.IsTrue(world.IsWater(raft.position));
        }

        [UnityTest]
        public IEnumerator LlamaWalksToAnAssemblyCourtAndReturnsFromTimberDuty()
        {
            game.PlayerCivilization=World.Inca;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Winding;
            game.StartMatch();
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var owner=world.Players[0];
            owner.resources=new Cost(500,400,200);
            owner.age=2;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settler=world.Entities.First(e=>e.owner==0&&e.Worker);
            var llama=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaLlama);
            var center=Enumerable.Range(7,9).SelectMany(x=>Enumerable.Range(8,8)
                .Select(z=>town.position+new Vector2(x,z)))
                .First(point=>world.CanBuild(0,World.IncaPlaza,point)=="");
            game.Controls.Focus(center);
            game.Controls.Select(settler);
            yield return Ready();
            yield return Press(Key.B);
            var choice=FindButton("Andean Assembly Court");
            Assert.IsTrue(choice.interactable);
            yield return Click(ButtonCenter(choice));
            var pointOnScreen=ScreenPoint(center,world.SurfaceHeight(center));
            AssertWorldPoint(pointOnScreen);
            yield return Click(pointOnScreen);
            var court=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaPlaza);
            Assert.AreEqual(235,owner.resources.wood);
            for(int i=0;i<700&&!court.Complete;i++)world.Tick();
            Assert.IsTrue(court.Complete);
            yield return Ready();

            game.Controls.Select(llama);
            yield return Ready();
            var gait=session.GetComponentsInChildren<QuadrupedWalk>().Single(g=>g.transform.parent.name=="Entity "+llama.id);
            var knees=gait.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(" knee")).ToArray();
            Assert.AreEqual(4,knees.Length);
            var origin=llama.position;
            var pasture=Enumerable.Range(0,16).Select(i=>origin+
                new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*7)
                .First(point=>world.Navigation.ClearLine(origin,point,llama.def.radius)&&
                    world.Layout.LandRegion(origin)==world.Layout.LandRegion(point)&&
                    world.Entities.All(other=>!other.Alive||Vector2.Distance(other.position,point)>2.5f));
            game.Controls.Focus(Vector2.Lerp(origin,pasture,.5f));
            yield return Ready();
            var meadow=ScreenPoint(pasture,world.SurfaceHeight(pasture));
            AssertWorldPoint(meadow);
            yield return Click(meadow,MouseButton.Right);
            Assert.AreEqual(OrderKind.Move,llama.orders.Single().kind);
            var moved=new bool[knees.Length];
            for(int i=0;i<34;i++)
            {
                world.Tick();
                yield return new WaitForSecondsRealtime(.03f);
                for(int leg=0;leg<knees.Length;leg++)moved[leg]|=Quaternion.Angle(knees[leg].localRotation,Quaternion.identity)>7;
            }
            Assert.Greater(Vector2.Distance(origin,llama.position),4);
            Assert.IsTrue(moved.All(x=>x),"The llama must move each knee during a right-click march");
            game.Controls.Focus(court.position);
            yield return Ready();
            var courtyard=ScreenPoint(court.position,world.SurfaceHeight(court.position)+.4f);
            AssertWorldPoint(courtyard);
            yield return Click(courtyard,MouseButton.Right);
            Assert.AreEqual(OrderKind.Garrison,llama.orders.Single().kind);
            for(int i=0;i<300&&llama.garrisonedIn==0;i++)world.Tick();
            Assert.AreEqual(court.id,llama.garrisonedIn);

            game.Controls.Select(court);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TIMBER RITE")));
            Assert.AreEqual(IncaCeremonyMode.Timber,court.incaCeremony);
            Assert.That(world.IncaCeremonyRoster(court),Is.EqualTo((0,1,0)));
            float stock=llama.remaining;
            float wallet=owner.resources.wood;
            for(int i=0;i<125;i++)world.Tick();
            Assert.That(owner.resources.wood-wallet,Is.EqualTo(1).Within(.02f));
            Assert.AreEqual(stock,llama.remaining);
            yield return Click(ButtonCenter(FindButton("RETURN PARTICIPANTS")));
            Assert.AreEqual(0,llama.garrisonedIn);
            float releasedWallet=owner.resources.wood;
            for(int i=0;i<35;i++)world.Tick();
            Assert.AreEqual(releasedWallet,owner.resources.wood);
            yield return Ready();

            string output=Environment.GetEnvironmentVariable("FRONTIER_ASSEMBLY_REVIEW");
            if(!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                var light=new GameObject("Highland plaza daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(47,-33,0);
                light.type=LightType.Directional;
                light.intensity=1.35f;
                light.color=new Color(1,.97f,.88f);
                var camera=game.GameCamera;
                game.Controls.enabled=false;
                var focus=Vector2.Lerp(court.position,llama.position,.35f);
                camera.orthographicSize=5.6f;
                camera.transform.position=new Vector3(focus.x+8,9,focus.y-12);
                camera.transform.LookAt(new Vector3(focus.x,.45f,focus.y));
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(output,"llama-and-assembly-court.png"));
            }
        }

        [UnityTest]
        public IEnumerator PaysForAWaystationAndMarchesAcrossItsRenderedRoad()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int page=Array.FindIndex(game.Rules.civs,civ=>civ.id==World.Inca)/4;
            for(int i=0;i<page;i++)yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("INCA\n")));
            game.OpponentCivilization=World.Haudenosaunee;
            game.SelectedMap=MapTopology.Winding;
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();

            var world=game.World;
            var player=world.Players[0];
            Assert.AreEqual(World.Inca,player.civilization);
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==World.IncaRunner));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settlers=world.Entities.Where(e=>e.owner==0&&e.Worker).ToArray();
            player.resources+=new Cost(1000,650,400);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("PASS CAPTAIN")));
            StepUntil(()=>player.age==2,105);

            var site=FindRoadSite();
            game.Controls.Focus(site);
            game.Controls.Select(settlers[0]);
            game.Controls.Select(settlers[1],true);
            game.Controls.Select(settlers[2],true);
            yield return Ready();
            yield return Press(Key.B);
            var choice=VisibleWaystation();
            while(choice==null)
            {
                var next=FindButton("NEXT");
                Assert.IsTrue(next.interactable);
                yield return Click(ButtonCenter(next));
                choice=VisibleWaystation();
            }
            yield return Click(ButtonCenter(choice));
            var placement=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(placement);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=placement});
            yield return Ready();
            var preview=game.Controls.CaptureBuildPlacementPreview079();
            Assert.IsTrue(preview.Valid,preview.Reason);
            StringAssert.Contains("road link",preview.Label);
            var before=player.resources;
            yield return Click(placement);
            var station=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaTambo);
            Assert.AreEqual(before,player.resources+new Cost(0,145,35));
            Assert.IsEmpty(world.IncaRoads);
            for(int tick=0;tick<900&&!station.Complete;tick++)world.Tick();
            Assert.IsTrue(station.Complete,$"Tambo {station.position} at {station.construction:P}: "+
                string.Join(", ",settlers.Take(3).Select(settler=>$"{settler.position} {settler.status}")));
            yield return new WaitForSecondsRealtime(.42f);
            var road=world.IncaRoads.Single();
            var roadModel=RoadModel();
            Assert.IsNotNull(roadModel);
            Assert.That(roadModel.GetComponent<Renderer>().sharedMaterial.name,Is.EqualTo("Andean stone paving"));
            var guards=world.Entities.Where(e=>e.owner==0&&e.def.id==World.IncaGuard).ToArray();
            Assert.AreEqual(3,guards.Length);
            var goal=Vector2.Lerp(road.Start,road.End,.62f);
            game.Controls.Focus(goal);
            game.Controls.Select(guards[0]);
            yield return Ready();
            var movement=ScreenPoint(goal,world.SurfaceHeight(goal));
            AssertWorldPoint(movement);
            yield return Click(movement,MouseButton.Right);
            Assert.AreEqual(OrderKind.Move,guards[0].orders.Peek().kind);
            StepUntil(()=>Vector2.Distance(guards[0].position,goal)<1f,24);
            Assert.AreEqual(1.25f,world.IncaRoadSpeedFactor(guards[0]));
            yield return Ready();
            var model=game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+guards[0].id);
            Assert.IsNotNull(model.GetComponentInChildren<SkinnedTroopPose>());

            string folder=Environment.GetEnvironmentVariable("FRONTIER_INCA_REVIEW");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                var light=new GameObject("Highland review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(48,-28,0);
                light.type=LightType.Directional;
                light.intensity=1.55f;
                light.color=new Color(1,.95f,.86f);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                for(int tick=0;tick<18;tick++)world.Tick();
                var center=(town.position+station.position)*.5f;
                var focus=new Vector3(center.x,world.SurfaceHeight(center)+.65f,center.y);
                var axis=(station.position-town.position).normalized;
                var side=new Vector2(axis.y,-axis.x);
                if(side.y>0)side=-side;
                var camera=game.GameCamera;
                camera.aspect=1280f/720;
                camera.orthographicSize=Mathf.Max(6.5f,Vector2.Distance(town.position,station.position)*.38f);
                camera.transform.position=focus+new Vector3(side.x*15,11,side.y*15);
                camera.transform.LookAt(focus);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(camera,Path.Combine(folder,"inca-road.png"));
            }

            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Demolish,actors=new[]{station.id}}).accepted);
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(guards[0]));
            yield return new WaitForSecondsRealtime(.42f);
            Assert.IsNull(RoadModel());

            Vector2 FindRoadSite()
            {
                for(int radius=18;radius>=10;radius--)
                    for(int direction=0;direction<24;direction++)
                    {
                        float angle=direction*Mathf.PI/12;
                        var point=town.position+new Vector2(Mathf.Round(radius*Mathf.Cos(angle)),
                            Mathf.Round(radius*Mathf.Sin(angle)));
                        if(world.CanBuild(0,World.IncaTambo,point)=="")return point;
                    }
                throw new InvalidOperationException("No legal visible Tambo site in the opening settlement");
            }

            Button VisibleWaystation()=>session.GetComponentsInChildren<Button>()
                .FirstOrDefault(button=>button.isActiveAndEnabled&&button.name.StartsWith("Tambo Waystation"));

            MeshFilter RoadModel()=>game.View.GetComponentsInChildren<MeshFilter>()
                .SingleOrDefault(mesh=>mesh.name=="Inca waystation roads");

            void StepUntil(Func<bool> ready,int seconds)
            {
                for(int tick=0;tick<seconds*10&&!ready();tick++)world.Tick();
                Assert.IsTrue(ready(),"Expected result by "+seconds+" simulation seconds.");
            }
        }
    }
}
