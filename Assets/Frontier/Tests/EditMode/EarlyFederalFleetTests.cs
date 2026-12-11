using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class EarlyFederalFleetTests
    {
        internal static void RemoveEarlyFleet(RuleCatalog rules)
        {
            MexicanCoastalShipmentTests.RemoveCoastalRules(rules);
            rules.entities=rules.entities.Where(unit=>unit.id is not (World.FederalSloop or World.HumpbackWhale)).ToArray();
            rules.cards=rules.cards.Where(card=>card.id!=World.FederalSloopsCard).ToArray();
        }

        static World Open(string civilization=World.UnitedStates,string map=MapTopology.River,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,civilization,"france",5,map);
            var owner=world.Players[0];
            owner.age=2;
            owner.resources=new Cost(4200,4200,4200);
            world.AwardXp(0,3000,0,"Early federal fleet test");
            for(int i=0;i<3;i++)world.Spawn("house",0,Town(world).position+new Vector2(-9,-12+i*7));
            return world;
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static void SetCard(World world)
        {
            var deck=world.Players[0].deck;
            deck.Clear();deck.Add(World.FederalSloopsCard);
        }

        static CommandResult Ship(World world)=>
            world.Issue(new GameCommand { kind=CommandKind.Ship,item=World.FederalSloopsCard });

        static CommandResult Train(World world,EntityState dock,int owner=0)=>
            world.Issue(new GameCommand{kind=CommandKind.Train,player=owner,item=World.FederalSloop,actors=new[]{dock.id}});

        static CommandResult Broadside(World world,EntityState ship,EntityState target)=>
            world.Issue(new GameCommand{kind=CommandKind.SloopBroadside,actors=new[]{ship.id},target=target.id});

        [TestCase(World.UnitedStates)]
        [TestCase(World.Mexico)]
        public void FiveSloopsMayBeCommittedAcrossDockQueuesAndTheTwoShipCard(string civilization)
        {
            var world=Open(civilization);
            var p=world.Players[0];
            SetCard(world);
            Assert.IsFalse(Ship(world).accepted);
            var dock=world.Spawn("dock",0,new Vector2(55,28));
            var second=world.Spawn("dock",0,new Vector2(55,61));
            var port=world.Spawn("dock",1,new Vector2(73,28));
            world.Players[1].age=2;
            Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules,"france",world.Rules.Card(World.FederalSloopsCard)));
            StringAssert.Contains("Civilization",Train(world,port,1).reason);
            p.age=1;
            StringAssert.Contains("age 2",Train(world,dock).reason);
            p.age=2;
            for(int i=0;i<4;i++)Accept(Train(world,dock));
            Assert.AreEqual(new Cost(0,200,200),dock.queue[0].paid);
            StringAssert.Contains("limit",Ship(world).reason);
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{dock.id},index=3}));
            var tokens=p.shipmentTokens;
            Accept(Ship(world));
            Assert.AreEqual(tokens-1,p.shipmentTokens);
            Assert.AreEqual(6,world.ShipmentPopulation(0,world.Rules.Card(World.FederalSloopsCard)));
            StringAssert.Contains("limit",Train(world,second).reason);
            world=Reload(world);
            world.Tick(world.Rules.Card(World.FederalSloopsCard).travel+.1f);
            var ships=world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id==World.FederalSloop).ToArray();
            Assert.AreEqual(2,ships.Length);
            Assert.IsTrue(ships.All(ship=>world.IsWater(ship.position)&&ship.def.transportCapacity==12));
            StringAssert.Contains("limit",Train(world,world.Get(second.id)).reason);
        }

        [Test]
        public void SloopBroadsideFiresThreeChargedShotsAndSurvivesAnInFlightSave()
        {
            var world=Open();
            var ship=world.Spawn(World.FederalSloop,0,new Vector2(64,23));
            var target=world.Spawn("fishing_boat",1,new Vector2(64,36.7f));
            var tower=world.Spawn("tower",1,new Vector2(73,23));
            var artillery=world.Spawn("cannon",1,new Vector2(73,24));
            world.Fog.Tick(world.Entities);
            Assert.IsFalse(Broadside(world,ship,tower).accepted);
            Assert.AreEqual(0,ship.sloopBroadsideReadyAt);
            Accept(Broadside(world,ship,target));
            Assert.AreEqual(3,world.Projectiles.Count(p=>p.source==ship.id&&p.target==target.id));
            Assert.AreEqual(3,world.Projectiles.Select(p=>p.start).Distinct().Count());
            Assert.IsTrue(world.Projectiles.All(p=>p.kind==DamageKind.Siege&&p.damage==p.baseDamage*2));
            Assert.IsFalse(Broadside(world,ship,artillery).accepted);
            world=Reload(world);
            world.Tick(1);
            ship=world.Get(ship.id);target=world.Get(target.id);artillery=world.Get(artillery.id);
            Assert.AreEqual(world.MaxHp(target)-102,target.hp,.01f);
            Assert.Greater(world.SloopBroadsideRemaining(ship),50);
            world.Tick(World.SloopBroadsideCooldown);
            if(!artillery.Alive)artillery=world.Spawn("cannon",1,new Vector2(73,24));
            world.Fog.Tick(world.Entities);
            var existing=world.Projectiles.ToArray();
            Accept(Broadside(world,ship,artillery));
            var salvo=world.Projectiles.Except(existing).ToArray();
            Assert.AreEqual(3,salvo.Length);
            Assert.IsTrue(salvo.All(p=>p.damage==17));
        }

        [Test]
        public void EstuaryWhaleKeepsItsStockAndOnlyFourNearbyVesselsGatherCoin()
        {
            var world=Open(map:MapTopology.Estuary);
            var whales=world.Entities.Where(e=>e.def.id==World.HumpbackWhale).ToArray();
            Assert.AreEqual(2,whales.Length);
            Assert.IsTrue(whales.All(e=>world.IsWater(e.position)&&world.Layout.SignedBankDistance(e.position)<-7));
            Assert.IsFalse(Open().Entities.Any(e=>e.def.id==World.HumpbackWhale));
            var whale=whales[0];
            var boats=new List<EntityState>();
            for(int i=0;i<5;i++)
            {
                float angle=i*Mathf.PI*2/5;
                var point=whale.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*2.8f;
                boats.Add(world.Spawn(i==0?World.FederalSloop:"fishing_boat",0,point));
            }
            world.Fog.Tick(world.Entities);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            Assert.IsFalse(world.CanGather(worker,whale));
            Assert.IsTrue(boats.All(e=>world.CanGather(e,whale)));
            float stock=whale.remaining;
            foreach(var boat in boats)
                Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{boat.id},target=whale.id}));
            for(int i=0;i<30;i++)world.Tick(.1f);
            Assert.IsTrue(boats.Take(4).All(b=>b.work.kind==WorkKind.Gather&&b.work.resource==ResourceKind.Coin));
            Assert.AreEqual("Waiting for a whale fishing position",boats[4].status);
            Assert.AreEqual(stock,whale.remaining);
            Assert.Greater(world.Players[0].gathered.coin,4);
            Assert.IsTrue(world.TryGatherSiteNear(0,whale.position,out var charted));
            Assert.AreEqual(whale.id,charted.id);
            world.Remove(boats[0]);
            world=Reload(world);
            for(int i=0;i<20;i++)world.Tick(.1f);
            Assert.AreEqual(ResourceKind.Coin,world.Get(boats[4].id).work.resource);
            Assert.AreEqual(stock,world.Get(whale.id).remaining);
        }

        [Test]
        public void FishingPlannerKeepsFoodAndWhaleCoinSeparateAndDocksRallyToWhales()
        {
            var world=Open();
            var whale=world.Spawn(World.HumpbackWhale,-1,new Vector2(64,31));
            var dock=world.Spawn("dock",0,new Vector2(55,25));
            var boat=world.Spawn("fishing_boat",0,new Vector2(64,28));
            world.Fog.Tick(world.Entities);
            var planner=new AiWaterInvestment084(world,0);
            Assert.AreEqual(whale,planner.NearestWhale(boat,new List<EntityState>()));
            var food=planner.NearestFish(boat,new List<EntityState>(),out _,out _);
            Assert.IsNotNull(food);
            Assert.AreEqual(ResourceKind.Food,food.def.resource);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Rally,actors=new[]{dock.id},target=whale.id}));
            Assert.AreEqual(ResourceKind.Coin,dock.rallyResource);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{dock.id},item="fishing_boat"}));
            world.Tick(25.1f);
            var newBoat=world.Entities.Single(e=>e.owner==0&&e.def.id=="fishing_boat"&&e.id!=boat.id);
            Assert.AreEqual(whale.id,newBoat.orders.Peek().target);
        }

        [Test]
        public void SloopFerriesTheSameSoldierAcrossTheRiverAfterAColdLoad()
        {
            var world=Open();
            var ship=world.Spawn(World.FederalSloop,0,new Vector2(64,28));
            float radius=world.Rules.Entity(World.AmericanRegular).radius;
            Assert.IsTrue(world.TryTransportShore(ship,new Vector2(55,28),radius,out var start,out _));
            var unit=world.Spawn(World.AmericanRegular,0,world.Navigation.NearestWalkable(start+Vector2.left*4,radius));
            world.Fog.Reveal(0,ship.position,30);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Embark,actors=new[]{unit.id},target=ship.id,point=start}));
            for(int i=0;i<420&&unit.garrisonedIn!=ship.id;i++)world.Tick(.1f);
            Assert.AreEqual(ship.id,unit.garrisonedIn);
            world=Reload(world);
            ship=world.Get(ship.id);
            unit=world.Get(unit.id);
            Assert.IsTrue(world.TryTransportShore(ship,new Vector2(73,28),radius,out var opposite,out _));
            world.Fog.Reveal(0,opposite,20);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Disembark,actors=new[]{ship.id},point=opposite}));
            for(int i=0;i<480&&unit.garrisonedIn!=0;i++)world.Tick(.1f);
            Assert.AreEqual(0,unit.garrisonedIn);
            Assert.AreEqual(world.Layout.LandRegion(opposite),world.Layout.LandRegion(unit.position));
            Assert.IsFalse(world.IsWater(unit.position));
            Assert.IsTrue(world.IsWater(ship.position));
        }

        [Test]
        public void PreviousFleetSavesCanLoadAndUseSloops()
        {
            var rules=Catalog.Load();
            var old=SnapshotCodec.Clone(rules);
            RemoveEarlyFleet(old);
            var historicalEstuary=Open(map:MapTopology.Estuary,rules:old);
            var restored=World.Restore(rules,SnapshotCodec.Clone(historicalEstuary.CaptureState()));
            Assert.IsFalse(restored.Entities.Any(e=>e.def.id==World.HumpbackWhale));
            var world=Open(rules:old);
            var dock=world.Spawn("dock",0,new Vector2(55,28));
            world=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            Accept(Train(world,world.Get(dock.id)));
        }
    }
}
