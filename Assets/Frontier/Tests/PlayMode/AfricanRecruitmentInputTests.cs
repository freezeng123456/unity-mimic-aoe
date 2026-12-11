using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class AfricanRecruitmentInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator HausaQueuesAProfessionalCompanyAndTowerIrregularWithDifferentCurrencies()
        {
            game.PlayerCivilization=World.Hausa;
            game.SelectedMap=MapTopology.Sahel;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;var player=world.Players[0];
            player.age=3;player.influence=1200;player.resources=new Cost(2000,2000,2000);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var palace=world.Spawn(World.HausaPalace,0,town.position+new Vector2(9,5));
            var tower=world.Spawn(World.AfricanWatchTower,0,town.position+new Vector2(-9,4));
            world.Spawn("house",0,town.position+new Vector2(0,-10));

            game.Controls.Select(palace);yield return Ready();
            var mercenary=world.Rules.Entity(World.SennarHorseman);
            var hire=FindButton(mercenary.name);
            StringAssert.Contains("355 INFLUENCE",hire.name);
            float coin=player.resources.coin;
            yield return Click(ButtonCenter(hire));
            Assert.AreEqual(355,palace.queue.Single().paidInfluence);
            Assert.AreEqual(coin,player.resources.coin,.001f);
            var influence=player.influence;

            game.Controls.Select(tower);yield return Ready();
            var archer=world.Rules.Entity(World.DesertBowman);
            yield return Click(ButtonCenter(FindButton(archer.name)));
            Assert.AreEqual(archer.cost,tower.queue.Single().paid);
            Assert.AreEqual(influence,player.influence,.001f);
            world.Tick(mercenary.time+.2f);
            var recruited=world.Entities.Single(e=>e.owner==0&&e.def.id==mercenary.id);
            var bowman=world.Entities.Single(e=>e.owner==0&&e.def.id==archer.id);
            var model=ProceduralArt.BuildEntity(recruited,session.transform,World.Hausa,3);
            Assert.IsNotNull(model.GetComponent<SkinnedMount178>());
            Assert.IsNotEmpty(model.GetComponentsInChildren<SkinnedMeshRenderer>());
            Assert.IsTrue(UnitAnimation.Evaluate(bowman,world.Time).bow);
        }

        [UnityTest]
        public IEnumerator EthiopianTownCenterChoosesTheArabAllianceAndPalaceRecruitsItsCamel()
        {
            game.PlayerCivilization=World.Ethiopian;
            game.SelectedMap=MapTopology.Frontier;
            game.AgeLimit=5;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            var player=world.Players[0];
            player.age=4;player.influence=1100;player.resources=new Cost(7500,7500,7500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var palace=world.Spawn(World.EthiopianPalace,0,town.position+new Vector2(11,4));
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(-11,5*i-9));

            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("ARAB ALLIANCE")));
            Assert.AreEqual(World.ArabAllianceAge,town.queue.Single().choice);
            world.Tick(town.queue.Single().duration+.2f);
            world.Tick(.1f);
            Assert.AreEqual(5,player.age);
            var camels=world.Entities.Where(e=>e.owner==0&&e.def.id==World.RotaryCamel).ToArray();
            Assert.AreEqual(4,camels.Length);

            game.Controls.Select(palace);yield return Ready();
            var unit=world.Rules.Entity(World.RotaryCamel);
            var button=FindButton(unit.name);
            StringAssert.Contains("450 INFLUENCE",button.name);
            var balance=player.influence;
            yield return Click(ButtonCenter(button));
            Assert.AreEqual(balance-450,player.influence,.001f);
            world.Tick(unit.time+.1f);
            Assert.AreEqual(5,world.Entities.Count(e=>e.owner==0&&e.def.id==unit.id));
            var model=ProceduralArt.BuildEntity(camels[0],session.transform,World.Ethiopian,5);
            var rig=model.GetComponent<UnitRig>();
            Assert.IsNotNull(rig.HorseHead);
            Assert.AreEqual("Rotary gun barrel cluster",rig.Weapon.name);
            Assert.IsNotEmpty(model.GetComponentsInChildren<SkinnedMeshRenderer>());
        }
    }
}
