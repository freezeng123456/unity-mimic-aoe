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
    public sealed class EuropeanTroop173Tests
    {
        static string Output=>Environment.GetEnvironmentVariable("FRONTIER_TROOPS173_IMAGES");
        static readonly string[] SharedRegiments={"spanish","portuguese","german","wayfarer","highland"};
        static readonly string[] Specialists={"rodelero","lancer","doppelsoldner","uhlan","carolean","cuirassier","carabineer",
            "cassador","voluntario","black_watch_highlander","revolutionary","russian_musketeer","strelet","cossack","oprichnik"};

        static SkinnedUnitCatalog Regiments()
        {
            var catalog=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedRegiments");
            if(catalog==null&&string.IsNullOrEmpty(Output))Assert.Ignore("Local regiment art is not installed");
            Assert.IsNotNull(catalog);
            return catalog;
        }

        [Test] public void EveryCivilizationWithRegularMusketeersHasAWorkingModelForEachAvailableAge()
        {
            var added=Regiments();
            var primary=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
            var rules=Catalog.Load();
            var definition=rules.Entity("musketeer");
            var civilizations=rules.civs.Where(civ=>!definition.excludedCivilizations.Contains(civ.id)).ToArray();
            CollectionAssert.AreEquivalent(SharedRegiments.Concat(new[]{"coast","france"}),civilizations.Select(civ=>civ.id));
            foreach(var civ in civilizations)
            for(int age=definition.age;age<=5;age++)
            {
                var asset=primary.Resolve("musketeer",civ.id,age)??added.Resolve("musketeer",civ.id,age);
                Assert.IsNotNull(asset,civ.id+" age "+age);
                Assert.IsTrue(asset.IsUsable(out var failure),failure);
                Assert.IsTrue(asset.motions.Any(m=>m.state==UnitPoseState.Reloading&&m.clip!=null),civ.id);
                Assert.IsTrue(asset.motions.Any(m=>m.state==UnitPoseState.Fire&&m.variant==SkinnedUnitAsset.Variant.Melee&&m.clip!=null),civ.id);
            }
        }

        [UnityTest] public IEnumerator PaidGuardResearchChangesTheLiveModelAndTheUpgradedUnitStillTakesTargetedFire()
        {
            Regiments();
            var session=new GameObject("Carolean upgrade and musketeer combat");
            try
            {
                var game=Start(session,"swedish","german");
                var world=game.World;
                foreach(var guard in world.Entities.Where(World.Guardian).ToArray())world.Remove(guard);
                var site=HumanoidArt172Tests.FreePoint(world);
                world.Players[0].age=4;
                world.Players[1].age=2;
                world.Players[0].resources=new Cost(5000,5000,5000);
                world.ApplyTechnology(0,"veteran_carolean");
                var infantry=world.Spawn("carolean",0,site+Vector2.left*2.5f);
                var barracks=world.Spawn("barracks",0,site+Vector2.up*8);
                world.Fog.Tick(world.Entities);
                HumanoidArt172Tests.SetCamera(game,site,5f,1.12f);
                AddLight(session.transform);
                for(int frame=0;frame<8;frame++)yield return null;

                Transform Model(EntityState entity)=>game.View.GetComponentsInChildren<Transform>().Single(t=>t.name=="Entity "+entity.id);
                var original=Model(infantry);
                Assert.IsTrue(original.GetComponentsInChildren<Transform>().Any(t=>t.name=="CockedHat"));
                var order=world.Issue(new GameCommand{player=0,kind=CommandKind.Research,
                    item="guard_carolean",actors=new[]{barracks.id}});
                Assert.IsTrue(order.accepted);
                Assert.AreSame(original,Model(infantry));
                for(int tick=0;tick<600&&!world.Players[0].technologies.Contains("guard_carolean");tick++)world.Tick(.1f);
                Assert.IsTrue(world.Players[0].technologies.Contains("guard_carolean"));
                for(int frame=0;frame<8;frame++)yield return null;
                var upgraded=Model(infantry);
                Assert.AreNotSame(original,upgraded);
                Assert.IsTrue(upgraded.GetComponentsInChildren<Transform>().Any(t=>t.name=="GrenadierCap"));
                Assert.IsNotNull(upgraded.GetComponentInChildren<SkinnedTroopPose>());
                Assert.AreSame(infantry,world.Get(infantry.id));

                var portraits=session.AddComponent<EntityPortraits>();
                Texture standard=null,guardPortrait=null;
                for(int frame=0;frame<10&&(standard==null||guardPortrait==null);frame++)
                {
                    standard=portraits.Request(infantry.def,"swedish",4,0,world.MapId);
                    guardPortrait=portraits.Request(infantry.def,"swedish",4,0,world.MapId,artVariant:"guard");
                    yield return null;
                }
                Assert.IsNotNull(standard);
                Assert.IsNotNull(guardPortrait);
                Assert.AreNotSame(standard,guardPortrait);

                var enemy=world.Spawn("musketeer",1,site+Vector2.right*3.5f);
                world.Fog.Tick(world.Entities);
                for(int frame=0;frame<8;frame++)yield return null;
                var regiment=Model(enemy).GetComponentInChildren<SkinnedUnitAnimation>();
                Assert.IsNotNull(regiment);
                Assert.IsNotNull(regiment.Muzzle);
                Assert.IsTrue(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Attack,
                    target=infantry.id,actors=new[]{enemy.id},point=infantry.position}).accepted);
                float startHp=infantry.hp;
                bool fired=false;
                for(int tick=0;tick<55&&(!fired||infantry.hp>=startHp);tick++)
                {
                    world.Tick(.1f);
                    yield return null;
                    fired|=regiment.CurrentState==UnitPoseState.Fire;
                }
                Assert.IsTrue(fired);
                Assert.Less(infantry.hp,startHp);
                Assert.IsTrue(infantry.Alive);
                Capture(game.GameCamera,"guard-carolean-in-match.png");
            }
            finally { Object.Destroy(session); }
            yield return null;
        }

        [UnityTest] public IEnumerator SpecialistsKeepTheirEquipmentAndTwoHandedGripInTheVisibleModels()
        {
            var regiments=Regiments();
            var session=new GameObject("European troop appearance review");
            try
            {
                var game=Start(session,"swedish","german");
                var world=game.World;
                var center=HumanoidArt172Tests.FreePoint(world);
                world.Fog.Reveal(0,center,28);
                AddLight(session.transform);
                var regimentLine=new GameObject("Regiment comparison line");
                regimentLine.transform.SetParent(session.transform);
                var specialistLine=new GameObject("Specialist comparison line");
                specialistLine.transform.SetParent(session.transform);
                var reserveLine=new GameObject("Second specialist comparison line");
                reserveLine.transform.SetParent(session.transform);
                for(int i=0;i<SharedRegiments.Length;i++)
                {
                    var unit=regiments.Resolve("musketeer",SharedRegiments[i],2).Create(regimentLine.transform,i%2);
                    HumanoidArt172Tests.Place(unit.transform,world,center+new Vector2((i-2)*1.85f,-2.4f));
                    unit.ResetPlayback(0,i+1);
                    unit.Apply(new AnimationPose{state=UnitPoseState.Idle},0);
                }
                for(int i=0;i<Specialists.Length;i++)
                {
                    var definition=world.Rules.Entity(Specialists[i]);
                    var entity=new EntityState{def=definition,id=173+i,owner=i%2,hp=definition.hp,construction=1,fireAt=-1};
                    var parent=i<8?specialistLine.transform:reserveLine.transform;
                    var model=ProceduralArt.BuildEntity(entity,parent,definition.civilization,3);
                    HumanoidArt172Tests.Place(model,world,center+new Vector2((i%8-3.5f)*1.75f,i<8?.55f:3.6f));
                    var rig=model.GetComponent<UnitRig>();
                    var skin=rig.GetComponent<SkinnedTroopPose>();
                    Assert.IsNotNull(skin,definition.id);
                    Assert.IsNotNull(rig.Weapon,definition.id);
                    Assert.IsTrue(skin.Body.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.bones.Length>=40),definition.id);
                    Assert.AreEqual((definition.tags&Tags.Cavalry)!=0,rig.LeftHorseLeg!=null,definition.id);
                    var pose=UnitAnimation.Evaluate(entity,0);
                    UnitAnimation.Apply(rig,pose);

                    if(definition.id=="rodelero")
                    {
                        Assert.IsTrue(rig.SwordAndShield);
                        Assert.AreEqual("Rodelero round buckler",rig.Shield.name);
                        Assert.Less(Vector3.Distance(skin.LeftGrip,rig.Shield.position),.13f);
                    }
                    if(definition.id=="doppelsoldner")
                    {
                        Assert.IsTrue(rig.TwoHandedBlade);
                        Assert.Less(Vector3.Distance(skin.LeftGrip,rig.WeaponPivot.TransformPoint(Vector3.down*.28f)),.095f);
                    }
                    if(definition.id=="black_watch_highlander")
                    {
                        var kilt=skin.Body.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Black Watch pleated tartan");
                        Assert.IsTrue(kilt.bones.Any(bone=>bone.name=="thigh_l"));
                    }
                    if(definition.id=="carolean")
                    {
                        UnitAnimation.Apply(rig,new AnimationPose{state=UnitPoseState.PreparingAttack,melee=true});
                        Assert.IsTrue(rig.MeleeWeapon.gameObject.activeInHierarchy);
                        Assert.IsFalse(rig.Weapon.gameObject.activeInHierarchy);
                    }
                }
                HumanoidArt172Tests.SetCamera(game,center,4.8f,1.12f);
                for(int frame=0;frame<8;frame++)yield return null;
                Capture(game.GameCamera,"european-troops-close.png");
                HumanoidArt172Tests.SetCamera(game,center,26f,0);
                Capture(game.GameCamera,"european-troops-rts.png");
                specialistLine.SetActive(false);
                reserveLine.SetActive(false);
                HumanoidArt172Tests.SetCamera(game,center-Vector2.up*2.4f,3.3f,1.02f);
                Capture(game.GameCamera,"musketeer-uniforms.png");
                regimentLine.SetActive(false);
                specialistLine.SetActive(true);
                HumanoidArt172Tests.SetCamera(game,center+Vector2.up*.55f,4.3f,1.46f);
                Capture(game.GameCamera,"western-specialists.png");
                specialistLine.SetActive(false);
                reserveLine.SetActive(true);
                HumanoidArt172Tests.SetCamera(game,center+Vector2.up*3.6f,4.3f,1.36f);
                Capture(game.GameCamera,"russian-and-revolutionary-specialists.png");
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
            return game;
        }

        static void AddLight(Transform parent)
        {
            var light=new GameObject("Troop review daylight").AddComponent<Light>();
            light.transform.SetParent(parent,false);
            light.transform.rotation=Quaternion.Euler(44,-32,0);
            light.type=LightType.Directional;
            light.intensity=1.65f;
        }

        static void Capture(Camera camera,string filename)
        {
            if(string.IsNullOrEmpty(Output))return;
            Directory.CreateDirectory(Output);
            CombatPresentationTests.CaptureCamera(camera,Path.Combine(Output,filename));
        }
    }
}
