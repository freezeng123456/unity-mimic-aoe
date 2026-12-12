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
    public sealed class FrontierTroopArt175Tests
    {
        static string Output=>Environment.GetEnvironmentVariable("FRONTIER_ROSTER175_IMAGES");
        static readonly string[] Hausa={"fulani_archer","hausa_raider","lifidi_knight","maigadi","hausa_akan_musketeer","hausa_berber_camel","ally_berber_camel"};
        static readonly string[] Ethiopia={"gascenya","shotel_warrior","neftenya","oromo_warrior","ethiopian_portuguese_musketeer","ethiopian_somali_javelin","ally_somali_javelineer"};
        static readonly string[] Lakota={"lakota_war_chief","lakota_cetan_bow","lakota_club_warrior","lakota_bow_rider","lakota_axe_rider","lakota_rifle_rider","lakota_tokala"};
        static readonly string[] Support={"guardian","escort","outrider","convoy_gunner","field_engineer","shield_guard","regent"};
        static readonly string[] Allies={"ally_river_guard","ally_river_pike","ally_highland_guard","ally_highland_rifle","ally_coastal_guard","ally_coastal_marine"};
        static readonly string[] NoWagonCrew={"caravan","factory_wagon","objective_cart","dojo_rickshaw","covered_wagon"};

        static void RequireAssets()
        {
            var catalog=Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            bool installed=catalog!=null&&catalog.entries.Any(entry=>entry.unit=="lifidi_knight");
            if(!installed&&string.IsNullOrEmpty(Output))Assert.Ignore("Local Frontier troop models are not installed");
            Assert.IsTrue(installed);
        }

        [UnityTest] public IEnumerator AllRemainingLandTroopsAndVisibleWagonCrewUseSkins()
        {
            RequireAssets();
            var session=new GameObject("Land troop and wagon lineup");
            try
            {
                var game=Start(session);
                var world=game.World;
                var center=HumanoidArt172Tests.FreePoint(world);
                world.Fog.Reveal(0,center,31);
                foreach(var entity in world.Entities.Where(e=>e.def.kind==EntityKind.Unit).ToArray())world.Remove(entity);
                foreach(var (name,ids,spacing,span) in new[]{
                    ("hausa-field-roster",Hausa,2.2f,5.65f),("ethiopian-field-roster",Ethiopia,2.15f,5.2f),
                    ("lakota-field-roster",Lakota,2.25f,5.65f),("frontier-specialists",Support,2.05f,5.15f),
                    ("frontier-allies",Allies,2.05f,4.4f),("wagon-crew",new[]{"settler_wagon","war_wagon"},3.35f,3.25f)})
                {
                    var lineup=new GameObject(name);
                    lineup.transform.SetParent(session.transform);
                    for(int i=0;i<ids.Length;i++)
                    {
                        var model=Build(world.Rules,ids[i],lineup.transform);
                        HumanoidArt172Tests.Place(model,world,center+Vector2.right*((i-(ids.Length-1)*.5f)*spacing));
                        var rig=model.GetComponent<UnitRig>();
                        var skin=ValidateSkin(model,ids[i]);
                        UnitAnimation.Apply(rig,new AnimationPose{state=UnitPoseState.Idle});
                        if(ids[i]=="shotel_warrior")
                        {
                            Assert.IsNotNull(rig.SecondaryWeapon);
                            Assert.Less(Vector3.Distance(skin.LeftGrip,rig.SecondaryWeapon.position),.001f);
                        }
                        if(ids[i]=="gascenya")
                        {
                            Assert.IsTrue(rig.JavelinThrow);
                            Assert.AreSame(rig.LeftHand,rig.Shield.parent);
                            Assert.Less(Vector3.Distance(skin.LeftGrip,rig.Shield.position),.17f);
                        }
                        if(ids[i]=="shield_guard")
                        {
                            UnitAnimation.Apply(rig,new AnimationPose{shielded=true});
                            Assert.That(rig.Shield.localPosition.z,Is.GreaterThan(.4f));
                        }
                        if(ids[i]=="field_engineer")
                        {
                            Assert.IsNotNull(rig.WorkerEquipment);
                            Assert.IsNotNull(rig.RepairWeapon);
                            UnitAnimation.Apply(rig,new AnimationPose{state=UnitPoseState.Repair,tool=WorkerTool.Hammer,actionPhase=.5f});
                            Assert.IsFalse(rig.RepairWeapon.gameObject.activeSelf);
                        }
                        if(name=="wagon-crew")
                        {
                            Assert.AreEqual(4,rig.CartWheels.Length);
                            Assert.IsFalse(model.GetComponentsInChildren<Transform>().Any(t=>
                                t.name is "War wagon gunner head" or "Settler wagon driver head"));
                        }
                    }
                    HumanoidArt172Tests.SetCamera(game,center,span,1.5f);
                    yield return null;
                    Capture(game.GameCamera,name+".png");
                    if(name=="lakota-field-roster")
                    {
                        HumanoidArt172Tests.SetCamera(game,center,25f,0);
                        Capture(game.GameCamera,"lakota-rts-distance.png");
                    }
                    lineup.SetActive(false);
                    Object.Destroy(lineup);
                }
                foreach(var id in NoWagonCrew)
                {
                    var model=Build(world.Rules,id,session.transform);
                    Assert.IsEmpty(model.GetComponentsInChildren<SkinnedTroopPose>(),id);
                }
            }
            finally { Object.Destroy(session); }
            yield return null;
        }

        [Test] public void EveryRulesUnitWithAHumanBodyHasASkinnedDirectPresentation()
        {
            RequireAssets();
            var stage=new GameObject("Rules-wide humanoid audit");
            try
            {
                var rules=Catalog.Load();
                var missing=new System.Collections.Generic.List<string>();
                foreach(var def in rules.entities.Where(def=>def.kind==EntityKind.Unit))
                {
                    string id=def.id;
                    var model=Build(rules,id,stage.transform);
                    var people=model.GetComponentsInChildren<SkinnedTroopPose>();
                    bool animal=World.IsEdibleLivestock(id)||id is "war_dog" or "sacred_cow" or "hausa_zebu"
                        or World.CaliforniaGrizzly or World.PolishPig or World.IncaRidgeworksTrain or World.BerberSaltCamel;
                    bool cart=!animal&&(World.CaliforniaWagonProject(id)!=null||World.IsAllianceBuilder(id)||
                        id is World.PastureWagon or World.FieldWorksWagon or World.BankWagon or World.DockWagon or World.MountainMonasteryBuilder);
                    bool unmannedArtillery=(def.tags&Tags.Artillery)!=0&&
                        id is not ("war_wagon" or "siege_elephant" or "humbaraci" or World.RotaryCamel or World.GatlingCamel);
                    if(animal||cart||unmannedArtillery||NoWagonCrew.Contains(id)||id is "tekkousen" or World.Fluyt)
                    {
                        Assert.IsEmpty(people,id);
                        if(cart)Assert.AreEqual(4,model.GetComponent<UnitRig>().CartWheels.Length,id);
                        continue;
                    }
                    // A mounted unit must have a skinned rider. Counting the horse alone would miss an absent rider.
                    if(people.Length==0||people.Any(p=>!p.Body.GetComponentsInChildren<SkinnedMeshRenderer>()
                        .Any(r=>r.enabled&&r.bones.Length>=40&&r.sharedMesh.vertexCount>1000)))missing.Add(id);
                }
                Assert.IsEmpty(missing,"Units with missing skinned bodies: "+string.Join(", ",missing));
            }
            finally { Object.Destroy(stage); }
        }

        [UnityTest] public IEnumerator MoveAndTargetOrdersAnimateTheCamelAndTheJavelin()
        {
            RequireAssets();
            var session=new GameObject("Live Hausa and Ethiopia skirmish");
            try
            {
                var game=Start(session);
                var world=game.World;
                foreach(var guard in world.Entities.Where(World.Guardian).ToArray())world.Remove(guard);
                var center=HumanoidArt172Tests.FreePoint(world);
                var camel=world.Spawn("hausa_berber_camel",0,center+Vector2.left*4);
                var lancer=world.Spawn("gascenya",1,center+Vector2.right*5);
                world.Fog.Tick(world.Entities);
                HumanoidArt172Tests.SetCamera(game,center,5.3f,1.45f);
                for(int frame=0;frame<7;frame++)yield return null;
                var camelRig=LiveModel(game,camel).GetComponentInChildren<UnitRig>();
                var lancerRig=LiveModel(game,lancer).GetComponentInChildren<UnitRig>();
                var lancerSkin=lancerRig.GetComponent<SkinnedTroopPose>();
                var arm=Bone(lancerSkin,"upperarm_r");
                var rest=arm.localRotation;
                var leg=camelRig.LeftHorseLeg.localRotation;
                var move=world.Issue(new GameCommand{kind=CommandKind.Order,player=0,order=OrderKind.Move,
                    actors=new[]{camel.id},point=center+new Vector2(-3,2)});
                Assert.IsTrue(move.accepted,move.reason);
                bool stepped=false;
                for(int tick=0;tick<35&&!stepped;tick++)
                {
                    world.Tick(.1f);
                    yield return null;
                    stepped=Quaternion.Angle(leg,camelRig.LeftHorseLeg.localRotation)>5;
                }
                Assert.IsTrue(stepped);
                Attack(world,lancer,camel);
                Attack(world,camel,lancer);
                bool aimed=false,damaged=false;
                for(int tick=0;tick<120&&!(aimed&&damaged);tick++)
                {
                    world.Tick(.1f);
                    yield return null;
                    if(!aimed&&lancer.fireAt>world.Time&&Quaternion.Angle(rest,arm.localRotation)>12)
                    {
                        aimed=true;
                        Assert.Less(Vector3.Distance(lancerSkin.RightGrip,lancerRig.WeaponPivot.position),.002f);
                        Capture(game.GameCamera,"hausa-ethiopia-javelin-action.png");
                    }
                    damaged=world.Events.Any(e=>e.kind=="Damage"&&e.entity==lancer.id&&e.target==camel.id);
                }
                Assert.IsTrue(aimed,"The visible throwing arm follows the live attack windup");
                Assert.IsTrue(damaged,"The issued attack lands on the selected camel");
            }
            finally { Object.Destroy(session); }
            yield return null;
        }

        [UnityTest] public IEnumerator DeckCrewsStayOnBoardAndReactToWorkingAndFiring()
        {
            RequireAssets();
            var session=new GameObject("Deck crew review");
            try
            {
                var game=Start(session,MapTopology.River);
                var center=new Vector2((MapTopology.RiverMinX+MapTopology.RiverMaxX)*.5f,62);
                game.World.Fog.Reveal(0,center,32);
                var ships=new[]{("fishing_boat",2),("gunboat",2),("transport_ship",2),("frigate",2),("monitor",1),
                    ("fune",1),("atakebune",2),("tekkousen",0),(World.Fluyt,0)};
                var group=new GameObject("Deck crew lineup");
                group.transform.SetParent(session.transform);
                for(int i=0;i<ships.Length;i++)
                {
                    var (id,count)=ships[i];
                    var model=Build(game.World.Rules,id,group.transform);
                    int column=i%3-1;
                    int row=i/3-1;
                    var point=center+new Vector2(column*3.52f,row*4.4f);
                    Assert.IsTrue(game.World.Layout.IsWater(point),id);
                    model.position=new Vector3(point.x,WaterPresentation.WaterLevel,point.y);
                    model.localRotation=Quaternion.Euler(0,154,0);
                    var skins=model.GetComponentsInChildren<SkinnedTroopPose>();
                    Assert.AreEqual(count,skins.Length,id);
                    if(count==0)continue;
                    var motion=model.GetComponent<BoatPresentationMotion>();
                    var crew=skins[0];
                    var arm=Bone(crew,"upperarm_r");
                    var rest=arm.localRotation;
                    var station=crew.transform.localPosition;
                    bool fishing=id is "fishing_boat" or "fune";
                    motion.Apply(new AnimationPose{state=fishing?UnitPoseState.Gather:UnitPoseState.Fire,
                        actionPhase=fishing?.25f:.5f},1);
                    Assert.Greater(Quaternion.Angle(rest,arm.localRotation),3,id);
                    Assert.AreEqual(station,crew.transform.localPosition,id);
                    foreach(var passenger in skins)
                    {
                        var pelvis=passenger.transform.InverseTransformPoint(Bone(passenger,"pelvis").position);
                        bool standing=id=="atakebune"&&passenger==skins[0];
                        Assert.Less(pelvis.y,standing?1.22f:.65f,id);
                        Assert.Less(passenger.transform.InverseTransformPoint(Bone(passenger,"foot_l").position).y,.28f,id);
                    }
                    motion.Apply(new AnimationPose{state=UnitPoseState.Move,moving=true,locomotionPhase=1.57f},1);
                    var forward=arm.localRotation;
                    motion.Apply(new AnimationPose{state=UnitPoseState.Move,moving=true,locomotionPhase=4.71f},1);
                    Assert.Greater(Quaternion.Angle(forward,arm.localRotation),3,id);
                    Assert.IsEmpty(model.GetComponentsInChildren<Collider>(),id);
                }
                var camera=game.GameCamera;
                HumanoidArt172Tests.SetCamera(game,center,5.1f,.7f);
                var focus=new Vector3(center.x,.7f,center.y);
                camera.transform.position=focus+new Vector3(-1,11,-13);
                camera.transform.LookAt(focus);
                yield return null;
                Capture(game.GameCamera,"skinned-boat-crews.png");
            }
            finally { Object.Destroy(session); }
            yield return null;
        }

        static SkinnedTroopPose ValidateSkin(Transform model,string id)
        {
            var skin=model.GetComponent<SkinnedTroopPose>();
            Assert.IsNotNull(skin,id);
            Assert.IsTrue(skin.Body.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Any(r=>r.enabled&&r.bones.Length>=40&&r.sharedMesh.vertexCount>1000),id);
            return skin;
        }
        static Transform Build(RuleCatalog rules,string id,Transform parent)
        {
            var def=rules.Entity(id);
            return ProceduralArt.BuildEntity(new EntityState{def=def,id=175,owner=0,hp=def.hp,construction=1,fireAt=-1},
                parent,def.civilization,4);
        }
        static GameController Start(GameObject session,string map=MapTopology.Frontier)
        {
            var game=session.AddComponent<GameController>();
            game.PlayerCivilization="hausa";
            game.OpponentCivilization="ethiopia";
            game.SelectedMap=map;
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
        static Transform LiveModel(GameController game,EntityState entity)
            => game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+entity.id);
        static Transform Bone(SkinnedTroopPose skin,string name)
            => skin.Body.GetComponentsInChildren<Transform>().Single(t=>t.name==name);
        static void Attack(World world,EntityState actor,EntityState target)
        {
            var result=world.Issue(new GameCommand{kind=CommandKind.Order,player=actor.owner,order=OrderKind.Attack,
                actors=new[]{actor.id},target=target.id,point=target.position});
            Assert.IsTrue(result.accepted,result.reason);
        }
        static void Capture(Camera camera,string filename)
        {
            if(string.IsNullOrEmpty(Output))return;
            Directory.CreateDirectory(Output);
            CombatPresentationTests.CaptureCamera(camera,Path.Combine(Output,filename));
        }
    }
}
