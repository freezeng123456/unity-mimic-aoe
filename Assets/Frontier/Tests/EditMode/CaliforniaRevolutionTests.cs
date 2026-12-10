using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class CaliforniaRevolutionTests
    {
        internal static World Opening(string map=MapTopology.Frontier,RuleCatalog rules=null)
        {
            var world = new World(rules??Catalog.Load(), 314159, World.Mexico, "france", 5,map);
            var player = world.Players[0];
            player.age = 4;
            player.resources = new Cost(6500,6500,6500);
            world.AwardXp(0,4000,0,"California test");
            var town=Town(world);
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(-9,-12+i*7));
            return world;
        }

        internal static EntityState Town(World world) =>
            world.Entities.Single(e => e.owner == 0 && e.def.id == "town");

        internal static RuleCatalog CatalogBeforeCalifornia(RuleCatalog rules)
        {
            var previous=SnapshotCodec.Clone(rules);
            TexasStatehoodTests.RemoveStatehoodCard(previous);
            var route=previous.revolutions.Single(r=>r.id==World.CaliforniaRevolt);
            previous.entities=previous.entities.Where(e=>e.requiredRevolution!=route.id).ToArray();
            previous.techs=previous.techs.Where(t=>t.id is not (World.CaliforniaStatehoodPermit or World.CaliforniaTrail or World.MountainGoldRush or
                World.CaliforniaBlockade or World.CaliforniaSpies))
                .Where(t=>t.id!="mx_california_ranchos_permit"&&t.id!="mx_california_haciendas_permit"&&t.id!=World.CaliforniaBearFlagPermit).ToArray();
            previous.cards=previous.cards.Where(c=>!route.cards.Contains(c.id)).ToArray();
            previous.revolutions=previous.revolutions.Where(r=>r.id!=route.id).ToArray();
            return previous;
        }

        internal static World Reload(World world) => World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        private static void Accept(CommandResult result) => Assert.IsTrue(result.accepted,result.reason);
        private static GameCommand Train(EntityState site,string unit) =>
            new GameCommand { kind=CommandKind.Train,actors=new[]{site.id},item=unit };
        internal static GameCommand Declare(EntityState town) =>
            new GameCommand { kind=CommandKind.Revolution,actors=new[]{town.id},choice=World.CaliforniaRevolt };

        internal static void Deliver(World world,string id)
        {
            Accept(world.Issue(new GameCommand { kind=CommandKind.Ship,item=id }));
            world.Tick(world.Rules.Card(id).travel+.1f);
            Assert.IsFalse(world.Players[0].shipments.Any(shipment=>shipment.card==id));
        }

        [Test]
        public void ConvertsTheSameSettlersAndRebuildsAtTheHaciendaBeforeGoldRush()
        {
            var world=Opening();
            var town=Town(world);
            var estate=world.Spawn(World.MexicanHacienda,0,town.position+new Vector2(9,2));
            var stable=world.Spawn("stable",0,town.position+new Vector2(0,12));
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            worker.hp=world.MaxHp(worker)*.61f;
            Assert.IsFalse(world.Issue(Train(stable,World.Californio)).accepted);
            Accept(world.Issue(Declare(town)));
            Assert.AreEqual(new Cost(1000,1000,1000),town.queue.Single().paid);
            world=Reload(world);
            world.Tick(15.1f);
            Assert.AreEqual(World.Californio,world.Get(worker.id).def.id);
            Assert.That(world.Get(worker.id).hp/world.MaxHp(world.Get(worker.id)),Is.EqualTo(.61f).Within(.001f));
            Assert.AreEqual(World.CaliforniaRevolt,world.Players[0].revolutionId);
            Assert.IsFalse(world.Issue(Train(Town(world),"villager")).accepted);
            Assert.IsFalse(world.Issue(new GameCommand { kind=CommandKind.AdvanceAge,actors=new[]{town.id} }).accepted);
            Assert.IsFalse(world.Issue(new GameCommand { kind=CommandKind.Ship,item=World.TexasSettlementCard }).accepted);
            Accept(world.Issue(Train(world.Get(estate.id),"villager")));
            Accept(world.Issue(Train(world.Get(stable.id),World.Californio)));
            Accept(world.Issue(Train(Town(world),World.Californio)));
            var before=world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.Californio);
            world=Reload(world);
            world.Tick(35);
            Assert.AreEqual(before+2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.Californio));
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="villager"));
            Assert.AreEqual(PoliticalPhase.Revolutionary,world.Players[0].politicalPhase);
            world=Reload(world);

            Deliver(world,World.CaliforniaGoldRush);
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt,world.Players[0].politicalPhase);
            Assert.AreEqual(38,world.AutoRecruitInterval(0));
            Assert.IsFalse(world.Issue(Train(Town(world),"villager")).accepted);
            world=Reload(world);
            world.Tick(38.1f);
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="villager"));
        }

        [Test]
        public void CattleWorkOnOneEstateAndRanchosEnablesRiderWorkAndHarvest()
        {
            var world=Opening();
            var town=Town(world);
            var estate=world.Spawn(World.MexicanHacienda,0,town.position+new Vector2(9,2));
            Accept(world.Issue(Declare(town)));
            world.Tick(15.1f);
            Assert.AreEqual(60,world.UnitLimit(0,world.Rules.Entity(World.BeefCattle)));
            var rider=world.Entities.First(e=>e.owner==0&&e.def.id==World.Californio);
            rider.position=estate.position+new Vector2(-3.1f,0);
            var cow=world.Spawn(World.BeefCattle,0,estate.position+new Vector2(0,3));
            world.Tick(.1f);
            Assert.IsFalse(world.CanGather(rider,cow));
            Assert.IsFalse(world.CanGather(rider,estate));
            Assert.That(world.MexicanHaciendaFoodRate(estate),Is.EqualTo(1.15f).Within(.001f));
            Deliver(world,World.CaliforniaHaciendas);
            Assert.AreEqual(3,world.MexicanHaciendaLimit(0));
            var second=world.Spawn(World.MexicanHacienda,0,estate.position+new Vector2(0,7));
            world.Tick(.1f);
            Assert.That(world.MexicanHaciendaFoodRate(estate)+world.MexicanHaciendaFoodRate(second),Is.EqualTo(1.7f).Within(.001f));
            Accept(world.Issue(Train(estate,World.BeefCattle)));
            world=Reload(world);
            world.Tick(38);
            estate=world.Get(estate.id);
            rider=world.Get(rider.id);
            cow=world.Get(cow.id);
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.BeefCattle));
            Deliver(world,World.CaliforniaRanchos);
            Assert.IsTrue(world.CanGather(rider,cow));
            Assert.IsTrue(world.CanGather(rider,estate));
            var order = new GameCommand { kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{rider.id},target=estate.id,point=estate.position };
            Accept(world.Issue(order));
            world=Reload(world);
            for(int i=0;i<30;i++)world.Tick(.1f);
            Assert.That(world.Get(rider.id).work.target,Is.EqualTo(estate.id));
            Assert.That(world.Get(rider.id).work.resource,Is.EqualTo(ResourceKind.Food));
            // Place the herd on the rider's side of the estate to isolate the
            // harvest order from the tight exits between the two test buildings.
            var harvestCow=world.Get(cow.id);
            harvestCow.position=world.Get(rider.id).position+new Vector2(-1.65f,0);
            order.target=harvestCow.id;
            order.point=harvestCow.position;
            Accept(world.Issue(order));
            world.Tick(.1f);
            Assert.IsTrue(harvestCow.livestockHarvesting,world.Get(rider.id).status);
            Assert.AreEqual(0,world.LivestockFatteningRate(harvestCow));
        }

        [Test]
        public void GalleonPaysForRidersAndRetainsTheQueueAfterReload()
        {
            var world=Opening(MapTopology.River);
            var town=Town(world);
            var ship=world.Spawn(World.Galleon,0,new Vector2(60,18));
            Accept(world.Issue(Declare(town)));
            world.Tick(15.1f);
            Assert.IsFalse(world.Issue(Train(ship,World.TexasVolunteer)).accepted);
            Accept(world.Issue(Train(ship,World.Californio)));
            Assert.AreEqual(new Cost(120,0,0),ship.queue.Single().paid);
            world=Reload(world);
            int riders=world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.Californio);
            world.Tick(34.1f);
            Assert.AreEqual(riders+1,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.Californio));
        }

        [Test]
        public void HaciendaCollectsOnlyItsOwnCrates()
        {
            var world=Opening();
            var town=Town(world);
            var estate=world.Spawn(World.MexicanHacienda,0,town.position+new Vector2(9,2));
            Accept(world.Issue(Declare(town)));
            world.Tick(15.1f);
            Deliver(world,World.CaliforniaHaciendas);
            Assert.AreEqual(3,world.MexicanHaciendaLimit(0));
            foreach(var crate in world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id.StartsWith("crate_")).ToArray())
                world.Remove(crate);
            var owned=world.Spawn("crate_wood",0,estate.position+new Vector2(0,3));
            var foreign=world.Spawn("crate_wood",1,estate.position+new Vector2(0,4));
            owned.remaining=foreign.remaining=20;
            float before=world.Players[0].resources.wood;
            world.Tick(1);
            Assert.AreEqual(17,owned.remaining,.001);
            Assert.AreEqual(20,foreign.remaining,.001);
            Assert.AreEqual(before+3,world.Players[0].resources.wood,.001);
            world.FlushEconomyLog();
            Assert.IsTrue(world.Events.Any(e=>e.kind=="HaciendaCrateIncome"&&e.entity==owned.id&&e.message=="Wood"));
        }

        [Test]
        public void AiWithAnEstateDeclaresCaliforniaAndSendsGoldRush()
        {
            var world=Opening();
            for(int i=0;i<32;i++)world.Spawn("villager",0,Town(world).position+new Vector2(-10+i%8,-11+i/8));
            for(int i=0;i<8;i++)world.Spawn("hussar",0,Town(world).position+new Vector2(-11+i,11));
            var town=Town(world);
            world.Spawn(World.MexicanHacienda,0,town.position+new Vector2(9,2));
            var ai=new AiRevolution071(world,0,AiDifficultyProfile.From(world.Rules,"hard"));
            Assert.IsTrue(ai.TryCommit(town));
            Assert.AreEqual(World.CaliforniaRevolt,town.queue.Single().item);
            world.Tick(15.1f);
            Assert.IsTrue(ai.TryCommit(town));
            Assert.AreEqual(World.CaliforniaGoldRush,world.Players[0].shipments.Single().card);
            world.Tick(world.Rules.Card(World.CaliforniaGoldRush).travel+.1f);
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt,world.Players[0].politicalPhase);
        }

        [Test]
        public void OlderRulesRestoreAndCaliforniaRangedHitsSlowCavalry()
        {
            var world=Opening();
            var old=CatalogBeforeCalifornia(world.Rules);
            var oldWorld=new World(old,314159,World.Mexico,"france",5);
            Assert.IsFalse(World.Restore(world.Rules,oldWorld.CaptureState()).HasCaliforniaRevolt(0));
            var town=Town(world);
            Accept(world.Issue(Declare(town)));
            world.Tick(15.1f);
            var rider=world.Entities.First(e=>e.owner==0&&e.def.id==World.Californio);
            var target=world.Spawn("hussar",1,rider.position+new Vector2(7,0));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand { kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{rider.id},target=target.id }));
            for(int i=0;i<20&&world.MeleeSnareRemaining(target)<=0;i++)world.Tick(.1f);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="MeleeSnare"&&e.entity==rider.id&&e.message.StartsWith("Californio")));
            Assert.Greater(world.MeleeSnareRemaining(target),0);
        }
    }
}
