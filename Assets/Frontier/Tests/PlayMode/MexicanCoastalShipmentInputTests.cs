using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class MexicanCoastalShipmentInputTests : NativeInputFixture
    {
        World StartCoastalMatch()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.SelectedMap=MapTopology.River;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            world.Players[0].resources=new Cost(3400,3400,3400);
            world.Players[0].deck.Clear();
            world.Players[0].deck.Add(World.GulfOfMexico);
            world.AwardXp(0,3000,0,"Mexican naval input");
            return world;
        }

        [UnityTest]
        public IEnumerator GulfCardDeliversTheWagonAndThePlacementToolStartsAnAgeOneDock()
        {
            var world=StartCoastalMatch();
            game.Hud.ShowHomeCity();
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("TEAM GULF OF MEXICO")));
            Assert.AreEqual(World.GulfOfMexico,world.Players[0].shipments.Single().card);
            world.Tick(world.Rules.Card(World.GulfOfMexico).travel+.1f);
            game.Hud.CloseModal();
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.DockWagon);
            game.Controls.Select(wagon);
            var site=new Vector2(55,28);
            world.Fog.Reveal(0,site,17);
            game.Controls.RestoreCamera(site,14);
            yield return Ready();

            yield return Click(ButtonCenter(FindButton("DEPLOY DOCK")));
            Assert.AreEqual("dock",game.Controls.BuildingToPlace);
            var pointer=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(pointer);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});
            yield return Ready();
            var preview=game.Controls.CaptureBuildPlacementPreview079();
            Assert.IsTrue(preview.Valid,preview.Reason);
            yield return Click(pointer);
            Assert.AreEqual(OrderKind.DeployDock,wagon.orders.Peek().kind);
            for(int i=0;i<700&&!world.Entities.Any(e=>e.owner==0&&e.Alive&&e.Complete&&e.def.id=="dock");i++)world.Tick(.1f);
            Assert.IsFalse(wagon.Alive);
            var dock=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.Complete&&e.def.id=="dock");
            Assert.AreEqual(default(Cost),dock.paidConstruction);
            Assert.AreEqual(1,world.Players[0].age);
        }

        [UnityTest]
        public IEnumerator MichoacanAgeChoiceOpensBothCardsAndShowsFishermenQuote()
        {
            var world=StartCoastalMatch();
            var owner=world.Players[0];
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(town);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            yield return Click(ButtonCenter(FindButton("MICHOACÁN")));
            Assert.AreEqual(World.MichoacanAge,town.queue.Single().choice);
            world.Tick(town.queue.Single().duration+.1f);
            Assert.AreEqual(2,owner.age);
            game.Hud.ShowHomeCity();
            yield return Ready();
            Assert.IsNotNull(FindButton("COLEGIO DE SAN NICOLÁS"));
            var card=FindButton("MICHOACÁN FISHERMEN");
            Assert.IsTrue(card.name.EndsWith("1 fishing boat",System.StringComparison.Ordinal));
            yield return Click(ButtonCenter(card));
            Assert.AreEqual(1,owner.shipments.Single().quotedUnits);
            world.Tick(world.Rules.Card(World.MichoacanFishermen).travel+.1f);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id==World.DockWagon));
            StringAssert.Contains("completed harbor",owner.rewards.Single().waiting);
        }
    }
}
