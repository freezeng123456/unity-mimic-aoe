using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SomaliEconomyTests
    {
        internal static void RemoveSomaliRules(RuleCatalog rules)
        {
            HausaUniversityDistrictTests.RemoveDistrictRules(rules);
            rules.techs=rules.techs.Where(tech=>tech.id is not (World.BerberaSeaport or World.SomaliCoinage)).ToArray();
        }

        static World Opening(string map=MapTopology.River,RuleCatalog rules=null,string civilization=World.Ethiopian)
        {
            var world=new World(rules??Catalog.Load(),314159,civilization,"france",5,map);
            var player=world.Players[0];
            player.age=2;player.resources=new Cost(5000,5000,5000);
            world.AwardXp(0,3000,0,"Somali economy test");
            player.deck.Clear();player.deck.AddRange(new[]{"ethiopian_monastery_supplies_2",World.ShipInfluence700,"food_supply_2"});
            return world;
        }

        static EntityState Monastery(World world)
        {
            var mine=world.Entities.First(e=>e.def.id=="mine"&&world.IsVisible(0,e));
            var site=world.Spawn(World.MountainMonastery,0,mine.position);
            site.monasteryMine=mine.id;
            return site;
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static GameCommand Study(EntityState site,string item)=>new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=item};
        static World Reload(World world)=>World.Restore(world.Rules,world.CaptureState());
        static void Ship(World world,string item)=>Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item=item}));
        static int Boats(World world)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="fishing_boat");
        static GameCommand Trade(EntityState site,ResourceKind mode)=>new GameCommand{player=site.owner,
            kind=CommandKind.TradeMode,actors=new[]{site.id},index=(int)mode};

        [Test]
        public void BerberaBindsOnlyNewOrdersAndWaitsForHarborAndHousingAfterReload()
        {
            const string earlier="ethiopian_monastery_supplies_2";
            var world=Opening();var site=Monastery(world);var p=world.Players[0];
            p.influence=499;
            StringAssert.Contains("Somali Alliance",world.Issue(Study(site,World.BerberaSeaport)).reason);
            world.ApplyTechnology(0,World.SomaliCharter);
            StringAssert.Contains("500 Influence",world.Issue(Study(site,World.BerberaSeaport)).reason);
            p.influence=500;var ordinary=p.resources;
            Ship(world,earlier);
            Accept(world.Issue(Study(site,World.BerberaSeaport)));
            Assert.AreEqual(500,site.queue.Single().paidInfluence);
            Assert.AreEqual(ordinary,p.resources);
            world=Reload(world);p=world.Players[0];site=world.Get(site.id);
            world.Tick(world.Rules.Tech(World.BerberaSeaport).time+.1f);
            Assert.IsTrue(world.BerberaFishingBonus(0));
            Assert.IsFalse(p.shipments.Single().berberaFishingBoat);
            Assert.AreEqual(1,world.Entities.Count(e=>e.owner==0&&e.def.id==World.DockWagon));
            Assert.IsFalse(world.Issue(Study(site,World.BerberaSeaport)).accepted);
            Ship(world,World.ShipInfluence700);
            Ship(world,"food_supply_2");
            Assert.AreEqual(2,p.shipments.Count(job=>job.berberaFishingBoat));
            var replica=new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world,"berbera312","test",1,0,new LanQueueTracker().Capture(world)));
            Assert.AreEqual(2,replica.World.Players[0].shipments.Count(job=>job.berberaFishingBoat));
            world=Reload(world);p=world.Players[0];
            for(int i=0;i<3;i++)world.Tick(40);
            Assert.IsEmpty(p.shipments);
            Assert.AreEqual(700,world.Entities.Where(e=>e.owner==0&&e.def.id==World.InfluenceCrate).Sum(e=>e.remaining));
            Assert.AreEqual(0,Boats(world));
            Assert.AreEqual(2,p.rewards.Single().count);
            StringAssert.Contains("completed harbor",p.rewards.Single().waiting);
            world=Reload(world);p=world.Players[0];

            var port=world.Spawn("dock",0,new Vector2(55,28));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var unit=world.WorkerDefinition(0);
            EntityState last=null;
            for(int i=0;p.usedPopulation<p.populationCap;i++)
                last=world.Spawn(unit.id,0,town.position+new Vector2(-12-i%4*2,2*i/4));
            Assert.IsNotNull(last);
            world.Tick(.1f);
            StringAssert.Contains("population capacity",p.rewards.Single().waiting);
            world.Remove(last);world.Tick(.1f);
            Assert.AreEqual(1,Boats(world));
            Assert.AreEqual(1,p.rewards.Single().count);
            world.Remove(port);
            var lastWorker=world.Entities.Last(e=>e.Alive&&e.owner==0&&e.Worker);
            world.Remove(lastWorker);world.Tick(.1f);
            Assert.AreEqual(1,Boats(world));
            StringAssert.Contains("completed harbor",p.rewards.Single().waiting);
            world=Reload(world);p=world.Players[0];
            world.Spawn("dock",0,new Vector2(55,28));world.Tick(.1f);
            Assert.AreEqual(2,Boats(world));
            Assert.IsEmpty(p.rewards);
            Assert.IsTrue(world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id=="fishing_boat").All(e=>world.IsWater(e.position)));
        }

        [Test]
        public void DryMapsRejectBerberaAndOlderSomaliAlliesCanResearchCoinage()
        {
            var world=Opening(MapTopology.Frontier);
            world.Players[0].influence=1000;
            var site=Monastery(world);
            world.ApplyTechnology(0,World.EthiopianSomaliAlliance);
            StringAssert.Contains("water map",world.Issue(Study(site,World.BerberaSeaport)).reason);
            Accept(world.Issue(Study(site,World.SomaliCoinage)));
            Assert.AreEqual(550,world.Players[0].influence);
        }

        [Test]
        public void CoinageImprovesMineWhaleAndTradeDeliveriesWhileInfluenceRemainsSeparate()
        {
            var world=Opening(MapTopology.Estuary);var p=world.Players[0];
            world.ApplyTechnology(0,World.SomaliCharter);
            p.influence=450;
            var monastery=Monastery(world);
            var mine=world.MonasteryMine(monastery);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var whale=world.Entities.First(e=>e.def.id==World.HumpbackWhale);
            var fish=world.Entities.First(e=>e.def.id=="fish");
            var boat=world.Spawn("fishing_boat",0,fish.position);
            float mineRate=world.GatherRate(worker,mine),whaleRate=world.GatherRate(boat,whale),fishRate=world.GatherRate(boat,fish);
            var post=world.Spawn("trade_post",0,world.Get(world.TradeSockets[0].entity).position);
            Assert.IsFalse(world.Issue(Trade(post,ResourceKind.Influence)).accepted);
            Accept(world.Issue(Study(monastery,World.SomaliCoinage)));
            world.Tick(world.Rules.Tech(World.SomaliCoinage).time+.1f);
            Assert.AreEqual(mineRate*1.1f,world.GatherRate(worker,mine),.001f);
            Assert.AreEqual(whaleRate*1.1f,world.GatherRate(boat,whale),.001f);
            Assert.AreEqual(fishRate,world.GatherRate(boat,fish),.001f);
            int mark=world.Events.Count;
            var xp=WaitForDelivery(world,post,mark);
            Assert.AreEqual("XP",xp.message);
            Assert.AreEqual(world.Rules.landmarks.tradeXp*1.3f,xp.amount,.001f);
            Accept(world.Issue(new GameCommand{kind=CommandKind.UpgradeTradeRoute,actors=new[]{post.id},index=1}));
            world.Tick(World.TradeRouteUpgradeFor(1).seconds+.1f);
            Accept(world.Issue(Trade(post,ResourceKind.Wood)));
            var wood=WaitForDelivery(world,post,world.Events.Count);
            Assert.AreEqual(world.Rules.landmarks.tradeResources.wood*1.3f,wood.amount,.001f);
            Accept(world.Issue(Trade(post,ResourceKind.Influence)));
            world=Reload(world);post=world.Get(post.id);p=world.Players[0];
            Assert.AreEqual(ResourceKind.Influence,post.tradeMode);
            var ordinary=p.resources;float influence=p.influence;
            var delivery=WaitForDelivery(world,post,world.Events.Count);
            Assert.AreEqual("Influence",delivery.message);
            Assert.AreEqual(world.Rules.landmarks.tradeResources.coin*1.3f,p.influence-influence,.001f);
            Assert.AreEqual(ordinary,p.resources);
        }

        static SimEvent WaitForDelivery(World world,EntityState post,int mark)
        {
            for(int i=0;i<250;i++)
            {
                world.Tick(1);
                var delivery=world.Events.Skip(mark).FirstOrDefault(e=>e.kind=="TradeDelivery"&&e.entity==post.id);
                if(delivery!=null)return delivery;
            }
            Assert.Fail("Trade post did not receive a delivery");
            return null;
        }

        [Test]
        public void StagecoachOffersTradeInfluenceToHausaAndRejectsTheSameOrderFromFrance()
        {
            var world=Opening(MapTopology.Frontier,civilization:World.Hausa);
            var post=world.Spawn("trade_post",0,world.Get(world.TradeSockets[0].entity).position);
            var rival=world.Spawn("trade_post",1,world.Get(world.TradeSockets[1].entity).position);
            Assert.IsFalse(world.Issue(Trade(post,ResourceKind.Influence)).accepted);
            Accept(world.Issue(new GameCommand{kind=CommandKind.UpgradeTradeRoute,actors=new[]{post.id},index=1}));
            world.Tick(World.TradeRouteUpgradeFor(1).seconds+.1f);
            Assert.IsFalse(world.Issue(Trade(rival,ResourceKind.Influence)).accepted);
            Accept(world.Issue(Trade(post,ResourceKind.Influence)));
            var p=world.Players[0];float before=p.influence;
            var delivery=WaitForDelivery(world,post,world.Events.Count);
            Assert.AreEqual(world.Rules.landmarks.tradeResources.coin,delivery.amount,.001f);
            Assert.AreEqual(delivery.amount,p.influence-before,.001f);
        }

        [Test]
        public void A311ShipmentLoadsWithoutRetroactiveFishingCargo()
        {
            var rules=Catalog.Load();var prior=SnapshotCodec.Clone(rules);RemoveSomaliRules(prior);
            var world=Opening(rules:prior);
            world.ApplyTechnology(0,World.SomaliCharter);
            Ship(world,"ethiopian_monastery_supplies_2");
            world=World.Restore(rules,world.CaptureState());
            Assert.IsFalse(world.Players[0].shipments.Single().berberaFishingBoat);
            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.players[0].shipments[0].berberaFishingBoat=true;
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,forged));
        }

        [Test]
        public void CoastalAiUsesItsInfluenceReserveOnBerberaBeforeTheOtherSomaliUpgrades()
        {
            var world=Opening();var monastery=Monastery(world);var p=world.Players[0];
            p.resources=default;p.influence=800;
            world.ApplyTechnology(0,World.SomaliCharter);
            world.ApplyTechnology(0,World.EthiopianMiningHymns);
            var ai=new SkirmishAI(world,0);
            for(int i=0;i<50&&monastery.queue.Count==0;i++){ai.Tick(.1f);world.Tick(.1f);}
            Assert.AreEqual(World.BerberaSeaport,monastery.queue.Single().item);
            Assert.AreEqual(500,monastery.queue.Single().paidInfluence);
            Assert.AreEqual(300,p.influence,.1f);
        }
    }
}
