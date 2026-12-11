using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IncaRoadTests
    {
        [Test]
        public void RoadStationsImproveFootTrafficOnlyWhileOnAnIntactRoad()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            world.Players[0].age=2;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var station=world.Spawn(World.IncaTambo,0,TamboSite(world,town.position,16,23));
            var road=world.IncaRoads.Single();
            var midpoint=(road.Start+road.End)*.5f;
            var guard=world.Spawn(World.IncaGuard,0,midpoint);
            Assert.AreEqual(1.25f,world.IncaRoadSpeedFactor(guard));
            world=RegionalShipmentTests.DeliverEconomyUpgrade(world,"road_stations");
            guard=world.Get(guard.id);
            Assert.AreEqual(1.4f,world.IncaRoadSpeedFactor(guard),.001f);
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(world.Spawn("pike",1,midpoint)));
            world.Remove(world.Get(station.id),1);
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(guard));
        }

        [Test]
        public void HighlandDispatchDeliversFreeCouriersAndReplacementsShareTheEraLimit()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var owner=world.Players[0];
            owner.resources=new Cost(2400,1600,1500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Assert.AreEqual(0,world.UnitLimit(0,world.Rules.Entity(World.IncaCourier)));
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,
                actors=new[]{town.id},choice=World.IncaDispatchRoute}).accepted);
            Assert.AreEqual(72,town.queue.Single().duration);
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            owner=world.Players[0];
            town=world.Get(town.id);
            Until(world,()=>world.Events.Count(e=>e.kind=="IncaAgeCourierArrived")==1,780);
            var courier=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaCourier);
            Assert.AreEqual(2,owner.age);
            Assert.AreEqual(0,world.PopulationCost(0,courier.def));
            Assert.IsTrue(World.CanClaimTreasure(courier));
            Assert.IsTrue(world.CanConstruct(courier,World.IncaTambo));
            Assert.IsFalse(world.CanConstruct(courier,World.IncaHouse));
            StringAssert.Contains("Age III",world.IncaShipmentReceiverReason(0,courier));
            StringAssert.Contains("limit",world.ProductionReason(0,town,World.IncaCourier));
            var point=TamboSite(world,town.position,11,24);
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Build,item=World.IncaTambo,
                actors=new[]{courier.id},point=point}).accepted);
            var station=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaTambo);
            Until(world,()=>station.Complete,650);
            world.Remove(courier,1);
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Train,item=World.IncaCourier,actors=new[]{station.id}}).accepted);
            StringAssert.Contains("limit",world.ProductionReason(0,town,World.IncaCourier));
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            station=world.Get(station.id);
            town=world.Get(town.id);
            Until(world,()=>station.queue.Count==0,270);
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,
                actors=new[]{town.id},choice="inca_granary_steward_3"}).accepted);
            Until(world,()=>world.Events.Count(e=>e.kind=="IncaAgeCourierArrived")==2,1190);
            Assert.AreEqual(3,world.Players[0].age);
            Assert.AreEqual(2,world.UnitCountIncludingProduction(0,World.IncaCourier));
            var survivor=world.Entities.First(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaCourier);
            Assert.AreEqual("",world.IncaShipmentReceiverReason(0,survivor));
        }

        [Test]
        public void RoadBreaksAndConcealedCouriersReturnLandShipmentsToTown()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var owner=world.Players[0];
            owner.age=3;
            owner.shipmentTokens=3;
            owner.resources=new Cost(600,1100,500);
            owner.deck.Clear();
            owner.deck.AddRange(new[]{"inca_valley_timber_1","inca_pass_guard_2","inca_tambo_supply_2"});
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var first=world.Spawn(World.IncaTambo,0,TamboSite(world,town.position,16,23));
            world.Fog.Reveal(0,first.position,26);
            var second=world.Spawn(World.IncaTambo,0,TamboSite(world,town.position,28,46));
            Assert.IsTrue(world.IncaRoadToTown(second.id));
            Assert.IsTrue(world.Issue(Select(second)).accepted);
            Assert.IsTrue(world.Issue(Ship("inca_valley_timber_1")).accepted);
            Until(world,()=>owner.shipments.Count==0,450);
            Assert.AreEqual(second.id,world.Events.Last(e=>e.kind=="ShipmentArrived").entity);
            world.Remove(first,1);
            Assert.IsFalse(world.IncaRoadToTown(second.id));
            Assert.IsNull(world.SpecialLandShipmentReceiver(0));

            var courier=world.Spawn(World.IncaCourier,0,second.position+new Vector2(4,4));
            Assert.IsFalse(world.Issue(Select(courier)).accepted);
            world.ApplyTechnology(0,World.IncaCourierNetwork);
            Assert.IsTrue(world.Issue(Select(courier)).accepted);
            Assert.IsTrue(world.Issue(Ship("inca_pass_guard_2")).accepted);
            var positionsBefore=courier.position;
            var destination=courier.position+Vector2.down*7;
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,
                point=destination,actors=new[]{courier.id}}).accepted);
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            courier=world.Get(courier.id);
            owner=world.Players[0];
            Until(world,()=>owner.shipments.Count==0,500);
            Assert.AreEqual(courier.id,world.Events.Last(e=>e.kind=="ShipmentArrived").entity);
            Assert.Greater(Vector2.Distance(courier.position,positionsBefore),4);
            var delivered=world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id==World.IncaGuard).ToArray();
            Assert.AreEqual(5,delivered.Length);
            Assert.IsTrue(delivered.All(unit=>Vector2.Distance(unit.position,courier.position)<6));

            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.ToggleStealth,actors=new[]{courier.id}}).accepted);
            Assert.IsNull(world.SpecialLandShipmentReceiver(0));
            Assert.IsTrue(world.Issue(Ship("inca_tambo_supply_2")).accepted);
            Until(world,()=>owner.shipments.Count==0,450);
            Assert.AreEqual(town.id,world.Events.Last(e=>e.kind=="ShipmentArrived").entity);
            Assert.AreEqual(courier.id,owner.LandShipmentReceiverId);
            world.Remove(courier,1);
            Assert.AreEqual(0,owner.LandShipmentReceiverId);

            GameCommand Select(EntityState receiver)=>new GameCommand
                {kind=CommandKind.SetShipmentReceiver,index=1,actors=new[]{receiver.id}};
            GameCommand Ship(string card)=>new GameCommand{kind=CommandKind.Ship,item=card};
        }

        private static Vector2 TamboSite(World world,Vector2 origin,int start,int end)
        {
            return Enumerable.Range(start,end-start+1).SelectMany(radius=>Enumerable.Range(0,48)
                .Select(i=>origin+new Vector2(Mathf.Cos(i*Mathf.PI/24),Mathf.Sin(i*Mathf.PI/24))*radius))
                .Select(point=>new Vector2(Mathf.Round(point.x),Mathf.Round(point.y)))
                .First(point=>world.CanBuild(0,World.IncaTambo,point)=="");
        }

        [Test]
        public void HealersRitePersistsAcrossRestoreAndPriestessesContributeTwiceASettler()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var court=world.Spawn(World.IncaPlaza,0,new Vector2(28,39));
            var settlers=world.Entities.Where(e=>e.owner==0&&e.Worker).Take(2).ToArray();
            Assert.IsFalse(world.Issue(Rite(court,IncaCeremonyMode.Healers)).accepted);
            world.Players[0].age=2;
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,target=court.id,
                actors=settlers.Select(e=>e.id).ToArray()}).accepted);
            Until(world,()=>world.IncaCeremonyRoster(court)==(2,0,0),550);
            Assert.IsTrue(world.Issue(Rite(court,IncaCeremonyMode.Healers)).accepted);
            for(int i=0;i<100;i++)world.Tick();
            Assert.That(court.incaHealerWork,Is.EqualTo(20).Within(.02));
            Assert.IsTrue(world.Issue(Rite(court,IncaCeremonyMode.Timber)).accepted);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            var hall=restored.Get(court.id);
            Assert.AreEqual(court.incaHealerWork,hall.incaHealerWork);
            Assert.IsTrue(restored.Issue(Rite(hall,IncaCeremonyMode.Healers)).accepted);
            Until(restored,()=>restored.Events.Any(e=>e.kind=="IncaPriestessReady"),620);
            var healer=restored.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaPriestess);
            Assert.AreEqual(0,hall.incaHealerWork);
            Assert.IsTrue(restored.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,
                target=hall.id,actors=new[]{healer.id}}).accepted);
            Until(restored,()=>restored.IncaCeremonyRoster(hall)==(2,0,1),250);
            float work=hall.incaHealerWork;
            for(int i=0;i<100;i++)restored.Tick();
            Assert.That(hall.incaHealerWork-work,Is.EqualTo(40).Within(.04));
            Assert.DoesNotThrow(()=>World.Restore(restored.Rules,SnapshotCodec.Clone(restored.CaptureState())));

            GameCommand Rite(EntityState plaza,IncaCeremonyMode mode)=>new GameCommand{kind=CommandKind.IncaCeremony,actors=new[]{plaza.id},index=(int)mode};
        }

        [Test]
        public void ConversionInterruptsUnderFireAndTransfersTheSameUnitAndPopulationAfterRestore()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            world.Players[0].age=2;
            world.Players[1].age=2;
            var site=new Vector2(37,38);
            var priestess=world.Spawn(World.IncaPriestess,0,site);
            var foe=world.Spawn("pike",1,site+Vector2.right*6);
            var other=world.Spawn("pike",1,site+new Vector2(5,4));
            var villager=world.Spawn(world.WorkerDefinition(1).id,1,site+Vector2.up*6);
            world.Fog.Reveal(0,site,18);
            foe.hold=true;
            other.hold=true;
            foe.hp=world.MaxHp(foe)*.52f;
            var medicine=world.Spawn("priest",1,site+new Vector2(13,-11));
            medicine.autoHeal=false;
            world.Fog.Reveal(1,foe.position,13);
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Order,player=1,order=OrderKind.Heal,
                actors=new[]{medicine.id},target=foe.id}).accepted);
            medicine.healingBlockedUntil=world.Time+2;
            Assert.IsFalse(world.Issue(Convert(villager)).accepted);
            Assert.IsTrue(world.Issue(Convert(foe)).accepted);
            Until(world,()=>priestess.orders.Peek().elapsed>1,60);
            world.ApplyDamage(priestess,7,DamageKind.Ranged,1,foe.id);
            world.Tick();
            Assert.AreEqual(0,priestess.orders.Peek().elapsed);
            Assert.AreEqual("Conversion interrupted by combat",priestess.status);
            Assert.AreEqual(1,foe.owner);
            Until(world,()=>priestess.orders.Peek().elapsed>2,80);

            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            var actor=restored.Get(priestess.id);
            var recruit=restored.Get(foe.id);
            var doctor=restored.Get(medicine.id);
            var previousPopulation=restored.Players.Select(player=>player.usedPopulation).ToArray();
            Assert.AreEqual(priestess.orders.Peek().elapsed,actor.orders.Peek().elapsed);
            Until(restored,()=>recruit.owner==0,55);
            Assert.AreEqual(foe.id,recruit.id);
            Assert.IsEmpty(recruit.orders);
            Assert.AreEqual(-1,recruit.fireAt);
            Assert.IsFalse(doctor.orders.Any(order=>order.kind==OrderKind.Heal&&order.target==foe.id));
            int cost=restored.PopulationCost(0,recruit.def);
            Assert.AreEqual(previousPopulation[0]+cost,restored.Players[0].usedPopulation);
            Assert.AreEqual(previousPopulation[1]-cost,restored.Players[1].usedPopulation);
            Assert.AreEqual(1,restored.Events.Count(e=>e.kind=="IncaConvertedUnit"&&e.target==foe.id));
            StringAssert.Contains("recharging",restored.Issue(Convert(other)).reason);
            Assert.DoesNotThrow(()=>World.Restore(restored.Rules,SnapshotCodec.Clone(restored.CaptureState())));
            var corrupt=SnapshotCodec.Clone(restored.CaptureState());
            corrupt.entities.Single(e=>e.state.id==priestess.id).state.incaConvertReadyAt=restored.Time+100;
            Assert.Throws<ArgumentException>(()=>World.Restore(restored.Rules,corrupt));

            GameCommand Convert(EntityState target)=>new GameCommand{kind=CommandKind.Order,order=OrderKind.Convert,actors=new[]{priestess.id},target=target.id};
        }

        [Test]
        public void TerraceHousesProduceOnlyWhenCompleteAndSwitchIndividuallyAfterShipments()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var owner=world.Players[0];
            owner.age=2;
            owner.shipmentTokens=2;
            owner.deck.Clear();
            owner.deck.AddRange(new[]{World.IncaGranariesCard,World.IncaTimberWorkshopsCard});
            int capacity=owner.populationCap;
            var first=world.Spawn(World.IncaHouse,0,new Vector2(29,39));
            var second=world.Spawn(World.IncaHouse,0,new Vector2(35,39));
            var foundation=world.Spawn(World.IncaHouse,0,new Vector2(41,39),false);
            Assert.AreEqual(capacity+28,owner.populationCap);
            Assert.AreEqual(0,world.IncaHouseRate(foundation));
            Assert.IsFalse(world.Issue(Supply(ResourceKind.Wood)).accepted);
            var stock=owner.resources;
            for(int i=0;i<100;i++)world.Tick();
            Assert.That(owner.resources.food-stock.food,Is.EqualTo(8.4f).Within(.02f));
            Assert.AreEqual(stock.wood,owner.resources.wood);

            Assert.IsTrue(world.Issue(Ship(World.IncaGranariesCard)).accepted);
            Assert.IsFalse(world.Issue(Ship(World.IncaTimberWorkshopsCard)).accepted);
            Until(world,()=>owner.technologies.Contains(World.IncaGranaries),500);
            Assert.AreEqual(.672f,world.IncaHouseRate(first));
            owner.age=4;
            Assert.IsTrue(world.Issue(Ship(World.IncaTimberWorkshopsCard)).accepted);
            Assert.IsFalse(world.Issue(Supply(ResourceKind.Wood)).accepted);
            Until(world,()=>owner.technologies.Contains(World.IncaTimberWorkshops),500);
            Assert.IsTrue(world.Issue(Supply(ResourceKind.Wood)).accepted);
            Assert.AreEqual(ResourceKind.Wood,World.IncaHouseResource(first));
            Assert.AreEqual(ResourceKind.Food,World.IncaHouseResource(second));

            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            stock=restored.Players[0].resources;
            for(int i=0;i<100;i++)restored.Tick();
            Assert.That(restored.Players[0].resources.food-stock.food,Is.EqualTo(6.72f).Within(.03f));
            Assert.That(restored.Players[0].resources.wood-stock.wood,Is.EqualTo(5).Within(.03f));
            restored.Remove(restored.Get(first.id),1);
            stock=restored.Players[0].resources;
            for(int i=0;i<100;i++)restored.Tick();
            Assert.AreEqual(stock.wood,restored.Players[0].resources.wood);
            Assert.IsTrue(restored.Events.Any(e=>e.kind=="TerraceFoodIncome"&&e.entity==first.id&&e.message=="Food"));
            Assert.IsTrue(restored.Events.Any(e=>e.kind=="TerraceWoodIncome"&&e.entity==first.id&&e.message=="Wood"));

            GameCommand Supply(ResourceKind resource)=>new GameCommand{kind=CommandKind.TradeMode,actors=new[]{first.id},index=(int)resource};
            GameCommand Ship(string card)=>new GameCommand{kind=CommandKind.Ship,item=card};
        }

        [Test]
        public void TerraceFestivalReservesFourWorkersAndWaitsForHousingAcrossRestore()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var owner=world.Players[0];
            owner.resources=new Cost(600,600,400);
            var first=world.Spawn(World.IncaHouse,0,new Vector2(29,39));
            var second=world.Spawn(World.IncaHouse,0,new Vector2(35,39));
            StringAssert.Contains("age 2",world.Issue(Festival(first)).reason);
            owner.age=2;
            int occupied=owner.populationCap-second.def.capacity-3;
            while(owner.usedPopulation<occupied)
            {
                int index=owner.usedPopulation;
                world.Spawn(world.WorkerDefinition(0).id,0,new Vector2(9+index%7,12+index/7));
            }
            int settlers=world.WorkerCountIncludingProduction(0);
            var stock=owner.resources;
            Assert.IsTrue(world.Issue(Festival(first)).accepted);
            Assert.AreEqual(4,owner.reservedPopulation);
            Assert.AreEqual(settlers+4,world.WorkerCountIncludingProduction(0));
            Assert.AreEqual(new Cost(360,420,240),owner.resources);
            Assert.IsFalse(world.Issue(Festival(second)).accepted);
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{first.id}}).accepted);
            Assert.AreEqual(stock,owner.resources);
            Assert.AreEqual(0,owner.reservedPopulation);
            Assert.IsTrue(world.Issue(Festival(first)).accepted);
            for(int i=0;i<150;i++)world.Tick();
            world.Remove(second,1);

            var corrupt=SnapshotCodec.Clone(world.CaptureState());
            corrupt.entities.Single(e=>e.state.id==first.id).queue.Single().population=0;
            StringAssert.Contains("Terrace Festival receipt",
                Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,corrupt)).Message);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            var producing=restored.Get(first.id);
            Until(restored,()=>producing.status=="Festival waiting for housing",400);
            Assert.AreEqual(settlers,restored.Entities.Count(e=>e.Alive&&e.owner==0&&e.Worker));
            Assert.AreEqual(4,restored.Players[0].reservedPopulation);
            var replacement=restored.Spawn(World.IncaHouse,0,new Vector2(36,40));
            Until(restored,()=>producing.queue.Count==0,100);
            Assert.AreEqual(settlers+4,restored.Entities.Count(e=>e.Alive&&e.owner==0&&e.Worker));
            Assert.AreEqual(0,restored.Players[0].reservedPopulation);
            Assert.AreEqual(4,restored.Events.Single(e=>e.kind=="IncaFestivalSettled").amount);
            Assert.IsFalse(restored.Issue(Festival(replacement)).accepted);

            GameCommand Festival(EntityState house)=>new GameCommand{kind=CommandKind.Research,actors=new[]{house.id},item=World.IncaTerraceFestival};
        }

        [Test]
        public void TerraceHouseLimitCountsFoundationsAndFreesARuinedSlot()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var owner=world.Players[0];
            owner.resources=new Cost(175,400,0);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var point=Enumerable.Range(7,5).Select(offset=>town.position+new Vector2(offset,6))
                .First(site=>world.CanBuild(0,World.IncaHouse,site)=="");
            for(int i=0;i<World.IncaHouseLimit;i++)
                world.Spawn(World.IncaHouse,0,new Vector2(8+i%4*5,52+i/4*5),i!=0);
            StringAssert.Contains("limit",world.CanBuild(0,World.IncaHouse,point));
            var excess=world.Spawn(World.IncaHouse,0,new Vector2(55,35));
            StringAssert.Contains("Terrace House ownership or limit",
                Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()))).Message);
            world.Remove(excess,1);
            world.Remove(world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaHouse&&!e.Complete),1);
            Assert.AreEqual("",world.CanBuild(0,World.IncaHouse,point));
        }

        [Test]
        public void LlamaAndSettlerStaffTheCourtAndCarryWorkAcrossRestore()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var owner=world.Players[0];
            var llama=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaLlama);
            var settlers=world.Entities.Where(e=>e.owner==0&&e.Worker).ToArray();
            var court=world.Spawn(World.IncaPlaza,0,new Vector2(28,39));
            var farm=world.Spawn("farm",0,new Vector2(21,40));
            Assert.IsFalse(world.Issue(Mode(IncaCeremonyMode.Timber)).accepted);
            owner.age=2;
            Assert.IsFalse(world.Issue(Mode(IncaCeremonyMode.Muster)).accepted);
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,target=court.id,
                actors=new[]{llama.id,settlers[0].id}}).accepted);
            Until(world,()=>world.IncaCeremonyRoster(court)==(1,1,0),380);
            Assert.AreEqual(0,world.LivestockFatteningRate(llama));
            Assert.IsFalse(world.CanGather(settlers[1],llama));
            Assert.IsTrue(world.Issue(Mode(IncaCeremonyMode.Timber)).accepted);
            float wood=owner.resources.wood;
            float meat=llama.remaining;
            for(int i=0;i<100;i++)world.Tick();
            Assert.That(owner.resources.wood-wood,Is.EqualTo(4f).Within(.02f));
            Assert.AreEqual(meat,llama.remaining);
            Assert.That(world.Events.Any(e=>e.kind=="IncaTimberIncome"&&e.message=="Wood"));

            owner.age=3;
            Assert.IsTrue(world.Issue(Mode(IncaCeremonyMode.Muster)).accepted);
            for(int i=0;i<240;i++)world.Tick();
            Assert.That(court.incaMusterWork,Is.EqualTo(30f).Within(.01f));
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            var courtAgain=restored.Get(court.id);
            var llamaAgain=restored.Get(llama.id);
            Assert.AreEqual(court.incaMusterWork,courtAgain.incaMusterWork);
            Assert.AreEqual((1,1,0),restored.IncaCeremonyRoster(courtAgain));
            Until(restored,()=>restored.Events.Any(e=>e.kind=="IncaMusterReady"),1800);
            Assert.AreEqual(1,restored.Entities.Count(e=>e.owner==0&&e.def.id==World.IncaGuard));
            Assert.IsTrue(restored.Issue(new GameCommand{kind=CommandKind.Ungarrison,actors=new[]{court.id}}).accepted);
            Assert.AreEqual(0,llamaAgain.garrisonedIn);
            Assert.IsTrue(restored.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Stop,actors=new[]{llama.id}}).accepted);
            llamaAgain.position=restored.Get(farm.id).position+Vector2.down*4;
            restored.Tick();
            Assert.AreEqual(1.4f,restored.LivestockFatteningRate(llamaAgain));
            Assert.Greater(llamaAgain.remaining,meat);

            GameCommand Mode(IncaCeremonyMode mode)=>new GameCommand{kind=CommandKind.IncaCeremony,index=(int)mode,actors=new[]{court.id}};
        }

        [Test]
        public void IncaFarmAndTerraceHerdUseTheSameLlamaLimit()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var owner=world.Players[0];
            owner.age=2;
            owner.shipmentTokens=1;
            owner.deck.Clear();
            owner.deck.Add(World.IncaTerraceHerd);
            owner.resources=new Cost(600,400,200);
            var farm=world.Spawn("farm",0,new Vector2(18,34));
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.IncaTerraceHerd}).accepted);
            var train=new GameCommand{kind=CommandKind.Train,item=World.IncaLlama,actors=new[]{farm.id}};
            for(int i=0;i<4;i++)Assert.IsTrue(world.Issue(train).accepted);
            StringAssert.Contains("limit",world.Issue(train).reason);
            Assert.AreEqual(300,owner.resources.food);
            Until(world,()=>farm.queue.Count==0&&owner.shipments.Count==0,1300);
            Assert.AreEqual(8,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.IncaLlama));
            var arrive=world.Events.Single(e=>e.kind=="ShipmentArrived");
            Assert.AreEqual(farm.id,arrive.entity);
            Assert.AreEqual(3,arrive.amount);
        }

        private static void Until(World world,Func<bool> end,int ticks)
        {
            for(int i=0;i<ticks&&!end();i++)world.Tick();
            Assert.IsTrue(end(),"Expected result by "+world.Time+" simulation seconds");
        }

        [Test]
        public void CompletedRoadShortensTheSameMarchAndObstaclesSeverIt()
        {
            var world=new World(Catalog.Load(),42,World.Inca,"france",5,MapTopology.Frontier);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var settler=world.Entities.First(e=>e.owner==0&&e.Worker);
            var player=world.Players[0];
            player.resources=new Cost(2000,1700,900);
            var site=FindSite(town.position,point=>Vector2.Distance(point,town.position)>=17);
            Assert.That(world.CanBuild(0,World.IncaTambo,site),Does.Contain("age 2"));
            player.age=2;
            var first=StartTambo(site);
            Assert.IsEmpty(world.IncaRoads,"A foundation must provide no road before it is complete");
            Finish(first);
            var road=world.IncaRoads.Single();
            Assert.AreEqual(1,world.IncaRoadLinkCount(first.id));

            var start=Vector2.Lerp(road.Start,road.End,.15f);
            var end=Vector2.Lerp(road.Start,road.End,.85f);
            var guard=world.Spawn(World.IncaGuard,0,start);
            var state=world.CaptureState();
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(state));
            Assert.AreEqual(road.Start,restored.IncaRoads.Single().Start);
            var restoredGuard=restored.Get(guard.id);
            var onRoad=March(restored,restoredGuard,start,end);
            restored=World.Restore(world.Rules,SnapshotCodec.Clone(state));
            restored.Remove(restored.Get(first.id),1);
            Assert.IsEmpty(restored.IncaRoads);
            var withoutRoad=March(restored,restored.Get(guard.id),start,end);
            Assert.Less(onRoad,withoutRoad*.90f);
            TestContext.WriteLine($"Inca road march {Vector2.Distance(start,end):F2} m: {onRoad:F2}s with road; {withoutRoad:F2}s after demolition");

            var midpoint=(road.Start+road.End)*.5f;
            var enemy=world.Spawn("pike",1,midpoint);
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(enemy));
            var blocker=world.Spawn("house",1,midpoint);
            Assert.IsEmpty(world.IncaRoads,"A building across the carriageway cuts the link");
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(guard));
            world.Remove(blocker,0);
            world.Remove(enemy,0);
            Assert.AreEqual(1.25f,world.IncaRoadSpeedFactor(guard));

            var secondSite=FindSite(first.position,point=>Vector2.Distance(point,town.position)>World.IncaRoadReach);
            var second=StartTambo(secondSite);
            Finish(second);
            Assert.AreEqual(2,world.IncaRoads.Count);
            Assert.AreEqual(2,world.IncaRoadLinkCount(first.id));
            Assert.AreEqual(1,world.IncaRoadLinkCount(second.id));
            Accept(world,new GameCommand{kind=CommandKind.Demolish,actors=new[]{first.id}});
            Assert.IsTrue(second.Alive);
            Assert.IsEmpty(world.IncaRoads);
            Assert.AreEqual(1,world.IncaRoadSpeedFactor(guard));

            Vector2 FindSite(Vector2 anchor,Func<Vector2,bool> allowed)
            {
                for(int radius=20;radius>=12;radius--)
                    for(int direction=0;direction<32;direction++)
                    {
                        float angle=direction*Mathf.PI/16;
                        var point=anchor+new Vector2(Mathf.Round(radius*Mathf.Cos(angle)),
                            Mathf.Round(radius*Mathf.Sin(angle)));
                        if(!allowed(point))continue;
                        world.Fog.Reveal(0,point,2);
                        int previousAge=player.age;
                        player.age=2;
                        var reason=world.CanBuild(0,World.IncaTambo,point);
                        player.age=previousAge;
                        if(reason=="")return point;
                    }
                throw new InvalidOperationException("No legal Tambo site near "+anchor);
            }

            EntityState StartTambo(Vector2 point)
            {
                var cost=world.EntityCost(0,world.Rules.Entity(World.IncaTambo));
                var before=player.resources;
                Accept(world,new GameCommand{kind=CommandKind.Build,item=World.IncaTambo,point=point,actors=new[]{settler.id}});
                Assert.AreEqual(before,player.resources+cost);
                return world.Entities.Last(e=>e.owner==0&&e.def.id==World.IncaTambo);
            }

            void Finish(EntityState building)
            {
                for(int tick=0;tick<850&&!building.Complete;tick++)world.Tick();
                Assert.IsTrue(building.Complete);
            }
        }

        [Test]
        public void StandardAiFromAgeOneBuildsARoadAndTrainsItsOwnInfantry()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,World.Haudenosaunee,5,MapTopology.Winding);
            var simulation=new MatchSimulation(world,new[]{0,1},"standard");
            float roadAt=-1,trainedAt=-1;
            int ledger=world.Events.Count;
            for(int step=0;step<7200&&(roadAt<0||trainedAt<0)&&simulation.Step();step++)
                for(;ledger<world.Events.Count;ledger++)
                {
                    var item=world.Events[ledger];
                    if(item.player!=0)continue;
                    if(roadAt<0&&item.kind=="BuildingComplete"&&world.Get(item.entity)?.def.id==World.IncaTambo&&
                        world.IncaRoadLinkCount(item.entity)>0)roadAt=item.time;
                    if(trainedAt<0&&item.kind=="UnitTrained"&&item.message is World.IncaGuard or World.IncaBowman)
                        trainedAt=item.time;
                }
            TestContext.WriteLine($"Winding standard AI at {world.Time:F1}s: road {roadAt:F1}s; paid infantry {trainedAt:F1}s");
            Assert.Greater(roadAt,0,"Standard AI never completed a linked waystation");
            Assert.Greater(trainedAt,0,"Standard AI never trained paid native infantry");
        }

        static float March(World world,EntityState unit,Vector2 start,Vector2 end)
        {
            Assert.AreEqual(start,unit.position);
            float initialTime=world.Time;
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,point=end,actors=new[]{unit.id}});
            for(int tick=0;tick<150&&Vector2.Distance(unit.position,end)>.65f;tick++)world.Tick();
            Assert.That(Vector2.Distance(unit.position,end),Is.LessThanOrEqualTo(.65f));
            return world.Time-initialTime;
        }

        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
    }
}
