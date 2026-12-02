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
    public sealed class MaltaSkirmishTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator MaltaCanAdvanceBuildTrainGarrisonAndHealThroughNormalCommands()
        {
            game.ReturnToMenu();
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("YOU:")));
            int civPage=Array.FindIndex(game.Rules.civs,civ=>civ.id=="malta")/4;
            for(int page=0;page<civPage;page++)
                yield return Click(ButtonCenter(FindButton("NEXT ")));
            yield return Click(ButtonCenter(FindButton("MALTESE\n")));
            Assert.AreEqual("malta",game.PlayerCivilization);
            game.OpponentCivilization="france";
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BEGIN SKIRMISH")));
            game.enabled=false;
            yield return Ready();
            var world=game.World;
            var player=world.Players[0];
            var town=world.Entities.Single(entity=>entity.owner==0&&entity.def.id=="town");
            var settlers=world.Entities.Where(entity=>entity.owner==0&&entity.Worker).ToArray();
            Assert.AreEqual(6,settlers.Length);
            Assert.AreEqual("malta",player.civilization);
            Assert.That(Model(town).GetComponentsInChildren<Transform>().Any(part=>part.name=="Civic arcade"));

            // Keep the focus on spending, production and tactics across a short fixture.
            player.resources+=new Cost(1000,650,700);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            var ageChoice=session.GetComponentsInChildren<Button>().Single(button=>button.name.StartsWith("Quay Captain",StringComparison.OrdinalIgnoreCase));
            yield return Click(ButtonCenter(ageChoice));
            Assert.AreEqual(world.Rules.Age(2).cost,town.queue.Single().paid);
            StepUntil(()=>player.age==2,150f);
            var wardens=world.Entities.Where(entity=>entity.def.id=="malta_warden"&&entity.owner==0).ToArray();
            Assert.AreEqual(3,wardens.Length);
            Assert.IsFalse(world.EntityAvailable(1,wardens[0].def));
            world.AwardXp(0,1000,0,"Shipment review");
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.That(session.GetComponentsInChildren<Text>().Any(label=>label.text.StartsWith("HOME CITY · VALLETTA")));
            yield return Click(ButtonCenter(FindButton("DOCKYARD APPRENTICES")));
            Assert.That(player.shipments.Any(shipment=>shipment.card=="malta_dockwrights_2"));
            game.Hud.CloseModal();

            Vector2 barracksPoint=BuildSite("barracks",town.position+Vector2.up*9);
            Accept(new GameCommand{kind=CommandKind.Build,item="barracks",point=barracksPoint,
                actors=settlers.Select(entity=>entity.id).ToArray()});
            var barracks=world.Entities.Single(entity=>entity.owner==0&&entity.def.id=="barracks");
            StepUntil(()=>barracks.Complete,100f);
            game.Controls.Select(barracks);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Harbor Warden")));
            Assert.AreEqual(new Cost(70,0,35),barracks.queue.Single().paid);
            StepUntil(()=>barracks.queue.Count==0,45f);
            var recruit=world.Entities.Single(entity=>entity.def.id=="malta_warden"&&!wardens.Contains(entity));

            var warden=wardens[0];
            Vector2 hallPoint=BuildSite("malta_relief_hall",town.position+Vector2.right*11+Vector2.up*3);
            game.Controls.Focus(hallPoint);
            game.Controls.Select(warden);
            yield return Ready();
            yield return Press(Key.B);
            yield return Click(ButtonCenter(FindButton("Relief Hall")));
            var wood=player.resources.wood;
            var screenPoint=ScreenPoint(hallPoint,world.SurfaceHeight(hallPoint));
            AssertWorldPoint(screenPoint);
            yield return Click(screenPoint);
            var hall=world.Entities.Single(entity=>entity.owner==0&&entity.def.id=="malta_relief_hall");
            Assert.IsFalse(hall.Complete);
            Assert.AreEqual(wood-170,player.resources.wood,.01f);
            Assert.IsTrue(warden.orders.Any(order=>order.kind==OrderKind.Build&&order.target==hall.id));
            StepUntil(()=>hall.Complete,100f);
            yield return Ready();
            Assert.That(Model(hall).GetComponentsInChildren<Transform>().Any(part=>part.name=="Relief hall three-bay limestone arcade"));
            Assert.IsNotNull(Model(recruit).GetComponentInChildren<SkinnedTroopPose>());
            Assert.AreEqual(0,world.GarrisonFirepowerCount(hall));

            game.Controls.Select(hall);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Order Surgeon")));
            Assert.AreEqual(new Cost(65,0,45),hall.queue.Single().paid);
            StepUntil(()=>hall.queue.Count==0,40f);
            var surgeon=world.Entities.Single(entity=>entity.def.id=="malta_surgeon");
            yield return Ready();
            Assert.IsNotNull(Model(surgeon).GetComponentInChildren<SkinnedTroopPose>());

            Accept(new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,
                actors=wardens.Append(recruit).Select(entity=>entity.id).ToArray(),target=hall.id,point=hall.position});
            StepUntil(()=>hall.occupants.Count==4,55f);
            Assert.AreEqual(3,world.GarrisonFirepowerCount(hall));
            var enemy=world.Spawn("coureur",1,world.Navigation.NearestWalkable(hall.position+Vector2.up*11,.4f));
            enemy.hold=true;
            StepUntil(()=>world.Events.Any(item=>item.kind=="Damage"&&item.entity==hall.id&&item.target==enemy.id),12f);
            world.Remove(enemy);
            Accept(new GameCommand{kind=CommandKind.Ungarrison,actors=new[]{hall.id}});
            Assert.AreEqual(0,world.GarrisonFirepowerCount(hall));

            // Supply a wounded casualty and issue the usual right-click treatment.
            recruit.hp-=80;
            if(surgeon.autoHeal)
                Accept(new GameCommand{kind=CommandKind.ToggleAutoHeal,actors=new[]{surgeon.id}});
            game.Controls.Select(surgeon);
            game.Controls.Focus(recruit.position);
            yield return Ready();
            var patientScreen=ScreenPoint(recruit.position,world.SurfaceHeight(recruit.position)+.65f);
            AssertWorldPoint(patientScreen);
            yield return Click(patientScreen,MouseButton.Right);
            Assert.That(surgeon.orders.Any(order=>order.kind==OrderKind.Heal&&order.target==recruit.id));
            StepUntil(()=>recruit.hp>=world.MaxHp(recruit)-.01f,25f);

            string capture=Environment.GetEnvironmentVariable("FRONTIER_MALTA_REVIEW");
            if(!string.IsNullOrEmpty(capture))
            {
                Directory.CreateDirectory(capture);
                var light=new GameObject("Maltese review daylight").AddComponent<Light>();
                light.transform.SetParent(session.transform,false);
                light.transform.rotation=Quaternion.Euler(48,-28,0);
                light.type=LightType.Directional;
                light.intensity=1.55f;
                light.color=new Color(1,.95f,.86f);
                game.Controls.ResetSelection();
                game.Controls.enabled=false;
                HumanoidArt172Tests.SetCamera(game,hall.position,6.1f,1.65f);
                yield return Ready();
                CombatPresentationTests.CaptureCamera(game.GameCamera,Path.Combine(capture,"malta-relief-hall.png"));
            }

            void Accept(GameCommand command)
            {
                command.player=0;
                var result=world.Issue(command);
                Assert.IsTrue(result.accepted,result.reason);
            }
            void StepUntil(Func<bool> ready,float seconds)
            {
                for(int i=0;i<seconds*10&&!ready();i++)world.Tick(.1f);
                Assert.IsTrue(ready(),"Expected result by "+seconds+" simulation seconds.");
            }
            Vector2 BuildSite(string definition,Vector2 near)
            {
                for(int distance=0;distance<=8;distance++)
                    for(int z=-distance;z<=distance;z++)
                        for(int x=-distance;x<=distance;x++)
                        {
                            var point=near+new Vector2(x,z);
                            if(world.CanBuild(0,definition,point)=="")return point;
                        }
                throw new InvalidOperationException("Cannot find a legal placement for "+definition);
            }
        }

        Transform Model(EntityState entity)=>game.View.GetComponentsInChildren<Transform>()
            .Single(item=>item.name=="Entity "+entity.id);
    }
}
