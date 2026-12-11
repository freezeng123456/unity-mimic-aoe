using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AfricanColonialAllianceTests
    {
        internal static void RemoveColonialRules(RuleCatalog rules)
        {
            SomaliEconomyTests.RemoveSomaliRules(rules);
            bool Added(string key)=>key.StartsWith("african_colonial_",StringComparison.Ordinal);
            rules.entities=rules.entities.Where(unit=>!Added(unit.id)).ToArray();
            rules.techs=rules.techs.Where(tech=>!Added(tech.id)).ToArray();
            rules.ageChoices=rules.ageChoices.Where(choice=>!Added(choice.id)).ToArray();
            rules.productionCharters=rules.productionCharters.Where(charter=>!Added(charter.technology)).ToArray();
        }

        static World Open(string civilization,RuleCatalog rules=null)=>new World(rules??Catalog.Load(),314159,civilization,"france",5,MapTopology.Frontier);
        static EntityState Town(World world)=>world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Advance(World world,string route)
        {
            var p=world.Players[0];
            p.resources=new Cost(5000,5000,5000);
            var town=Town(world);
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=route}));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
        }
        static string Choice(World world,string technology)=>world.AgeChoices(0,2).Single(choice=>choice.tech==technology).id;

        [TestCase(World.Hausa,World.HausaCharter,World.HausaBuilder,300,0,0)]
        [TestCase(World.Hausa,World.AkanCharter,World.EmbassyBuilder,0,300,0)]
        [TestCase(World.Hausa,World.BerberCharter,World.EmbassyBuilder,0,300,0)]
        [TestCase(World.Hausa,World.MoroccanCharter,World.MoroccanMosqueWagon,0,0,0)]
        [TestCase(World.Ethiopian,World.JesuitCharter,World.JesuitBuilder,0,0,400)]
        [TestCase(World.Ethiopian,World.PortugueseCharter,"",300,0,0)]
        [TestCase(World.Ethiopian,World.SomaliCharter,World.EmbassyBuilder,0,300,0)]
        public void ColonialAllianceGrantsTheAuthoredReward(string civ,string tech,string builder,int wood,int influence,int experience)
        {
            var world=Open(civ);
            Assert.AreEqual(civ==World.Hausa?6:5,world.AgeChoices(0,2).Count);
            float initialWood=world.Entities.Where(e=>e.owner==0&&e.def.id=="crate_wood").Sum(e=>e.remaining);
            Advance(world,Choice(world,tech));
            Assert.AreEqual(2,world.Players[0].age);
            Assert.IsTrue(world.Players[0].technologies.Contains(tech));
            Assert.AreEqual(builder==""?0:1,world.Entities.Count(e=>e.owner==0&&e.def.id==builder));
            Assert.AreEqual(initialWood+wood,world.Entities.Where(e=>e.owner==0&&e.def.id=="crate_wood").Sum(e=>e.remaining));
            var tokens=world.Entities.Where(e=>e.owner==0&&e.def.id==World.InfluenceCrate).ToArray();
            Assert.AreEqual(influence,tokens.Sum(e=>e.remaining));
            if(influence>0)CollectionAssert.AreEquivalent(new[]{100f,100f,100f},tokens.Select(e=>e.remaining));
            var experienceGrant=world.Events.Where(e=>e.kind=="Experience"&&e.message==world.Rules.Tech(tech).name).Sum(e=>e.amount);
            Assert.AreEqual(experience,experienceGrant);
            if(tech==World.MoroccanCharter)
                Assert.AreEqual(400,world.Entities.Where(e=>e.owner==0&&e.def.id==World.MoroccanBooks).Sum(e=>e.remaining));
            Assert.IsEmpty(world.Players[0].rewards);
            if(civ==World.Ethiopian)Assert.AreEqual(1,world.Entities.Count(e=>e.owner==0&&e.def.id==World.MountainMonasteryBuilder));
        }

        [TestCase(World.Hausa,World.AkanCharter,World.HausaPalace,World.HausaAkanMusketeer,"hausa_akan_alliance_3")]
        [TestCase(World.Hausa,World.BerberCharter,World.HausaPalace,World.HausaBerberCamel,"hausa_berber_alliance_3")]
        [TestCase(World.Ethiopian,World.PortugueseCharter,World.EthiopianPalace,World.EthiopianPortugueseMusketeer,"")]
        [TestCase(World.Ethiopian,World.SomaliCharter,World.EthiopianPalace,World.EthiopianSomaliJavelin,"ethiopian_somali_alliance_3")]
        public void AllianceOpensItsPalaceUnitInAgeTwoAndSurvivesSave(string civ,string tech,string palaceId,string unit,string duplicate)
        {
            var world=Open(civ);
            Advance(world,Choice(world,tech));
            var p=world.Players[0];p.influence=600;
            var palace=world.Spawn(palaceId,0,Town(world).position+new Vector2(15,4));
            var price=world.InfluenceCost(0,unit);
            var command=new GameCommand{kind=CommandKind.Train,actors=new[]{palace.id},item=unit};
            Accept(world.Issue(command));
            Assert.AreEqual(600-price,p.influence,.001f);
            world=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(price,world.Get(palace.id).queue.Single().paidInfluence);
            if(duplicate!="")
            {
                Assert.IsFalse(world.AgeChoices(0,3).Any(choice=>choice.id==duplicate));
                Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{Town(world).id},choice=duplicate}).accepted);
            }
        }

        [Test]
        public void AkanTokensFundARealUniversityUpgradeAndAnEmbassyMayBeBuiltBeforeASiteTreaty()
        {
            var world=Open(World.Hausa);
            Assert.IsFalse(world.MayFoundNativeEmbassy(0));
            Advance(world,Choice(world,World.AkanCharter));
            Assert.IsTrue(world.MayFoundNativeEmbassy(0));
            var p=world.Players[0];p.resources=default;
            var tokens=world.Entities.Where(e=>e.owner==0&&e.def.id==World.InfluenceCrate).ToArray();
            var workers=world.Entities.Where(e=>e.owner==0&&e.Worker).Take(tokens.Length).ToArray();
            for(int i=0;i<tokens.Length;i++)
                Accept(world.Issue(new GameCommand{kind=CommandKind.Order,actors=new[]{workers[i].id},order=OrderKind.Gather,
                    point=tokens[i].position,target=tokens[i].id}));
            for(int i=0;i<1800&&p.influence<300-.05f;i++)world.Tick(.1f);
            Assert.AreEqual(300,p.influence,.05f);
            Assert.AreEqual(default(Cost),p.resources);
            var university=world.Spawn(World.HausaUniversity,0,Town(world).position+new Vector2(13,2));
            p.resources=new Cost(84,1,2);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Research,actors=new[]{university.id},item=World.AkanPalmOil}));
            Assert.AreEqual(210,p.influence,.05f);
            world=World.Restore(world.Rules,world.CaptureState());world.Tick(5.1f);
            Assert.IsTrue(world.Players[0].technologies.Contains(World.AkanPalmOil));
            Assert.AreEqual(new Cost(0,43,44),world.Players[0].resources);
        }

        [Test]
        public void HausaBuilderIsDeployedByTheAiAndCompletesAFreeAnchoredUniversity()
        {
            var world=Open(World.Hausa);Advance(world,Choice(world,World.HausaCharter));
            world.Players[0].resources=default;
            var ai=new SkirmishAI(world,0);
            for(int i=0;i<65;i++){ai.Tick(.1f);world.Tick(.1f);}
            world=World.Restore(world.Rules,world.CaptureState());
            for(int i=0;i<560;i++)world.Tick(.1f);
            var university=world.Entities.Single(e=>e.owner==0&&e.def.id==World.HausaUniversity);
            Assert.IsTrue(university.Complete);
            Assert.IsTrue(world.HausaUniversityHasAnchor(0,university.position));
            Assert.AreEqual(default(Cost),university.paidConstruction);
        }

        [Test]
        public void PriorRulesSaveLoadsAndCanChooseANewAllianceOnItsNextAge()
        {
            var current=Catalog.Load();var prior=SnapshotCodec.Clone(current);RemoveColonialRules(prior);
            var world=Open(World.Ethiopian,prior);
            Assert.AreEqual(2,world.AgeChoices(0,2).Count);
            world=World.Restore(current,world.CaptureState());
            Advance(world,Choice(world,World.JesuitCharter));
            Assert.IsTrue(world.Players[0].technologies.Contains(World.JesuitCharter));
        }
    }
}
