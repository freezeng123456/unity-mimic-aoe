using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FulaniAllianceTests
    {
        internal static void RemoveFulaniRules(RuleCatalog rules)
        {
            AkanAllianceTests.UsePreviousCatalog(rules);
            if(rules.Tech(World.FulaniCharter)==null)return;
            rules.entities=rules.entities.Where(e=>e.id!=World.FulaniGoat).ToArray();
            var archer=rules.Entity(World.FulaniArcher);
            archer.damage=13;archer.range=15;archer.period=2.15f;archer.siegeRange=0;
            archer.description="Fast-firing light archer that punishes heavy infantry and ranged cavalry. Protect it from charging cavalry.";
            rules.techs=rules.techs.Where(t=>t.id is not (World.FulaniCharter or World.FulaniMigrations or World.GerewolFestival)).ToArray();
            rules.ageChoices=rules.ageChoices.Where(c=>c.tech!=World.FulaniCharter).ToArray();
            rules.ageChoices.Single(c=>c.id=="hausa_fulani_alliance_2").name="Fulani Alliance";
        }

        [TestCase(3,7)]
        [TestCase(4,9)]
        [TestCase(5,18)]
        public void FulaniDeliversTheAuthoredHerdAndCanOnlyBeChosenOnce(int age,int count)
        {
            var world=Opening(age-1);
            var p=world.Players[0];
            Assert.IsFalse(world.HasFulaniAlliance(0));
            Advance(world,age);
            Assert.AreEqual(age,p.age);
            Assert.IsTrue(world.HasFulaniAlliance(0));
            var herd=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==World.FulaniGoat).ToArray();
            Assert.AreEqual(count,herd.Length);
            Assert.IsTrue(herd.All(e=>e.remaining>=120&&e.remaining<121&&world.Navigation.IsWalkable(e.position,e.def.radius)));
            Assert.AreEqual(count,world.Events.Single(e=>e.kind=="FulaniHerdArrived").amount);
            Assert.IsFalse(world.AgeChoices(0,5).Any(choice=>choice.tech==World.FulaniCharter));
            Assert.IsTrue(Reload(world).HasFulaniAlliance(0));
        }

        [Test]
        public void ABlockedHerdRetainsItsPendingRewardThroughReload()
        {
            var world=Opening(2);
            var home=Town(world).position;
            var navigation=world.Navigation.CaptureState();
            world.Navigation.SetBlocked(home,14,true);
            Advance(world,3);
            Assert.That(world.Players[0].rewards.Single().waiting,Does.Contain("clear land receiver"));
            Assert.IsFalse(world.Entities.Any(e=>e.def.id==World.FulaniGoat));

            world=Reload(world);
            Assert.AreEqual(7,world.Players[0].rewards.Single().count);
            world.Navigation.RestoreState(navigation);
            world.Tick(.1f);
            Assert.AreEqual(7,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.FulaniGoat));
            Assert.IsEmpty(world.Players[0].rewards);
            world.Tick(2);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="FulaniHerdArrived"));
        }

        [Test]
        public void TrainedGoatsFattenEarnInfluenceAndCanEitherBeSoldOrHarvested()
        {
            var world=Opening(2);
            var town=Town(world);
            var market=world.Spawn(World.HausaMarket,0,town.position+new Vector2(11,4));
            Assert.IsNotEmpty(world.ProductionReason(0,market,World.FulaniGoat));
            Advance(world,3);
            var p=world.Players[0];var wallet=p.resources;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{market.id},item=World.FulaniGoat}));
            Assert.AreEqual(100,wallet.food-p.resources.food);
            world=Reload(world);p=world.Players[0];market=world.Get(market.id);
            world.Tick(10.1f);
            var newborn=world.Entities.Last(e=>e.Alive&&e.owner==0&&e.def.id==World.FulaniGoat);
            Assert.AreEqual(50,newborn.remaining,.01f);
            float influence=p.influence;
            for(int i=0;i<180&&newborn.remaining<=50;i++)world.Tick(.1f);
            Assert.Greater(newborn.remaining,50,newborn.status);
            Assert.Greater(world.HausaCattleInfluenceRate(newborn),0);
            Assert.Greater(p.influence,influence);
            var oldest=world.HausaCattleForSale(0,market,World.FulaniGoat);
            Assert.AreNotEqual(oldest.id,newborn.id);
            int proceeds=world.HausaCattleSaleValue(oldest,true);
            var sale=new GameCommand{kind=CommandKind.HausaSellCattle,actors=new[]{market.id},index=1,target=oldest.id};
            Accept(world.Issue(sale));
            Assert.AreEqual(wallet.wood+proceeds,p.resources.wood);
            Assert.IsFalse(world.Issue(sale).accepted);

            var archer=world.Spawn(World.FulaniArcher,0,newborn.position+new Vector2(1.5f,0));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{archer.id},target=newborn.id}));
            for(int i=0;i<90&&!newborn.livestockHarvesting;i++)world.Tick(.1f);
            Assert.IsTrue(newborn.livestockHarvesting,archer.status);
            Assert.AreNotEqual(newborn,world.HausaCattleForSale(0,market,World.FulaniGoat));
            Assert.AreEqual(0,world.HausaCattleInfluenceRate(newborn));
            Assert.Greater(p.gathered.food,0);
        }

        [Test]
        public void MigrationsUnlocksWoodcuttingAndACommittedLongRangeShot()
        {
            var world=Opening(3);
            world.ApplyTechnology(0,World.FulaniCharter);
            var home=Town(world).position;
            var archer=world.Spawn(World.FulaniArcher,0,home+new Vector2(-5,10));
            var tree=world.Spawn("tree",-1,archer.position+new Vector2(2,0));
            var university=world.Spawn(World.HausaUniversity,0,home+new Vector2(11,4));
            world.Fog.Tick(world.Entities);
            Assert.IsFalse(world.CanGather(archer,tree));
            float vision=world.VisionRange(archer);
            Assert.AreEqual(17,world.RangedRange(archer));
            world.Players[0].influence=1000;
            Study(world,university,World.FulaniMigrations);
            Assert.AreEqual(1000,university.queue.Single().paidInfluence);
            world.Tick(30.1f);
            Assert.AreEqual(vision+2,world.VisionRange(archer));
            Assert.AreEqual(21,world.RangedRange(archer));

            Assert.IsTrue(world.CanGather(archer,tree));
            Assert.AreEqual(.125f,world.GatherRate(archer,tree),.001f);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{archer.id},target=tree.id}));
            for(int i=0;i<90&&world.Players[0].gathered.wood<=0;i++)world.Tick(.1f);
            Assert.Greater(world.Players[0].gathered.wood,0,archer.status);
            var enemy=world.Spawn("villager",1,archer.position+new Vector2(20,0));
            world.Fog.Reveal(0,enemy.position,4);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{archer.id},target=enemy.id}));
            for(int i=0;i<8&&!archer.fulaniLongShot;i++)world.Tick(.1f);
            Assert.IsTrue(archer.fulaniLongShot,archer.status);
            Assert.AreEqual(3,archer.attackReadyAt-world.Time,.01f);
            world=Reload(world);
            Assert.IsTrue(world.Get(archer.id).fulaniLongShot);
            for(int i=0;i<20&&!world.Events.Any(e=>e.kind=="Fire"&&e.entity==archer.id);i++)world.Tick(.1f);
            Assert.AreEqual(13,world.Events.First(e=>e.kind=="Fire"&&e.entity==archer.id).amount,.001f);
        }

        [Test]
        public void FestivalChangesTheBountyOfCompletedLandVillagerTraining()
        {
            var world=Opening(3);
            world.ApplyTechnology(0,World.FulaniCharter);
            var p=world.Players[0];
            var town=Town(world);
            var university=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(11,4));
            Accept(world.Issue(new GameCommand{kind=CommandKind.HausaUniversityMode,actors=new[]{university.id},index=1}));
            p.influence=100;
            Study(world,university,World.GerewolFestival);
            world.Tick(5.1f);
            Assert.AreEqual(25,p.influence,.001f);
            var worker=world.WorkerDefinition(0);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item=worker.id}));
            Assert.AreEqual(25,p.influence,.001f);
            world.Tick(worker.time+.1f);
            Assert.AreEqual(25+worker.trainXp,p.influence,.001f);
            Assert.AreEqual(worker.trainXp,world.Events.Single(e=>e.kind=="GerewolInfluence").amount);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="Experience"&&e.message=="Unit trained"));
        }

        [Test]
        public void PreviousCatalogLoadsWithoutRetrofittingACharterToTheBowGuard()
        {
            var current=Catalog.Load();var prior=SnapshotCodec.Clone(current);
            RemoveFulaniRules(prior);
            var world=Opening(1,prior);
            Advance(world,2);
            Assert.AreEqual(4,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.FulaniArcher));
            var loaded=World.Restore(current,world.CaptureState());
            Assert.IsFalse(loaded.HasFulaniAlliance(0));
            Advance(loaded,3);
            Assert.IsTrue(loaded.HasFulaniAlliance(0));
        }

        static void Advance(World world,int age)
        {
            var town=Town(world);
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice="hausa_fulani_alliance_"+age}));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<4;i++)world.Tick(.1f);
        }
        static World Opening(int age,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
            var p=world.Players[0];p.age=age;p.resources=new Cost(8000,8000,8000);p.influence=0;
            return world;
        }
        static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        static World Reload(World world)=>World.Restore(world.Rules,world.CaptureState());
        static void Study(World world,EntityState campus,string item)
            =>Accept(world.Issue(new GameCommand{kind=CommandKind.Research,actors=new[]{campus.id},item=item}));
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
