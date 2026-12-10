using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class TexasRevolutionInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator MexicoDeclaresTexasAndChoosesAFortCompanyThroughNativeInput()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.StartMatch();
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6000,6000,6000);
            world.AwardXp(0,3000,0,"Texas native test");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(-8,-9+i*6));

            game.Controls.Focus(town.position);
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TEXAS REVOLT")));
            yield return Click(ButtonCenter(FindButton("DECLARE TEXAS")));
            Assert.AreEqual(World.TexasRevolt,town.queue.Single().item);
            Assert.AreEqual(new Cost(1000,1000,1000),town.queue.Single().paid);
            world.Tick(15.1f);
            Assert.IsTrue(world.HasTexasRevolt(0));
            Assert.That(world.Entities,Has.Some.Matches<EntityState>(e=>e.owner==0&&e.Alive&&e.def.id==World.TexasVolunteer));
            yield return Ready();
            Assert.IsFalse(FindButton("ADVANCE AGE").interactable);

            game.Hud.ShowHomeCity();
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("SETTLEMENT CHARTER")));
            Assert.AreEqual(World.TexasSettlementCard,player.shipments.Single().card);
            int settlers=player.shipments.Single().quotedUnits;
            world.Tick(world.Rules.Card(World.TexasSettlementCard).travel+.1f);
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt,player.politicalPhase);
            Assert.AreEqual(settlers,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id=="villager"));

            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("FRONTIER FORTS")));
            Assert.AreEqual(World.TexasFortCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TexasFortCard).travel+.1f);
            Assert.IsTrue(world.HasTexasFortDrill(0));
            game.Hud.CloseModal();
            var site=world.Navigation.NearestWalkable(town.position+new Vector2(16,10),3);
            var fort=world.Spawn(World.IndependenceFort,0,site);
            game.Controls.Focus(fort.position);
            game.Controls.Select(fort);
            yield return Ready();
            yield return new WaitForSecondsRealtime(.24f);
            yield return Click(ButtonCenter(FindButton("FORT MUSTER")));
            yield return Click(ButtonCenter(FindButton("Texas Regular ×2")));
            Assert.AreEqual(World.TexasRegular,fort.texasMusterUnit);
            world.Tick(World.TexasMusterSeconds(World.TexasRegular)+.1f);
            Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.TexasRegular));
            Assert.AreEqual(4,player.age);
            TestContext.WriteLine($"TEXAS_NATIVE settlers={settlers} fort={fort.id} regular_company=2 age={player.age}");
        }
    }
}
