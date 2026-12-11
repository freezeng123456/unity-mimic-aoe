using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class HausaUniversityDistrictInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator DeployUniversityFromPreviewThenSwitchBothCampusesAndDeliverGobarau()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;var player=world.Players[0];
            player.resources=new Cost(2000,2000,2000);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var ageUp=world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,
                actors=new[]{town.id},choice="african_colonial_hausa_alliance_2"});
            Assert.IsTrue(ageUp.accepted,ageUp.reason);
            world.Tick(town.queue.Single().duration+.1f);world.Tick(.1f);
            var builder=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaBuilder);
            var point=Enumerable.Range(0,24).Select(index=>index*Mathf.PI/12).Select(angle=>
                world.BuildPoint(0,World.HausaUniversity,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*12))
                .First(candidate=>world.AllianceBuilderDeploymentReason(0,candidate,builder.id)=="");

            game.Controls.Select(builder);game.Controls.RestoreCamera(point,16);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            yield return Click(ButtonCenter(FindButton("DEPLOY UNIVERSITY")));
            var preview=BuildPlacementPreview079.Evaluate(world,0,World.HausaUniversity,point,builder.id);
            Assert.IsTrue(preview.Valid,preview.Reason);
            StringAssert.Contains("1.5 Influence/s · Town Center",preview.Label);
            var pixel=ScreenPoint(point,world.SurfaceHeight(point));
            AssertWorldPoint(pixel);yield return Click(pixel);
            Assert.AreEqual(OrderKind.DeployAlliance,builder.orders.Single().kind,game.Notice);
            for(int i=0;i<480&&builder.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(builder.Alive);
            world.Tick(60);
            var campus=world.Entities.Single(e=>e.owner==0&&e.def.id==World.HausaUniversity);
            Assert.IsTrue(campus.Complete);
            Assert.AreEqual(1.5f,world.HausaUniversityRate(campus),.001f);

            var remote=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(4,32));
            game.Controls.Select(campus);yield return Ready();
            yield return Click(ButtonCenter(FindButton("XP")));
            Assert.IsTrue(campus.hausaUniversityXp);
            Assert.IsTrue(remote.hausaUniversityXp);

            player.deck.Clear();player.deck.Add(World.GobarauMinaretCard);
            world.AwardXp(0,900,0,"University input test");
            game.Hud.ShowHomeCity();yield return Ready();
            yield return Click(ButtonCenter(FindButton("GOBARAU MINARET")));
            Assert.AreEqual(World.GobarauMinaretCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.GobarauMinaretCard).travel+.1f);
            Assert.AreEqual(1.1f,world.GobarauRate(town,false),.001f);
        }
    }
}
