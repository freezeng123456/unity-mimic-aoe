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
    public sealed class AsianTroops174Tests
    {
        static string Output=>Environment.GetEnvironmentVariable("FRONTIER_ASIAN174_IMAGES");
        static readonly string[] Japan={"ashigaru","yumi","samurai","naginata","yabusame","daimyo","consulate_yamabushi","consulate_hatamoto"};
        static readonly string[] China={"chu_ko_nu","qiang_pikeman","steppe_rider","keshik","changdao_swordsman","arquebusier","iron_flail","meteor_hammer"};
        static readonly string[] India={"sepoy","gurkha","rajput","sowar","zamburak","sepoy_mansabdar"};
        static readonly string[] Elephants={"brahmin","mahout_lancer","flail_elephant","howdah","siege_elephant"};
        static readonly string[] Meiji={"meiji_musketeer","meiji_rifleman","meiji_grenadier","meiji_uhlan","meiji_dragoon"};
        static readonly string[] Consulate={"consulate_besteiro","consulate_tercio","consulate_garrochista","consulate_blue_guard","consulate_ruyter"};

        static void RequireAssets()
        {
            var catalog=Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            bool installed=catalog!=null&&catalog.entries.Any(entry=>entry.unit=="ashigaru");
            if(!installed&&string.IsNullOrEmpty(Output))Assert.Ignore("Local Asian troop models are not installed");
            Assert.IsTrue(installed);
        }

        [UnityTest] public IEnumerator AllAsianTroopsUseVisibleSkinsAndKeepTheirWeaponsAndMounts()
        {
            RequireAssets();
            var session=new GameObject("Asian troop render review");
            try
            {
                var game=Start(session,"japanese","indian");
                var world=game.World;
                var center=HumanoidArt172Tests.FreePoint(world);
                world.Fog.Reveal(0,center,31);
                foreach(var (file,ids,span) in new[]{
                    ("japanese-traditional",Japan,4.9f),("chinese-banner-army",China,4.9f),
                    ("indian-foot-and-camel",India,4.65f),("indian-elephant-crew",Elephants,6.6f),
                    ("japanese-meiji",Meiji,4.1f),("japanese-consulate",Consulate,4.1f)})
                {
                    var lineup=new GameObject(file);
                    lineup.transform.SetParent(session.transform);
                    float spacing=file=="indian-elephant-crew"?3.7f:1.95f;
                    for(int i=0;i<ids.Length;i++)
                    {
                        var definition=world.Rules.Entity(ids[i]);
                        var entity=new EntityState{def=definition,id=174+i,owner=0,hp=definition.hp,construction=1,fireAt=-1};
                        var model=ProceduralArt.BuildEntity(entity,lineup.transform,definition.civilization,4);
                        HumanoidArt172Tests.Place(model,world,center+Vector2.right*((i-(ids.Length-1)*.5f)*spacing));
                        var rig=model.GetComponent<UnitRig>();
                        var skin=rig.GetComponent<SkinnedTroopPose>();
                        Assert.IsNotNull(skin,definition.id);
                        Assert.IsTrue(skin.Body.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.bones.Length>=40),definition.id);
                        Assert.AreEqual((definition.tags&Tags.Cavalry)!=0,rig.LeftHorseLeg!=null,definition.id);
                        Assert.IsTrue(rig.Weapon!=null||rig.HealerBook!=null||rig.Barrel!=null,definition.id);
                        var pose=UnitAnimation.Evaluate(entity,0);
                        UnitAnimation.Apply(rig,pose);
                        if(definition.id=="howdah")
                            Assert.AreEqual(2,rig.GetComponentsInChildren<SkinnedTroopPose>().Length);
                        if(definition.id=="siege_elephant")
                        {
                            var arm=Bone(skin,"upperarm_r");
                            var resting=arm.localRotation;
                            UnitAnimation.Apply(rig,new AnimationPose{state=UnitPoseState.Fire,actionPhase=.5f,deployed=true});
                            Assert.Greater(Quaternion.Angle(resting,arm.localRotation),4,"The visible rider braces with recoil.");
                        }
                        if(definition.id=="rajput")
                        {
                            Assert.IsNotNull(rig.SecondaryWeapon);
                            Assert.Less(Vector3.Distance(skin.LeftGrip,rig.SecondaryWeapon.position),.001f);
                        }
                    }
                    HumanoidArt172Tests.SetCamera(game,center,span,file=="indian-elephant-crew"?2.02f:1.25f);
                    for(int frame=0;frame<3;frame++)yield return null;
                    Capture(game.GameCamera,file+".png");
                    if(file=="chinese-banner-army")
                    {
                        HumanoidArt172Tests.SetCamera(game,center,26f,0);
                        Capture(game.GameCamera,"chinese-banner-army-rts.png");
                    }
                    lineup.SetActive(false);
                    Object.Destroy(lineup);
                    yield return null;
                }
            }
            finally { Object.Destroy(session); }
            yield return null;
        }

        [UnityTest] public IEnumerator MountedArchersFollowRealMoveAndAttackOrdersAndTheElephantCrewAims()
        {
            RequireAssets();
            var session=new GameObject("Mounted archers in live match");
            try
            {
                var game=Start(session,"japanese","indian");
                var world=game.World;
                foreach(var guard in world.Entities.Where(World.Guardian).ToArray())world.Remove(guard);
                var center=HumanoidArt172Tests.FreePoint(world);
                world.Players[0].age=4;
                world.Players[1].age=4;
                var rider=world.Spawn("yabusame",0,center+Vector2.left*4);
                var elephant=world.Spawn("howdah",1,center+Vector2.right*6);
                world.Fog.Tick(world.Entities);
                HumanoidArt172Tests.SetCamera(game,center,5.8f,1.7f);
                for(int frame=0;frame<7;frame++)yield return null;
                var horse=Model(game,rider).GetComponentInChildren<UnitRig>();
                var howdah=Model(game,elephant).GetComponentInChildren<UnitRig>();
                var crew=howdah.GetComponentsInChildren<SkinnedTroopPose>().Single(skin=>skin.transform!=howdah.transform);
                var crewArm=Bone(crew,"upperarm_r");
                var gait=horse.LeftHorseLeg.localRotation;
                var beforeAim=crewArm.localRotation;
                Accept(world.Issue(new GameCommand{kind=CommandKind.Order,player=0,order=OrderKind.Move,
                    actors=new[]{rider.id},point=center+new Vector2(-2,2)}));
                bool stepped=false;
                for(int tick=0;tick<35&&!stepped;tick++)
                {
                    world.Tick(.1f);
                    yield return null;
                    stepped=Quaternion.Angle(gait,horse.LeftHorseLeg.localRotation)>5;
                }
                Assert.IsTrue(stepped);
                Accept(world.Issue(Attack(rider,elephant)));
                Accept(world.Issue(Attack(elephant,rider)));
                bool nockConnected=false,crewAimed=false;
                for(int tick=0;tick<120&&!(nockConnected&&crewAimed&&Damaged(world,rider,elephant));tick++)
                {
                    world.Tick(.1f);
                    yield return null;
                    if(rider.fireAt>world.Time)
                    {
                        var grip=horse.GetComponent<SkinnedTroopPose>().RightGrip;
                        nockConnected|=Vector3.Distance(grip,horse.BowStringUpper.TransformPoint(Vector3.down*.5f))<.002f;
                    }
                    crewAimed|=Quaternion.Angle(beforeAim,crewArm.localRotation)>12;
                    if(nockConnected&&crewAimed&&!File.Exists(Path.Combine(Output??string.Empty,"mounted-archers.png")))
                        Capture(game.GameCamera,"mounted-archers.png");
                }
                Assert.IsTrue(nockConnected,"The live Yabusame draw joins the string to the visible hand");
                Assert.IsTrue(crewAimed,"The secondary archer readies the bow when the elephant prepares a shot");
                Assert.IsTrue(Damaged(world,rider,elephant));
            }
            finally { Object.Destroy(session); }
            yield return null;
        }

        [UnityTest] public IEnumerator MeijiResearchRefreshesTheExistingUnitToItsModernSkinnedUniform()
        {
            RequireAssets();
            var session=new GameObject("Meiji live model swap");
            try
            {
                var game=Start(session,"japanese","chinese");
                var world=game.World;
                var center=HumanoidArt172Tests.FreePoint(world);
                var player=world.Players[0];
                player.age=4;
                player.export=World.MeijiRestorationCost+world.ConsulateRelationCost(0)+100;
                var consulate=world.Spawn(World.Consulate,0,center+Vector2.up*8);
                var soldier=world.Spawn("ashigaru",0,center);
                world.Fog.Tick(world.Entities);
                HumanoidArt172Tests.SetCamera(game,center,3.5f,1.2f);
                for(int frame=0;frame<7;frame++)yield return null;
                var original=Model(game,soldier);
                Assert.IsTrue(original.GetComponentsInChildren<Transform>().Any(t=>t.name=="Jingasa"));
                Accept(world.Issue(new GameCommand{kind=CommandKind.ConsulateRelation,player=0,actors=new[]{consulate.id},item="isolation"}));
                for(int i=0;i<350&&world.ActiveConsulateRelation(0)!="isolation";i++)world.Tick(.1f);
                Assert.AreEqual("isolation",world.ActiveConsulateRelation(0));
                Accept(world.Issue(new GameCommand{kind=CommandKind.ConsulateRecruit,player=0,actors=new[]{consulate.id},item=World.MeijiRestorationTechnology}));
                for(int i=0;i<(World.MeijiRestorationSeconds+5)*10&&!world.HasMeijiRestoration(0);i++)world.Tick(.1f);
                Assert.IsTrue(world.HasMeijiRestoration(0));
                Assert.AreSame(soldier,world.Get(soldier.id));
                Assert.AreEqual("meiji_musketeer",soldier.def.id);
                for(int frame=0;frame<7;frame++)yield return null;
                var modern=Model(game,soldier);
                Assert.AreNotSame(original,modern);
                Assert.IsNotNull(modern.GetComponentInChildren<SkinnedTroopPose>());
                Assert.IsTrue(modern.GetComponentsInChildren<Transform>().Any(t=>t.name=="Shako"));
                Assert.AreEqual("Meiji service rifle",modern.GetComponentInChildren<UnitRig>().Weapon.name);
            }
            finally { Object.Destroy(session); }
            yield return null;
        }

        static GameController Start(GameObject session,string player,string opponent)
        {
            var game=session.AddComponent<GameController>();
            game.PlayerCivilization=player;
            game.OpponentCivilization=opponent;
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=42;
            game.StartMatch();
            game.enabled=false;
            game.Controls.enabled=false;
            var light=new GameObject("Troop review daylight").AddComponent<Light>();
            light.transform.SetParent(session.transform,false);
            light.transform.rotation=Quaternion.Euler(44,-32,0);
            light.type=LightType.Directional;
            light.intensity=1.65f;
            return game;
        }

        static Transform Model(GameController game,EntityState entity)
            => game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+entity.id);
        static Transform Bone(SkinnedTroopPose skin,string name)
            => skin.Body.GetComponentsInChildren<Transform>().Single(t=>t.name==name);
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static GameCommand Attack(EntityState actor,EntityState target)
            => new GameCommand{kind=CommandKind.Order,player=actor.owner,order=OrderKind.Attack,actors=new[]{actor.id},target=target.id,point=target.position};
        static bool Damaged(World world,EntityState actor,EntityState target)
            => world.Events.Any(e=>e.kind=="Damage"&&e.entity==actor.id&&e.target==target.id);
        static void Capture(Camera camera,string filename)
        {
            if(string.IsNullOrEmpty(Output))return;
            Directory.CreateDirectory(Output);
            CombatPresentationTests.CaptureCamera(camera,Path.Combine(Output,filename));
        }
    }
}
