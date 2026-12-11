using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class RegionalRecruitmentTests
    {
        internal static void RemoveRegionalRules(RuleCatalog rules)
        {
            AfricanRecruitmentTests.RemoveAfricanRules(rules);
            rules.entities=rules.entities.Where(unit=>unit.id is not (World.AsianMonastery or World.NativeEmbassy or
                World.PassSpearman or World.PassHorseArcher or World.SeafarerFirelock or World.CapturedSiegeMortar)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id!=World.EmbassyArmsTrade).ToArray();
        }

        static World Open(string civilization,int age=2,string map=MapTopology.Frontier,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,civilization,"france",5,map);
            world.Players[0].age=age;
            world.Players[0].resources=new Cost(3500,3500,3500);
            return world;
        }

        static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");

        static World Restore(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static void Step(World world,Func<bool> complete,int limit)
        {
            for(int i=0;i<limit*10&&!complete();i++)world.Tick(.1f);
            Assert.IsTrue(complete(),"Timed out in "+limit+" simulation seconds");
        }

        [TestCase("chinese")]
        [TestCase("japanese")]
        [TestCase("indian")]
        public void MonasteryAccruesQuietExperienceInAgeOneAndOpensRegionalRecruitmentInAgeTwo(string civilization)
        {
            var world=Open(civilization,1);
            var player=world.Players[0];
            var town=Town(world);
            var monastery=world.Spawn(World.AsianMonastery,0,town.position+new Vector2(10,0));
            Assert.AreEqual(1,monastery.def.age);
            StringAssert.Contains("limit",world.CanBuild(0,World.AsianMonastery,town.position));
            var roster=world.ContractRoster(0).ToArray();
            CollectionAssert.AreEqual(new[]{World.PassSpearman,World.PassHorseArcher},roster.Take(2).Select(unit=>unit.id));
            StringAssert.Contains("age 2",world.ProductionReason(0,monastery,World.PassHorseArcher));
            float before=player.xp;
            world.Tick(10);
            Assert.AreEqual(before+7,player.xp,.001f);
            Assert.IsFalse(world.Events.Any(item=>item.kind=="Experience"&&item.entity==monastery.id));
            world=Restore(world);
            player=world.Players[0];monastery=world.Get(monastery.id);
            player.age=2;
            var unit=world.Rules.Entity(World.PassHorseArcher);float coin=player.resources.coin;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{monastery.id},item=unit.id}));
            Assert.AreEqual(coin-unit.cost.coin,player.resources.coin);
            world.Tick(unit.time+.1f);
            Assert.IsTrue(world.Entities.Any(e=>e.owner==0&&e.def.id==unit.id));
        }

        [Test]
        public void ItalianTradeAndRecruitmentAdvanceTogetherAndResumeFromThePreviousRelease()
        {
            var current=Catalog.Load();var prior=SnapshotCodec.Clone(current);RemoveRegionalRules(prior);
            var old=Open(World.Italian,rules:prior);
            var loggia=old.Spawn(World.ItalianLoggia,0,Town(old).position+new Vector2(9,4));
            Accept(old.Issue(new GameCommand{kind=CommandKind.ItalianTradeContract,actors=new[]{loggia.id},item="grain_cargo"}));
            old.Tick(7);
            Assert.IsEmpty(old.ContractRoster(0));

            var world=World.Restore(current,SnapshotCodec.Clone(old.CaptureState()));
            loggia=world.Get(loggia.id);
            Assert.AreEqual(7,loggia.queue.Single().elapsed,.001f);
            var unit=world.ContractRoster(0).First();
            Assert.AreEqual(World.RoadCarbineer,unit.id);
            float coins=world.Players[0].resources.coin;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{loggia.id},item=unit.id}));
            world.Tick(10);
            Assert.That(loggia.queue.Single(job=>job.kind=="Train").elapsed,Is.EqualTo(10).Within(.002f));
            Assert.That(loggia.queue.Single(job=>job.kind==World.ItalianContractJob).elapsed,Is.EqualTo(17).Within(.002f));
            world=Restore(world);
            world.Tick(31);
            Assert.IsTrue(world.Entities.Any(e=>e.owner==0&&e.def.id==unit.id));
            Assert.AreEqual(coins-unit.cost.coin+145,world.Players[0].resources.coin,.001f);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="ItalianContractDelivered"));
        }

        internal static NeutralAllianceState SecureTreaty(World world,out EntityState post,out EntityState contact)
        {
            var treaty=world.NeutralAllies.First();
            var anchor=world.Get(treaty.site);
            var definition=world.NeutralDefinition(treaty.id);
            post=world.Spawn("trade_post",0,anchor.position);
            contact=world.Spawn(world.WorkerDefinition(0).id,0,anchor.position+Vector2.right*4);
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{kind=CommandKind.NeutralAlliance,target=treaty.site}));
            world.Tick(definition.allianceSeconds+.1f);
            Assert.IsTrue(world.ActiveEmbassyTreaty(0,treaty));
            return treaty;
        }

        [Test]
        public void EmbassyRecruitsFarFromItsSettlementAndLosesThePaidJobWhenDestroyed()
        {
            var world=Open("france",3);
            var home=Town(world).position;
            StringAssert.Contains("alliance",world.CanBuild(0,World.NativeEmbassy,home+new Vector2(-11,0)));
            var treaty=SecureTreaty(world,out var post,out var contact);
            world.Remove(contact);
            Assert.IsTrue(world.MayFoundNativeEmbassy(0));
            var embassy=world.Spawn(World.NativeEmbassy,0,home+new Vector2(-11,0));
            var unit=world.Rules.Entity(world.NeutralDefinition(treaty.id).unit);
            Assert.IsNotEmpty(world.NeutralCommandReason(0,treaty.site,CommandKind.NeutralRecruit,unit.id));
            var request=new GameCommand{kind=CommandKind.NeutralRecruit,actors=new[]{embassy.id},target=treaty.site,item=unit.id};
            Accept(world.Issue(request));
            Assert.AreEqual(embassy.id,treaty.jobs.Single().receiver);
            Assert.IsFalse(world.Issue(request).accepted);

            var replica=new LanReplica(world.Rules);
            var tracker=new LanQueueTracker();
            replica.Install(LanProjection.Full(world,"embassy305","test",1,0,tracker.Capture(world)));
            Assert.AreEqual(embassy.id,replica.World.NeutralAt(treaty.site).jobs.Single().receiver);
            world=Restore(world);treaty=world.NeutralAt(treaty.site);embassy=world.Get(embassy.id);
            world.Tick(unit.time+.1f);
            var hired=world.Entities.Single(e=>e.owner==0&&e.def.id==unit.id);
            Assert.That(Vector2.Distance(hired.position,embassy.position),Is.LessThan(9f));
            Assert.That(Vector2.Distance(hired.position,post.position),Is.GreaterThan(10f));
            Accept(world.Issue(request));
            int reserved=world.Players[0].reservedPopulation;
            float coin=world.Players[0].resources.coin;
            world.Remove(embassy);
            Assert.AreEqual(reserved-unit.population,world.Players[0].reservedPopulation);
            Assert.IsEmpty(treaty.jobs);
            Assert.AreEqual(coin,world.Players[0].resources.coin);
            Assert.IsEmpty(Restore(world).NeutralAt(treaty.site).jobs);
        }

        [Test]
        public void NativeArmsTradeUnlocksLocalTroopsAndAnIndustrialMortar()
        {
            var world=Open(World.Inca);
            var player=world.Players[0];
            var town=Town(world);
            var site=world.Spawn(World.NativeEmbassy,0,town.position+new Vector2(9,3));
            Assert.IsTrue(world.MayFoundNativeEmbassy(0));
            StringAssert.Contains("Arms Trade",world.ProductionReason(0,site,World.RoadCarbineer));
            Assert.IsEmpty(world.ContractRoster(0));
            float coins=player.resources.coin;
            var research=world.Rules.Tech(World.EmbassyArmsTrade);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=research.id}));
            Assert.AreEqual(coins-700,player.resources.coin,.001f);
            world=Restore(world);site=world.Get(site.id);player=world.Players[0];
            world.Tick(research.time+.1f);
            CollectionAssert.AreEquivalent(new[]{World.RoadCarbineer,World.BorderRider,World.CapturedSiegeMortar},
                world.ContractRoster(0).Select(def=>def.id));
            Assert.AreEqual("",world.ProductionReason(0,site,World.RoadCarbineer));
            StringAssert.Contains("age 4",world.ProductionReason(0,site,World.CapturedSiegeMortar));
            player.age=4;
            world.Spawn(World.IncaHouse,0,town.position+new Vector2(10,-8));
            var mortar=world.Rules.Entity(World.CapturedSiegeMortar);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{site.id},item=mortar.id}));
            Step(world,()=>world.Entities.Any(e=>e.owner==0&&e.def.id==mortar.id),55);
            Assert.That(mortar.siegeRange,Is.GreaterThan(mortar.range));
        }
    }
}
