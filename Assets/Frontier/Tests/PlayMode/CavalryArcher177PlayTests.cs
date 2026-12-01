using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class CavalryArcher177PlayTests : NativeInputFixture
    {
        [UnityTest] public IEnumerator StableClickPaysForTheSkinnedRiderAndLiveOrdersDrawFireAndUseTheSabre()
        {
            var catalog=Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            if(catalog==null||!catalog.entries.Any(entry=>entry.unit==World.CavalryArcher))
                Assert.Ignore("Installed cavalry archer models are required");
            game.PlayerCivilization="ottoman";
            game.OpponentCivilization="france";
            game.StartMatch();
            game.enabled=false;
            var light=new GameObject("Cavalry daylight").AddComponent<Light>();
            light.transform.SetParent(session.transform,false);
            light.transform.rotation=Quaternion.Euler(44,-32,0);
            light.type=LightType.Directional;
            light.shadows=LightShadows.Soft;
            light.intensity=1.65f;
            var world=game.World;
            var player=world.Players[0];
            player.age=3;
            player.resources=new Cost(1100,900,1000);
            foreach(var guardian in world.Entities.Where(World.Guardian).ToArray())world.Remove(guardian);
            for(int i=0;i<4;i++)world.Spawn("house",0,new Vector2(12+i*5,17));
            var center=HumanoidArt172Tests.FreePoint(world);
            var stable=world.Spawn("stable",0,center+Vector2.left*7);
            world.Fog.Tick(world.Entities);
            world.Fog.Reveal(0,center,24);
            game.Controls.Focus(center);
            game.Controls.Select(stable);
            yield return Ready();
            var button=FindButton("Cavalry Archer");
            var funds=player.resources;
            yield return Click(ButtonCenter(button));
            Assert.AreEqual(new Cost(100,0,60),stable.queue.Single().paid);
            Assert.AreEqual(funds.food-100,player.resources.food,.001f);
            Assert.AreEqual(funds.coin-60,player.resources.coin,.001f);
            for(int tick=0;tick<370&&stable.queue.Count>0;tick++)world.Tick();
            var rider=world.Entities.Single(e=>e.owner==0&&e.def.id==World.CavalryArcher);
            game.Controls.Select(rider);
            HumanoidArt172Tests.SetCamera(game,center,5.1f,1.5f);
            for(int frame=0;frame<4;frame++)yield return null;
            var model=Model(rider);
            var rig=model.GetComponentInChildren<UnitRig>();
            var skin=rig.GetComponent<SkinnedTroopPose>();
            Assert.IsNotNull(skin);
            Assert.IsNotNull(rig.BowStringUpper);
            Assert.AreEqual("Cavalry archer sabre",rig.MeleeWeapon.name);
            Assert.IsTrue(model.GetComponentsInChildren<Transform>().Any(t=>t.name=="FoldedTurban"));
            var rest=rig.LeftHorseLeg.localRotation;
            var destination=center+Vector2.left*2;
            Accept(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{rider.id},
                point=destination});
            bool stepped=false;
            for(int tick=0;tick<40&&rider.orders.Count>0;tick++)
            {
                world.Tick();
                yield return null;
                stepped|=Quaternion.Angle(rest,rig.LeftHorseLeg.localRotation)>5;
            }
            Assert.IsTrue(stepped);
            Assert.Less(Vector2.Distance(rider.position,destination),.3f,"The selected rider reaches the ordered position");
            Assert.IsEmpty(rider.orders);
            var target=world.Spawn("hussar",1,center+Vector2.right*5);
            Accept(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{target.id}});
            world.ApplyTechnology(0,World.FlightArcheryTechnology);
            world.Fog.Tick(world.Entities);
            Accept(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{rider.id},
                target=target.id,point=target.position});
            bool draw=false,arrow=false,damaged=false;
            for(int tick=0;tick<60&&!(draw&&arrow&&damaged);tick++)
            {
                world.Tick();
                yield return null;
                if(rider.fireAt>world.Time)
                {
                    float nock=Vector3.Distance(skin.RightGrip,rig.BowStringUpper.TransformPoint(Vector3.down*.5f));
                    draw|=nock<.002f;
                    var pose=UnitAnimation.Evaluate(rider,world.Time,attackWindup:world.WeaponWindup(rider,false),
                        attackPeriod:world.WeaponPeriod(rider,false));
                    Assert.That(pose.actionPhase,Is.InRange(0f,1f));
                    if(draw)Capture("cavalry-archer-draw.png");
                }
                bool visibleArrow=world.Projectiles.Any(p=>p.source==rider.id&&p.target==target.id)&&
                    game.View.GetComponentsInChildren<LineRenderer>().Any(line=>
                        line.name=="Projectile"&&line.gameObject.activeInHierarchy&&line.positionCount==5);
                if(visibleArrow&&!arrow)Capture("cavalry-archer-arrow.png");
                arrow|=visibleArrow;
                damaged=world.Events.Any(e=>e.kind=="Damage"&&e.entity==rider.id&&e.target==target.id);
            }
            Assert.IsTrue(draw,"The live mounted draw connects the visible fingers to the string");
            Assert.IsTrue(arrow,"The world view draws an arrow for the live projectile");
            Assert.IsTrue(damaged,"The selected enemy takes damage");
            Accept(new GameCommand{kind=CommandKind.ToggleMode,actors=new[]{rider.id}});
            for(int tick=0;tick<80&&!world.Events.Any(e=>e.kind=="Fire"&&e.entity==rider.id&&e.fireMelee);tick++)
            {
                world.Tick();
                yield return null;
            }
            Assert.IsTrue(rig.MeleeWeapon.gameObject.activeInHierarchy);
            Assert.IsFalse(rig.Weapon.gameObject.activeSelf);
            Assert.Less(Vector3.Distance(skin.RightGrip,rig.MeleeWeapon.position),.002f);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Fire"&&e.entity==rider.id&&e.target==target.id&&e.fireMelee));
            Capture("cavalry-archer-sabre.png");
        }

        Transform Model(EntityState entity)=>game.View.GetComponentsInChildren<Transform>()
            .Single(t=>t.name=="Entity "+entity.id);

        void Accept(GameCommand command)
        {
            var result=game.World.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
        void Capture(string name)
        {
            string path=Environment.GetEnvironmentVariable("FRONTIER_ARCHER177_IMAGES");
            if(string.IsNullOrEmpty(path))return;
            Directory.CreateDirectory(path);
            CombatPresentationTests.CaptureCamera(game.GameCamera,Path.Combine(path,name));
        }
    }
}
