using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class AfricanShipmentInputTests : NativeInputFixture
    {
        void Open(string civilization,int age,params string[] cards)
        {
            game.PlayerCivilization=civilization;game.OpponentCivilization="france";
            game.AgeLimit=5;game.SelectedMap=MapTopology.Frontier;game.MatchSeed=314159;
            game.StartMatch();game.enabled=false;
            var world=game.World;var p=world.Players[0];
            p.age=age;p.influence=0;p.resources=new Cost(5000,5000,5000);
            p.deck.Clear();p.deck.AddRange(cards);
            world.AwardXp(0,2200,0,"Native African shipment test");
            var point=world.OpeningTownPosition(0);
            for(int i=0;i<5;i++)world.Spawn("house",0,point+new Vector2(-15,i*5-10));
        }

        [UnityTest]
        public IEnumerator HausaHomeCityDisplaysDiscountAndPaysInfluenceWhenTheMercenariesAreOrdered()
        {
            Open(World.Hausa,3,World.ShipLoyalWarriors,World.ShipCannoneers);
            var world=game.World;var player=world.Players[0];
            player.influence=850;
            int cattle=world.Entities.Count(unit=>unit.owner==0&&unit.def.id==World.HausaZebu);
            game.Hud.ShowHomeCity();yield return Ready();
            var company=FindButton("CANNONEER COMPANY");
            StringAssert.Contains("1000 Influence",company.name);
            Assert.IsFalse(company.interactable);
            yield return Click(ButtonCenter(FindButton("LOYAL WARRIORS")));
            Assert.AreEqual(World.ShipLoyalWarriors,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.ShipLoyalWarriors).travel+.2f);
            yield return Ready();
            Assert.IsTrue(world.HasLoyalWarriors(0));
            company=FindButton("CANNONEER COMPANY");
            StringAssert.Contains("850 Influence",company.name);
            Assert.IsTrue(company.interactable);
            var pointer=ButtonCenter(company);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});yield return Ready();
            var ordinary=player.resources;
            yield return Click(pointer);
            Assert.AreEqual(850,player.shipments.Single().paidInfluence);
            Assert.AreEqual(0,player.influence,.001f);
            Assert.AreEqual(ordinary,player.resources);
            world.Tick(world.Rules.Card(World.ShipCannoneers).travel+.2f);
            Assert.AreEqual(12,world.Entities.Count(e=>e.owner==0&&e.def.id==World.ContractCannoneer));
            Assert.AreEqual(cattle+2,world.Entities.Count(e=>e.owner==0&&e.def.id==World.HausaZebu));
        }

        [UnityTest]
        public IEnumerator XebecBuildsItsShallowHullAndThreeLateenSails()
        {
            var ship=game.Rules.Entity(World.Xebec);
            var model=ProceduralArt.BuildEntity(new EntityState{def=ship,owner=0,hp=ship.hp,construction=1},
                session.transform,World.Hausa,4);
            var meshes=model.GetComponentsInChildren<MeshFilter>();
            Assert.IsTrue(meshes.Any(mesh=>mesh.name.StartsWith("Xebec shallow hull")));
            Assert.IsTrue(meshes.Any(mesh=>mesh.name.StartsWith("Xebec three lateen sails")));
            Assert.IsTrue(meshes.Any(mesh=>mesh.name.StartsWith("Xebec bowsprit and guns")));
            Assert.IsNotNull(model.GetComponent<BoatPresentationMotion>());
            yield return null;
        }

        [UnityTest]
        public IEnumerator EthiopianHomeCityDeliversPhysicalTokensAndRightClickCollectsInfluence()
        {
            Open(World.Ethiopian,2,World.ShipInfluence700);
            var world=game.World;var player=world.Players[0];
            game.Hud.ShowHomeCity();yield return Ready();
            var card=FindButton("700 INFLUENCE TOKENS");
            StringAssert.Contains("Collect tokens: 700 Influence",card.name);
            yield return Click(ButtonCenter(card));
            Assert.AreEqual(World.ShipInfluence700,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.ShipInfluence700).travel+.2f);
            var crates=world.Entities.Where(e=>e.owner==0&&e.def.id==World.InfluenceCrate).ToArray();
            Assert.AreEqual(3,crates.Length);
            Assert.AreEqual(0,player.influence,.001f);
            var crate=crates.Single(e=>Mathf.Abs(e.remaining-500)<.01f);
            var worker=world.Entities.Where(e=>e.owner==0&&e.Worker).OrderBy(e=>(crate.position-e.position).sqrMagnitude).First();
            game.Hud.CloseModal();game.Controls.Select(worker);
            game.Controls.RestoreCamera(crate.position,14);yield return Ready();
            var point=ScreenPoint(crate.position,world.SurfaceHeight(crate.position)+.3f);
            AssertWorldPoint(point);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
            // The shipment button suppresses world clicks for .22 seconds.
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            yield return Click(point,MouseButton.Right);
            Assert.That(worker.orders,Has.Count.EqualTo(1));
            Assert.AreEqual(OrderKind.Gather,worker.orders.Peek().kind);
            Assert.AreEqual(crate.id,worker.orders.Peek().target);
            float coin=player.resources.coin;
            for(int i=0;i<250&&player.influence<=0;i++)world.Tick(.1f);
            Assert.Greater(player.influence,0);
            Assert.AreEqual(coin,player.resources.coin,.001f);
            Assert.Less(crate.remaining,500);
        }
    }
}
