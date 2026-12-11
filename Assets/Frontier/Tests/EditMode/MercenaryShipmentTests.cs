using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class MercenaryShipmentTests
    {
        internal static void RemoveShipmentRules(RuleCatalog rules)
        {
            AfricanShipmentTests.RemoveAfricanShipmentRules(rules);
            rules.cards=rules.cards.Where(card=>!World.IsMercenaryShipmentCard(card.id)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id!=World.MercenaryLoyalty).ToArray();
            rules.entities=rules.entities.Where(unit=>!World.ShipmentOnlyMercenary(unit.id)).ToArray();
        }

        static World Open(string civilization,int age,params string[] cards)
        {
            var world=new World(Catalog.Load(),314159,civilization,"france",5,MapTopology.Frontier);
            var state=world.Players[0];
            state.age=age;state.resources=new Cost(10000,10000,10000);
            state.deck.Clear();state.deck.AddRange(cards);
            world.AwardXp(0,5000,0,"Mercenary consignment test");
            return world;
        }

        static void AddHousing(World world)
        {
            var point=world.OpeningTownPosition(0);
            for(int i=0;i<9;i++)world.Spawn("house",0,point+new Vector2(-17-i/5*6,(i%5-2)*5));
        }

        static CommandResult Ship(World world,string card)=>world.Issue(new GameCommand{kind=CommandKind.Ship,item=card});
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Arrive(World world,string card)
        {
            world.Tick(world.Rules.Card(card).travel+.2f);
            world.Tick(.1f);
        }

        [Test]
        public void FifteenCivilizationsHavePaidCompanyCardsAndAllFourteenDiscountsHaveACargo()
        {
            var rules=Catalog.Load();
            var audiences=rules.civs.Where(civ=>DeckLibrary.Available(rules,civ.id).Any(card=>World.IsMercenaryShipmentCard(card.id)&&World.IsPaidMercenaryShipment(card)))
                .Select(civ=>civ.id).ToArray();
            CollectionAssert.AreEquivalent(new[]{"coast","river","france","ottoman","portuguese","spanish","german","swedish",
                "japanese","chinese","russia","italian","malta","denmark","poland"},audiences);
            var loyalty=rules.Card(World.ShipMercenaryLoyalty);
            CollectionAssert.AreEquivalent(audiences.Where(civilization=>civilization!=World.German),
                rules.civs.Where(civ=>DeckLibrary.CardAllowed(rules,civ.id,loyalty)).Select(civ=>civ.id));
            foreach(string civilization in audiences)
                Assert.IsTrue(DeckLibrary.Preset(rules,civilization,"military").Any(id=>World.IsPaidMercenaryShipment(rules.Card(id))),civilization);
            Assert.IsFalse(DeckLibrary.CardAllowed(rules,"ottoman",rules.Card(World.ShipHighlandArmy)));
            Assert.IsFalse(DeckLibrary.CardAllowed(rules,"coast",rules.Card(World.ShipOttomanCompany)));
        }

        [Test]
        public void LoyaltyActivatesOnArrivalAndPricesLaterOrdersWithoutChangingTheInvoiceAlreadyPaid()
        {
            var world=Open("river",4,World.ShipMercenaryLoyalty,World.ShipHarquebusiers,World.ShipSwissPikemen,World.ShipHighlandArmy);
            AddHousing(world);
            var player=world.Players[0];
            var harquebus=world.Rules.Card(World.ShipHarquebusiers);
            float recruitPrice=world.UnitCost(0,world.Rules.Entity(harquebus.unit)).coin;
            int tokens=player.shipmentTokens;
            Accept(Ship(world,World.ShipMercenaryLoyalty));
            Assert.IsFalse(world.HasMercenaryLoyalty(0));
            player.resources=new Cost(10000,10000,999);
            StringAssert.Contains("1000 coin",world.ShipmentReason(0,harquebus.id));
            Assert.IsFalse(Ship(world,harquebus.id).accepted);
            Assert.AreEqual(tokens-1,player.shipmentTokens);
            Assert.AreEqual(999,player.resources.coin);
            player.resources=new Cost(10000,10000,4000);
            Accept(Ship(world,harquebus.id));
            Assert.AreEqual(3000,player.resources.coin);
            Assert.AreEqual(tokens-2,player.shipmentTokens);
            Arrive(world,World.ShipMercenaryLoyalty);
            Assert.AreEqual(harquebus.id,player.shipments.Single().card);
            Assert.IsTrue(world.HasMercenaryLoyalty(0));
            Assert.AreEqual(3000,player.resources.coin);
            Assert.AreEqual(recruitPrice,world.UnitCost(0,world.Rules.Entity(harquebus.unit)).coin);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.IsTrue(restored.HasMercenaryLoyalty(0));
            Accept(Ship(restored,World.ShipSwissPikemen));
            Assert.AreEqual(2250,restored.Players[0].resources.coin);
            Accept(Ship(restored,World.ShipHighlandArmy));
            Assert.AreEqual(450,restored.Players[0].resources.coin);
            Assert.IsFalse(Ship(restored,harquebus.id).accepted);
            Arrive(restored,harquebus.id);
            Assert.AreEqual(6,restored.Entities.Count(e=>e.owner==0&&e.def.id==harquebus.unit));
            Assert.IsFalse(restored.EntityAvailable(0,restored.Rules.Entity(harquebus.unit)));
        }

        [TestCase("coast",World.ShipHighlandArmy,18)]
        [TestCase("ottoman",World.ShipOttomanCompany,13)]
        [TestCase(World.Italian,World.ShipMediterraneanArmy,8)]
        [TestCase(World.Chinese,World.ShipMandarinArmy,17)]
        public void MixedCompanyWaitsIntactAndAllGroupsArriveExactlyOnce(string civilization,string id,int total)
        {
            var world=Open(civilization,4,id);
            var rules=world.Rules;
            var card=rules.Card(id);
            var cargo=World.AdditionalMercenaryCargo(id).Prepend((unit:card.unit,count:card.count)).ToArray();
            Assert.AreEqual(total,World.MercenaryShipmentCount(card));
            Assert.AreEqual(cargo.Sum(row=>rules.Entity(row.unit).population*row.count),world.ShipmentPopulation(0,card));
            float before=world.Players[0].resources.coin;
            Accept(Ship(world,id));
            Arrive(world,id);
            Assert.IsNotEmpty(world.Players[0].shipments.Single().waiting);
            Assert.IsFalse(world.Entities.Any(unit=>unit.owner==0&&cargo.Any(company=>company.unit==unit.def.id)));
            Assert.AreEqual(before-card.coinCost,world.Players[0].resources.coin);

            var snapshot=SnapshotCodec.Clone(world.CaptureState());
            var forged=SnapshotCodec.Clone(snapshot);
            forged.players[0].sentCards=Array.Empty<string>();
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,forged));
            var tracker=new LanQueueTracker();var replica=new LanReplica(rules);
            replica.Install(LanProjection.Full(world,"mercenary308","test",1,0,tracker.Capture(world)));
            Assert.AreEqual(id,replica.World.Players[0].shipments.Single().card);
            Assert.AreEqual(world.Players[0].shipments.Single().waiting,replica.World.Players[0].shipments.Single().waiting);
            world=World.Restore(rules,snapshot);
            AddHousing(world);
            for(int i=0;i<5;i++)world.Tick(.1f);
            var soldiers=world.Entities.Where(unit=>unit.owner==0&&cargo.Any(company=>company.unit==unit.def.id)).ToArray();
            CollectionAssert.AreEquivalent(cargo.SelectMany(row=>Enumerable.Repeat(row.unit,row.count)),soldiers.Select(unit=>unit.def.id));
            Assert.AreEqual(total,soldiers.Select(unit=>unit.position).Distinct().Count());
            Assert.IsEmpty(world.Players[0].shipments);
            Assert.AreEqual(before-card.coinCost,world.Players[0].resources.coin);
            Assert.AreEqual(card.repeatable,Ship(world,id).accepted);
        }

        [Test]
        public void JapaneseRoninOrdersRetainTwoUsesAndTheArmyReceivesTheLargerDiscount()
        {
            var world=Open(World.Japanese,4,World.ShipMercenaryLoyalty,World.ShipRoninArmy);
            AddHousing(world);
            Accept(Ship(world,World.ShipMercenaryLoyalty));
            Arrive(world,World.ShipMercenaryLoyalty);
            var card=world.Rules.Card(World.ShipRoninArmy);
            Assert.AreEqual(2,world.ShipmentUsesRemaining(0,card));
            Accept(Ship(world,card.id));
            Accept(Ship(world,card.id));
            Assert.AreEqual(4000,world.Players[0].resources.coin);
            Assert.AreEqual(0,world.ShipmentUsesRemaining(0,card));
            Assert.IsFalse(Ship(world,card.id).accepted);
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual(2,world.Players[0].shipments.Count);
        }

        [Test]
        public void AiUsesTheCombinedPopulationBeforeCommittingCoin()
        {
            var world=Open("coast",4,World.ShipHighlandArmy);
            var state=world.Players[0];state.resources=new Cost(0,0,2500);
            var card=world.Rules.Card(World.ShipHighlandArmy);
            int room=world.ShipmentPopulation(0,card)-1;
            state.populationCap=state.usedPopulation+room;
            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);
            Assert.IsEmpty(state.shipments);
            Assert.AreEqual(2500,state.resources.coin);
            AddHousing(world);
            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);
            Assert.AreEqual(card.id,state.shipments.Single().card);
            Assert.AreEqual(500,state.resources.coin);
        }

        [Test]
        public void A307SaveRetainsAnExistingPaidFrenchShipment()
        {
            var rules=Catalog.Load();var legacy=SnapshotCodec.Clone(rules);RemoveShipmentRules(legacy);
            var world=new World(legacy,314159,"france","coast",5,MapTopology.Frontier);
            var state=world.Players[0];state.age=2;state.resources=new Cost(500,0,400);
            state.deck.Clear();state.deck.Add("france_lancer_patrol_2");
            world.AwardXp(0,3500,0,"Existing shipment");
            Accept(Ship(world,"france_lancer_patrol_2"));
            var restored=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual("france_lancer_patrol_2",restored.Players[0].shipments.Single().card);
            Assert.AreEqual(state.resources.coin,restored.Players[0].resources.coin);
        }
    }
}
