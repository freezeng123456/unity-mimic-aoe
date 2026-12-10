using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class TexasEconomyTests
    {
        internal static void RemoveEconomyCards(RuleCatalog rules)
        {
            TexasNavyTests.RemoveNavyCards(rules);
            static bool EconomyCard(string id)=>id is World.TexasRobberBaronsCard or World.TexasFortifiedHaciendasCard or World.TexasHaciendaWagonsCard;
            rules.cards=rules.cards.Where(card=>!EconomyCard(card.id)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id is not (World.TexasRobberBaronsPermit or World.TexasFortifiedHaciendasPermit)).ToArray();
            rules.entities=rules.entities.Where(unit=>unit.id!=World.TexasHaciendaWagon).ToArray();
            var hacienda=rules.Entity(World.MexicanHacienda);
            hacienda.description="One estate per player. Produces 0.55 food per second. Agrarian revolts increase its income.";
            hacienda.garrison=hacienda.garrisonAttackLimit=0;
            hacienda.damage=0;
            hacienda.damageKind=DamageKind.Melee;
            hacienda.range=1;
            hacienda.period=2;
            hacienda.projectileSpeed=30;
            var route=rules.revolutions.Single(revolt=>revolt.id==World.TexasRevolt);
            route.cards=route.cards.Where(id=>!EconomyCard(id)).ToArray();
        }

        static World Revolt(World world)
        {
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasRobberBaronsCard}).accepted);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{Town(world).id}}));
            world.Tick(15.1f);
            return world;
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Until(World world,Func<bool> done,int limit=750)
        {
            for(int i=0;i<limit&&!done();i++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition not reached at "+world.Time);
        }
        static Vector2 Site(World world,EntityState wagon,string project)
        {
            return Enumerable.Range(-19,39).SelectMany(y=>Enumerable.Range(-19,39)
                .Select(x=>Town(world).position+new Vector2(x,y))).OrderBy(p=>(p-wagon.position).sqrMagnitude)
                .First(p=>project=="factory"?world.CanBuild(0,project,p)==""&&world.IndustrialDeploymentReason(0,p,wagon.id)=="":
                    world.CaliforniaWagonDeploymentReason(0,p,wagon.id)=="");
        }

        [Test]
        public void FactoryShipmentRestoresInTransitAndItsWagonBuildsAResourceFactory()
        {
            var world=Revolt(Opening());
            string card=World.TexasRobberBaronsCard;
            Assert.IsFalse(world.ClassicIndustryAvailable(0));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item=card}));
            world.Tick(5);
            world=Reload(world);
            world.Tick(world.Rules.Card(card).travel);
            Assert.IsTrue(world.HasTexasRobberBarons(0));
            Assert.IsNull(world.FactoryArtilleryDefinition(0));
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="factory_wagon");
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,item="factory",actors=new[]{wagon.id},point=Site(world,wagon,"factory")}));
            Until(world,()=>!wagon.Alive);
            var factory=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="factory");
            Until(world,()=>factory.Complete);
            StringAssert.Contains("resources only",world.Issue(new GameCommand{kind=CommandKind.FactoryMode,item="artillery",actors=new[]{factory.id}}).reason);
            StringAssert.Contains("resources only",world.ProductionReason(0,factory,World.FactoryMassProduction,research:true));
            Accept(world.Issue(new GameCommand{kind=CommandKind.FactoryMode,item="coin",actors=new[]{factory.id}}));
            world=Reload(world);
            float coins=world.Players[0].resources.coin;
            world.Tick(2);
            Assert.AreEqual("coin",world.Get(factory.id).factoryMode);
            Assert.That(world.Players[0].resources.coin-coins,Is.EqualTo(2*world.FactoryResourceRate(0,ResourceKind.Coin)).Within(.002f));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=card}).accepted);
        }

        [Test]
        public void RepeatableEstateWagonsReserveSlotsAndDeployBeforeStatehood()
        {
            var world=Revolt(Opening());
            world.Spawn(World.MexicanHacienda,0,Town(world).position+new Vector2(12,10));
            Deliver(world,World.TexasHaciendaWagonsCard);
            Deliver(world,World.TexasFortifiedHaciendasCard);
            Deliver(world,World.TexasHaciendaWagonsCard);
            Assert.AreEqual(5,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasHaciendaWagon));
            Assert.AreEqual(World.TexasHaciendaLimit,world.MexicanHaciendaLimit(0));
            StringAssert.Contains("limit",world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasHaciendaWagonsCard}).reason);
            var wagon=world.Entities.First(e=>e.Alive&&e.def.id==World.TexasHaciendaWagon);
            var second=world.Entities.Last(e=>e.Alive&&e.def.id==World.TexasHaciendaWagon);
            var point=Site(world,wagon,World.MexicanHacienda);
            var treasury=world.Players[0].resources;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,item=World.MexicanHacienda,actors=new[]{wagon.id},point=point}));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Build,item=World.MexicanHacienda,actors=new[]{second.id},point=point}).accepted);
            Assert.AreEqual(treasury,world.Players[0].resources);
            world=Reload(world);
            Assert.AreEqual(OrderKind.DeployCaliforniaWagon,world.Get(wagon.id).orders.Single().kind);
            Until(world,()=>world.Entities.Count(e=>e.Alive&&e.Complete&&e.def.id==World.MexicanHacienda)==2);
            Assert.IsFalse(world.Get(wagon.id).Alive);
            Assert.IsFalse(world.Players[0].technologies.Contains(World.TexasStatehoodPermit));
        }

        [Test]
        public void ExistingHaciendaSheltersSettlersAndItsFireTracksTheLiveCrew()
        {
            var world=Revolt(Opening());
            var estate=world.Spawn(World.MexicanHacienda,0,Town(world).position+new Vector2(11,8));
            Deliver(world,World.TexasSettlementCard);
            var settlers=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.Worker).Take(2).ToArray();
            Assert.AreEqual(2,settlers.Length);
            for(int i=0;i<settlers.Length;i++)settlers[i].position=estate.position+new Vector2(4,-1+i*2);
            var infantry=world.Entities.First(e=>e.Alive&&e.def.id==World.TexasVolunteer);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,actors=new[]{infantry.id},target=estate.id}).accepted);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,actors=settlers.Select(e=>e.id).ToArray(),target=estate.id}));
            Until(world,()=>estate.occupants.Count==2);
            Assert.AreEqual(0,world.Attack(estate));
            Deliver(world,World.TexasFortifiedHaciendasCard);
            world=Reload(world);
            estate=world.Get(estate.id);
            Assert.AreEqual(10,world.Attack(estate),.001f);
            var enemy=world.Spawn("pike",1,estate.position+Vector2.right*10);
            enemy.hold=true;
            world.Fog.Reveal(0,estate.position,24);
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==estate.id&&e.target==enemy.id),40);
            Assert.AreEqual(10,world.Events.First(e=>e.kind=="Damage"&&e.entity==estate.id&&e.target==enemy.id).amount,.001f);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ungarrison,actors=new[]{estate.id}}));
            Assert.AreEqual(0,world.Attack(estate));
        }

        [Test]
        public void FortifiedHaciendaGunsReachAShipBeyondItsLandRange()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            Deliver(world,World.TexasFortifiedHaciendasCard);
            var estate=world.Spawn(World.MexicanHacienda,0,new Vector2(51,28));
            var settler=world.Spawn("villager",0,new Vector2(54.7f,28));
            var spotter=world.Spawn(World.TexasVolunteer,0,new Vector2(55,55));
            var gunboat=world.Spawn("gunboat",1,new Vector2(64,55));
            spotter.hold=gunboat.hold=true;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,actors=new[]{settler.id},target=estate.id}));
            Assert.Greater(Vector2.Distance(estate.position,gunboat.position)-4,world.RangedRange(estate));
            Assert.AreEqual(World.TexasHaciendaNavalRange,world.RangedRange(estate,gunboat));
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==estate.id&&e.target==gunboat.id),45);
            var hit=world.Events.First(e=>e.kind=="Damage"&&e.entity==estate.id&&e.target==gunboat.id);
            Assert.AreEqual("Siege",hit.message);
            Assert.AreEqual(75,hit.amount,.001f);
            Assert.AreEqual(5,world.Attack(estate),.001f);
            Assert.IsTrue(world.IsWater(gunboat.position));
        }

        [Test]
        public void Candidate297SaveGainsTheIndustryAndEstateShipments()
        {
            var rules=Catalog.Load();
            var previous=SnapshotCodec.Clone(rules);
            RemoveEconomyCards(previous);
            var world=Revolt(Opening(rules:previous));
            var estate=world.Spawn(World.MexicanHacienda,0,Town(world).position+Vector2.right*10);
            world=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual(0,world.Attack(world.Get(estate.id)));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasRobberBaronsCard}));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasFortifiedHaciendasCard}));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasHaciendaWagonsCard}));
        }
    }
}
