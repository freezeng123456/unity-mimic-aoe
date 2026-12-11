using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class FulaniAllianceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator AdvanceWithFulaniThenTrainAndSellAGoatAndResearchMigrations()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;var p=world.Players[0];
            p.age=2;p.influence=1800;p.resources=new Cost(2500,2500,2500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var market=world.Spawn(World.HausaMarket,0,town.position+new Vector2(11,4));
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("FULANI ALLIANCE")));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<4;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasFulaniAlliance(0));

            game.Controls.Select(market);yield return Ready();
            yield return Click(ButtonCenter(FindButton("Goat")));
            for(int frame=0;frame<12&&market.queue.Count==0;frame++)yield return null;
            Assert.AreEqual(100,market.queue.Single().paid.food);
            world.Tick(10.1f);yield return Ready();
            Assert.AreEqual(8,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.FulaniGoat));
            var goat=world.HausaCattleForSale(0,market,World.FulaniGoat);
            var model=ProceduralArt.BuildEntity(goat,session.transform,World.Hausa,3);
            Assert.IsTrue(model.GetComponentsInChildren<Transform>().Any(t=>t.name=="Swept goat horns"));
            Assert.IsNotNull(model.GetComponent<QuadrupedWalk>());
            Assert.AreEqual(4,model.GetComponentsInChildren<Transform>().Count(t=>t.name.EndsWith(" hoof")&&t.parent.name.EndsWith(" knee")));
            var sale=session.GetComponentsInChildren<UnityEngine.UI.Button>()
                .Single(button=>button.name.StartsWith("SELL GOAT")&&button.name.EndsWith("COIN"));
            yield return Click(ButtonCenter(sale));
            for(int frame=0;frame<12&&goat.Alive;frame++)yield return null;
            Assert.IsFalse(goat.Alive);

            var campus=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(0,-10));
            game.Controls.Select(campus);yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            yield return Click(ButtonCenter(FindButton("Fulani Migrations\nRESEARCH")));
            for(int frame=0;frame<12&&campus.queue.Count==0;frame++)yield return null;
            Assert.AreEqual(1000,campus.queue.Single().paidInfluence);
            world.Tick(30.1f);
            Assert.IsTrue(p.technologies.Contains(World.FulaniMigrations));
        }
    }
}
