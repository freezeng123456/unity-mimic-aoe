using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HausaBritishAllianceTests
    {
        [Test]
        public void ImperialRouteSendsOneCannonAndOneWagonTheWagonEstablishesTheArsenal()
        {
            var world=Open(4);
            Assert.IsFalse(world.AgeChoices(0,4).Any(c=>c.tech==World.HausaBritishCharter));
            var town=Owned(world,"town");
            var choice=world.AgeChoices(0,5).Single(c=>c.tech==World.HausaBritishCharter);
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=choice.id}));
            world=Reload(world);town=world.Get(town.id);
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasHausaBritishAlliance(0));
            Assert.IsFalse(world.AgeChoices(0,5).Any(c=>c.tech==World.HausaBritishCharter));
            var wagon=Owned(world,World.HausaArsenalWagon);
            Assert.IsNotNull(Owned(world,World.HausaHeavyCannon));
            Assert.IsFalse(Train(world,town,World.HausaArsenalWagon).accepted);
            var point=MoroccanAllianceTests.Site(world,wagon,World.HausaArsenal);
            Assert.IsNotEmpty(world.CanBuild(0,World.HausaArsenal,point));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item=World.HausaArsenal,point=point}));
            world=Reload(world);
            for(int i=0;i<350&&world.Get(wagon.id).Alive;i++)world.Tick(.1f);
            Assert.IsFalse(world.Get(wagon.id).Alive);
            world=Reload(world);town=world.Get(town.id);
            var arsenal=Owned(world,World.HausaArsenal);
            world.Tick(7);
            Assert.IsTrue(arsenal.Complete);
            Assert.AreEqual(default(Cost),arsenal.paidConstruction);
            Assert.IsFalse(Train(world,town,World.HausaArsenalWagon).accepted);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Demolish,actors=new[]{arsenal.id}}));
            Accept(Train(world,town,World.HausaArsenalWagon));
            Assert.AreEqual(250,town.queue.Single().paidInfluence);
            Reload(world);
        }

        [Test]
        public void UniversityArmyIsAtomicAtTheHousingLimitAndSurvivesReload()
        {
            var world=Open(5);
            world.ApplyTechnology(0,World.HausaBritishCharter);
            var town=Owned(world,"town");
            var university=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(13,5));
            Accept(Study(world,university,World.BritishArmyResearch));
            Assert.AreEqual(3500,university.queue.Single().paidInfluence);
            world=Reload(world);
            world.Tick(15.1f);world.Tick(.1f);
            Assert.AreEqual(0,Count(world,World.HausaRedcoat)+Count(world,World.HausaImperialRocket));
            Assert.AreEqual("British Army needs housing",world.Players[0].rewards.Single().waiting);
            world=Reload(world);town=world.Get(town.id);university=world.Get(university.id);
            for(int i=0;i<6;i++)world.Spawn("house",0,town.position+new Vector2(8+i*3,13));
            world.Tick(.2f);
            Assert.AreEqual(17,Count(world,World.HausaRedcoat));
            Assert.AreEqual(3,Count(world,World.HausaImperialRocket));
            Assert.IsEmpty(world.Players[0].rewards);
            Assert.IsFalse(Study(world,university,World.BritishArmyResearch).accepted);
            Reload(world);
        }

        [Test]
        public void PalaceAndPortOpenSeparatePaidProductionRoutes()
        {
            var world=Open(5,MapTopology.River);
            var town=Owned(world,"town");
            var university=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(12,4));
            var palace=world.Spawn(World.HausaPalace,0,town.position+new Vector2(12,-5));
            var port=world.Spawn("dock",0,new Vector2(55,28));
            Assert.IsFalse(Train(world,port,World.HausaBritishFrigate).accepted);
            Assert.IsFalse(Study(world,university,World.BritishArtilleryEngineers).accepted);
            world.ApplyTechnology(0,World.HausaBritishCharter);
            Assert.IsFalse(Train(world,palace,World.HausaHeavyCannon).accepted);
            Assert.IsFalse(Train(world,port,"frigate").accepted);
            Accept(Train(world,port,World.HausaBritishFrigate));
            Assert.AreEqual(1000,port.queue.Single().paidInfluence);
            Assert.IsFalse(Train(world,port,World.HausaBritishFrigate).accepted);
            Accept(Study(world,university,World.BritishArtilleryEngineers));
            Assert.AreEqual(1500,university.queue.Single().paidInfluence);
            world.Tick(15.1f);world.Spawn("house",0,town.position+new Vector2(-12,4));
            Accept(Train(world,palace,World.HausaHeavyCannon));
            Assert.AreEqual(800,palace.queue.Single().paidInfluence);
            var snapshot=Reload(world);
            Assert.AreEqual(World.HausaHeavyCannon,snapshot.Get(palace.id).queue.Single().item);
            Assert.AreEqual(World.HausaBritishFrigate,snapshot.Get(port.id).queue.Single().item);
            for(int i=0;i<180&&(Count(snapshot,World.HausaBritishFrigate)+Count(snapshot,World.HausaHeavyCannon)<2);i++)
                snapshot.Tick(.5f);
            Assert.NotNull(Owned(snapshot,World.HausaHeavyCannon));
            Assert.IsTrue(snapshot.IsWater(Owned(snapshot,World.HausaBritishFrigate).position));
        }

        [Test]
        public void ArsenalResearchOnlyImprovesItsNamedWeaponsAndTroops()
        {
            var world=Open(5);
            world.ApplyTechnology(0,World.HausaBritishCharter);
            var town=Owned(world,"town");
            var arsenal=world.Spawn(World.HausaArsenal,0,town.position+new Vector2(14,5));
            var archer=world.Spawn(World.FulaniArcher,0,town.position+new Vector2(3,6));
            var horse=world.Spawn("lifidi_knight",0,town.position+new Vector2(5,6));
            var cannon=world.Spawn(World.HausaHeavyCannon,0,town.position+new Vector2(7,6));
            var rider=world.Spawn("dragoon",0,town.position+new Vector2(3,9));
            var gunner=world.Spawn(World.Maigadi,0,town.position+new Vector2(2,7));
            var scout=world.Spawn("explorer",0,town.position+new Vector2(4,8));
            float cannonVision=world.VisionRange(cannon);
            float riderRange=world.RangedRange(rider);
            float riderVision=world.VisionRange(rider);
            Accept(world.Issue(new GameCommand{kind=CommandKind.ToggleMode,actors=new[]{gunner.id}}));
            float bayonet=world.Attack(gunner);
            var upgrades=new[]{World.HausaCounterRifling,World.HausaInfantryBreastplate,World.HausaCavalryCuirass,
                World.HausaGunnersQuadrant,World.HausaHeatedShot,World.HausaSocketBayonet,World.HausaRangedCaracole};
            foreach(string tech in upgrades)
            {
                Accept(Study(world,arsenal,tech));
                world.Tick(world.Rules.Tech(tech).time+.1f);
                Assert.IsTrue(world.Players[0].technologies.Contains(tech));
            }
            Assert.AreEqual(archer.def.hp*1.10f,world.MaxHp(archer),.01f);
            Assert.AreEqual(horse.def.hp*1.10f,world.MaxHp(horse),.01f);
            Assert.AreEqual(cannonVision+6,world.VisionRange(cannon));
            Assert.AreEqual(.5f,world.RangedBonusAddition(cannon,Tags.Naval));
            Assert.AreEqual(1,world.RangedBonusAddition(gunner,Tags.HeavyInfantry));
            Assert.AreEqual(0,world.RangedBonusAddition(archer,Tags.HeavyInfantry));
            Assert.AreEqual(0,world.RangedBonusAddition(scout,Tags.Naval));
            Assert.AreEqual(bayonet*1.2f,world.Attack(gunner),.01f);
            Assert.AreEqual(riderRange+1,world.RangedRange(rider));
            Assert.AreEqual(riderVision+2,world.VisionRange(rider));
            Reload(world);
        }

        [Test]
        public void PriorCatalogLoadsWithAnUnchangedHausaOpening()
        {
            var latest=Catalog.Load();var prior=SnapshotCodec.Clone(latest);
            UsePreviousCatalog(prior);
            var original=Open(4,MapTopology.Frontier,prior);
            Assert.IsFalse(original.AgeChoices(0,5).Any(c=>c.tech==World.HausaBritishCharter));
            var world=World.Restore(latest,original.CaptureState());
            Assert.AreEqual(4,world.Players[0].age);
            Assert.AreEqual(1,world.AgeChoices(0,5).Count(c=>c.tech==World.HausaBritishCharter));
        }

        internal static void UsePreviousCatalog(RuleCatalog rules)
        {
            RegionalShipmentTests.UsePreviousCatalog(rules);
            bool Added(string id)=>id.StartsWith("hausa_british_",System.StringComparison.Ordinal);
            rules.entities=rules.entities.Where(e=>!Added(e.id)).ToArray();
            rules.techs=rules.techs.Where(t=>!Added(t.id)).ToArray();
            rules.ageChoices=rules.ageChoices.Where(c=>!Added(c.id)).ToArray();
        }
        private static World Open(int age,string map=MapTopology.Frontier,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,map);
            var owner=world.Players[0];owner.age=age;owner.influence=6500;owner.resources=new Cost(6500,6500,6500);
            return world;
        }
        private static int Count(World world,string id)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==id);
        private static EntityState Owned(World world,string id)=>world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==id);
        private static World Reload(World world)=>World.Restore(world.Rules,world.CaptureState());
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static CommandResult Train(World world,EntityState site,string unit)=>world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{site.id},item=unit});
        private static CommandResult Study(World world,EntityState site,string tech)=>world.Issue(new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=tech});
    }
}
