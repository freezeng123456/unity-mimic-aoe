using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HausaHomeAllianceTests
    {
        [TestCase(2,300,1)]
        [TestCase(3,700,0)]
        [TestCase(4,1000,0)]
        [TestCase(5,2000,0)]
        public void HomeAllianceCanBeChosenOnceAndGrantsCollectibleWood(int age,int wood,int builders)
        {
            var world=Open(age-1);
            var town=Town(world);
            float startingWood=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id=="crate_wood").Sum(e=>e.remaining);
            string route=age==2?"african_colonial_hausa_alliance_2":"hausa_home_alliance_"+age;
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=route}));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasHausaHomeAlliance(0));
            Assert.AreEqual(startingWood+wood,world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id=="crate_wood").Sum(e=>e.remaining));
            Assert.AreEqual(builders,Builders(world));
            Assert.IsFalse(world.AgeChoices(0,5).Any(c=>c.tech==World.HausaHomeCharter));
            world=Reload(world);
            Assert.AreEqual("",world.ProductionReason(0,Town(world),World.HausaBuilder));
            Assert.AreEqual("",world.ProductionReason(0,Town(world),World.KingdomBuilder));
        }

        [Test]
        public void PaidBuilderCanDeployFreeMilitaryConstructionAndEarnTowerAccess()
        {
            var world=Open(2);
            var university=Campus(world);
            var p=world.Players[0];
            Assert.IsFalse(Train(world).accepted);
            world.ApplyTechnology(0,World.HausaCharter);
            Accept(Train(world));
            Assert.AreEqual(2400-200,p.influence);
            world.Tick(2.6f);
            var builder=world.Entities.Single(e=>e.Alive&&e.def.id==World.HausaBuilder);
            Assert.IsTrue(world.CanConstruct(builder,"barracks"));
            Assert.IsTrue(world.CanConstruct(builder,World.HausaMarket));
            Assert.IsTrue(world.CanConstruct(builder,"trade_post"));
            Assert.IsTrue(world.CanConstruct(builder,"dock"));
            Assert.IsFalse(world.CanConstruct(builder,"tower"));
            Assert.IsFalse(Study(world,university,World.Arewa).accepted);
            Accept(Study(world,university,World.KanoChronicle));world.Tick(5.1f);
            Accept(Study(world,university,World.Arewa));world.Tick(5.1f);
            Assert.IsTrue(world.CanConstruct(builder,"tower"));
            Assert.AreEqual(2400-200-600-250,p.influence,.001f);

            var point=Site(world,builder,"tower");
            var resources=p.resources;
            Accept(Deploy(world,builder,"tower",point));
            world=Reload(world);
            Finish(world,builder.id,world.Rules.Entity("tower").time);
            var tower=world.Entities.Single(e=>e.owner==0&&e.def.id=="tower");
            Assert.IsTrue(tower.Complete);
            Assert.AreEqual(default(Cost),tower.paidConstruction);
            Assert.AreEqual(resources,world.Players[0].resources);
        }

        [TestCase("trade_post",MapTopology.Sahel)]
        [TestCase("dock",MapTopology.Winding)]
        public void ExpansionWagonUsesTheOrdinaryTradeAndShorePlacementRules(string project,string topology)
        {
            var world=new World(Catalog.Load(),314159,World.Hausa,"france",5,topology);
            var owner=world.Players[0];owner.age=2;owner.resources=new Cost(5000,5000,5000);
            world.ApplyTechnology(0,World.HausaCharter);
            world.Fog.Reveal(0,new Vector2(64,64),180);
            Vector2 point=default,approach=default;
            bool found=false;
            if(project=="trade_post")
            {
                foreach(var socket in world.TradeSockets)
                {
                    var position=world.Get(socket.entity).position;
                    var land=world.Navigation.NearestWalkable(position+Vector2.right*5,.68f);
                    if(world.CanBuild(0,project,position)!=""||!world.Navigation.IsWalkable(land,.68f))continue;
                    point=position;approach=land;found=true;break;
                }
            }
            else
            {
                for(int y=12;y<=116&&!found;y++)for(int x=12;x<=116&&!found;x++)
                {
                    var position=new Vector2(x,y);
                    Vector2 shore=world.DockWaterDirection(position);
                    if(shore.sqrMagnitude<.5f||world.CanBuild(0,project,position)!="")continue;
                    var land=position-shore*7;
                    if(!world.Navigation.IsWalkable(land,.68f))continue;
                    point=position;approach=land;found=true;
                }
            }
            Assert.IsTrue(found,"No legal " + project + " site");
            var builder=world.Spawn(World.HausaBuilder,0,approach);
            Accept(Deploy(world,builder,project,point));
            world=Reload(world);
            Finish(world,builder.id,world.Rules.Entity(project).time);
            var site=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==project);
            Assert.IsTrue(site.Complete);
            Assert.AreEqual(default(Cost),site.paidConstruction);
            if(project=="trade_post")Assert.AreEqual(site,world.TradingPostAt(world.SocketAt(point).id));
        }

        [Test]
        public void KanoLatchesAtDispatchAndQueuesTheBuilderUntilThereIsRoom()
        {
            var world=Open(2);
            world.ApplyTechnology(0,World.HausaCharter);
            var campus=Campus(world);
            var owner=world.Players[0];
            owner.deck.Clear();owner.deck.Add("wood_supply_2");owner.deck.Add("food_supply_2");
            owner.shipmentTokens=2;
            Accept(Ship(world,"wood_supply_2"));
            Assert.IsFalse(owner.shipments.Single().kanoBuilder);
            Accept(Study(world,campus,World.KanoChronicle));world.Tick(5.1f);
            Accept(Ship(world,"food_supply_2"));
            Assert.IsTrue(owner.shipments.Single(s=>s.card=="food_supply_2").kanoBuilder);
            var center=Town(world).position;
            for(int i=0;i<10;i++)world.Spawn(World.HausaBuilder,0,center+new Vector2(-18-i%5*2,i/5*3));
            world=Reload(world);
            world.Tick(60);world.Tick(60);
            Assert.AreEqual(0,world.Players[0].shipments.Count);
            Assert.AreEqual(10,Builders(world));
            var waiting=world.Players[0].rewards.Single(r=>r.technology==World.KanoChronicle);
            Assert.AreEqual(1,waiting.count);
            StringAssert.Contains("limit",waiting.waiting);
            world=Reload(world);
            world.Remove(world.Entities.First(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaBuilder));
            world.Tick(.1f);
            Assert.AreEqual(10,Builders(world));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="KanoBuilderArrived"));
            Assert.IsFalse(world.Players[0].rewards.Any(r=>r.technology==World.KanoChronicle));
        }

        [Test]
        public void BayajiddaDeliversAnotherEmirAndConvertsOnlyConstructionBounty()
        {
            var world=Open(2);
            world.ApplyTechnology(0,World.HausaCharter);
            var university=Campus(world);
            Accept(Study(world,university,World.BayajiddaEpic));
            world=Reload(world);
            world.Tick(30.1f);world.Tick(.1f);
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="explorer"));
            Assert.IsFalse(Study(world,world.Get(university.id),World.BayajiddaEpic).accepted);
            Accept(Train(world));world.Tick(2.6f);
            var builder=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaBuilder);
            float influence=world.Players[0].influence;
            const string project="house";
            Accept(Deploy(world,builder,project,Site(world,builder,project)));
            Finish(world,builder.id,world.Rules.Entity(project).time);
            var bounty=world.Events.Single(e=>e.kind=="BayajiddaBuildingInfluence");
            Assert.AreEqual(world.Rules.Entity(project).buildXp,bounty.amount);
            Assert.AreEqual(influence+bounty.amount,world.Players[0].influence,.001f);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="Experience"&&e.entity==bounty.entity&&e.message=="Building completed"));
            world=Reload(world);
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="explorer"));
        }

        [Test]
        public void AUniversityWagonEnRouteAndPaidScholarshipsSurviveTheOlderCatalog()
        {
            var current=Catalog.Load();
            var prior=SnapshotCodec.Clone(current);UsePreviousCatalog(prior);
            var world=Open(2,prior);
            world.ApplyTechnology(0,World.HausaCharter);
            var university=Campus(world);
            Accept(Study(world,university,World.KanoScholarships));
            var town=Town(world);
            var builder=world.Spawn(World.HausaBuilder,0,town.position+new Vector2(2,6));
            string project=World.HausaUniversity;
            Accept(Deploy(world,builder,project,Site(world,builder,project)));
            Assert.AreEqual(0,builder.orders.Single().target);
            world=World.Restore(current,world.CaptureState());
            Finish(world,builder.id,world.Rules.Entity(project).time);
            Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.Complete&&e.def.id==project));
            Assert.IsTrue(world.Players[0].technologies.Contains(World.KanoScholarships));
        }

        internal static void UsePreviousCatalog(RuleCatalog rules)
        {
            MoroccanAllianceTests.UsePreviousCatalog(rules);
            if(rules.Tech(World.HausaHomeCharter)==null)return;
            var builder=rules.Entity(World.HausaBuilder);
            builder.description="Carries materials for one free University. Deploy on a clear visible site.";
            builder.time=20;builder.trainingLimit=0;builder.constructs=new[]{World.HausaUniversity};
            rules.Tech(World.HausaCharter).description="Open Kano Scholarships at the University.";
            rules.Tech(World.KanoScholarships).building=World.HausaUniversity;
            rules.techs=rules.techs.Where(t=>t.id is not (World.HausaHomeCharter or World.KanoChronicle or World.Arewa or World.BayajiddaEpic)).ToArray();
            rules.ageChoices.Single(c=>c.id=="african_colonial_hausa_alliance_2").description="Establish a University and build up regional influence.";
            rules.ageChoices=rules.ageChoices.Where(c=>c.tech!=World.HausaHomeCharter).ToArray();
            rules.productionCharters=rules.productionCharters.Where(c=>c.unit!=World.HausaBuilder).ToArray();
        }

        private static World Open(int age,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
            var player=world.Players[0];
            player.age=age;player.resources=new Cost(6500,6500,6500);player.influence=2400;
            return world;
        }
        private static EntityState Town(World world)=>world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
        private static EntityState Campus(World world)
        {
            var campus=world.Spawn(World.HausaUniversity,0,Town(world).position+new Vector2(14,3));
            Accept(world.Issue(new GameCommand{kind=CommandKind.HausaUniversityMode,actors=new[]{campus.id},index=1}));
            return campus;
        }
        private static Vector2 Site(World world,EntityState builder,string project)
        {
            Vector2 center=Town(world).position;world.Fog.Reveal(0,center,25);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float a=sector*Mathf.PI/8;
                var point=world.BuildPoint(0,project,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(8+ring*2));
                if(world.AllianceBuilderDeploymentReason(0,point,builder.id,project)=="")return point;
            }
            throw new AssertionException("No deployment site for "+project);
        }
        private static void Finish(World world,int builder,float seconds)
        {
            for(int i=0;i<350&&world.Get(builder).Alive;i++)world.Tick(.1f);
            Assert.IsFalse(world.Get(builder).Alive,world.Get(builder).status);
            world.Tick(seconds+.2f);
        }
        private static int Builders(World world)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.HausaBuilder);
        private static World Reload(World world)=>World.Restore(world.Rules,world.CaptureState());
        private static CommandResult Train(World world)=>world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{Town(world).id},item=World.HausaBuilder});
        private static CommandResult Study(World world,EntityState site,string tech)=>world.Issue(new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=tech});
        private static CommandResult Ship(World world,string card)=>world.Issue(new GameCommand{kind=CommandKind.Ship,item=card});
        private static CommandResult Deploy(World world,EntityState builder,string project,Vector2 site)=>world.Issue(new GameCommand{kind=CommandKind.Build,actors=new[]{builder.id},item=project,point=site});
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
