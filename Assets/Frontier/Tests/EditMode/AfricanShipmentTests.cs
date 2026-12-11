using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AfricanShipmentTests
    {
        internal static void RemoveAfricanShipmentRules(RuleCatalog rules)
        {
            AfricanColonialAllianceTests.RemoveColonialRules(rules);
            rules.entities=rules.entities.Where(unit=>unit.id!=World.MountainMonasteryBuilder).ToArray();
            rules.entities=rules.entities.Where(unit=>!World.IsAfricanShipmentAsset(unit.id)).ToArray();
            rules.cards=rules.cards.Where(card=>!World.IsAfricanShipmentCard(card.id)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id!=World.LoyalWarriors).ToArray();
        }

        static World Open(string civilization,int age,string[] deck,RuleCatalog rules=null,string map=MapTopology.Frontier)
        {
            var world=new World(rules??Catalog.Load(),314159,civilization,"france",5,map);
            var p=world.Players[0];p.age=age;p.resources=new Cost(9000,9000,9000);
            p.deck.Clear();p.deck.AddRange(deck);
            world.AwardXp(0,2800,0,"African shipment test");
            var point=world.OpeningTownPosition(0);
            for(int i=0;i<7;i++)world.Spawn("house",0,point+new Vector2(-15-i/4*5,i%4*5-8));
            return world;
        }

        static CommandResult Ship(World world,string id)=>world.Issue(new GameCommand{kind=CommandKind.Ship,item=id});
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Arrive(World world,string id)=>world.Tick(world.Rules.Card(id).travel+.2f);
        static World Restore(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        static int Cows(World world)=>world.Entities.Count(unit=>unit.Alive&&unit.owner==0&&unit.def.id==World.HausaZebu);

        [Test]
        public void PaidCardsAndTokensAreAvailableToTheCorrectCivilizationsAndPresets()
        {
            var rules=Catalog.Load();
            Assert.AreEqual(13,rules.cards.Count(card=>World.IsAfricanShipmentCard(card.id)));
            Assert.AreEqual(8,rules.cards.Count(card=>World.IsAfricanShipmentCard(card.id)&&World.IsPaidMercenaryShipment(card)));
            var african=new[]{World.Hausa,World.Ethiopian};
            CollectionAssert.AreEquivalent(african,rules.civs.Where(civ=>DeckLibrary.CardAllowed(rules,civ.id,
                rules.Card(World.ShipCannoneers))).Select(civ=>civ.id));
            foreach(string civilization in african)
            {
                var deck=DeckLibrary.Preset(rules,civilization,"military");
                Assert.Contains(World.ShipCannoneers,deck);
                Assert.Contains(World.ShipInfluence700,deck);
            }
            Assert.IsFalse(DeckLibrary.CardAllowed(rules,World.Ethiopian,rules.Card(World.ShipKanuriGuards)));
            Assert.IsFalse(DeckLibrary.CardAllowed(rules,World.Ethiopian,rules.Card(World.ShipTwoXebecs)));
        }

        [TestCase(World.Hausa)]
        [TestCase(World.Ethiopian)]
        public void SennarShipmentUsesInfluenceAndSurvivesSaveAndLanBeforeDelivery(string civilization)
        {
            var world=Open(civilization,3,new[]{World.ShipSennarHorsemen});
            var p=world.Players[0];p.influence=999;var stock=p.resources;int tokens=p.shipmentTokens;
            StringAssert.Contains("1000 Influence",world.ShipmentReason(0,World.ShipSennarHorsemen));
            Assert.IsFalse(Ship(world,World.ShipSennarHorsemen).accepted);
            Assert.AreEqual(tokens,p.shipmentTokens);
            p.influence=1200;
            Accept(Ship(world,World.ShipSennarHorsemen));
            Assert.AreEqual(stock,p.resources);
            Assert.AreEqual(200,p.influence,.001f);
            Assert.AreEqual(tokens-1,p.shipmentTokens);
            Assert.AreEqual(1000,p.shipments.Single().paidInfluence);
            Assert.AreEqual(civilization==World.Hausa,p.shipments.Single().hausaCattle);
            Assert.IsFalse(Ship(world,World.ShipSennarHorsemen).accepted);
            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.players[0].shipments[0].paidInfluence=850;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));
            var tracker=new LanQueueTracker();var replica=new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world,"influence309","test",1,0,tracker.Capture(world)));
            Assert.AreEqual(1000,replica.World.Players[0].shipments.Single().paidInfluence);
            int herd=Cows(world);
            world=Restore(world);Arrive(world,World.ShipSennarHorsemen);
            Assert.AreEqual(5,world.Entities.Count(unit=>unit.owner==0&&unit.def.id==World.SennarHorseman));
            Assert.AreEqual(herd+(civilization==World.Hausa?1:0),Cows(world));
            Assert.IsEmpty(world.Players[0].shipments);
        }

        [Test]
        public void LoyalWarriorsReduceNewQuotesAndPreservePreviouslyPaidOrders()
        {
            var world=Open(World.Hausa,4,new[]{World.ShipLoyalWarriors,World.ShipCannoneers,World.ShipSennarHorsemen});
            var p=world.Players[0];p.influence=3200;
            var town=world.OpeningTownPosition(0);
            var palace=world.Spawn(World.HausaPalace,0,town+new Vector2(13,9));
            var tower=world.Spawn(World.AfricanWatchTower,0,town+new Vector2(13,-7));
            var recruit=world.ContractRoster(0).First(unit=>unit.age==4&&(unit.tags&Tags.Mercenary)!=0);
            var irregular=world.Rules.Entity(World.DesertRider);
            int originalPrice=world.InfluenceCost(0,recruit.id);
            var originalIrregular=world.UnitCost(0,irregular);
            int originalNative=world.SettlementInfluenceCost(0,new Cost(80,40,50),true);
            GameCommand Train(EntityState source,string unit)=>new GameCommand{kind=CommandKind.Train,actors=new[]{source.id},item=unit};
            Accept(world.Issue(Train(palace,recruit.id)));
            Accept(Ship(world,World.ShipLoyalWarriors));
            Accept(Ship(world,World.ShipCannoneers));
            Assert.AreEqual(1000,p.shipments[1].paidInfluence);
            Assert.IsFalse(world.HasLoyalWarriors(0));
            Arrive(world,World.ShipLoyalWarriors);
            Assert.IsTrue(world.HasLoyalWarriors(0));
            Assert.AreEqual(1000,p.shipments.Single().paidInfluence);
            Assert.AreEqual(originalPrice,palace.queue.Single().paidInfluence);
            Assert.AreEqual((originalPrice*85+50)/100,world.InfluenceCost(0,recruit.id));
            Assert.AreEqual(Mathf.RoundToInt(originalIrregular.food*.85f),world.UnitCost(0,irregular).food);
            Assert.AreEqual(Mathf.RoundToInt(originalIrregular.coin*.85f),world.UnitCost(0,irregular).coin);
            Assert.Less(world.SettlementInfluenceCost(0,new Cost(80,40,50),true),originalNative);
            Assert.AreEqual(originalNative,world.SettlementInfluenceCost(0,new Cost(80,40,50)));
            Accept(world.Issue(Train(tower,irregular.id)));
            Accept(Ship(world,World.ShipSennarHorsemen));
            Assert.AreEqual(850,p.shipments.Last().paidInfluence);
            var restored=Restore(world);
            Assert.AreEqual(850,restored.Players[0].shipments.Last().paidInfluence);
            Assert.AreEqual(world.UnitCost(0,irregular),restored.Get(tower.id).queue.Single().paid);
            var treaty=RegionalRecruitmentTests.SecureTreaty(restored,out _,out _);
            var ally=restored.Rules.Entity(restored.NeutralDefinition(treaty.id).unit);
            int allyPrice=restored.SettlementInfluenceCost(0,ally.cost,true);
            Accept(restored.Issue(new GameCommand{kind=CommandKind.NeutralRecruit,target=treaty.site,item=ally.id}));
            Assert.AreEqual(allyPrice,Restore(restored).NeutralAt(treaty.site).jobs.Single().paidInfluence);
        }

        [Test]
        public void TokensNeedWorkersCreditOnlyInfluenceAndAreCollectedByTheAi()
        {
            var world=Open(World.Ethiopian,2,new[]{World.ShipInfluence700});
            var p=world.Players[0];p.influence=0;var stock=p.resources;
            Accept(Ship(world,World.ShipInfluence700));
            Arrive(world,World.ShipInfluence700);
            var crates=world.Entities.Where(unit=>unit.owner==0&&unit.def.id==World.InfluenceCrate).ToArray();
            CollectionAssert.AreEquivalent(new[]{500f,100f,100f},crates.Select(x=>x.remaining));
            Assert.AreEqual(0,p.influence);
            var enemy=world.Entities.First(unit=>unit.Worker&&unit.owner==1);
            foreach(var crate in crates)world.Fog.Reveal(1,crate.position,5);
            Assert.IsFalse(world.CanGather(enemy,crates[0]));
            var workers=world.Entities.Where(unit=>unit.Worker&&unit.owner==0).Take(1).ToList();
            new AiWorkforce(world,0).Assign(workers,new Cost(1000,1000,1000),new List<EntityState>());
            Assert.IsTrue(workers.Any(worker=>worker.orders.Count>0&&crates.Any(crate=>crate.id==worker.orders.Peek().target)));
            for(int i=0;i<1600&&crates.Any(crate=>crate.Alive);i++)world.Tick(.1f);
            Assert.AreEqual(700,p.influence,.05f);
            Assert.AreEqual(stock,p.resources);
            Assert.IsFalse(crates.Any(crate=>crate.Alive));
        }

        [Test]
        public void HausaXebecsRequireAHarborAndDeliverTheirCattleOnLand()
        {
            var world=Open(World.Hausa,4,new[]{World.ShipTwoXebecs},map:MapTopology.River);
            var p=world.Players[0];p.influence=700;
            var startingTokens=p.shipmentTokens;
            StringAssert.Contains("harbor",world.ShipmentReason(0,World.ShipTwoXebecs));
            Assert.IsFalse(Ship(world,World.ShipTwoXebecs).accepted);
            Assert.AreEqual(700,p.influence);
            Assert.AreEqual(startingTokens,p.shipmentTokens);
            world.Spawn("dock",0,new Vector2(55,28));
            int herd=Cows(world);
            Accept(Ship(world,World.ShipTwoXebecs));
            Assert.AreEqual(500,p.shipments.Single().paidInfluence);
            Arrive(world,World.ShipTwoXebecs);
            var fleet=world.Entities.Where(unit=>unit.owner==0&&unit.def.id==World.Xebec).ToArray();
            Assert.AreEqual(2,fleet.Length);
            Assert.IsTrue(fleet.All(ship=>world.IsWater(ship.position)));
            Assert.AreEqual(herd+1,Cows(world));
            Assert.IsTrue(world.Entities.Where(unit=>unit.owner==0&&unit.def.id==World.HausaZebu).All(cow=>!world.IsWater(cow.position)));
        }

        [Test]
        public void A308HausaOrderKeepsItsOriginalCargoAfterMigration()
        {
            var current=Catalog.Load();var old=SnapshotCodec.Clone(current);RemoveAfricanShipmentRules(old);
            var world=Open(World.Hausa,3,new[]{"hausa_kano_timber_1","hausa_millet_1"},rules:old);
            Accept(Ship(world,"hausa_kano_timber_1"));
            Assert.IsFalse(world.Players[0].shipments.Single().hausaCattle);
            int herd=Cows(world);
            world=World.Restore(current,SnapshotCodec.Clone(world.CaptureState()));
            Arrive(world,"hausa_kano_timber_1");
            Assert.AreEqual(herd,Cows(world));
            Accept(Ship(world,"hausa_millet_1"));
            Assert.IsTrue(world.Players[0].shipments.Single().hausaCattle);
            Arrive(world,"hausa_millet_1");
            Assert.AreEqual(herd+1,Cows(world));
        }

        [Test]
        public void AiReservesPalaceInfluenceBeforePayingForAnOverseasCompany()
        {
            var world=Open(World.Hausa,3,new[]{World.ShipCannoneers});
            var p=world.Players[0];p.resources=new Cost();p.influence=1080;
            world.Spawn(World.HausaPalace,0,world.OpeningTownPosition(0)+new Vector2(12,7));
            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);
            Assert.IsEmpty(p.shipments);
            p.influence=1600;
            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);
            Assert.AreEqual(World.ShipCannoneers,p.shipments.Single().card);
            Assert.AreEqual(1000,p.shipments.Single().paidInfluence);
            Assert.GreaterOrEqual(p.influence,90);
        }
    }
}
