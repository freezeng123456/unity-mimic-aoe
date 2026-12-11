using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class MoroccanAllianceTests
    {
        [TestCase(2,400,4)]
        [TestCase(3,600,2)]
        [TestCase(4,900,2)]
        [TestCase(5,1900,4)]
        public void EraRouteUnloadsOneWagonAndBooksWithoutCreditingTheirExperience(int age,int experience,int volumes)
        {
            var world=Open(age-1);
            var owner=world.Players[0];
            var town=Town(world);
            var route=world.AgeChoices(0,age).Single(choice=>choice.unit==World.MoroccanMosqueWagon);
            Assert.AreEqual(experience,World.MoroccanBookExperience(route));
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=route.id}));
            world=Reload(world);town=world.Get(town.id);owner=world.Players[0];
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
            Assert.AreEqual(age,owner.age);
            Assert.IsTrue(world.HasMoroccanAlliance(0));
            Assert.NotNull(Owned(world,World.MoroccanMosqueWagon));
            var books=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==World.MoroccanBooks).ToArray();
            Assert.AreEqual(volumes,books.Length);
            Assert.AreEqual(experience,books.Sum(e=>e.remaining));
            Assert.AreEqual(100,world.Events.Where(e=>e.kind=="Experience"&&e.player==0&&e.message=="Age advancement").Sum(e=>e.amount));
            Assert.IsFalse(world.Events.Any(e=>e.kind=="Experience"&&e.player==0&&e.message=="Moroccan Alliance"));
            Assert.IsEmpty(owner.rewards);
            for(int later=age+1;later<=5;later++)
                Assert.IsFalse(world.AgeChoices(0,later).Any(choice=>choice.unit==World.MoroccanMosqueWagon));
            Assert.IsFalse(Train(world,town,World.MoroccanMosqueWagon).accepted);
            Reload(world);
        }

        [Test]
        public void AWorkerCollectsExactBookExperienceAndTheAiCanAssignACollector()
        {
            var world=Open(2);
            world.ApplyTechnology(0,World.MoroccanCharter);
            var town=Town(world);
            var def=world.Rules.Entity(World.MoroccanBooks);
            Assert.IsTrue(world.FindSpawnPositions(town,1,def.radius,out var points));
            var book=world.Spawn(def.id,0,points[0]);
            book.remaining=40;
            var workers=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.Worker).ToList();
            var enemies=world.Entities.Where(e=>e.Alive&&e.owner==1&&e.Worker).ToList();
            world.Fog.Reveal(0,town.position,20);
            world.Fog.Reveal(1,book.position,2);
            Assert.IsTrue(world.IsVisible(1,book));
            Assert.IsFalse(world.CanGather(enemies[0],book));
            var workforce=new AiWorkforce(world,0);
            workforce.Assign(workers,new Cost(200,100,100),new());
            var collector=workers.Single(worker=>worker.orders.Count>0&&worker.orders.Peek().target==book.id);
            foreach(var worker in workers.Where(worker=>worker!=collector))worker.orders.Clear();
            var owner=world.Players[0];float before=owner.xp;
            Cost resources=owner.resources;
            for(int i=0;i<250&&book.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(book.Alive);
            Assert.AreEqual(before+40,owner.xp,.02f);
            Assert.AreEqual(resources,owner.resources);
        }

        [Test]
        public void MosqueWagonFoundationsTrainingAndUniversityResearchSurviveReload()
        {
            var world=Open(2);
            world.ApplyTechnology(0,World.MoroccanCharter);
            var town=Town(world);
            var university=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(14,4));
            var palace=world.Spawn(World.HausaPalace,0,town.position+new Vector2(-12,4));
            Accept(Train(world,town,World.MoroccanMosqueWagon));
            Assert.AreEqual(150,town.queue.Single().paidInfluence);
            world=Reload(world);town=world.Get(town.id);
            world.Tick(2.6f);
            var wagon=Owned(world,World.MoroccanMosqueWagon);
            var point=Site(world,wagon,World.HausaMosque);
            Assert.IsNotEmpty(world.CanBuild(0,World.HausaMosque,point));
            Accept(Deploy(world,wagon,World.HausaMosque,point));
            world=Reload(world);
            var mosque=Finish(world,wagon.id,World.HausaMosque);
            Assert.IsFalse(Train(world,world.Get(town.id),World.MoroccanMosqueWagon).accepted);
            float before=world.Players[0].xp;
            world.Tick(3);
            Assert.AreEqual(before+2.4f,world.Players[0].xp,.02f);

            Accept(Train(world,mosque,World.MoroccanImam));
            Accept(Train(world,mosque,World.MoroccanMuhbir));
            Accept(Train(world,world.Get(palace.id),World.MoroccanZouave));
            Assert.AreEqual(115,mosque.queue[0].paid.food);
            Assert.AreEqual(130,mosque.queue[1].paidInfluence);
            Assert.AreEqual(300,world.Get(palace.id).queue.Single().paidInfluence);
            Accept(Study(world,world.Get(university.id),World.ArmaGarrisons));
            world=Reload(world);
            world.Tick(world.Rules.Tech(World.ArmaGarrisons).time+.1f);world.Tick(.1f);
            var builder=Owned(world,World.MoroccanTowerBuilder);
            Accept(Deploy(world,builder,"tower",Site(world,builder,"tower")));
            var tower=Finish(world,builder.id,"tower");
            Accept(Train(world,tower,World.MoroccanMarksman));
            var quote=tower.queue.Single();
            Assert.AreEqual(new Cost(35,0,80),quote.paid);
            world=Reload(world);
            Assert.AreEqual(2,world.Get(tower.id).queue.Single().population);
            Assert.IsFalse(Study(world,world.Get(university.id),World.ArmaGarrisons).accepted);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Demolish,actors=new[]{mosque.id}}));
            Accept(Train(world,world.Get(town.id),World.MoroccanMosqueWagon));
        }

        [Test]
        public void ShipmentsQuoteArganGoatsAtDispatchAndCombineWithKanoBuilders()
        {
            var world=Open(3);var owner=world.Players[0];
            world.ApplyTechnology(0,World.HausaMoroccanAlliance);
            world.ApplyTechnology(0,World.HausaHomeCharter);
            world.ApplyTechnology(0,World.KanoChronicle);
            var town=Town(world);
            var campus=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(14,4));
            var market=world.Spawn(World.HausaMarket,0,town.position+new Vector2(-12,4));
            owner.deck.Clear();owner.deck.AddRange(new[]{"wood_supply_2","wood_supply_3"});
            owner.shipmentTokens=2;
            Accept(Ship(world,"wood_supply_2"));
            Assert.IsFalse(owner.shipments.Single().arganGoat);
            Accept(Study(world,campus,World.ArganTreePlanting));
            world.Tick(5.1f);
            Assert.IsTrue(world.HausaArganShipments(0));
            Accept(Ship(world,"wood_supply_3"));
            Assert.IsTrue(owner.shipments[1].arganGoat);
            Assert.IsTrue(owner.shipments[1].kanoBuilder);
            world=Reload(world);
            for(int i=0;i<260&&world.Players[0].shipments.Count>0;i++)world.Tick(.5f);
            for(int i=0;i<10;i++)world.Tick(.1f);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="ArganGoatArrived"));
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaBuilder));
            var goat=Owned(world,World.FulaniGoat);
            Assert.AreEqual(120,goat.remaining,1);
            world=Reload(world);
            Assert.IsFalse(Train(world,world.Get(market.id),World.FulaniGoat).accepted);
            Assert.IsNotNull(world.Get(goat.id));
        }

        [Test]
        public void FitsOlderTreasuryRouteAndPaidDrillWhileOpeningNewResearch()
        {
            var latest=Catalog.Load();var prior=SnapshotCodec.Clone(latest);
            UsePreviousCatalog(prior);
            var world=Open(2,prior);
            world.ApplyTechnology(0,World.MoroccanCharter);
            var university=world.Spawn(World.HausaUniversity,0,Town(world).position+new Vector2(14,4));
            Accept(Study(world,university,World.MoroccanDrill));
            world=World.Restore(latest,world.CaptureState());
            Assert.IsTrue(world.HasMoroccanAlliance(0));
            Assert.AreEqual(150,world.Get(university.id).queue.Single().paidInfluence);
            world.Tick(28.1f);
            Assert.IsTrue(world.Players[0].technologies.Contains(World.MoroccanDrill));
            Accept(Study(world,world.Get(university.id),World.ArganTreePlanting));
        }

        [Test]
        public void MosqueResearchChangesTrainingHealingVisionAndExperience()
        {
            var world=Open(4);
            world.ApplyTechnology(0,World.HausaMoroccanAlliance);
            var town=Town(world);
            var mosque=world.Spawn(World.HausaMosque,0,town.position+new Vector2(10,5));
            var imam=world.Spawn(World.MoroccanImam,0,town.position+new Vector2(3,6));
            var spy=world.Spawn(World.MoroccanMuhbir,0,town.position+new Vector2(5,6));
            var horse=world.Rules.Entity("lifidi_knight");
            var marksman=world.Rules.Entity(World.MoroccanMarksman);
            float initialTownSight=world.VisionRange(town),initialSpySight=world.VisionRange(spy);
            float cavalryTime=world.TrainingSeconds(0,horse,horse.time);
            float infantryTime=world.TrainingSeconds(0,marksman,marksman.time);
            var upgrades=new[]{World.MoroccanTownWatch,World.MoroccanGasLighting,World.MoroccanMissionFervor,
                World.MoroccanCityWalls,World.MoroccanStandingArmy,World.MoroccanMassCavalry,World.MoroccanMercantilism};
            foreach(string tech in upgrades)
            {
                Accept(Study(world,mosque,tech));
                world.Tick(world.Rules.Tech(tech).time+.1f);
                Assert.IsTrue(world.Players[0].technologies.Contains(tech),tech);
            }
            Assert.AreEqual(initialTownSight+4,world.VisionRange(town));
            Assert.AreEqual(initialSpySight+3,world.VisionRange(spy));
            Assert.AreEqual(cavalryTime*.65f,world.TrainingSeconds(0,horse,horse.time),.01f);
            Assert.AreEqual(infantryTime*.75f,world.TrainingSeconds(0,marksman,marksman.time),.01f);
            Assert.AreEqual(imam.def.hp*1.5f,world.MaxHp(imam));
            Assert.AreEqual(imam.def.healRate*1.5f,world.HealRate(imam));
            Assert.AreEqual(imam.def.time*.5f,world.TrainingSeconds(0,imam.def,imam.def.time));
            var worker=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            var line=Enumerable.Range(0,24).Select(direction=>
            {
                float angle=direction*Mathf.PI/12;
                var point=town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*12;
                return world.PreviewPalisadeLine(0,point,point+Vector2.right);
            }).First(site=>site.Valid);
            Accept(world.Issue(new GameCommand{kind=CommandKind.BuildPalisadeLine,actors=new[]{worker.id},
                point=line.Start,choice=line.Heading,count=line.Count}));
            var wall=Owned(world,line.Wall);
            Assert.AreEqual(wall.def.hp*7,world.MaxHp(wall),.01f);
            Assert.AreEqual(2000,world.Events.Single(e=>e.kind=="Experience"&&e.message=="Mercantilism").amount);
            Accept(world.Issue(new GameCommand{kind=CommandKind.ToggleStealth,actors=new[]{spy.id}}));
            Assert.IsTrue(spy.stealth);
            Reload(world);
        }

        internal static void UsePreviousCatalog(RuleCatalog rules)
        {
            HausaBritishAllianceTests.UsePreviousCatalog(rules);
            if(rules.Tech(World.HausaMoroccanAlliance)==null)return;
            const string prefix="hausa_moroccan_";
            rules.entities=rules.entities.Where(item=>!item.id.StartsWith(prefix,System.StringComparison.Ordinal)).ToArray();
            rules.techs=rules.techs.Where(item=>!item.id.StartsWith(prefix,System.StringComparison.Ordinal)).ToArray();
            rules.Tech(World.MoroccanCharter).description="Open Moroccan Garrison Drill at the University.";
            rules.Tech(World.MoroccanDrill).building=World.HausaUniversity;
            var opening=rules.ageChoices.Single(choice=>choice.id=="african_colonial_moroccan_alliance_2");
            opening.description="Gain shipment experience and improve desert garrisons.";
            opening.unit="";opening.count=0;
            var industrial=rules.ageChoices.Single(choice=>choice.id=="hausa_moroccan_alliance_4");
            industrial.description="Receive 300 wood and 400 coin.";
            industrial.tech="";industrial.unit="";industrial.count=0;industrial.crates=new Cost(0,300,400);
            rules.ageChoices=rules.ageChoices.Where(choice=>choice.tech!=World.HausaMoroccanAlliance).ToArray();
        }

        private static World Open(int age,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
            var owner=world.Players[0];owner.age=age;owner.influence=6000;owner.resources=new Cost(6500,6500,6500);
            return world;
        }
        private static EntityState Town(World world)=>Owned(world,"town");
        private static EntityState Owned(World world,string id)=>world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==id);
        private static World Reload(World world)=>World.Restore(world.Rules,world.CaptureState());
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static CommandResult Train(World world,EntityState site,string unit)=>world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{site.id},item=unit});
        private static CommandResult Study(World world,EntityState site,string tech)=>world.Issue(new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=tech});
        private static CommandResult Ship(World world,string card)=>world.Issue(new GameCommand{kind=CommandKind.Ship,item=card});
        private static CommandResult Deploy(World world,EntityState wagon,string project,Vector2 point)=>
            world.Issue(new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item=project,point=point});
        private static EntityState Finish(World world,int wagon,string project)
        {
            for(int i=0;i<350&&world.Get(wagon).Alive;i++)world.Tick(.1f);
            Assert.IsFalse(world.Get(wagon).Alive,world.Get(wagon).status);
            var building=Owned(world,project);
            world.Tick(building.def.time+.2f);
            Assert.IsTrue(building.Complete);
            Assert.AreEqual(default(Cost),building.paidConstruction);
            return building;
        }
        internal static Vector2 Site(World world,EntityState builder,string project)
        {
            Vector2 center=Town(world).position;
            world.Fog.Reveal(0,center,26);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float angle=sector*Mathf.PI/8;
                var point=world.BuildPoint(0,project,center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(8+ring*2));
                if(world.AllianceBuilderDeploymentReason(0,point,builder.id,project)=="")return point;
            }
            throw new AssertionException("No deployment site for "+project);
        }
    }
}
