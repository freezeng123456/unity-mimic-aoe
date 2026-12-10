using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class CaliforniaBearFlagInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator TheHomeCityCardUnlocksRealGroundPlacementAndArticulatedGrizzlies()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,4000,0,"Bear Flag native");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var general=world.Entities.Single(e=>e.owner==0&&e.def.id==World.MexicanSurveyor);
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(-9,-12+i*7));

            var revolution=world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.CaliforniaRevolt,actors=new[]{town.id}});
            Assert.IsTrue(revolution.accepted,revolution.reason);
            world.Tick(15.1f);
            yield return Ready();
            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(.28f);
            yield return Click(ButtonCenter(FindButton("BEAR FLAG REVOLT")));
            Assert.IsTrue(player.shipments.Any(job=>job.card==World.CaliforniaBearFlagCard));
            world.Tick(38.1f);
            Assert.IsTrue(world.HasBearFlag(0));
            yield return Press(Key.Escape);

            var point=town.position+new Vector2(2,17);
            general.position=point+new Vector2(-4,0);
            world.Fog.Reveal(0,point,24);
            game.Controls.Focus(point);
            game.Controls.Select(general);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Ready();
            var command=FindButton("PLANT BEAR FLAG");
            Assert.IsTrue(command.interactable,world.BearFlagReason(0,general));
            yield return Click(ButtonCenter(command));
            Assert.IsTrue(game.Controls.BearFlagMode);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Ready();
            Vector2 screen=ScreenPoint(point,world.SurfaceHeight(point,false));
            AssertWorldPoint(screen);
            yield return Click(screen);
            Assert.IsFalse(game.Controls.BearFlagMode,game.Notice);
            Assert.AreEqual(6,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.CaliforniaGrizzly));
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id==World.CaliforniaStandard));
            Assert.That(world.BearFlagCooldownRemaining(general),Is.EqualTo(160).Within(.1));

            float deadline=Time.realtimeSinceStartup+1;
            UnitRig[] rigs;
            do
            {
                yield return null;
                rigs=session.GetComponentsInChildren<UnitRig>().Where(r=>r.DogJaw?.name=="Grizzly jaw pivot").ToArray();
            }
            while(rigs.Length<6&&Time.realtimeSinceStartup<deadline);
            Assert.AreEqual(6,rigs.Length);
            Assert.That(rigs,Has.All.Matches<UnitRig>(r=>r.LeftHorseLeg!=null&&r.RightHorseLeg!=null&&
                r.RearLeftHorseLeg!=null&&r.RearRightHorseLeg!=null));
        }
    }
}
