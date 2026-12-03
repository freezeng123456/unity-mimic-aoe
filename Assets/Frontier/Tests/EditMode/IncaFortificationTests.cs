using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IncaFortificationTests
    {
        private World world;
        private PlayerState owner=>world.Players[0];
        private EntityState town=>world.Entities.Single(entity=>entity.owner==0&&entity.def.id=="town");

        [SetUp] public void OpenSkirmish()
        {
            world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            owner.age=3;
            owner.resources=new Cost(3000,3000,2000);
        }

        [Test] public void FoundationsPayOnceAndCountAgainstTheAgeSpecificLimit()
        {
            var worker=world.Entities.First(unit=>unit.owner==0&&unit.Worker);
            owner.age=2;
            Assert.That(world.CanBuild(0,World.IncaRidgeCitadel,town.position),Is.EqualTo("Requires age 3"));
            owner.age=3;
            string id=World.IncaRidgeCitadel;
            var cost=world.EntityCost(0,world.Rules.Entity(id));
            var initial=owner.resources;
            Assert.IsTrue(Build(id,Site(id),worker).accepted);
            var foundation=world.Entities.Single(e=>e.def.id==id);
            Assert.IsFalse(foundation.Complete);
            Assert.AreEqual(initial+cost*(-1),owner.resources);
            Assert.That(Build(id,town.position,worker).reason,Does.Contain("limit reached (1)"));
            Assert.AreEqual(initial+cost*(-1),owner.resources);
            owner.age=4;
            Assert.IsTrue(Build(id,Site(id),worker).accepted);
            Assert.That(world.CanBuild(0,id,town.position),Does.Contain("limit reached (2)"));
            world.Remove(foundation,1);
            Assert.IsEmpty(world.CanBuild(0,id,Site(id)));
        }

        [Test] public void ShelterRestoresTheSamePopulationOnExitOrDestructionAndBlocksQueuedTrainingWhenFull()
        {
            var hall=world.Spawn(World.IncaReserveHall,0,Site(World.IncaReserveHall));
            var cost=world.Rules.Entity(World.IncaSlinger).population;
            var slinger=SpawnAtEdge(World.IncaSlinger,hall);
            var medic=SpawnAtEdge(World.IncaPriestess,hall);
            var guard=SpawnAtEdge(World.IncaGuard,hall);
            var settler=world.Entities.First(unit=>unit.owner==0&&unit.Worker);
            foreach(var ineligible in new[]{medic,settler})Assert.IsFalse(Garrison(ineligible,hall).accepted);
            Assert.IsTrue(Garrison(slinger,hall).accepted);
            Assert.IsTrue(Garrison(guard,hall).accepted);
            int fieldPopulation=owner.usedPopulation;
            Steps(12);
            Assert.AreEqual(0,slinger.garrisonedIn,"Slinger remains exposed during entry");
            Reload();
            hall=world.Get(hall.id);slinger=world.Get(slinger.id);guard=world.Get(guard.id);
            Until(()=>hall.occupants.Count==2);
            Assert.AreEqual(fieldPopulation-2,owner.usedPopulation);
            Assert.AreEqual(2,world.IncaReservePopulationSaved(hall));
            var tampered=world.CaptureState();
            tampered.players[0].state.usedPopulation++;
            Assert.That(Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,tampered)).Message,
                Does.Contain("Inca sheltered population"));
            Reload();
            hall=world.Get(hall.id);slinger=world.Get(slinger.id);guard=world.Get(guard.id);
            owner.populationCap=fieldPopulation;
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{hall.id},item=World.IncaSlinger}).accepted);
            Assert.AreEqual(cost,owner.reservedPopulation);
            Assert.IsTrue(Release(hall).accepted);
            Assert.AreEqual(fieldPopulation,owner.usedPopulation);
            Assert.AreEqual(0,slinger.garrisonedIn);
            Until(()=>hall.status=="Production waiting for housing",420);
            Assert.AreEqual(cost,owner.reservedPopulation);
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.IncaSlinger));
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{hall.id},index=0}).accepted);

            Assert.IsTrue(Garrison(slinger,hall).accepted);
            Assert.IsTrue(Garrison(guard,hall).accepted);
            Until(()=>hall.occupants.Count==2);
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{hall.id},item=World.IncaSlinger}).accepted);
            world.Remove(slinger);
            Assert.AreEqual(fieldPopulation-3,owner.usedPopulation,"Death releases only the one paid slot");
            Assert.AreEqual(cost,owner.reservedPopulation);
            world.Remove(hall,1);
            Assert.AreEqual(fieldPopulation-cost,owner.usedPopulation);
            Assert.AreEqual(0,owner.reservedPopulation);
            Assert.AreEqual(0,guard.garrisonedIn);
            Assert.IsTrue(world.Navigation.IsWalkable(guard.position,guard.def.radius));
            Reload();
        }

        [Test] public void CitadelShootsEmptyAndCrewOnlyAmplifiesLandFire()
        {
            var citadel=world.Spawn(World.IncaRidgeCitadel,0,Site(World.IncaRidgeCitadel));
            var enemy=world.Spawn("musketeer",1,citadel.position+Vector2.right*(citadel.def.width*.5f+7));
            enemy.hp=10000;
            world.Issue(new GameCommand{player=1,kind=CommandKind.Order,actors=new[]{enemy.id},order=OrderKind.Hold});
            Assert.AreEqual(30,Shot(citadel,enemy).damage,.01f);
            var soldier=SpawnAtEdge(World.IncaGuard,citadel);
            int population=owner.usedPopulation;
            Assert.IsTrue(Garrison(soldier,citadel).accepted);
            Until(()=>soldier.garrisonedIn==citadel.id);
            Assert.AreEqual(population,owner.usedPopulation);
            Assert.AreEqual(36,Shot(citadel,enemy).damage,.01f);
            world.Remove(enemy);
            // These stationary targets isolate both weapon domains at the same
            // distance, inside the land weapon's minimum range.
            var closePoint=citadel.position+Vector2.right*(citadel.def.width*.5f+1.7f);
            var walker=world.Spawn("musketeer",1,closePoint);
            walker.hp=10000;
            world.Issue(new GameCommand{player=1,kind=CommandKind.Order,actors=new[]{walker.id},order=OrderKind.Hold});
            Steps(45);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="Fire"&&e.entity==citadel.id&&e.target==walker.id));
            var vessel=world.Spawn("gunboat",1,closePoint);
            vessel.hp=10000;
            world.Issue(new GameCommand{player=1,kind=CommandKind.Order,actors=new[]{vessel.id},order=OrderKind.Hold});
            Assert.AreEqual(51,Shot(citadel,vessel).damage,.01f);
        }

        [Test] public void RidgeworksTravelsAtFullPopulationAndSharesThePaidBuildingLimit()
        {
            foreach(var animal in world.Entities.Where(e=>e.owner<0&&e.def.id is "deer" or World.Sheep or World.BeefCattle).ToArray())
                world.Remove(animal);
            Assert.Contains(World.IncaRidgeworksCard,DeckLibrary.Preset(world.Rules,World.Inca,"military"));
            owner.deck.Clear();
            owner.deck.Add(World.IncaRidgeworksCard);
            owner.shipmentTokens=1;
            owner.populationCap=owner.usedPopulation-1;
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=World.IncaRidgeworksCard}).accepted);
            Until(()=>owner.shipments.Count==0,360);
            var train=world.Entities.Single(e=>e.Alive&&e.def.id==World.IncaRidgeworksTrain);
            Assert.AreEqual(town.id,world.Events.Last(e=>e.kind=="ShipmentArrived").entity);
            Assert.That(world.ShipmentReason(0,World.IncaRidgeworksCard),Does.Contain("Already sent"));

            string fort=World.IncaRidgeCitadel;
            Vector2 site=Site(fort);
            var settler=world.Entities.First(e=>e.owner==0&&e.Worker);
            var competing=world.Spawn(World.IncaRidgeworksTrain,0,train.position+Vector2.right*2);
            Assert.IsTrue(Build(fort,site,train).accepted);
            Assert.That(world.RidgeworksDeploymentReason(0,site,competing.id),Does.Contain("Another Ridgeworks"));
            var otherSite=world.Navigation.FormationSlots(town.position+new Vector2(-12,5),220,1.8f)
                .First(p=>Vector2.Distance(p,site)>11&&world.CanBuild(0,fort,p)=="");
            Assert.IsTrue(Build(fort,otherSite,settler).accepted);
            Steps(80);
            Assert.IsTrue(train.Alive,"The pack waits when a paid foundation uses the only slot");
            world.Remove(world.Entities.Single(e=>e.Alive&&e.def.id==fort),1);
            Reload();
            train=world.Get(train.id);
            Assert.AreEqual(OrderKind.DeployRidgeCitadel,train.orders.Peek().kind);
            var livestock=world.Spawn(World.IncaLlama,0,site);
            Steps(50);
            Assert.IsTrue(train.Alive,"A new obstacle holds the pack outside construction");
            Assert.That(train.status,Does.Contain("Footprint occupied"));
            world.Remove(livestock);
            int baselineLosses=owner.losses;
            for(int i=0;i<250&&train.Alive;i++)world.Tick();
            Assert.IsFalse(train.Alive,$"{train.status} at {train.position}, intended site {site}. "+
                world.RidgeworksDeploymentReason(0,site,train.id));
            var foundation=world.Entities.Single(e=>e.Alive&&e.def.id==fort);
            Assert.IsFalse(train.Alive);
            Assert.AreEqual(baselineLosses,owner.losses);
            Assert.IsTrue(foundation.wagonFoundation);
            Assert.AreEqual(new Cost(),foundation.paidConstruction);
            Assert.That(world.RidgeworksDeploymentReason(0,otherSite,competing.id),Does.Contain("limit reached (1)"));
            Reload();
            foundation=world.Get(foundation.id);
            Until(()=>foundation.Complete,345);
            Assert.IsFalse(foundation.wagonFoundation);
            owner.age=4;
            Assert.IsEmpty(world.RidgeworksDeploymentReason(0,otherSite,competing.id));
        }

        [Test] public void PassEngineerRewardsAnotherPackWithoutConsumingAShipment()
        {
            var existing=world.Spawn(World.IncaRidgeCitadel,0,Site(World.IncaRidgeCitadel));
            float stocks=WoodCrates();
            var route=world.AgeChoices(0,4).Single(c=>c.id==World.IncaPassEngineerRoute);
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=route.id}).accepted);
            Reload();
            Until(()=>world.Entities.Any(e=>e.Alive&&e.def.id==World.IncaRidgeworksTrain),1500);
            Assert.AreEqual(4,owner.age);
            Assert.IsEmpty(owner.shipments);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="ShipmentSent"));
            Assert.IsTrue(world.Get(existing.id).Alive);
            Assert.That(world.Events,Has.Some.Matches<SimEvent>(e=>e.kind=="AgeRouteChosen"&&e.message==route.id));
            Assert.That(WoodCrates()-stocks,Is.EqualTo(200).Within(.01f));

            float WoodCrates()=>world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id=="crate_wood").Sum(crate=>crate.remaining);
        }

        [Test] public void RidgeMasonsUnlockTheFirstPackBeforeAHomeCityToken()
        {
            owner.age=2;
            owner.shipmentTokens=0;
            world.Players[1].age=3;
            var choice=new AiAgePlan(world,0).ChooseBranch(false);
            Assert.AreEqual(World.IncaRidgeMasonsRoute,choice);
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=choice}).accepted);
            Until(()=>world.Entities.Any(e=>e.Alive&&e.def.id==World.IncaRidgeworksTrain),1200);
            Assert.AreEqual(3,owner.age);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="AgeRouteChosen"&&e.message==choice));
            Assert.IsFalse(world.Events.Any(e=>e.kind=="ShipmentSent"));
        }

        private ProjectileState Shot(EntityState from,EntityState to)
        {
            float after=world.Time;
            Until(()=>world.Projectiles.Any(p=>p.source==from.id&&p.target==to.id&&p.firedAt>after));
            return world.Projectiles.First(p=>p.source==from.id&&p.target==to.id&&p.firedAt>after);
        }
        private EntityState SpawnAtEdge(string id,EntityState host)
        {
            var point=host.position-Vector2.up*(host.def.depth*.5f+1);
            world.Fog.Reveal(0,host.position,16);
            return world.Spawn(id,0,point);
        }
        private CommandResult Build(string building,Vector2 point,EntityState worker)=>world.Issue(new GameCommand
            {player=0,kind=CommandKind.Build,actors=new[]{worker.id},item=building,point=point});
        private CommandResult Garrison(EntityState unit,EntityState host)=>world.Issue(new GameCommand
            {player=0,kind=CommandKind.Order,order=OrderKind.Garrison,actors=new[]{unit.id},target=host.id});
        private CommandResult Release(EntityState host)=>world.Issue(new GameCommand
            {player=0,kind=CommandKind.Ungarrison,actors=new[]{host.id}});
        private Vector2 Site(string id)=>Enumerable.Range(8,13).SelectMany(radius=>Enumerable.Range(0,32)
            .Select(i=>town.position+new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16))*radius))
            .Select(point=>new Vector2(Mathf.Round(point.x),Mathf.Round(point.y)))
            .First(point=>world.CanBuild(0,id,point)=="");
        private void Reload()=>world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        private void Steps(int steps){for(int i=0;i<steps;i++)world.Tick();}
        private void Until(Func<bool> done,int steps=120)
        {
            for(int i=0;i<steps&&!done();i++)world.Tick();
            Assert.IsTrue(done(),"Expected state at "+world.Time.ToString("0.0")+"s");
        }
    }
}
