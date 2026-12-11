using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class AfricanColonialAllianceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator ChooseBerbersOnTheSecondPageAndDeployTheNativeEmbassy()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;
            var player=world.Players[0];player.resources=new Cost(1600,0,0);
            var town=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("MORE ALLIANCES")));
            var alliance=FindButton("BERBER ALLIANCE");
            StringAssert.Contains("300 Influence in collectible tokens",alliance.name);
            yield return Click(ButtonCenter(alliance));
            world.Tick(town.queue.Single().duration+.1f);world.Tick(.1f);
            Assert.AreEqual(2,player.age);
            Assert.IsTrue(player.technologies.Contains(World.BerberCharter));
            Assert.AreEqual(300,world.Entities.Where(e=>e.owner==0&&e.def.id==World.InfluenceCrate).Sum(e=>e.remaining));
            var builder=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.EmbassyBuilder);
            player.resources=default;
            var point=Enumerable.Range(0,24).Select(index=>index*Mathf.PI/12).Select(angle=>
                world.BuildPoint(0,World.NativeEmbassy,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*12))
                .First(candidate=>world.AllianceBuilderDeploymentReason(0,candidate,builder.id)=="");
            game.Controls.Select(builder);game.Controls.RestoreCamera(point,16);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            yield return Click(ButtonCenter(FindButton("DEPLOY NATIVE EMBASSY")));
            var preview=BuildPlacementPreview079.Evaluate(world,0,World.NativeEmbassy,point,builder.id);
            Assert.IsTrue(preview.Valid,preview.Reason);
            StringAssert.Contains("no resource cost",preview.Label);
            var pixel=ScreenPoint(point,world.SurfaceHeight(point));
            AssertWorldPoint(pixel);yield return Click(pixel);
            Assert.AreEqual(OrderKind.DeployAlliance,builder.orders.Single().kind,game.Notice);
            for(int i=0;i<480&&builder.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(builder.Alive);
            world.Tick(30);
            Assert.IsTrue(world.Entities.Single(e=>e.owner==0&&e.def.id==World.NativeEmbassy).Complete);
            Assert.AreEqual(default(Cost),player.resources);
        }
    }
}
