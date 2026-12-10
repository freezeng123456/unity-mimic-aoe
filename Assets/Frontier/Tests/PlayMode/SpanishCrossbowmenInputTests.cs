using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class SpanishCrossbowmenInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator BarracksButtonTrainsSkinnedCrossbowmanAndRightClickReleasesABolt()
        {
            game.PlayerCivilization=World.Spanish;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var home=world.OpeningTownPosition(0);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(400,400,400);
            var barracks=world.Spawn("barracks",0,home+new Vector2(-7,5));
            game.Controls.Select(barracks);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("Crossbowman")));
            Assert.AreEqual(World.SpanishCrossbowman,barracks.queue.Single().item);
            Assert.AreEqual(new Cost(40,40,0),barracks.queue.Single().paid);
            world.Tick(28);
            var crossbow=world.Entities.Single(e=>e.owner==0&&e.def.id==World.SpanishCrossbowman);
            var target=world.Spawn("musketeer",1,crossbow.position+new Vector2(0,10));
            target.hold=true;
            target.attackReadyAt=1000;
            game.Controls.Select(crossbow);
            game.Controls.Focus((crossbow.position+target.position)*.5f);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Ready();
            var rig=GameObject.Find("Entity "+crossbow.id).GetComponentInChildren<UnitRig>();
            Assert.IsNotNull(rig.GetComponentInChildren<SkinnedTroopPose>());
            Assert.IsNotNull(rig.Weapon.Find("Stock axis/Carved walnut tiller"));
            Assert.IsNotNull(rig.Weapon.Find("Left limb axis/Tapered steel prod"));
            var rail=rig.Weapon.Find("Crossbow bolt release");
            Assert.IsNotNull(rail);
            float cocked=rig.BowStringUpper.localPosition.z;
            Assert.AreEqual(.132f,cocked,.01f);
            var point=ScreenPoint(target.position,world.SurfaceHeight(target.position)+.85f);
            AssertWorldPoint(point);
            yield return Click(point,MouseButton.Right);
            Assert.AreEqual(OrderKind.Attack,crossbow.orders.Single().kind);
            Assert.AreEqual(target.id,crossbow.orders.Single().target);
            crossbow.attackReadyAt=world.Time;
            for(int i=0;i<40&&!world.Events.Any(e=>e.kind=="Fire"&&e.entity==crossbow.id);i++)
            {
                world.Tick(.05f);
                yield return null;
            }
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Fire"&&e.entity==crossbow.id&&e.target==target.id));
            yield return null;
            Assert.Greater(rig.BowStringUpper.localPosition.z,cocked+.15f);
            var bolt=Object.FindObjectsByType<LineRenderer>().FirstOrDefault(
                line=>line.name=="Projectile"&&line.positionCount==5&&Mathf.Abs(Vector3.Distance(line.GetPosition(0),line.GetPosition(1))-.46f)<.015f);
            Assert.IsNotNull(bolt,"The crossbow fires a short bolt");
            Assert.Less(Vector3.Distance(rail.position,bolt.GetPosition(1)),.20f,"The bolt appears at the rail");
            world.Tick(.5f);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&e.entity==crossbow.id&&e.target==target.id&&Mathf.Abs(e.amount-20)<.001f));
            world.Tick(1.65f);
            yield return Ready();
            Assert.AreEqual(cocked,rig.BowStringUpper.localPosition.z,.025f);
            TestContext.WriteLine("CROSSBOW_NATIVE barracks=paid skinned=1 targeted=1 released=1 reloaded=1 hit=20");
        }
    }
}
