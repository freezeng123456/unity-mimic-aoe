using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class BerberAllianceTests
    {
        [TestCase(3,4)]
        [TestCase(4,5)]
        [TestCase(5,10)]
        public void BerberAgeRoutesDispatchRidersAndUnlockRecruitmentOnce(int age,int riders)
        {
            var world=Opening(age-1);
            var town=Town(world);
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice="hausa_berber_alliance_"+age}));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasBerberAlliance(0));
            Assert.IsTrue(world.MayFoundNativeEmbassy(0));
            Assert.AreEqual(riders,Living(world,World.HausaBerberCamel));
            Assert.AreEqual(0,Living(world,World.EmbassyBuilder));
            Assert.IsFalse(world.AgeChoices(0,5).Any(c=>c.tech==World.HausaBerberAlliance));
            Assert.AreEqual(riders,Living(Reload(world),World.HausaBerberCamel));
        }

        [Test]
        public void NativeEmbassyAndTownShareTheNomadCapAndChargeInfluence()
        {
            var world=Opening(2);
            var town=Town(world);
            var embassy=world.Spawn(World.NativeEmbassy,0,town.position+new Vector2(-12,3));
            Assert.IsFalse(Train(world,town,World.BerberNomad).accepted);
            world.ApplyTechnology(0,World.BerberCharter);
            for(int i=0;i<5;i++)Accept(Train(world,i%2==0?town:embassy,World.BerberNomad));
            Assert.AreEqual(1800,world.Players[0].influence);
            Assert.IsFalse(Train(world,embassy,World.BerberNomad).accepted);
            var copy=Reload(world);
            for(int i=0;i<3;i++)copy.Tick(35.1f);
            Assert.AreEqual(5,Living(copy,World.BerberNomad));
            var palace=world.Spawn(World.HausaPalace,0,town.position+new Vector2(11,4));
            Accept(Train(world,palace,World.HausaBerberCamel));
            Accept(Train(world,embassy,World.HausaBerberCamel));
        }

        [Test]
        public void SaltCamelAndDepositShareOneSlotAcrossQueuesAndReload()
        {
            var world=Opening(2);
            world.ApplyTechnology(0,World.BerberCharter);
            var town=Town(world);
            var embassy=world.Spawn(World.NativeEmbassy,0,town.position+new Vector2(-12,6));
            var balance=world.Players[0].resources;
            Accept(Train(world,embassy,World.BerberSaltCamel));
            Assert.AreEqual(balance.wood-200,world.Players[0].resources.wood);
            Assert.IsFalse(Train(world,town,World.BerberSaltCamel).accepted);
            world=Reload(world);
            world.Tick(2.6f);
            var camel=world.Entities.Single(e=>e.Alive&&e.def.id==World.BerberSaltCamel);
            var site=ClearSite(world,camel,World.BerberSaltMine);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Build,actors=new[]{camel.id},item=World.BerberSaltMine,
                point=town.position}).accepted);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,actors=new[]{camel.id},item=World.BerberSaltMine,point=site}));
            world=Reload(world);
            for(int i=0;i<280&&world.Get(camel.id).Alive;i++)world.Tick(.1f);
            Assert.IsFalse(world.Get(camel.id).Alive,world.Get(camel.id).status);
            var mine=world.Entities.Single(e=>e.Alive&&e.def.id==World.BerberSaltMine);
            Assert.AreEqual(0,mine.owner);
            Assert.AreEqual(10000,mine.remaining);
            Assert.IsFalse(Train(world,Town(world),World.BerberSaltCamel).accepted);
            world=Reload(world);
            mine=world.Get(mine.id);
            mine.remaining=.5f;
            var miner=world.Spawn("villager",1,mine.position+new Vector2(1.6f,0));
            world.Fog.Reveal(1,mine.position,8);
            float coin=world.Players[1].resources.coin;
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Gather,
                actors=new[]{miner.id},target=mine.id,point=mine.position}));
            for(int i=0;i<30&&mine.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(mine.Alive,mine.status);
            Assert.AreEqual(coin+.5f,world.Players[1].resources.coin,.001f);
            Accept(Train(world,Town(world),World.BerberSaltCamel));
        }

        [Test]
        public void AiFindsANewSaltMineSiteWhenTheChosenFootprintIsBlocked()
        {
            var world=Opening(3);
            world.ApplyTechnology(0,World.HausaBerberAlliance);
            var town=Town(world);
            Accept(Train(world,town,World.BerberSaltCamel));
            world.Tick(2.6f);
            var camel=world.Entities.Single(e=>e.Alive&&e.def.id==World.BerberSaltCamel);
            var ai=new SkirmishAI(world,0);
            for(int i=0;i<200&&!camel.orders.Any(order=>order.kind==OrderKind.DeployAlliance);i++)
            {ai.Tick(.1f);world.Tick(.1f);}
            Assert.AreEqual(OrderKind.DeployAlliance,camel.orders.Single().kind);
            var blocked=camel.orders.Single().point;
            world.Spawn("berry",-1,blocked);
            for(int i=0;i<380&&camel.Alive;i++){ai.Tick(.1f);world.Tick(.1f);}
            Assert.IsFalse(camel.Alive,camel.status);
            Assert.AreNotEqual(blocked,world.Entities.Single(e=>e.Alive&&e.def.id==World.BerberSaltMine).position);
        }

        [Test]
        public void NomadsWorkNaturalSourcesFasterAndPreserveTheirHealthRatioWhenTheySplit()
        {
            var world=Opening(2);
            world.ApplyTechnology(0,World.BerberCharter);
            var center=Town(world).position+new Vector2(-5,9);
            var first=world.Spawn(World.BerberNomad,0,center);
            var second=world.Spawn(World.BerberNomad,0,center+new Vector2(1,1));
            var worker=world.Entities.First(e=>e.Worker&&e.owner==0&&e.def.id!=World.BerberNomad);
            var mine=world.Entities.First(e=>e.def.id=="mine");
            var farm=world.Spawn("farm",0,center+new Vector2(4,5));
            Assert.AreEqual(world.GatherRate(worker,mine)*1.33f,world.GatherRate(first,mine),.001f);
            Assert.AreEqual(world.GatherRate(worker,farm)*.67f,world.GatherRate(first,farm),.001f);
            first.hp=85;world.Tick(.1f);
            Assert.AreEqual(170*1.05f,world.MaxHp(first),.01f);
            Assert.AreEqual(world.MaxHp(first)*.5f,first.hp,.01f);
            Assert.AreEqual(4.1f,world.Speed(first),.001f);
            world=Reload(world);
            first=world.Get(first.id);
            Assert.AreEqual(4.1f,world.Speed(first),.001f);
            world.Remove(world.Get(second.id));world.Tick(.1f);
            Assert.AreEqual(85,first.hp,.01f);
            Assert.AreEqual(170,world.MaxHp(first),.01f);
        }

        [Test]
        public void UniversityResearchProtectsVillagersAndSlowsEnemiesOnlyNearFinishedFarms()
        {
            var world=Opening(2);
            world.ApplyTechnology(0,World.BerberCharter);
            var town=Town(world);
            var university=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(11,4));
            var farm=world.Spawn("farm",0,town.position+new Vector2(-12,0));
            world.Spawn("farm",0,farm.position+new Vector2(-8,0));
            var unfinished=world.Spawn("estate",0,town.position+new Vector2(14,-10),false);
            var enemy=world.Spawn("hussar",1,farm.position+new Vector2(-4,4));
            var ally=world.Spawn(World.HausaBerberCamel,0,farm.position+new Vector2(0,-6));
            var civilian=world.Spawn("villager",1,farm.position+new Vector2(-4,6));
            var remote=world.Spawn("hussar",1,unfinished.position+new Vector2(2,4));
            foreach(var unit in new[]{enemy,ally,civilian,remote})unit.hold=true;
            var worker=world.Entities.First(e=>e.Worker&&e.owner==0);
            float health=world.MaxHp(worker);
            float speed=world.Speed(enemy),allySpeed=world.Speed(ally),civilianSpeed=world.Speed(civilian),remoteSpeed=world.Speed(remote);
            Accept(Study(world,university,World.BerberKings));
            Accept(Study(world,university,World.BerberGhorfas));
            Assert.AreEqual(1380,world.Players[0].influence);
            world=Reload(world);
            world.Tick(30.1f);world.Tick(50.1f);
            Assert.AreEqual(health*1.35f,world.MaxHp(world.Get(worker.id)),.01f);
            Assert.AreEqual(speed*.7f,world.Speed(world.Get(enemy.id)),.01f);
            Assert.AreEqual(allySpeed,world.Speed(world.Get(ally.id)),.01f);
            Assert.AreEqual(civilianSpeed,world.Speed(world.Get(civilian.id)),.01f);
            Assert.AreEqual(remoteSpeed,world.Speed(world.Get(remote.id)),.01f);
        }

        [Test]
        public void CamelRiderClosesToMeleeAndItsFirstStrikeCountersCavalry()
        {
            var world=Opening(3);
            world.ApplyTechnology(0,World.HausaBerberAlliance);
            var point=Town(world).position+new Vector2(8,0);
            var camel=world.Spawn(World.HausaBerberCamel,0,point);
            var horse=world.Spawn("hussar",1,point+new Vector2(6,0));
            horse.hold=true;
            float hp=horse.hp;
            world.Fog.Reveal(0,point,18);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{camel.id},
                target=horse.id,point=horse.position}));
            world.Tick(.1f);
            Assert.AreEqual(hp,horse.hp,.001f);
            for(int i=0;i<50&&horse.hp==hp;i++)world.Tick(.1f);
            Assert.Less(horse.hp,hp-camel.def.meleeDamage);
            Assert.Greater(Vector2.Distance(point,camel.position),2);
        }

        [TestCase(false,3)]
        [TestCase(true,5)]
        public void NomadCanDefendItselfWithTheResearchedCavalryMultiplier(bool kings,int multiplier)
        {
            var world=Opening(2);
            world.ApplyTechnology(0,World.BerberCharter);
            if(kings)world.ApplyTechnology(0,World.BerberKings);
            var point=Town(world).position+new Vector2(8,0);
            var nomad=world.Spawn(World.BerberNomad,0,point);
            var horse=world.Spawn("hussar",1,point+new Vector2(2,0));
            horse.hold=true;
            float hp=horse.hp;
            world.Fog.Reveal(0,point,16);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{nomad.id},
                target=horse.id,point=horse.position}));
            for(int i=0;i<20&&horse.hp==hp;i++)world.Tick(.1f);
            Assert.AreEqual(multiplier*nomad.def.meleeDamage*(1-horse.def.meleeResist),hp-horse.hp,.01f);
        }

        [Test]
        public void PriorRulesLoadWithThePaidCaravanResearchAndUnlockTheNewRoster()
        {
            var rules=Catalog.Load();
            var previous=SnapshotCodec.Clone(rules);
            UsePreviousCatalog(previous);
            var world=Opening(2,previous);
            world.ApplyTechnology(0,World.BerberCharter);
            var town=Town(world);
            var university=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(11,4));
            Accept(Study(world,university,World.BerberCaravans));
            world=World.Restore(rules,world.CaptureState());
            world.Tick(28.1f);
            Assert.IsTrue(world.Players[0].technologies.Contains(World.BerberCaravans));
            Assert.IsFalse(Study(world,world.Get(university.id),World.BerberCaravans).accepted);
            Accept(Train(world,Town(world),World.BerberNomad));
        }

        internal static void UsePreviousCatalog(RuleCatalog rules)
        {
            HausaHomeAllianceTests.UsePreviousCatalog(rules);
            if(rules.Tech(World.BerberKings)==null)return;
            rules.entities=rules.entities.Where(e=>e.id is not (World.BerberNomad or World.BerberSaltCamel or World.BerberSaltMine)).ToArray();
            var rider=rules.Entity(World.HausaBerberCamel);
            rider.description="Mobile ranged cavalry that intercepts heavy horsemen. Requires the Berber Alliance and 145 Influence.";
            rider.damage=23;rider.meleeDamage=12;rider.range=13;rider.period=2.5f;
            rider.damageKind=DamageKind.Ranged;rider.rangedResist=.15f;rider.meleeResist=0;
            rider.bonuses=new[]{new TargetBonus{tags=Tags.HeavyCavalry,multiplier=2.2f}};
            rules.Tech(World.HausaBerberAlliance).description="Unlocks Berber Camel Riders at the Palace.";
            rules.Tech(World.BerberCharter).description="Open Berber Caravan Trails at the University.";
            rules.Tech(World.BerberCaravans).building=World.HausaUniversity;
            rules.techs=rules.techs.Where(t=>t.id is not (World.BerberKings or World.BerberGhorfas)).ToArray();
            rules.ageChoices=rules.ageChoices.Where(c=>c.tech!=World.HausaBerberAlliance||c.age==3).ToArray();
            var route=rules.ageChoices.Single(c=>c.id=="hausa_berber_alliance_3");
            route.description="Unlock Berber Camel Riders at the Palace and receive 120 wood.";
            route.unit="";route.count=0;route.crates=new Cost(0,120,0);
            rules.productionCharters=rules.productionCharters.Where(c=>
                c.unit is not (World.BerberNomad or World.BerberSaltCamel)&&(c.unit!=World.HausaBerberCamel||c.producer!=World.NativeEmbassy)).ToArray();
        }

        private static World Opening(int age,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
            var p=world.Players[0];p.age=age;p.resources=new Cost(6500,6500,6500);p.influence=2400;
            var town=Town(world);
            for(int i=0;i<3;i++)world.Spawn("house",0,town.position+new Vector2(-14-i*6,-6));
            return world;
        }

        private static Vector2 ClearSite(World world,EntityState builder,string project)
        {
            Vector2 center=Town(world).position;
            world.Fog.Reveal(0,center,23);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float a=sector*Mathf.PI/8;
                Vector2 point=world.BuildPoint(0,project,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(8+ring*2));
                if(world.AllianceBuilderDeploymentReason(0,point,builder.id,project)=="")return point;
            }
            throw new AssertionException("No legal site for "+project);
        }

        private static int Living(World world,string id)=>world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==id);
        private static World Reload(World world)=>World.Restore(world.Rules,world.CaptureState());
        private static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        private static CommandResult Train(World world,EntityState site,string unit)=>world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{site.id},item=unit});
        private static CommandResult Study(World world,EntityState site,string tech)=>world.Issue(new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=tech});
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
