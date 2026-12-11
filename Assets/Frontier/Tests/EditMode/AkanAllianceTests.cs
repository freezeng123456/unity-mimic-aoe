using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AkanAllianceTests
    {
        [TestCase(3,6)]
        [TestCase(4,8)]
        [TestCase(5,16)]
        public void LateAllianceDeliversAnEmbassyBuilderAndItsFullInfantryReward(int age,int count)
        {
            var world=Opening(age-1);
            var town=Town(world);
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},
                choice="hausa_akan_alliance_"+age}));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<6;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasAkanAlliance(0));
            Assert.AreEqual(count,Count(world,World.HausaAkanMusketeer));
            Assert.AreEqual(1,Count(world,World.EmbassyBuilder));
            Assert.IsFalse(world.AgeChoices(0,5).Any(choice=>choice.tech==World.HausaAkanAlliance));
            world=Reload(world);
            Assert.AreEqual(count,Count(world,World.HausaAkanMusketeer));
        }

        [TestCase(World.AkanCharter,2)]
        [TestCase(World.HausaAkanAlliance,3)]
        public void PalaceAndNativeEmbassyUseTheSameInfluencePrice(string charter,int age)
        {
            var world=Opening(age);
            var center=Town(world).position;
            var palace=world.Spawn(World.HausaPalace,0,center+new Vector2(10,3));
            var embassy=world.Spawn(World.NativeEmbassy,0,center+new Vector2(-8,5));
            Assert.IsFalse(Train(world,embassy).accepted);
            world.ApplyTechnology(0,charter);
            Assert.AreEqual(age,world.MinimumTrainingAge(0,world.Rules.Entity(World.HausaAkanMusketeer),embassy.def.id));
            Accept(Train(world,palace));Accept(Train(world,embassy));
            Assert.AreEqual(750,world.Players[0].influence);
            world=Reload(world);
            world.Tick(27.1f);
            Assert.AreEqual(2,Count(world,World.HausaAkanMusketeer));
        }

        [Test]
        public void GoldResearchUsesOneProspectorAndOpensAWorkingMineAfterReload()
        {
            var world=Opening(2);
            var university=University(world);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var mine=world.Entities.First(e=>e.def.id=="mine");
            var p=world.Players[0];
            Assert.IsFalse(Study(world,university,World.AkanGoldEconomy).accepted);
            world.ApplyTechnology(0,World.AkanCharter);
            float baseline=world.GatherRate(worker,mine);
            Accept(Study(world,university,World.AkanGoldEconomy));
            Assert.AreEqual(415,p.influence);
            world=Reload(world);
            world.Tick(30.1f);world.Tick(.1f);
            Assert.AreEqual(baseline*1.1f,world.GatherRate(world.Get(worker.id),world.Get(mine.id)),.001f);
            Assert.IsFalse(Study(world,world.Get(university.id),World.AkanGoldEconomy).accepted);
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.AkanProspector);
            var town=Town(world);
            Assert.IsFalse(world.Issue(Build(wagon,town.position)).accepted);
            Vector2 site=ClearMineSite(world,wagon);
            var stock=world.Players[0].resources;
            Assert.IsFalse(world.Issue(Build(world.Get(worker.id),site)).accepted);
            Accept(world.Issue(Build(wagon,site)));
            Assert.AreEqual(stock,world.Players[0].resources);
            world=Reload(world);
            for(int i=0;i<280&&world.Get(wagon.id).Alive;i++)world.Tick(.1f);
            Assert.IsFalse(world.Get(wagon.id).Alive,world.Get(wagon.id).status);
            var seam=world.Entities.Single(e=>e.prospectedMine&&e.Alive);
            Assert.AreEqual(-1,seam.owner);
            Assert.AreEqual(site,seam.position);
            Assert.AreEqual(5000,seam.remaining);
            var miner=world.Spawn(world.WorkerDefinition(0).id,0,seam.position+new Vector2(1.6f,0));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{miner.id},
                point=seam.position,target=seam.id}));
            for(int i=0;i<22;i++)world.Tick(.1f);
            Assert.Less(seam.remaining,5000);
            Assert.AreEqual(seam.remaining,Reload(world).Get(seam.id).remaining);
        }

        [Test]
        public void PalmOilUsesTheFoodBalanceAtCompletionAndOnlyConvertsOnce()
        {
            var world=Opening(2);
            world.ApplyTechnology(0,World.AkanCharter);
            var university=University(world);
            world.Players[0].resources=new Cost(200,30,50);
            Accept(Study(world,university,World.AkanPalmOil));
            Assert.AreEqual(910,world.Players[0].influence);
            world.Tick(2);
            world=Reload(world);
            world.Players[0].resources.food=321;
            world.Tick(3.1f);
            var balance=new Cost(0,190.5f,210.5f);
            Assert.AreEqual(balance,world.Players[0].resources);
            var receipt=world.Events.Single(e=>e.kind=="AkanPalmOilExports");
            Assert.AreEqual(new Cost(-321,160.5f,160.5f),receipt.economy.actualDelta);
            world=Reload(world);
            Assert.IsFalse(Study(world,world.Get(university.id),World.AkanPalmOil).accepted);
            world.Tick(5.1f);
            Assert.AreEqual(balance,world.Players[0].resources);
        }

        [Test]
        public void SharedStockpileConvertsOnceWithoutTouchingTheOtherTeam()
        {
            var world=new World(Catalog.Load(),314159,new[]{World.Hausa,"france","coast","ottoman"},
                new[]{0,1,0,1},5,MapTopology.GeneratedRiver);
            world.EnableTeamResources();
            world.Players[0].age=2;world.Players[0].influence=90;
            world.ApplyTechnology(0,World.AkanCharter);
            var university=University(world);
            var enemy=world.Players[1].resources;
            world.Players[0].resources=new Cost(600,35,90);
            Accept(Study(world,university,World.AkanPalmOil));
            world=Reload(world);
            world.Tick(5.1f);
            var balance=new Cost(0,335,390);
            Assert.AreEqual(balance,world.Players[0].resources);
            Assert.AreEqual(balance,world.Players[2].resources);
            Assert.AreEqual(enemy,world.Players[1].resources);
        }

        [Test]
        public void AiDeploysItsProspectorThroughAnOrdinaryConstructionOrder()
        {
            var world=Opening(2);
            world.ApplyTechnology(0,World.AkanCharter);
            world.ApplyTechnology(0,World.AkanGoldEconomy);
            world.Tick(.1f);
            var wagon=world.Entities.Single(e=>e.Alive&&e.def.id==World.AkanProspector);
            var ai=new SkirmishAI(world,0);
            for(int i=0;i<100&&wagon.orders.Count==0;i++){ai.Tick(.1f);world.Tick(.1f);}
            Assert.AreEqual(OrderKind.DeployAlliance,wagon.orders.Single().kind);
            var blockedSite=wagon.orders.Single().point;
            world.Spawn("berry",-1,blockedSite);
            for(int i=0;i<380&&wagon.Alive;i++){ai.Tick(.1f);world.Tick(.1f);}
            Assert.IsFalse(wagon.Alive,wagon.status);
            var mine=world.Entities.Single(e=>e.Alive&&e.prospectedMine);
            Assert.AreNotEqual(blockedSite,mine.position);
        }

        [Test]
        public void LegacyMiningQueueSurvivesMigrationWithoutStackingItsBonus()
        {
            var current=Catalog.Load();
            var previous=SnapshotCodec.Clone(current);
            UsePreviousCatalog(previous);
            var world=Opening(2,previous);
            world.ApplyTechnology(0,World.AkanCharter);
            var university=University(world);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var mine=world.Entities.First(e=>e.def.id=="mine");
            float baseline=world.GatherRate(worker,mine);
            Accept(Study(world,university,World.AkanMining));
            Assert.AreEqual(860,world.Players[0].influence);
            world=World.Restore(current,world.CaptureState());
            world.Tick(28.1f);
            Assert.IsTrue(world.Players[0].technologies.Contains(World.AkanMining));
            Accept(Study(world,world.Get(university.id),World.AkanGoldEconomy));
            world.Tick(30.1f);world.Tick(.1f);
            Assert.AreEqual(baseline*1.1f,world.GatherRate(world.Get(worker.id),world.Get(mine.id)),.001f);
            Assert.AreEqual(1,Count(world,World.AkanProspector));
        }

        [Test]
        public void AnkobiaVolleyHitsAdjacentHostilesAndSparesAllies()
        {
            var world=Opening(3);
            world.ApplyTechnology(0,World.HausaAkanAlliance);
            var center=Town(world).position+new Vector2(12,0);
            var shooter=world.Spawn(World.HausaAkanMusketeer,0,center);
            var primary=world.Spawn("villager",1,center+new Vector2(6,0));
            var adjacent=world.Spawn("villager",1,primary.position+new Vector2(0,.85f));
            var outside=world.Spawn("villager",1,primary.position+new Vector2(0,2.2f));
            var ally=world.Spawn("sheep",0,primary.position+new Vector2(0,-.85f));
            foreach(var unit in new[]{primary,adjacent,outside,ally})unit.hold=true;
            world.Fog.Reveal(0,center,20);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{shooter.id},
                point=primary.position,target=primary.id}));
            for(int i=0;i<16&&!world.Events.Any(e=>e.kind=="Impact"&&e.entity==shooter.id);i++)world.Tick(.1f);
            Assert.Less(primary.hp,world.MaxHp(primary));
            Assert.Less(adjacent.hp,world.MaxHp(adjacent));
            Assert.AreEqual(world.MaxHp(outside),outside.hp,.001f);
            Assert.AreEqual(world.MaxHp(ally),ally.hp,.001f);
        }

        internal static void UsePreviousCatalog(RuleCatalog rules)
        {
            BerberAllianceTests.UsePreviousCatalog(rules);
            if(rules.Tech(World.AkanGoldEconomy)==null)return;
            var infantry=rules.Entity(World.HausaAkanMusketeer);
            infantry.name="Akan Musketeer";
            infantry.description="Alliance infantry with effective bayonets against cavalry. Requires the Akan Alliance and 125 Influence.";
            infantry.period=2.65f;infantry.splash=0;
            rules.entities=rules.entities.Where(e=>e.id!=World.AkanProspector).ToArray();
            rules.techs=rules.techs.Where(t=>t.id is not (World.AkanGoldEconomy or World.AkanPalmOil)).ToArray();
            rules.Tech(World.AkanMining).building=World.HausaUniversity;
            rules.Tech(World.AkanCharter).description="Open Akan Mining Partnership at the University.";
            rules.Tech(World.HausaAkanAlliance).description="Unlocks Akan Musketeers at the Palace.";
            var route=rules.ageChoices.Single(c=>c.id=="hausa_akan_alliance_3");
            route.description="Unlock Akan Musketeers at the Palace and receive 110 coin.";
            route.unit="";route.count=0;route.crates=new Cost(0,0,110);
            rules.ageChoices=rules.ageChoices.Where(c=>c.tech!=World.HausaAkanAlliance||c.age==3).ToArray();
            rules.productionCharters=rules.productionCharters.Where(c=>c.unit!=World.HausaAkanMusketeer||c.producer!=World.NativeEmbassy).ToArray();
        }

        private static World Opening(int age,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
            var player=world.Players[0];
            player.age=age;player.resources=new Cost(8000,8000,8000);player.influence=1000;
            var town=Town(world);
            for(int i=0;i<3;i++)world.Spawn("house",0,town.position+new Vector2(-14-i*6,-6));
            return world;
        }

        private static Vector2 ClearMineSite(World world,EntityState wagon)
        {
            var center=Town(world).position;
            world.Fog.Reveal(0,center,23);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float angle=sector*Mathf.PI/8;
                Vector2 site=world.BuildPoint(0,"mine",center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(8+ring*2));
                if(world.AllianceBuilderDeploymentReason(0,site,wagon.id)=="")return site;
            }
            throw new AssertionException("No legal mine site");
        }

        private static int Count(World world,string unit)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==unit);
        private static World Reload(World world)=>World.Restore(world.Rules,world.CaptureState());
        private static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        private static EntityState University(World world)=>world.Spawn(World.HausaUniversity,0,Town(world).position+new Vector2(11,4));
        private static GameCommand Build(EntityState actor,Vector2 site)=>new GameCommand{kind=CommandKind.Build,actors=new[]{actor.id},item="mine",point=site};
        private static CommandResult Train(World world,EntityState site)=>world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{site.id},item=World.HausaAkanMusketeer});
        private static CommandResult Study(World world,EntityState site,string item)=>world.Issue(new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=item});
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
