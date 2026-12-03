using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ExpeditionRushTests
    {
        static World Fixture(bool rush=true,string first="france",string map="frontier")
        {
            var world=new World(Catalog.Load(),civ0:first,civ1:"ottoman",maxAge:5,mapId:map);
            if(rush)Accept(world.ConfigureMapObjective(World.ExpeditionRushMode));
            return world;
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static EntityState Town(World world,int player)=>world.Entities.Single(e=>e.Alive&&e.owner==player&&e.def.id=="town");
        static EntityState Wagon(World world,int player)=>world.Entities.Single(e=>e.Alive&&e.owner==player&&e.def.id==World.FieldWorksWagon);
        static bool Occurred(World world,string kind)=>world.Events.Any(e=>e.kind==kind&&e.player==0);
        static void StepUntil(World world,Func<bool> done,float limit)
        {
            int steps=Mathf.CeilToInt(limit/.1f);
            for(int step=0;step<steps&&!done()&&!world.IsMatchEnded;step++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition not reached within "+limit+" simulation seconds");
        }

        [Test] public void OpeningFundsAgeUpAndAddsOneWagonPerPlayerWithoutChangingEliminationRules()
        {
            var normal=Fixture(false);
            var rush=Fixture();
            for(int player=0;player<2;player++)
            {
                Assert.AreEqual(normal.Players[player].usedPopulation,rush.Players[player].usedPopulation);
                Assert.IsFalse(rush.IsWater(Wagon(rush,player).position));
                Assert.GreaterOrEqual(rush.Players[player].resources.food,rush.AgeCommitmentCost(player,2).food);
                Assert.AreEqual(normal.ShipmentXpThreshold(player)*.75f,rush.ShipmentXpThreshold(player),.001f);
                Assert.AreEqual(normal.ShipmentTravelRate(player)*1.5f,rush.ShipmentTravelRate(player),.001f);
            }
            Assert.IsFalse(normal.Entities.Any(e=>e.def.id==World.FieldWorksWagon));
            Assert.IsFalse(rush.ConfigureMapObjective(World.ExpeditionRushMode).accepted);
            Accept(rush.Issue(new GameCommand{kind=CommandKind.Resign,player=1}));
            Assert.AreEqual(0,rush.Winner);
            Assert.AreEqual("ended",rush.MapObjective.status);
            Assert.AreEqual("ended",World.Restore(rush.Rules,rush.CaptureState()).MapObjective.status);
        }

        [TestCase("france","tower")]
        [TestCase("russia","blockhouse")]
        [TestCase("france","market")]
        public void WagonWalksToFreeFoundationAndSurvivesPendingDeploymentSave(string civilization,string building)
        {
            var world=Fixture(first:civilization);
            var wagon=Wagon(world,0);
            var town=Town(world,0);
            var point=Enumerable.Range(0,32).Select(i=>i*Mathf.PI/8).Select(angle=>
                world.BuildPoint(0,building,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*13))
                .First(site=>world.FieldWorksDeploymentReason(0,site,wagon.id,building)=="");
            var build=new GameCommand{kind=CommandKind.Build,player=0,actors=new[]{wagon.id},item=building,point=point};
            var resources=world.Players[0].resources;
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Build,player=0,actors=new[]{wagon.id},item=building,point=town.position}).accepted);
            Accept(world.Issue(build));
            Assert.IsTrue(wagon.Alive);
            Assert.IsFalse(Occurred(world,"FieldWorksFoundationStarted"));
            var cold=World.Restore(world.Rules,world.CaptureState());
            StepUntil(cold,()=>Occurred(cold,"FieldWorksFoundationStarted"),45);
            Assert.IsFalse(cold.Get(wagon.id).Alive);
            var foundation=cold.Entities.Single(e=>e.owner==0&&e.def.id==building&&e.position==point);
            Assert.IsTrue(foundation.wagonFoundation);
            Assert.AreEqual(resources,cold.Players[0].resources);
            var savedFoundation=World.Restore(world.Rules,cold.CaptureState());
            StepUntil(savedFoundation,()=>savedFoundation.Get(foundation.id).Complete,90);
        }

        [Test] public void CommerceAddsExactlyOneExtraTokenAndAgeWagon()
        {
            var world=Fixture();
            var player=world.Players[0];
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,player=0,actors=new[]{Town(world,0).id},choice=world.AgeChoices(0,2)[0].id}));
            Assert.AreEqual(0,player.shipmentTokens);
            StepUntil(world,()=>Occurred(world,"FieldWorksAgeWagonArrived"),150);
            Assert.AreEqual(2,player.age);
            Assert.AreEqual(player.xpLevels+1,player.shipmentTokens);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="ShipmentEarned"&&e.player==0&&e.message.Contains("Commerce")));
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.FieldWorksWagon));
        }

        [Test] public void ACrateCardAndItsWagonArriveTogetherAtAcceleratedTransitTime()
        {
            var world=Fixture(first:"coast");
            var player=world.Players[0];
            var card=world.Rules.Card("food_crates");
            player.deck.Clear();
            player.deck.Add(card.id);
            world.AwardXp(0,world.ShipmentXpThreshold(0),Town(world,0).id,"Fixture");
            Assert.AreEqual(1,player.shipmentTokens);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,player=0,item=card.id}));
            float duration=card.travel/world.ShipmentTravelRate(0);
            while(world.Time<duration-1)world.Tick(.1f);
            Assert.IsFalse(Occurred(world,"FieldWorksShipmentWagonArrived"));
            StepUntil(world,()=>Occurred(world,"ShipmentArrived"),1.5f);
            var received=world.Events.Single(e=>e.kind=="FieldWorksShipmentWagonArrived"&&e.player==0);
            var crate=world.Entities.Last(e=>e.owner==0&&e.def.id=="crate_food");
            Assert.Greater(Vector2.Distance(world.Get(received.target).position,crate.position),1);
            Assert.AreEqual(0,player.shipments.Count);
            Assert.AreEqual(0,player.shipmentTokens);
        }

        [Test] public void NavalCardWaitsForASeparateLandReceiverAndDeliversBothCargoesOnce()
        {
            var world=Fixture(first:"coast",map:MapTopology.River);
            var player=world.Players[0];
            var town=Town(world,0);
            var card=world.Rules.Card("naval_transport");
            player.age=2;
            player.deck.Clear();
            player.deck.Add(card.id);
            world.Spawn("dock",0,new Vector2(55,28));
            for(int i=0;i<3;i++)world.Spawn("house",0,town.position+new Vector2(-12,i*6));
            world.Remove(town);
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Fixture");
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,player=0,item=card.id}));
            StepUntil(world,()=>player.shipments.Count==1&&player.shipments[0].waiting.Contains("land shipment receiver"),card.travel+2);
            Assert.IsFalse(Occurred(world,"ShipmentArrived"));
            Assert.IsFalse(world.Entities.Any(e=>e.owner==0&&e.def.id==card.unit));

            world.Spawn("town",0,town.position);
            StepUntil(world,()=>player.shipments.Count==0,5);
            var vessel=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==card.unit);
            var delivered=world.Events.Single(e=>e.player==0&&e.kind=="FieldWorksShipmentWagonArrived");
            Assert.IsTrue(world.IsWater(vessel.position));
            Assert.IsFalse(world.IsWater(world.Get(delivered.target).position));
            world.Tick(1);
            Assert.AreEqual(1,world.Events.Count(e=>e.player==0&&e.kind=="ShipmentArrived"));
        }

        [Test] public void CompatibleEarlierRuleCatalogsRestoreOrdinaryMatches()
        {
            var world=Fixture(false);
            foreach(bool beforeFishTraps in new[]{false,true})
            {
                var previous=SnapshotCodec.Clone(world.Rules);
                previous.techs=Array.FindAll(previous.techs,tech=>tech.id!=World.PalisadeMasonry);
                previous.entities=Array.FindAll(previous.entities,e=>!World.IsPalisade(e.id)&&e.id!=World.FieldWorksWagon&&(!beforeFishTraps||e.id!=World.FishTrap));
                var saved=world.CaptureState();
                saved.rulesHash=SnapshotCodec.RulesHash(previous);
                Assert.AreEqual("elimination",World.Restore(world.Rules,saved).MapObjective.mode);
                saved.mapObjective=Fixture().CaptureMapObjective();
                Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,saved));
            }
        }
    }
}
