using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class WaterInput061Tests : NativeInputFixture
    {
        IEnumerator River(Vector2 focus)
        {
            game.SelectedMap=MapTopology.River;game.StartMatch();game.Controls.Focus(focus);
            foreach(var e in game.World.Entities.ToArray())if(e.def.kind!=EntityKind.Building)game.World.Remove(e);
            game.World.Fog.Reveal(0,focus,40);yield return Ready();
        }
        [UnityTest] public IEnumerator MapButtonCreatesRiverAndReturningToLandRemovesRiverArt()
        {
            game.ReturnToMenu();yield return Ready();yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("MAP:")));
            Assert.AreEqual(MapTopology.River,game.SelectedMap);
            yield return BeginSkirmishFromMenu();
            Assert.AreEqual(MapTopology.River,game.World.MapId);yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Transform>().Any(t=>t.name=="Continuous navigable river"));
            game.ReturnToMenu();yield return Ready();yield return OpenSkirmishSetup();
            for(int i=1;i<MapTopology.All.Length;i++)yield return Click(ButtonCenter(FindButton("MAP:")));
            yield return BeginSkirmishFromMenu();yield return Ready();
            Assert.AreEqual(MapTopology.Frontier,game.World.MapId);
            Assert.IsFalse(session.GetComponentsInChildren<Transform>().Any(t=>t.name=="Continuous navigable river"));
        }
        [UnityTest] public IEnumerator FishingBoatRightClickFishProducesGatheredFood()
        {
            yield return River(new Vector2(64,25));var w=game.World;
            var boat=SpawnHere("fishing_boat",0,new Vector2(62,25));var fish=SpawnHere("fish",-1,new Vector2(66,25));w.Fog.Tick(w.Entities);yield return Ready();
            yield return Click(ScreenPoint(boat.position,1.02f));Assert.AreEqual(boat.id,game.Controls.FirstSelected?.id);
            yield return Click(ScreenPoint(fish.position,.02f),MouseButton.Right);
            Assert.AreEqual(OrderKind.Gather,boat.orders.Peek().kind);Assert.AreEqual(fish.id,boat.orders.Peek().target);
            float before=w.Players[0].gathered.food;for(int i=0;i<200&&w.Players[0].gathered.food<=before;i++)w.Tick(.1f);
            Assert.Greater(w.Players[0].gathered.food,before);Assert.IsTrue(w.WaterNavigation.IsWalkable(boat.position,boat.def.radius));
        }
        [UnityTest] public IEnumerator GunboatRightClickDamagesDockThenSwitchesToEnemyBoat()
        {
            yield return River(new Vector2(64,25));var w=game.World;
            var gunboat=SpawnHere("gunboat",0,new Vector2(63,25));var dock=SpawnHere("dock",1,new Vector2(73,25));
            var enemy=SpawnHere("fishing_boat",1,new Vector2(66,32));dock.hp=enemy.hp=10000;
            w.Fog.Tick(w.Entities);yield return Ready();yield return Click(ScreenPoint(gunboat.position,1.02f));
            Assert.AreEqual(gunboat.id,game.Controls.FirstSelected?.id);
            yield return Click(ScreenPoint(dock.position,1),MouseButton.Right);Assert.AreEqual(dock.id,gunboat.orders.Peek().target);
            for(int i=0;i<150&&!w.Events.Any(e=>e.kind=="Damage"&&e.entity==gunboat.id&&e.target==dock.id);i++)w.Tick(.1f);
            Assert.IsTrue(w.Events.Any(e=>e.kind=="Damage"&&e.entity==gunboat.id&&e.target==dock.id));
            yield return Click(ScreenPoint(enemy.position,1.02f),MouseButton.Right);int switched=w.Events.Count;
            for(int i=0;i<150&&!w.Events.Skip(switched).Any(e=>e.kind=="Damage"&&e.entity==gunboat.id&&e.target==enemy.id);i++)w.Tick(.1f);
            Assert.IsTrue(w.Events.Skip(switched).Any(e=>e.kind=="Damage"&&e.entity==gunboat.id&&e.target==enemy.id));
            Assert.IsFalse(w.Events.Skip(switched).Any(e=>e.kind=="Fire"&&e.entity==gunboat.id&&e.target==dock.id));
        }
        [UnityTest] public IEnumerator BridgeMouseCoordinatesAndSelectionUseRaisedSurface()
        {
            yield return River(new Vector2(64,40));var w=game.World;
            foreach(var point in new[]{new Vector2(54,40),new Vector2(64,40),new Vector2(74,40)})
            {
                var screen=ScreenPoint(point,w.SurfaceHeight(point));
                Assert.Less(Vector2.Distance(point,game.Controls.GroundPoint(screen)),.02f,"Bridge deck and slopes must receive the intended command point");
            }
            var soldier=SpawnHere("pike",0,new Vector2(64,40));yield return Ready();
            yield return Click(ScreenPoint(soldier.position,MapTopology.BridgeHeight+1));Assert.AreEqual(soldier.id,game.Controls.FirstSelected?.id);
            var boat=SpawnHere("fishing_boat",0,new Vector2(62,43));game.Controls.Selected.Clear();game.Controls.Selected.Add(boat.id);
            var under=new Vector2(63,40);Assert.Less(Vector2.Distance(under,game.Controls.GroundPoint(ScreenPoint(under))),.02f,"Boat commands stay in the water channel beneath the bridge");
        }
        [UnityTest] public IEnumerator GunboatShotLeavesTheBarrelAndTheHitDisturbsTheWaterline()
        {
            yield return River(new Vector2(64,25));
            var world=game.World;
            var boat=SpawnHere("gunboat",0,new Vector2(62,24));
            var target=SpawnHere("fishing_boat",1,new Vector2(66,33));
            world.Fog.Tick(world.Entities);yield return Ready();
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{boat.id},
                order=OrderKind.Attack,target=target.id,point=target.position}).accepted);

            ProjectileState shot=null;
            for(int i=0;i<20&&shot==null;i++)
            {
                world.Tick(.1f);yield return null;
                shot=world.Projectiles.SingleOrDefault(p=>p.source==boat.id&&p.target==target.id);
            }
            Assert.IsNotNull(shot);
            var feedback=game.View.GetComponentInChildren<CombatFeedback>();
            var flash=feedback.GetComponentsInChildren<Renderer>().Single(r=>r.name=="Flash or impact core"&&r.enabled);
            var origin=flash.transform.parent.position;
            var barrel=session.GetComponentsInChildren<Transform>().Single(t=>t.name=="Gunboat deck cannon recoil");
            Assert.Less(Vector3.Distance(origin,barrel.TransformPoint(Vector3.up*.55f)),.13f);
            var tracer=game.View.GetComponentsInChildren<LineRenderer>().Single(r=>r.name=="Projectile");
            Assert.Less(Vector3.Distance(origin,tracer.GetPosition(0)),.001f);
            Assert.Less(Vector3.Distance(origin,tracer.GetPosition(1)),.001f);

            int deadline=12;
            while(world.Projectiles.Contains(shot)&&deadline-->0)
            {world.Tick(.1f);yield return null;}
            Assert.IsFalse(world.Projectiles.Contains(shot));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Impact"&&e.entity==boat.id&&e.target==target.id));
            var foam=feedback.GetComponentsInChildren<Renderer>().Single(r=>r.sharedMaterial.name=="Frontier impact foam ring");
            Assert.IsTrue(foam.enabled);
            Assert.That(foam.transform.position.y,Is.EqualTo(world.Layout.WaterHeight+.065f).Within(.001f));
            Assert.Less(Vector2.Distance(target.position,new Vector2(foam.transform.position.x,foam.transform.position.z)),.001f);
            Assert.That(Mathf.Abs(Vector3.Dot(foam.transform.forward,Vector3.up)),Is.GreaterThan(.99f));
            world.Fog.RestoreState(new int[world.Fog.CaptureState().Length]);
            feedback.Tick();
            Assert.IsFalse(foam.gameObject.activeInHierarchy);
        }

        [UnityTest] public IEnumerator AChartedShoalCanBeRevisitedAndFishedFromTheWorldView()
        {
            Vector2 start=new Vector2(64,67),site=new Vector2(64,104);
            yield return River(start);
            var world=game.World;
            var boat=world.Spawn("fishing_boat",0,start);
            var fish=world.Spawn("fish",-1,site);
            var worker=world.Spawn(world.WorkerDefinition(0).id,0,new Vector2(50,65));
            world.Tick(.1f);
            Assert.IsFalse(world.IsVisible(0,fish));
            Move(new Vector2(64,100));Step(145);
            Assert.IsTrue(world.IsVisible(0,fish));
            Move(start);Step(145);
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(0,site));
            Assert.IsTrue(world.ResourcesLastSeenBy(0).Any(s=>s.id==fish.id));
            Assert.IsFalse(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.SurveyResource,
                actors=new[]{worker.id},point=site,target=fish.id}).accepted);

            game.Controls.Focus(site);
            game.Controls.Select(boat);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Transform>().Any(t=>t.name=="Remembered resource "+fish.id));
            yield return Click(ScreenPoint(site,world.Layout.WaterHeight),MouseButton.Right);
            Assert.AreEqual(OrderKind.SurveyResource,boat.orders.Peek().kind);
            var saved=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(OrderKind.SurveyResource,saved.Get(boat.id).orders.Peek().kind);
            float food=world.Players[0].gathered.food;
            for(int i=0;i<200&&world.Players[0].gathered.food<=food;i++)world.Tick(.1f);
            Assert.Greater(world.Players[0].gathered.food,food);
            Assert.AreEqual(OrderKind.Gather,boat.orders.Peek().kind);
            Assert.AreEqual(fish.id,boat.orders.Peek().target);

            void Step(int count){for(int i=0;i<count;i++)world.Tick(.1f);}
            void Move(Vector2 point)
            {
                var result=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,
                    actors=new[]{boat.id},point=point});
                Assert.IsTrue(result.accepted,result.reason);
            }
        }

        [UnityTest] public IEnumerator NavalCombatShowsDamageAndSinksTheShipWithFoamAndTimber()
        {
            game.ReturnToMenu();
            game.SelectedMap=MapTopology.Winding;
            game.PlayerCivilization="france";
            game.OpponentCivilization="ottoman";
            game.StartMatch();
            var world=game.World;
            var bend=world.Layout.Channels[0].Centers.OrderByDescending(p=>p.x).First();
            foreach(var e in world.Entities.ToArray())if(e.def.kind!=EntityKind.Building)world.Remove(e);
            var frigate=world.Rules.Entity("frigate");
            var gunboat=world.Rules.Entity("gunboat");
            var attacker=SpawnHere(frigate.id,0,world.WaterNavigation.NearestWalkable(bend+new Vector2(-2,-5),frigate.radius));
            var target=SpawnHere(gunboat.id,1,world.WaterNavigation.NearestWalkable(bend+new Vector2(1,4),gunboat.radius));
            Assert.IsTrue(world.IsWater(attacker.position)&&world.IsWater(target.position));
            target.attackReadyAt=world.Time+180; // Keep this controlled exchange on a single target.
            world.Fog.Tick(world.Entities);
            yield return Ready();
            var model=session.GetComponentsInChildren<BoatPresentationMotion>().Single(m=>m.transform.parent.name=="Entity "+target.id).transform;
            var feedback=game.View.GetComponentInChildren<CombatFeedback>();
            var camera=game.GameCamera;
            camera.transform.position=new Vector3(bend.x+15,19,bend.y-14);
            camera.transform.LookAt(new Vector3(bend.x,0,bend.y));
            camera.orthographicSize=9.4f;
            float waterline=world.Layout.WaterHeight;
            float full=world.MaxHp(target);
            string shots=System.Environment.GetEnvironmentVariable("FRONTIER_NAVAL_DAMAGE_CAPTURE_DIR");
            if(!string.IsNullOrWhiteSpace(shots))
            {
                var sun=new GameObject("Ship damage study illumination").AddComponent<Light>();
                sun.transform.SetParent(session.transform,false);sun.type=LightType.Directional;
                sun.color=new Color(1,.96f,.86f);sun.intensity=1.27f;sun.transform.rotation=Quaternion.Euler(47,-32,0);
            }
            yield return CaptureHullFrame(camera,shots,"01-intact");
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{attacker.id},
                order=OrderKind.Attack,target=target.id}).accepted);
            for(int i=0;i<240&&target.hp>full*.69f;i++)world.Tick(.1f);
            yield return Ready();
            Assert.That(target.hp/full,Is.InRange(.36f,.69f));
            Assert.IsTrue(feedback.GetComponentsInChildren<Transform>().Any(t=>t.name=="Damaged hull smoke"));
            yield return CaptureHullFrame(camera,shots,"02-damaged");

            for(int i=0;i<240&&target.hp>full*.35f;i++)world.Tick(.1f);
            yield return Ready();
            Assert.IsTrue(target.Alive);
            var critical=feedback.GetComponentsInChildren<Transform>().Single(t=>t.name=="Flooded hull smoke and foam");
            var wash=critical.Find("Flash or impact core");
            Assert.IsTrue(wash.GetComponent<Renderer>().enabled);
            Assert.That(wash.position.y,Is.EqualTo(waterline+.075f).Within(.001f));
            Assert.Less(model.position.y,waterline-.06f);
            yield return CaptureHullFrame(camera,shots,"03-flooding");

            for(int i=0;i<320&&target.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(target.Alive);
            var death=world.Events.Single(e=>e.kind=="Death"&&e.entity==target.id);
            Assert.AreEqual(0,death.target);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&e.entity==attacker.id&&e.target==target.id));
            yield return Ready();
            for(int i=0;i<12;i++)world.Tick(.1f);
            yield return Ready();
            Assert.IsTrue(model.gameObject.activeInHierarchy,"The hull should remain above the water briefly after the usual infantry death lifetime.");
            Assert.Less(model.position.y,waterline-.5f);
            var wreck=feedback.GetComponentsInChildren<Transform>().Single(t=>t.name=="Naval wreck and foam");
            var timbers=wreck.GetComponentsInChildren<MeshRenderer>().Where(m=>m.name=="Detached hull timber"&&m.enabled).ToArray();
            Assert.AreEqual(4,timbers.Length);
            Assert.IsTrue(timbers.All(t=>t.transform.parent==wreck&&t.GetComponent<Collider>()==null));
            yield return CaptureHullFrame(camera,shots,"04-sinking");

            world.Fog.RestoreState(new int[world.Fog.CaptureState().Length]);
            yield return Ready();
            Assert.IsFalse(model.gameObject.activeInHierarchy);
            Assert.IsFalse(wreck.gameObject.activeInHierarchy);
        }

        [UnityTest] public IEnumerator RetiringAnUnarmedBoatClearsItWithoutASinkingEffect()
        {
            yield return River(new Vector2(64,27));
            var boat=SpawnHere("fishing_boat",0,new Vector2(64,27));
            yield return Ready();
            var visual=session.GetComponentsInChildren<BoatPresentationMotion>().Single();
            Assert.IsTrue(game.World.Issue(new GameCommand{player=0,kind=CommandKind.Disband,actors=new[]{boat.id}}).accepted);
            yield return Ready();
            Assert.IsFalse(visual.gameObject.activeInHierarchy);
            var feedback=game.View.GetComponentInChildren<CombatFeedback>();
            Assert.IsFalse(feedback.GetComponentsInChildren<Transform>().Any(t=>t.name=="Naval wreck and foam"));
        }

        [UnityTest] public IEnumerator PaidDockRepairClearsTheSmokeAndList()
        {
            yield return River(new Vector2(62,28));
            var world=game.World;
            var shore=world.Layout.DockSites[0][0];
            var dock=SpawnHere("dock",0,shore);
            Assert.IsTrue(world.FindSpawnPositions(dock,1,world.Rules.Entity("gunboat"),out var berth));
            var boat=SpawnHere("gunboat",0,berth[0]);
            var feedback=game.View.GetComponentInChildren<CombatFeedback>();
            float full=world.MaxHp(boat);
            world.Tick(.1f);
            world.ApplyDamage(boat,full*.85f,DamageKind.Siege,-1);
            Assert.That(boat.hp/full,Is.InRange(.10f,.25f));
            game.Controls.Focus(boat.position);
            game.Controls.Select(boat);
            yield return Ready();
            Assert.IsTrue(feedback.GetComponentsInChildren<Transform>().Any(t=>t.name=="Flooded hull smoke and foam"));
            var motion=session.GetComponentsInChildren<BoatPresentationMotion>().Single();
            Assert.Less(motion.transform.position.y,world.Layout.WaterHeight-.08f);
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.DockRepair,actors=new[]{boat.id},target=dock.id}).accepted);
            for(int i=0;i<450&&boat.hp<full-.01f;i++)world.Tick(.1f);
            yield return Ready();
            Assert.AreEqual(full,boat.hp,.02f);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Payment"&&e.entity==boat.id&&e.hasEconomy&&e.economy.hasRepair));
            Assert.IsFalse(feedback.GetComponentsInChildren<Transform>().Any(t=>t.name is "Damaged hull smoke" or "Flooded hull smoke and foam"));
            Assert.That(motion.transform.position.y,Is.EqualTo(world.Layout.WaterHeight).Within(.03f));
        }

        private static IEnumerator CaptureHullFrame(Camera camera,string directory,string name)
        {
            if(string.IsNullOrWhiteSpace(directory))yield break;
            Directory.CreateDirectory(directory);
            const int width=960,height=540;
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var sample=new Texture2D(width,height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                yield return null;
                RenderTexture.active=target;
                sample.ReadPixels(new Rect(0,0,width,height),0,0);
                sample.Apply();
                File.WriteAllBytes(Path.Combine(directory,name+".jpg"),sample.EncodeToJPG(87));
            }
            finally
            {
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(sample);
            }
        }
    }
}
