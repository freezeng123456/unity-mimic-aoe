using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class EarlyFederalFleetInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator SloopShipmentAndEnemyTargetedBroadsideUseTheNativeControls()
        {
            game.PlayerCivilization=World.UnitedStates;
            game.OpponentCivilization="france";
            game.MatchSeed=314159;
            game.SelectedMap=MapTopology.River;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            var player=world.Players[0];
            player.age=2;
            player.deck.Clear();
            player.deck.Add(World.FederalSloopsCard);
            world.AwardXp(0,1000,0,"Sloop command check");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            world.Spawn("house",0,town.position+new Vector2(-9,-12));
            world.Spawn("dock",0,new Vector2(55,28));

            game.Hud.ShowHomeCity();
            yield return Ready();
            var card=FindButton("2 SLOOPS");
            Assert.IsTrue(card.name.Contains("6 population"));
            yield return Click(ButtonCenter(card));
            Assert.AreEqual(World.FederalSloopsCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.FederalSloopsCard).travel+.1f);
            game.Hud.CloseModal();
            var ships=world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id==World.FederalSloop).OrderBy(e=>e.id).ToArray();
            Assert.AreEqual(2,ships.Length);
            var sloop=ships[0];
            var target=world.Spawn("fishing_boat",1,new Vector2(66,20));
            game.Controls.RestoreCamera(target.position,14);
            world.Fog.Reveal(0,target.position,15);
            game.Controls.Select(sloop);
            yield return Ready();

            yield return Click(ButtonCenter(FindButton("BROADSIDE")));
            yield return new WaitForSecondsRealtime(.28f);
            Assert.IsTrue(game.Controls.SloopBroadsideMode);
            var point=ScreenPoint(target.position,world.SurfaceHeight(target.position,true));
            AssertWorldPoint(point);
            yield return Click(point);
            Assert.IsFalse(game.Controls.SloopBroadsideMode);
            Assert.AreEqual(3,world.Projectiles.Count(shell=>shell.source==sloop.id&&shell.target==target.id));
            Assert.IsFalse(FindButton("BROADSIDE").interactable);
        }

        [UnityTest]
        public IEnumerator EstuaryWhaleAcceptsRightClickGatheringAndProducesCoin()
        {
            game.PlayerCivilization=World.Mexico;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Estuary;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            var whale=world.Entities.First(e=>e.def.id==World.HumpbackWhale);
            var boat=world.Spawn(World.FederalSloop,0,whale.position+Vector2.down*3.1f);
            game.Controls.RestoreCamera(whale.position,15);
            world.Fog.Reveal(0,whale.position,15);
            game.Controls.Select(boat);
            yield return Ready();
            float before=world.Players[0].resources.coin;
            var point=ScreenPoint(whale.position,world.SurfaceHeight(whale.position,true)+.20f);
            AssertWorldPoint(point);
            yield return Click(point,MouseButton.Right);
            var gather=boat.orders.Peek();
            Assert.AreEqual(OrderKind.Gather,gather.kind);
            Assert.AreEqual(whale.id,gather.target);
            for(int i=0;i<20;i++)world.Tick(.1f);
            Assert.Greater(world.Players[0].resources.coin,before);
            Assert.AreEqual(ResourceKind.Coin,boat.work.resource);
        }
    }
}
