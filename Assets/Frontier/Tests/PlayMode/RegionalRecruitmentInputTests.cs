using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class RegionalRecruitmentInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator ChineseVillagerBuildsAMonasteryThenRecruitsAMountedArcher()
        {
            game.PlayerCivilization=World.Chinese;
            game.SelectedMap=MapTopology.Frontier;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;var player=world.Players[0];
            player.resources=new Cost(1700,1700,1700);
            var town=world.Entities.Single(entity=>entity.owner==0&&entity.def.id=="town");
            var villager=world.Entities.First(entity=>entity.owner==0&&entity.Worker);
            var point=Enumerable.Range(0,16).Select(i=>town.position+
                new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*11)
                .First(candidate=>world.CanBuild(0,World.AsianMonastery,candidate)=="");

            game.Controls.Select(villager);game.Controls.RestoreCamera(point,14);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BUILD [B]")));
            yield return Click(ButtonCenter(FindButton("Monastery")));
            var click=ScreenPoint(point,world.SurfaceHeight(point));
            AssertWorldPoint(click);
            yield return Click(click);
            var monastery=world.Entities.Single(entity=>entity.owner==0&&entity.def.id==World.AsianMonastery);
            Assert.AreEqual(225,monastery.paidConstruction.wood);
            for(int i=0;i<550&&!monastery.Complete;i++)world.Tick(.1f);
            Assert.IsTrue(monastery.Complete);
            Assert.AreEqual(1,player.age);
            game.Controls.Select(monastery);yield return Ready();
            var archer=world.Rules.Entity(World.PassHorseArcher);
            Assert.IsFalse(FindButton(archer.name).interactable);
            player.age=2;yield return Ready();
            float coin=player.resources.coin;
            yield return Click(ButtonCenter(FindButton(archer.name)));
            Assert.AreEqual(archer.id,monastery.queue.Single().item);
            Assert.AreEqual(coin-archer.cost.coin,player.resources.coin,.001f);
            world.Tick(archer.time+.1f);
            var arrived=world.Entities.Single(entity=>entity.owner==0&&entity.def.id==archer.id);
            var model=ProceduralArt.BuildEntity(arrived,session.transform,World.Chinese,2);
            Assert.IsNotNull(model.GetComponent<SkinnedMount178>());
            Assert.IsTrue(UnitAnimation.Evaluate(arrived,world.Time).bow);
        }

        [UnityTest]
        public IEnumerator FrenchEmbassySummonsATreatyRecruitThroughTheExistingSettlementPanel()
        {
            game.PlayerCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            world.Players[0].age=3;
            world.Players[0].resources=new Cost(1700,1700,1700);
            var treaty=world.NeutralAllies.First();
            var definition=world.NeutralDefinition(treaty.id);
            var anchor=world.Get(treaty.site);
            var town=world.Entities.Single(entity=>entity.owner==0&&entity.def.id=="town");
            world.Spawn("trade_post",0,anchor.position);
            var contact=world.Spawn(world.WorkerDefinition(0).id,0,anchor.position+Vector2.right*4);
            world.Fog.Tick(world.Entities);
            var result=world.Issue(new GameCommand{kind=CommandKind.NeutralAlliance,target=treaty.site});
            Assert.IsTrue(result.accepted,result.reason);
            world.Tick(definition.allianceSeconds+.1f);
            world.Remove(contact);
            var embassy=world.Spawn(World.NativeEmbassy,0,town.position+new Vector2(-11,0));
            game.Controls.Select(embassy);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ALLIES · "+definition.name)));
            var unit=world.Rules.Entity(definition.unit);
            yield return Click(ButtonCenter(FindButton(unit.name)));
            Assert.AreEqual(embassy.id,treaty.jobs.Single().receiver);
            world.Tick(unit.time+.2f);
            var recruit=world.Entities.Single(entity=>entity.owner==0&&entity.def.id==unit.id);
            Assert.That(Vector2.Distance(recruit.position,embassy.position),Is.LessThan(9f));
            Assert.IsEmpty(treaty.jobs);
        }
    }
}
