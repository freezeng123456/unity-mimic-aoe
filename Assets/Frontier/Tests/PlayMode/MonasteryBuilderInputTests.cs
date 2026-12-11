using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class MonasteryBuilderInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator AdvanceThroughTheAgeMenuAndDeployAtACoinMineWithNoWood()
        {
            game.PlayerCivilization=World.Ethiopian;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;
            var player=world.Players[0];player.resources=new Cost(1600,0,0);
            var town=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            var alliance=FindButton("HABESHA ALLIANCE");
            StringAssert.Contains("1 free Mountain Monastery Builder",alliance.name);
            Assert.IsTrue(alliance.interactable);
            yield return Click(ButtonCenter(alliance));
            world.Tick(town.queue.Single().duration+.1f);world.Tick(.1f);
            Assert.AreEqual(2,player.age);
            var builder=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.MountainMonasteryBuilder);
            var mine=world.Entities.First(e=>e.def.id=="mine"&&world.MonasteryBuilderDeploymentReason(0,e.position,builder.id)=="");
            player.resources=default;
            game.Controls.Select(builder);game.Controls.RestoreCamera(mine.position,16);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            yield return Press(Key.B);
            var action=FindButton("DEPLOY MONASTERY");
            Assert.IsTrue(action.interactable);
            yield return Click(ButtonCenter(action));
            Assert.AreEqual(World.MountainMonastery,game.Controls.BuildingToPlace);
            var pixel=ScreenPoint(mine.position,world.SurfaceHeight(mine.position));
            AssertWorldPoint(pixel);
            var preview=BuildPlacementPreview079.Evaluate(world,0,World.MountainMonastery,mine.position,builder.id);
            Assert.IsTrue(preview.Valid,preview.Reason);
            StringAssert.Contains("no wood cost",preview.Label);
            yield return Click(pixel);
            Assert.AreEqual(OrderKind.DeployMonastery,builder.orders.Single().kind,game.Notice);
            for(int i=0;i<450&&builder.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(builder.Alive);
            world.Tick(14);
            Assert.IsTrue(world.MonasteryAtMine(mine.id).Complete);
            Assert.AreEqual(0,player.resources.wood);
        }
    }
}
