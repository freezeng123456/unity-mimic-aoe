using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class MercenaryContractorTests
    {
        internal static void RemoveContractorRules(RuleCatalog rules)
        {
            MercenaryShipmentTests.RemoveShipmentRules(rules);
            var additions=rules.ageChoices.Where(choice=>choice.name=="Mercenary Contractor").ToArray();
            var technologies=additions.Select(choice=>choice.tech).ToHashSet();
            rules.entities=rules.entities.Where(unit=>!World.IsCharteredCompany(unit.id)).ToArray();
            rules.ageChoices=rules.ageChoices.Except(additions).ToArray();
            rules.techs=rules.techs.Where(tech=>!technologies.Contains(tech.id)).ToArray();
            rules.productionCharters=rules.productionCharters.Where(charter=>!technologies.Contains(charter.technology)).ToArray();
        }

        static World Open(string civilization,int age=2,int seed=314159,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),seed,civilization,"ottoman",5,MapTopology.Frontier);
            world.Players[0].age=age;
            world.Players[0].resources=new Cost(10000,10000,10000);
            var point=Town(world).position;
            for(int i=0;i<4;i++)world.Spawn("house",0,point+new Vector2(-12,5*i-9));
            return world;
        }

        static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        static World Restore(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        static GameCommand Train(EntityState site,string item)=>new GameCommand
            {kind=CommandKind.Train,actors=new[]{site.id},item=item};
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Advance(World world,AgeChoiceDef choice)
        {
            var town=Town(world);
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=choice.id}));
            world.Tick(town.queue.Single().duration+.2f);
            for(int i=0;i<10;i++)world.Tick(.1f);
            Assert.AreEqual(choice.age,world.Players[0].age);
            Assert.IsTrue(world.Players[0].technologies.Contains(choice.tech));
        }

        [TestCase("coast",World.ForestRifleman,World.Harquebusier,"tavern","tavern",3,3)]
        [TestCase("river",World.ContractFusilier,World.Elmetto,"tavern","tavern",3,4)]
        [TestCase("france",World.MountedRifleman,World.RoyalHorseman,"tavern","tavern",4,4)]
        [TestCase("ottoman",World.BarbaryCorsair,World.Mameluke,"tavern","tavern",3,4)]
        [TestCase(World.Portuguese,World.Ronin,World.ContractBombard,"tavern","tavern",3,4)]
        [TestCase(World.Swedish,World.ForestRifleman,World.CarpathianDragoon,"barracks","stable",3,3)]
        [TestCase(World.Italian,World.MountedRifleman,World.RoyalHorseman,World.ItalianLoggia,World.ItalianLoggia,4,4)]
        [TestCase("malta",World.ArmoredPistoleer,World.ContractCannoneer,"tavern","tavern",3,3)]
        [TestCase(World.Poland,World.ContractFusilier,World.Gallowglass,"tavern","tavern",3,3)]
        public void FortressRouteSignsTheCivilizationsTwoCompanies(string civilization,string first,string second,
            string firstSource,string secondSource,int firstAge,int secondAge)
        {
            var world=Open(civilization);
            var choice=world.AgeChoices(0,3).Single(route=>route.tech==World.FortressMercenaryContract(civilization));
            var publicRoster=world.ContractRoster(0).Select(unit=>unit.id).ToArray();
            var point=Town(world).position;
            var site=world.Spawn(firstSource,0,point+new Vector2(12,8));
            var other=firstSource==secondSource?site:world.Spawn(secondSource,0,point+new Vector2(12,-8));
            Assert.IsFalse(world.Issue(Train(site,first)).accepted);
            Assert.IsFalse(world.Issue(Train(other,second)).accepted);

            Advance(world,choice);
            var after=world.ContractRoster(0).Select(unit=>unit.id).ToArray();
            CollectionAssert.IsSubsetOf(publicRoster,after);
            Assert.AreEqual(after.Length,after.Distinct().Count());
            foreach(var row in new[]{(site,first,firstAge),(other,second,secondAge)})
            {
                var unit=world.Rules.Entity(row.Item2);
                Assert.IsTrue(world.EntityAvailable(0,unit));
                Assert.AreEqual(row.Item3,world.MinimumTrainingAge(0,unit,row.Item1.def.id));
                Assert.IsTrue(world.ContractRoster(0,row.Item1.def.id).Any(offer=>offer.id==unit.id));
                if(row.Item3==4)StringAssert.Contains("age 4",world.ProductionReason(0,row.Item1,unit.id));
            }
            int delivered=civilization is "france" or World.Italian?1:0;
            Assert.AreEqual(delivered,world.Entities.Count(e=>e.owner==0&&e.def.id==World.MountedRifleman));
        }

        [Test]
        public void SwedishBarracksHonorLicenseAndRejectAnUnlistedTavernQueue()
        {
            var rules=Catalog.Load();
            World world=null;
            for(int seed=0;seed<20;seed++)
            {
                world=Open(World.Swedish,seed:seed,rules:rules);
                if(!world.ContractRoster(0).Any(unit=>unit.id==World.ForestRifleman))break;
            }
            Assert.IsFalse(world.ContractRoster(0).Any(unit=>unit.id==World.ForestRifleman));
            var point=Town(world).position;
            var barracks=world.Spawn("barracks",0,point+new Vector2(12,8));
            var tavern=world.Spawn(World.BritishTavern,0,point+new Vector2(12,-8));
            var choice=world.AgeChoices(0,3).Single(route=>route.tech==World.FortressMercenaryContract(World.Swedish));
            Advance(world,choice);
            Assert.IsFalse(world.Issue(Train(tavern,World.ForestRifleman)).accepted);
            var unit=rules.Entity(World.ForestRifleman);
            float coin=world.Players[0].resources.coin;
            Accept(world.Issue(Train(barracks,unit.id)));
            Assert.AreEqual(coin-unit.cost.coin,world.Players[0].resources.coin);
            Assert.AreEqual(unit.population,world.Players[0].reservedPopulation);

            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.entities.Single(row=>row.state.id==tavern.id).queue=forged.entities.Single(row=>row.state.id==barracks.id).queue;
            forged.entities.Single(row=>row.state.id==barracks.id).queue=Array.Empty<ProductionJob>();
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,forged));
            var tracker=new LanQueueTracker();
            var replica=new LanReplica(rules);
            replica.Install(LanProjection.Full(world,"contractor307","test",1,0,tracker.Capture(world)));
            Assert.AreEqual(unit.id,replica.World.Get(barracks.id).queue.Single().item);
            world=Restore(world);
            world.Tick(unit.time+.1f);
            Assert.AreEqual(1,world.Entities.Count(e=>e.owner==0&&e.def.id==unit.id));
            Assert.AreEqual(0,world.Players[0].reservedPopulation);
        }

        [Test]
        public void ImperialRouteBuffsMercenariesByTierWithoutOpeningPaidRoyalHorsemen()
        {
            var world=Open("coast",4);
            var point=Town(world).position;
            var tavern=world.Spawn(World.BritishTavern,0,point+new Vector2(13,0));
            var units=new[]{world.Spawn(World.ForestRifleman,0,point+new Vector2(6,7)),
                world.Spawn(World.RhineFieldGun,0,point+new Vector2(7,-7)),
                world.Spawn(World.RoadCarbineer,0,point+new Vector2(6,0))};
            var baseline=units.Select(unit=>(world.MaxHp(unit),world.Attack(unit))).ToArray();
            foreach(var unit in units)unit.hp*=.4f;
            var choice=world.AgeChoices(0,5).Single(route=>route.tech==World.ImperialMercenaryContract);
            Advance(world,choice);
            var expected=new[]{1.5f,1.35f,1f};
            for(int i=0;i<units.Length;i++)
            {
                Assert.AreEqual(baseline[i].Item1*expected[i],world.MaxHp(units[i]),.002f);
                Assert.AreEqual(baseline[i].Item1*expected[i]*.4f,units[i].hp,.002f);
                Assert.AreEqual(baseline[i].Item2*expected[i],world.Attack(units[i]),.002f);
            }
            var royal=world.Entities.Where(e=>e.owner==0&&e.def.id==World.RoyalHorseman).ToArray();
            Assert.AreEqual(2,royal.Length);
            Assert.AreEqual(royal[0].def.hp*1.35f,royal[0].hp,.002f);
            Assert.IsFalse(world.Issue(Train(tavern,World.RoyalHorseman)).accepted);
            var restored=Restore(world);
            Assert.AreEqual(royal[0].hp,restored.Get(royal[0].id).hp,.002f);
        }

        [Test]
        public void FrenchAdvancePreservesThePaidRouteAndWaitsUntilIndustrialForReplacements()
        {
            var world=Open("france");
            var town=Town(world);
            var tavern=world.Spawn(World.BritishTavern,0,town.position+new Vector2(12,4));
            var route=world.AgeChoices(0,3).Single(choice=>choice.tech==World.FortressMercenaryContract("france"));
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=route.id}));
            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.entities.Single(row=>row.state.id==town.id).queue[0].paid.coin-=1;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));
            world=Restore(world);
            town=world.Get(town.id);tavern=world.Get(tavern.id);
            world.Tick(town.queue.Single().duration+.2f);
            world.Tick(.1f);
            Assert.AreEqual(1,world.Entities.Count(e=>e.owner==0&&e.def.id==World.MountedRifleman));
            StringAssert.Contains("age 4",world.Issue(Train(tavern,World.MountedRifleman)).reason);

            var industrial=world.AgeChoices(0,4).First();
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=industrial.id}));
            world.Tick(town.queue.Single().duration+.2f);
            var rifleman=world.Rules.Entity(World.MountedRifleman);
            float coin=world.Players[0].resources.coin;
            Accept(world.Issue(Train(tavern,rifleman.id)));
            Assert.AreEqual(coin-rifleman.cost.coin,world.Players[0].resources.coin);
            world=Restore(world);
            world.Tick(rifleman.time+.1f);
            Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.def.id==rifleman.id));
        }

        [Test]
        public void ImperialRouteMembershipAnd306SaveCompatibility()
        {
            var rules=Catalog.Load();
            CollectionAssert.AreEquivalent(new[]{"coast","river","france","ottoman","portuguese","swedish","italian",
                "malta","poland","german","russia","spanish","denmark"},rules.ageChoices.Where(route=>
                    route.age==5&&route.tech==World.ImperialMercenaryContract).Select(route=>route.civilization));
            var old=SnapshotCodec.Clone(rules);RemoveContractorRules(old);
            var world=Open("france",3,rules:old);
            var tavern=world.Spawn(World.BritishTavern,0,Town(world).position+new Vector2(12,4));
            var recruit=world.ContractRoster(0).First(unit=>unit.age==3);
            Accept(world.Issue(Train(tavern,recruit.id)));
            var restored=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual(recruit.id,restored.Get(tavern.id).queue.Single().item);
            CollectionAssert.AreEqual(world.ContractRoster(0).Select(unit=>unit.id),restored.ContractRoster(0).Select(unit=>unit.id));
        }

        [Test]
        public void AiSelectsFortressContractWithATavernAndEnoughCoinForRecruits()
        {
            var world=Open("coast");
            var ai=new AiAgePlan(world,0);
            string option=world.AgeChoices(0,3).Single(route=>route.tech==World.FortressMercenaryContract("coast")).id;
            Assert.AreNotEqual(option,ai.ChooseBranch(false));
            world.Spawn(World.BritishTavern,0,Town(world).position+new Vector2(12,4));
            Assert.AreEqual(option,ai.ChooseBranch(false));
            world.Players[0].resources=world.AgeCommitmentCost(0,3);
            Assert.AreNotEqual(option,ai.ChooseBranch(false));
        }
    }
}
