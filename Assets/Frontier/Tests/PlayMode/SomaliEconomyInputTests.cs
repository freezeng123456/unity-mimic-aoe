using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class SomaliEconomyInputTests : NativeInputFixture
    {
        World Start(string civilization,string map)
        {
            game.PlayerCivilization=civilization;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=map;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;var p=world.Players[0];
            p.age=2;p.resources=new Cost(4000,4000,4000);
            return world;
        }

        [UnityTest]
        public IEnumerator ResearchBerberaDeployTheDockAndLaunchTheFishingBoatFromAHomeCityOrder()
        {
            var world=Start(World.Ethiopian,MapTopology.River);
            var player=world.Players[0];
            player.influence=500;player.deck.Clear();player.deck.Add(World.ShipInfluence700);
            world.AwardXp(0,900,0,"Berbera input test");
            var mine=world.Entities.First(e=>e.def.id=="mine"&&world.IsVisible(0,e));
            var monastery=world.Spawn(World.MountainMonastery,0,mine.position);
            monastery.monasteryMine=mine.id;
            game.Controls.Select(monastery);yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            var technology=FindButton("Berbera Seaport\nRESEARCH");
            Assert.IsFalse(technology.interactable);
            world.ApplyTechnology(0,World.SomaliCharter);
            game.Hud.InvalidateActions();yield return Ready();
            technology=FindButton("Berbera Seaport\nRESEARCH");
            Assert.IsTrue(technology.interactable);
            yield return Click(ButtonCenter(technology));
            Assert.AreEqual(World.BerberaSeaport,monastery.queue.Single().item);
            Assert.AreEqual(500,monastery.queue.Single().paidInfluence);
            world.Tick(world.Rules.Tech(World.BerberaSeaport).time+.1f);
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.DockWagon);
            var shore=new Vector2(55,28);
            world.Fog.Reveal(0,shore,17);
            game.Controls.Select(wagon);game.Controls.RestoreCamera(shore,14);yield return Ready();
            yield return Click(ButtonCenter(FindButton("DEPLOY DOCK")));
            Assert.AreEqual("dock",game.Controls.BuildingToPlace);
            var pointer=ScreenPoint(shore,world.SurfaceHeight(shore));
            AssertWorldPoint(pointer);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});yield return Ready();
            Assert.IsTrue(game.Controls.CaptureBuildPlacementPreview079().Valid);
            yield return Click(pointer);
            Assert.AreEqual(OrderKind.DeployDock,wagon.orders.Single().kind);
            for(int i=0;i<700&&!world.Entities.Any(e=>e.owner==0&&e.Alive&&e.Complete&&e.def.id=="dock");i++)world.Tick(.1f);
            Assert.IsFalse(wagon.Alive);
            Assert.IsTrue(world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="dock").Complete);

            game.Hud.ShowHomeCity();yield return Ready();
            yield return Click(ButtonCenter(FindButton("700 INFLUENCE TOKENS")));
            Assert.IsTrue(player.shipments.Single().berberaFishingBoat);
            world.Tick(world.Rules.Card(World.ShipInfluence700).travel+.1f);
            Assert.AreEqual(3,world.Entities.Count(e=>e.owner==0&&e.def.id==World.InfluenceCrate));
            var fishing=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="fishing_boat");
            Assert.IsTrue(world.IsWater(fishing.position));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="BerberaBoatsArrived"&&e.player==0));
        }

        [UnityTest]
        public IEnumerator TradePostRevealsInfluenceAfterTheStagecoachUpgrade()
        {
            var world=Start(World.Hausa,MapTopology.Frontier);
            var post=world.Spawn("trade_post",0,world.Get(world.TradeSockets[0].entity).position);
            game.Controls.Select(post);yield return Ready();
            yield return Click(ButtonCenter(FindButton("STAGECOACH")));
            Assert.AreEqual(post.id,world.TradeRouteUpgradePost.id);
            world.Tick(World.TradeRouteUpgradeFor(1).seconds+.1f);yield return Ready();
            yield return Click(ButtonCenter(FindButton("Influence")));
            Assert.AreEqual(ResourceKind.Influence,post.tradeMode);
            Assert.IsTrue(FindButton("[ACTIVE] Influence").interactable);
        }
    }
}
