using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class HumanoidArt172Tests
    {
        static string Output=>Environment.GetEnvironmentVariable("FRONTIER_HUMANOID172_IMAGES");

        static SkinnedUnitCatalog Workers()
        {
            var catalog=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedWorkers");
            if(catalog==null&&string.IsNullOrEmpty(Output))Assert.Ignore("Local character art is not installed");
            Assert.IsNotNull(catalog,"The review must use the installed worker art");
            return catalog;
        }

        [Test] public void AllOpeningWorkerDefinitionsHaveAnInstalledAssetWithGatheringAndBuildingMotions()
        {
            var workers=Workers();
            var primary=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
            foreach(var civilization in Catalog.Load().civs)
            {
                for(int age=1;age<=5;age++)
                {
                    var asset=primary.Resolve(civilization.workerUnit,civilization.id,age)
                        ??workers.Resolve(civilization.workerUnit,civilization.id,age);
                    Assert.IsNotNull(asset,civilization.id+" age "+age);
                    foreach(var tool in new[]{SkinnedUnitAsset.Variant.Axe,SkinnedUnitAsset.Variant.Pick,SkinnedUnitAsset.Variant.Basket})
                        Assert.IsTrue(asset.motions.Any(m=>m.state==UnitPoseState.Gather&&m.variant==tool&&m.clip!=null),asset.name);
                    Assert.IsTrue(asset.motions.Any(m=>m.state==UnitPoseState.Build&&m.variant==SkinnedUnitAsset.Variant.Hammer&&m.clip!=null),asset.name);
                }
            }
        }

        [UnityTest] public IEnumerator ActualMatchDisplaysNewWorkerAndPlaysWorkAndTreatment()
        {
            Workers();
            var session=new GameObject("Worker and healer match review");
            try
            {
                var game=session.AddComponent<GameController>();
                game.PlayerCivilization="spanish";
                game.OpponentCivilization="japanese";
                game.SelectedMap=MapTopology.Frontier;
                game.MatchSeed=42;
                game.StartMatch();
                game.enabled=false;
                game.Controls.enabled=false;
                var world=game.World;
                world.Players[0].age=3;
                foreach(var guard in world.Entities.Where(World.Guardian).ToArray())world.Remove(guard);
                var center=FreePoint(world);
                var worker=world.Spawn("villager",0,center+Vector2.left*2);
                var tree=world.Spawn("tree",-1,center+new Vector2(-5,2));
                var healer=world.Spawn("missionary",0,center+Vector2.right*2);
                var patient=world.Spawn("pike",0,center+Vector2.right*3.4f);
                patient.hp-=50;
                healer.autoHeal=false;
                world.Fog.Tick(world.Entities);
                SetCamera(game,center,4.8f,1.3f);
                for(int frame=0;frame<8;frame++)yield return null;

                Transform Model(EntityState entity)=>game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+entity.id);
                var workerSkin=Model(worker).GetComponentInChildren<SkinnedUnitAnimation>();
                var healerRig=Model(healer).GetComponentInChildren<UnitRig>();
                var healerSkin=healerRig.GetComponent<SkinnedTroopPose>();
                Assert.IsNotNull(workerSkin);
                Assert.IsTrue(workerSkin.GetComponentsInChildren<Transform>().Any(t=>t.name=="SunHat"));
                Assert.IsNotNull(healerSkin);
                Assert.IsNotNull(healerRig.LeftHorseLeg);
                var rightArm=healerSkin.Body.GetComponentsInChildren<Transform>().Single(t=>t.name=="upperarm_r");
                var resting=rightArm.localRotation;
                float initialHp=patient.hp;

                Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Gather,
                    actors=new[]{worker.id},target=tree.id,point=tree.position}).accepted);
                Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Heal,
                    actors=new[]{healer.id},target=patient.id,point=patient.position}).accepted);
                bool walked=false,chopped=false,treated=false,healingGesture=false;
                for(int tick=0;tick<150&&!(walked&&chopped&&treated&&healingGesture);tick++)
                {
                    world.Tick(.1f);
                    yield return null;
                    walked|=workerSkin.CurrentState==UnitPoseState.Move;
                    chopped|=workerSkin.CurrentState==UnitPoseState.Gather&&workerSkin.CurrentVariant==SkinnedUnitAsset.Variant.Axe;
                    treated|=patient.hp>initialHp&&healer.work.kind==WorkKind.Heal;
                    healingGesture|=treated&&Quaternion.Angle(resting,rightArm.localRotation)>8;
                }
                Assert.IsTrue(walked,"The gather order makes the skinned worker play its walking clip");
                Assert.IsTrue(chopped,"At the tree the worker plays the axe clip");
                Assert.IsTrue(treated,"Treatment should restore HP. Current state: "+healer.status+" / "+world.HealingPauseReason(healer,patient));
                Assert.IsTrue(healingGesture,"The visible healer's arm follows the treatment");
                Capture(game.GameCamera,"work-and-heal.png");
            }
            finally { Object.Destroy(session); }
            yield return null;
        }

        [UnityTest] public IEnumerator InstalledModelsShowTheirRoleAtCloseAndNormalCameraDistance()
        {
            var workers=Workers();
            var session=new GameObject("Installed character comparison");
            try
            {
                var game=session.AddComponent<GameController>();
                game.SelectedMap=MapTopology.Frontier;
                game.MatchSeed=42;
                game.StartMatch();
                game.enabled=false;
                game.Controls.enabled=false;
                var world=game.World;
                Vector2 center=FreePoint(world);
                world.Fog.Reveal(0,center,28);
                var fill=new GameObject("Daylight for character comparison").AddComponent<Light>();
                fill.transform.SetParent(session.transform);
                fill.transform.rotation=Quaternion.Euler(44,-32,0);
                fill.type=LightType.Directional;
                fill.intensity=1.65f;
                string[] civs={"german","portuguese","japanese","chinese","indian","hausa","ethiopia","lakota"};
                for(int i=0;i<civs.Length;i++)
                {
                    string unit=civs[i]=="indian"?"indian_villager":"villager";
                    var playback=workers.Resolve(unit,civs[i],1).Create(session.transform,i%2);
                    Place(playback.transform,world,center+new Vector2((i-3.5f)*1.6f,-2.4f));
                    playback.ResetPlayback(0,i+1);
                    playback.Apply(new AnimationPose{state=UnitPoseState.Idle},0);
                }
                string[] ids={"explorer","envoy","native_scout","skirmisher","imam","priest","abun","missionary"};
                for(int i=0;i<ids.Length;i++)
                {
                    var def=world.Rules.Entity(ids[i]);
                    var entity=new EntityState{def=def,id=110+i,owner=i%2,hp=def.hp,construction=1,fireAt=-1};
                    var model=ProceduralArt.BuildEntity(entity,session.transform,def.civilization,3);
                    Place(model,world,center+new Vector2((i-3.5f)*1.6f,1.7f));
                    var rig=model.GetComponent<UnitRig>();
                    Assert.IsNotNull(rig.GetComponent<SkinnedTroopPose>(),ids[i]);
                    var state=def.healer?UnitPoseState.Heal:ids[i]=="skirmisher"?UnitPoseState.PreparingAttack:UnitPoseState.Idle;
                    var pose=new AnimationPose{state=state,actionPhase=.6f};
                    UnitAnimation.Apply(rig,pose);
                }
                SetCamera(game,center,4.7f,1.18f);
                for(int frame=0;frame<8;frame++)yield return null;
                Capture(game.GameCamera,"workers-and-field-roles.png");
                SetCamera(game,center,26f,.1f);
                Capture(game.GameCamera,"workers-and-field-roles-rts.png");
            }
            finally { Object.Destroy(session); }
            yield return null;
        }

        internal static Vector2 FreePoint(World world)
        {
            return Enumerable.Range(0,33*33).Select(i=>new Vector2(16+i%33*3,16+i/33*3))
                .OrderBy(point=>Vector2.SqrMagnitude(point-new Vector2(48,52))).First(point=>
                world.Layout.LandRegion(point)!=0&&world.Entities.All(entity=>!entity.Alive||
                    Vector2.SqrMagnitude(entity.position-point)>100)&&
                new[]{-3,0,3}.All(offset=>world.Navigation.ClearLine(
                    point+new Vector2(-8,offset),point+new Vector2(8,offset),.5f)));
        }

        internal static void Place(Transform model,World world,Vector2 point)
        {
            model.position=new Vector3(point.x,world.SurfaceHeight(point),point.y);
            model.rotation=Quaternion.Euler(0,151,0);
        }

        internal static void SetCamera(GameController game,Vector2 center,float size,float height)
        {
            var camera=game.GameCamera;
            camera.aspect=1280f/720;
            camera.orthographicSize=size;
            var focus=new Vector3(center.x,game.World.SurfaceHeight(center)+height,center.y);
            float pitch=size>10?13:4.8f;
            camera.transform.position=focus+new Vector3(0,pitch,-13);
            camera.transform.LookAt(focus);
        }

        static void Capture(Camera camera,string filename)
        {
            if(string.IsNullOrEmpty(Output))return;
            Directory.CreateDirectory(Output);
            CombatPresentationTests.CaptureCamera(camera,Path.Combine(Output,filename));
        }
    }
}
