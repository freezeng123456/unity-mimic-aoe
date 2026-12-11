using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class SonghaiAllianceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator ChooseSonghaiBuildAWatchtowerAndMusterRaiders()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;
            var player=world.Players[0];player.resources=new Cost(1600,0,0);
            var town=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("SONGHAI ALLIANCE")));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasSonghaiAlliance(0));
            var builder=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.SonghaiCampBuilder);
            player.resources=default;
            var point=Enumerable.Range(0,24).Select(index=>index*Mathf.PI/12).Select(angle=>
                world.BuildPoint(0,"tower",town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*12))
                .First(candidate=>world.AllianceBuilderDeploymentReason(0,candidate,builder.id,"tower")=="");
            game.Controls.Select(builder);game.Controls.RestoreCamera(point,16);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            Assert.IsNotNull(FindButton("DEPLOY BARRACKS"));
            Assert.IsNotNull(FindButton("DEPLOY STABLE"));
            yield return Click(ButtonCenter(FindButton("DEPLOY "+world.Rules.Entity("tower").name.ToUpperInvariant())));
            var preview=BuildPlacementPreview079.Evaluate(world,0,"tower",point,builder.id);
            Assert.IsTrue(preview.Valid,preview.Reason);
            StringAssert.Contains("no resource cost",preview.Label);
            var pixel=ScreenPoint(point,world.SurfaceHeight(point));
            AssertWorldPoint(pixel);yield return Click(pixel);
            Assert.AreEqual(OrderKind.DeployAlliance,builder.orders.Single().kind,game.Notice);
            for(int i=0;i<480&&builder.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(builder.Alive,builder.status);
            world.Tick(world.Rules.Entity("tower").time+1);
            var tower=world.Entities.Single(e=>e.owner==0&&e.def.id=="tower");
            Assert.IsTrue(tower.Complete);

            player.influence=500;
            game.Controls.Select(tower);yield return Ready();
            var raid=FindButton("Songhai Raid ×5");
            StringAssert.Contains("500 INFLUENCE",raid.name);
            Assert.IsTrue(raid.interactable);
            yield return Click(ButtonCenter(raid));
            for(int frame=0;frame<12&&tower.queue.Count==0;frame++)yield return null;
            Assert.AreEqual(500,tower.queue.Single().paidInfluence);
            world.Tick(10.1f);
            Assert.AreEqual(5,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaRaider));
            Assert.AreEqual(default(Cost),player.resources);
        }
    }
}
