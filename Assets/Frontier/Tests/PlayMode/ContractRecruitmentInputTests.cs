using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class ContractRecruitmentInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator FrenchSettlersPreviewAndBuildATavernThenHireThroughItsCommandTray()
        {
            game.PlayerCivilization="france";
            game.OpponentCivilization=World.Mexico;
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            var player=world.Players[0];
            player.age=3;
            player.resources=new Cost(1500,1500,1500);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Vector2 point=Enumerable.Range(0,16).Select(i=>town.position+
                new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*11)
                .First(candidate=>world.CanBuild(0,World.BritishTavern,candidate)=="");

            game.Controls.Select(worker);
            game.Controls.RestoreCamera(point,14);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BUILD [B]")));
            var tavernIcon=FindButton("Tavern");
            var hover=ButtonCenter(tavernIcon);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=hover});
            yield return Ready();
            foreach(var unit in world.ContractRoster(0))StringAssert.Contains(unit.name,game.Hud.Help);

            yield return Click(hover);
            Assert.AreEqual(World.BritishTavern,game.Controls.BuildingToPlace);
            var target=ScreenPoint(point,world.SurfaceHeight(point));
            AssertWorldPoint(target);
            yield return Click(target);
            var tavern=world.Entities.Single(e=>e.owner==0&&e.def.id==World.BritishTavern);
            Assert.AreEqual(200,tavern.paidConstruction.wood);
            for(int i=0;i<550&&!tavern.Complete;i++)world.Tick(.1f);
            Assert.IsTrue(tavern.Complete);

            game.Controls.Select(tavern);
            yield return Ready();
            var recruit=world.ContractRoster(0).First(unit=>unit.age==3);
            var hire=FindButton(recruit.name);
            Assert.IsTrue(hire.interactable);
            var industrial=world.ContractRoster(0).Single(unit=>unit.age==4);
            Assert.IsFalse(FindButton(industrial.name).interactable);
            float coin=player.resources.coin;
            yield return Click(ButtonCenter(hire));
            Assert.AreEqual(recruit.id,tavern.queue.Single().item);
            Assert.AreEqual(recruit.cost.coin,coin-player.resources.coin);
            world.Tick(recruit.time+.1f);
            var hired=world.Entities.Single(e=>e.owner==0&&e.def.id==recruit.id);
            var graphic=ProceduralArt.BuildEntity(hired,session.transform,"france",3);
            Assert.IsNotEmpty(graphic.GetComponentsInChildren<SkinnedMeshRenderer>());

            foreach(var definition in world.Rules.entities.Where(unit=>World.IsContractTroop(unit.id)&&(unit.tags&Tags.Artillery)==0))
            {
                var preview=new EntityState{def=definition,owner=0,hp=definition.hp,construction=1};
                var model=ProceduralArt.BuildEntity(preview,session.transform,"france",3);
                Assert.IsNotEmpty(model.GetComponentsInChildren<SkinnedMeshRenderer>(),definition.name);
                if((definition.tags&Tags.Cavalry)!=0)
                    Assert.IsNotNull(model.GetComponent<SkinnedMount178>(),definition.name);
                if(definition.id is World.SwissHalberdier or World.SavoyardLancer)
                    Assert.IsTrue(UnitAnimation.Evaluate(preview,world.Time).polearm,definition.name);
                Object.Destroy(model.gameObject);
            }
        }
    }
}
