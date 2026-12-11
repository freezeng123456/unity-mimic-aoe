using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class MercenaryShipmentInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator HomeCityShowsFullCargoAndPaysTheDiscountedHighlandArmyPrice()
        {
            game.PlayerCivilization="coast";
            game.OpponentCivilization="france";
            game.AgeLimit=5;
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            var player=world.Players[0];
            player.age=4;player.resources=new Cost(8000,8000,4000);
            player.deck.Clear();player.deck.AddRange(new[]{World.ShipMercenaryLoyalty,World.ShipHighlandArmy});
            world.AwardXp(0,1800,0,"Shipment input regression");
            var point=world.OpeningTownPosition(0);
            for(int i=0;i<7;i++)world.Spawn("house",0,point+new Vector2(-17-i/5*6,(i%5-2)*5));

            game.Hud.ShowHomeCity();yield return Ready();
            var army=FindButton("HIGHLAND MERCENARY ARMY");
            StringAssert.Contains("6 × Highland Musketeer",army.name);
            StringAssert.Contains("8 × Swiss Halberdier",army.name);
            StringAssert.Contains("4 × Harquebusier",army.name);
            StringAssert.Contains("40 population",army.name);
            StringAssert.Contains("2000 coin",army.name);
            yield return Click(ButtonCenter(FindButton("MERCENARY LOYALTY")));
            Assert.AreEqual(World.ShipMercenaryLoyalty,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.ShipMercenaryLoyalty).travel+.2f);
            yield return Ready();
            Assert.IsTrue(world.HasMercenaryLoyalty(0));

            army=FindButton("HIGHLAND MERCENARY ARMY");
            StringAssert.Contains("1800 coin",army.name);
            var pointer=ButtonCenter(army);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});yield return Ready();
            yield return Click(pointer);
            Assert.AreEqual(World.ShipHighlandArmy,player.shipments.Single().card);
            Assert.AreEqual(2200,player.resources.coin);
            world.Tick(world.Rules.Card(World.ShipHighlandArmy).travel+.2f);
            Assert.IsEmpty(player.shipments);
            Assert.AreEqual(6,world.Entities.Count(e=>e.owner==0&&e.def.id==World.HighlandCompanyFoot));
            Assert.AreEqual(8,world.Entities.Count(e=>e.owner==0&&e.def.id==World.SwissHalberdier));
            Assert.AreEqual(4,world.Entities.Count(e=>e.owner==0&&e.def.id==World.Harquebusier));
        }

        [UnityTest]
        public IEnumerator NewShipmentTroopsUseSkinnedBodiesAndMountedArchersUseBowPoses()
        {
            var world=game.World;
            foreach(var unit in world.Rules.entities.Where(def=>World.ShipmentOnlyMercenary(def.id)))
            {
                var state=new EntityState{def=unit,owner=0,hp=unit.hp,construction=1};
                var model=ProceduralArt.BuildEntity(state,session.transform,unit.id==World.CompanyManchu||
                    unit.id==World.CompanyIronTroop?World.Chinese:"coast",4);
                Assert.IsNotEmpty(model.GetComponentsInChildren<SkinnedMeshRenderer>(),unit.id);
                if((unit.tags&Tags.Cavalry)!=0)Assert.IsNotNull(model.GetComponent<SkinnedMount178>(),unit.id);
                if(unit.id is World.CompanyManchu or World.CompanyIronTroop)
                    Assert.IsTrue(UnitAnimation.Evaluate(state,world.Time).bow,unit.id);
                Object.Destroy(model.gameObject);
            }
            yield return null;
        }
    }
}
