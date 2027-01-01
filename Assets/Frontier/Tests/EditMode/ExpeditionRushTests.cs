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
                Assert.AreEqual(normal.Players[player].usedPopulation+3,rush.Players[player].usedPopulation);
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

        [TestCase("france","coureur",9)]
        [TestCase("ottoman","yoruk",9)]
        [TestCase("german","settler_wagon",5)]
        [TestCase("russia","villager",12)]
        [TestCase("indian","indian_villager",10)]
        public void CivilizationOpeningUsesItsOwnWorkersAndEnoughFundsToAdvance(string civilization,string worker,int count)
        {
            var rush=Fixture(first:civilization);
            var crew=rush.Entities.Where(e=>e.owner==0&&e.def.id==worker).ToArray();
            Assert.AreEqual(count,crew.Length);
            Assert.That(rush.Players[0].usedPopulation,Is.LessThan(rush.Players[0].populationCap));
            Assert.AreEqual(crew.Length,crew.Select(e=>e.position).Distinct().Count());
            Assert.IsTrue(crew.All(e=>rush.Navigation.IsWalkable(e.position,e.def.radius)));
            Cost supplies=rush.Players[0].resources;
            Assert.IsTrue(rush.CanAfford(0,rush.AgeCommitmentCost(0,2)));
            var cold=World.Restore(rush.Rules,rush.CaptureState());
            Assert.AreEqual(supplies,cold.Players[0].resources);
            Assert.AreEqual(count,cold.Entities.Count(e=>e.owner==0&&e.def.id==worker));
            Debug.Log($"RUSH_OPENING civ={civilization} workers={count} food={supplies.food} wood={supplies.wood} coin={supplies.coin}");
        }

        [Test] public void AllCivilizationsFitTheirOpeningOnGroupedMaps()
        {
            var rules=Catalog.Load();
            string[] maps={MapTopology.Frontier,MapTopology.Winding,MapTopology.Estuary};
            for(int first=0;first<rules.civs.Length;first+=4)
            {
                var roster=rules.civs.Skip(first).Take(4).Select(civ=>civ.id).ToArray();
                var teams=new[]{0,1,0,1}.Take(roster.Length).ToArray();
                var world=new World(rules,314159,roster,teams,5,maps[(first/4)%maps.Length]);
                var originalWorkers=world.Players.Select(p=>world.Entities.Count(e=>e.owner==p.id&&e.Worker)).ToArray();
                Accept(world.ConfigureMapObjective(World.ExpeditionRushMode));
                foreach(var player in world.Players)
                {
                    int workers=world.Entities.Count(e=>e.owner==player.id&&e.Worker);
                    Assert.Greater(workers,originalWorkers[player.id],player.civilization);
                    Assert.That(player.usedPopulation,Is.LessThanOrEqualTo(player.populationCap),player.civilization);
                    Assert.IsTrue(world.CanAfford(player.id,world.AgeCommitmentCost(player.id,2)),player.civilization);
                    Assert.IsFalse(world.IsWater(Wagon(world,player.id).position));
                }
                var balances=world.Players.Select(p=>p.resources).ToArray();
                world.EnableTeamResources();
                foreach(var player in world.Players)
                {
                    Cost expected=new Cost();
                    for(int i=0;i<teams.Length;i++)if(teams[i]==player.team)expected+=balances[i];
                    Assert.AreEqual(expected,player.resources);
                }
                Assert.IsTrue(World.Restore(world.Rules,world.CaptureState()).ExpeditionRushActive);
            }
        }

        [TestCase("france","tower")]
        [TestCase("russia","blockhouse")]
        [TestCase("france","market")]
        [TestCase("france","barracks")]
        [TestCase("chinese","war_academy")]
        [TestCase("france","dock")]
        public void WagonWalksToFreeFoundationAndSurvivesPendingDeploymentSave(string civilization,string building)
        {
            var world=Fixture(first:civilization,map:building=="dock"?MapTopology.Winding:MapTopology.Frontier);
            var wagon=Wagon(world,0);
            var town=Town(world,0);
            var candidates=building=="dock"?world.Layout.DockSites[0].AsEnumerable():Enumerable.Range(0,32).Select(i=>i*Mathf.PI/8)
                .Select(angle=>town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*13);
            if(building=="dock")foreach(var shore in world.Layout.DockSites[0])world.Fog.Reveal(0,shore,8);
            var point=candidates.Select(site=>world.BuildPoint(0,building,site))
                .First(site=>world.FieldWorksDeploymentReason(0,site,wagon.id,building)=="");
            var build=new GameCommand{kind=CommandKind.Build,player=0,actors=new[]{wagon.id},item=building,point=point};
            var resources=world.Players[0].resources;
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Build,player=0,actors=new[]{wagon.id},item=building,point=town.position}).accepted);
            Accept(world.Issue(build));
            Assert.IsTrue(wagon.Alive);
            Assert.IsFalse(Occurred(world,"FieldWorksFoundationStarted"));
            var cold=World.Restore(world.Rules,world.CaptureState());
            if(wagon.orders.Peek().kind==OrderKind.DeployFieldWorks)
            {
                var bad=world.CaptureState();
                bad.entities.Single(e=>e.state.id==wagon.id).orders[0].target=int.MaxValue;
                Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,bad));
            }
            StepUntil(cold,()=>Occurred(cold,"FieldWorksFoundationStarted"),65);
            Assert.IsFalse(cold.Get(wagon.id).Alive);
            var foundation=cold.Entities.Single(e=>e.owner==0&&e.def.id==building&&e.position==point);
            Assert.IsTrue(foundation.wagonFoundation);
            Assert.AreEqual(resources,cold.Players[0].resources);
            var savedFoundation=World.Restore(world.Rules,cold.CaptureState());
            StepUntil(savedFoundation,()=>savedFoundation.Get(foundation.id).Complete,90);
            if(building=="barracks")
            {
                var train=new GameCommand{kind=CommandKind.Train,player=0,actors=new[]{foundation.id},item="musketeer"};
                Assert.IsFalse(savedFoundation.Issue(train).accepted,"An early barracks must obey the unit age.");
                var producer=Town(savedFoundation,0);
                Accept(savedFoundation.Issue(new GameCommand{kind=CommandKind.AdvanceAge,player=0,actors=new[]{producer.id},
                    choice=savedFoundation.AgeChoices(0,2)[0].id}));
                StepUntil(savedFoundation,()=>savedFoundation.Players[0].age==2,150);
                Accept(savedFoundation.Issue(train));
                StepUntil(savedFoundation,()=>savedFoundation.Events.Any(e=>e.kind=="UnitTrained"&&e.entity==foundation.id&&e.message=="musketeer"),90);
            }
        }

        [Test] public void WagonCannotDeployPrematureFoundryOrReservedFootprint()
        {
            var world=Fixture();
            var wagon=Wagon(world,0);
            var town=Town(world,0);
            var point=Enumerable.Range(0,16).Select(i=>i*Mathf.PI/8).Select(angle=>
                world.BuildPoint(0,"barracks",town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*14))
                .First(site=>world.FieldWorksDeploymentReason(0,site,wagon.id,"barracks")=="");
            Assert.AreEqual("Requires age 2",world.FieldWorksDeploymentReason(0,point,wagon.id,"foundry"));
            Assert.IsFalse(world.CanConstruct(wagon,"bank"));
            Assert.IsFalse(world.CanConstruct(wagon,"town"));
            Assert.IsFalse(world.CanConstruct(wagon,"house"));
            var other=world.Spawn(World.FieldWorksWagon,0,wagon.position);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,player=0,actors=new[]{wagon.id},item="barracks",point=point}));
            StringAssert.Contains("Another Field Works Wagon",world.FieldWorksDeploymentReason(0,point,other.id,"market"));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Order,player=0,actors=new[]{other.id},order=OrderKind.DeployFieldWorks,point=point}).accepted);
        }

        [Test] public void AiUsesOpeningWagonForAProductionBuilding()
        {
            var world=Fixture();
            var match=new MatchSimulation(world,0,1);
            for(int step=0;step<1800&&!world.IsMatchEnded;step++)
            {
                match.Step();
                if(world.Events.Any(e=>e.kind=="FieldWorksFoundationStarted"&&e.player==0)&&
                    world.Events.Any(e=>e.kind=="FieldWorksFoundationStarted"&&e.player==1)&&
                    world.Events.Any(e=>e.kind=="UnitTrained"&&e.player==0&&world.Get(e.entity)?.def.id=="barracks")&&
                    world.Events.Any(e=>e.kind=="UnitTrained"&&e.player==1&&world.Get(e.entity)?.def.id=="barracks"))break;
            }
            foreach(int player in new[]{0,1})
            {
                var built=world.Events.First(e=>e.kind=="FieldWorksFoundationStarted"&&e.player==player);
                Assert.AreEqual("barracks",world.Get(built.entity)?.def.id);
                Assert.LessOrEqual(world.Entities.Count(e=>e.owner==player&&e.def.id=="foundry"&&e.Alive),1,
                    "Do not spend wood on a duplicate foundry while the Commerce wagon is en route");
                var trained=world.Events.First(e=>e.kind=="UnitTrained"&&e.player==player&&e.entity==built.entity);
                Debug.Log($"RUSH_AI civ={world.Players[player].civilization} foundation={built.time:F1} trained={trained.time:F1} unit={trained.message}");
            }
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
                var previous=PolishRevolutionsTests.CatalogBeforeIndustrialRoutes(world.Rules);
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
