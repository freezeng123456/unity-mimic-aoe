using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AfricanRecruitmentTests
    {
        internal static void RemoveAfricanRules(RuleCatalog rules)
        {
            MercenaryContractorTests.RemoveContractorRules(rules);
            rules.entities=rules.entities.Where(unit=>unit.id is not (World.DesertBowman or World.DuneGuard or
                World.DesertRider or World.SennarHorseman or World.LeviedGunner or World.RotaryCamel)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id!=World.ArabAlliance).ToArray();
            rules.ageChoices=rules.ageChoices.Where(choice=>choice.id!=World.ArabAllianceAge).ToArray();
            rules.Entity(World.HausaPalace).age=3;
            rules.Entity(World.EthiopianPalace).age=3;
        }

        static World Open(string first=World.Hausa,string second="france",int age=3,string map=MapTopology.Frontier,
            RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,first,second,5,map);
            foreach(var player in world.Players){player.age=age;player.resources=new Cost(7500,7500,7500);}
            return world;
        }

        static EntityState Town(World world,int owner=0)=>world.Entities.Single(e=>e.owner==owner&&e.def.id=="town");
        static World Restore(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static GameCommand Train(EntityState site,string id,int count=1)=>new GameCommand
        {player=site.owner,kind=CommandKind.Train,actors=new[]{site.id},item=id,count=count};

        [TestCase(World.Hausa,World.HausaPalace)]
        [TestCase(World.Ethiopian,World.EthiopianPalace)]
        public void PalaceAndTowerSeparateInfluenceFromCoinAndPreserveAPaidBatch(string civilization,string palaceId)
        {
            var world=Open(civilization,age:2);
            var state=world.Players[0];var town=Town(world);
            var palace=world.Spawn(palaceId,0,town.position+new Vector2(12,3));
            var tower=world.Spawn(World.AfricanWatchTower,0,town.position+new Vector2(-12,3));
            world.Spawn("house",0,town.position+new Vector2(1,-11));
            Assert.AreEqual(2,palace.def.age);
            StringAssert.Contains("Influence",world.Issue(Train(palace,World.LeviedGunner)).reason);
            Assert.IsFalse(world.Issue(Train(tower,World.LeviedGunner)).accepted);
            Assert.IsFalse(world.Issue(Train(palace,World.DesertRider)).accepted);
            state.influence=2500;
            var desert=world.Rules.Entity(World.DesertRider);var ordinary=state.resources;
            Accept(world.Issue(Train(tower,desert.id)));
            Assert.AreEqual(ordinary.coin-desert.cost.coin,state.resources.coin,.001f);
            Assert.AreEqual(2500,state.influence,.001f);
            var contract=world.ContractRoster(0).First(unit=>unit.age==3&&(unit.tags&Tags.Mercenary)!=0);
            StringAssert.Contains("age 3",world.Issue(Train(palace,contract.id)).reason);
            state.age=3;ordinary=state.resources;
            Accept(world.Issue(Train(palace,contract.id,2)));
            var quote=world.InfluenceCost(0,contract.id);
            Assert.AreEqual(contract.cost.coin,quote);
            Assert.AreEqual(ordinary,state.resources);
            Assert.AreEqual(quote*2,palace.queue.Single().paidInfluence);
            Assert.AreEqual(2500-quote*2,state.influence,.002f);

            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.entities.Single(e=>e.state.id==palace.id).queue[0].paidInfluence=0;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));
            var tracker=new LanQueueTracker();
            var replica=new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world,"african306","test",1,0,tracker.Capture(world)));
            Assert.AreEqual(quote*2,replica.World.Get(palace.id).queue.Single().paidInfluence);

            world=Restore(world);
            palace=world.Get(palace.id);state=world.Players[0];
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{palace.id},index=0}));
            Assert.AreEqual(2500,state.influence,.002f);
            Accept(world.Issue(Train(palace,contract.id,2)));
            world.Tick(contract.time+.1f);
            Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.def.id==contract.id));
            Assert.AreEqual(0,state.reservedPopulation);
        }

        [Test]
        public void NewRegionalOffersPreserveA305TavernOrderAndUseCoinOutsideAfrica()
        {
            var current=Catalog.Load();var old=SnapshotCodec.Clone(current);RemoveAfricanRules(old);
            var world=Open("france",World.Hausa,map:MapTopology.Sahel,rules:old);
            var tavern=world.Spawn(World.BritishTavern,0,Town(world).position+new Vector2(11,2));
            Accept(world.Issue(Train(tavern,World.RoadCarbineer)));
            world=World.Restore(current,SnapshotCodec.Clone(world.CaptureState()));
            tavern=world.Get(tavern.id);
            Assert.AreEqual(World.RoadCarbineer,tavern.queue.Single().item);
            CollectionAssert.IsSubsetOf(new[]{World.DesertBowman,World.DuneGuard,World.SennarHorseman},
                world.ContractRoster(0).Select(unit=>unit.id).ToArray());
            CollectionAssert.IsSubsetOf(new[]{World.LeviedGunner,World.SennarHorseman},
                world.ContractRoster(1).Select(unit=>unit.id).ToArray());
            float before=world.Players[0].resources.coin;
            Accept(world.Issue(Train(tavern,World.SennarHorseman)));
            Assert.AreEqual(0,tavern.queue[1].paidInfluence);
            Assert.AreEqual(before-current.Entity(World.SennarHorseman).cost.coin,world.Players[0].resources.coin,.001f);
        }

        [Test]
        public void AfricanTreatyRecruitmentAndResearchSpendInfluenceAtTheEmbassyAndPost()
        {
            var world=Open(World.Hausa);var state=world.Players[0];
            var treaty=RegionalRecruitmentTests.SecureTreaty(world,out var post,out var contact);
            var embassy=world.Spawn(World.NativeEmbassy,0,Town(world).position+new Vector2(-11,0));
            var offers=world.NeutralDefinition(treaty.id);var unit=world.Rules.Entity(offers.unit);
            var command=new GameCommand{kind=CommandKind.NeutralRecruit,actors=new[]{embassy.id},target=treaty.site,item=unit.id};
            StringAssert.Contains("Influence",world.Issue(command).reason);
            state.influence=500;
            var normal=state.resources;int quote=world.SettlementInfluenceCost(0,unit.cost);
            Accept(world.Issue(command));
            Assert.AreEqual(quote,treaty.jobs.Single().paidInfluence);
            Assert.AreEqual(normal,state.resources);
            Assert.AreEqual(500-quote,state.influence,.001f);
            world=Restore(world);state=world.Players[0];treaty=world.NeutralAt(treaty.site);
            world.Tick(unit.time+.1f);
            Assert.AreEqual(embassy.id,world.Events.Last(e=>e.kind=="HausaInfluencePaid").entity);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id==unit.id));

            var technology=world.Rules.Tech(offers.tech);
            float before=state.influence;
            Accept(world.Issue(new GameCommand{kind=CommandKind.NeutralResearch,item=technology.id,target=treaty.site}));
            int research=world.SettlementInfluenceCost(0,technology.cost);
            Assert.AreEqual(research,treaty.jobs.Single().paidInfluence);
            Assert.AreEqual(before-research,state.influence,.001f);
            Assert.AreEqual(normal,state.resources);
            world.Tick(technology.time+.1f);
            Assert.IsTrue(state.technologies.Contains(technology.id));
        }

        [Test]
        public void ImperialArabAllianceDeliversFourRotaryCamelsAndUnlocksPaidPalaceReplacements()
        {
            var world=Open(World.Ethiopian,age:4);var state=world.Players[0];
            var town=Town(world);
            var palace=world.Spawn(World.EthiopianPalace,0,town.position+new Vector2(12,4));
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(-12,5*i-9));
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(World.RotaryCamel)));
            Assert.IsNotEmpty(world.ProductionReason(0,palace,World.RotaryCamel));
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=World.ArabAllianceAge}));
            world=Restore(world);town=world.Get(town.id);palace=world.Get(palace.id);
            world.Tick(town.queue.Single().duration+.2f);
            for(int i=0;i<10;i++)world.Tick(.1f);
            state=world.Players[0];state.influence=900;
            Assert.AreEqual(5,state.age);
            Assert.IsTrue(state.technologies.Contains(World.ArabAlliance));
            Assert.AreEqual(4,world.Entities.Count(e=>e.owner==0&&e.def.id==World.RotaryCamel));
            Accept(world.Issue(Train(palace,World.RotaryCamel)));
            Assert.AreEqual(450,state.influence,.001f);
            Assert.AreEqual(450,palace.queue.Single().paidInfluence);
            world=Restore(world);world.Tick(world.Rules.Entity(World.RotaryCamel).time+.2f);
            Assert.AreEqual(5,world.Entities.Count(e=>e.owner==0&&e.def.id==World.RotaryCamel));
        }
    }
}
