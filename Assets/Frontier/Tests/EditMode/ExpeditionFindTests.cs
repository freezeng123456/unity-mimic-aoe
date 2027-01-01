using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ExpeditionFindTests
    {
        private static EntityState Pathfinder(World w,int player=0)=>
            w.Entities.First(e=>e.owner==player&&(e.def.tags&Tags.Explorer)!=0);

        private static void Claim(World w,TreasureState site,bool contest=false)
        {
            var cache=w.Get(site.entity);
            foreach(int id in site.guards)w.Remove(w.Get(id),0);
            for(int i=0;i<(contest?2:1);i++)
            {
                var unit=Pathfinder(w,i);
                unit.position=unit.previousPosition=cache.position+Vector2.right*(i==0?-1.4f:1.4f);
                w.Fog.Tick(w.Entities);
                var result=w.Issue(new GameCommand{player=i,kind=CommandKind.Order,actors=new[]{unit.id},
                    order=OrderKind.Claim,target=cache.id});
                Assert.IsTrue(result.accepted,result.reason);
            }
            for(int i=0;i<42&&cache.Alive;i++)w.Tick();
            Assert.IsFalse(cache.Alive);
            Assert.AreEqual(1,w.Events.Count(e=>e.kind=="ExpeditionFind"&&e.entity==cache.id));
        }

        [Test]
        public void RescuedSettlerUsesPopulationAndFullRosterGetsRealFoodCrate()
        {
            var w=new World(Catalog.Load());
            var camps=w.Treasures.Where(t=>t.definition.xp>0).ToList();
            Assert.AreEqual(ExpeditionFind.None,w.TreasureFind(0,camps.Last()));
            int workers=w.WorkerCountIncludingProduction(0);
            int pop=w.Players[0].usedPopulation;
            Claim(w,camps[0],true);
            Assert.AreEqual(workers+1,w.WorkerCountIncludingProduction(0));
            Assert.AreEqual(pop+1,w.Players[0].usedPopulation);
            w=World.Restore(w.Rules,w.CaptureState());
            var p=w.Players[0];
            while(p.usedPopulation<p.populationCap)w.Spawn("villager",0,new Vector2(29,21));
            int cap=p.usedPopulation;
            Claim(w,w.Treasures.Last(t=>t.definition.xp>0));
            Assert.AreEqual(cap,p.usedPopulation);
            Assert.IsTrue(w.Entities.Any(e=>e.owner==0&&e.def.id=="crate_food"&&e.remaining==80));
        }

        [TestCase(MapTopology.Frontier,1,ExpeditionFind.FieldGlass)]
        [TestCase(MapTopology.TwinTrails,2,ExpeditionFind.TrailRations)]
        [TestCase(MapTopology.Winding,1,ExpeditionFind.LoggingSaws)]
        [TestCase(MapTopology.Sahel,1,ExpeditionFind.GoldSluice)]
        [TestCase(MapTopology.GeneratedStrait,1,ExpeditionFind.RiverNets)]
        public void MapPrizesArePairedFunctionalAndSurviveLoad(string map,int seed,ExpeditionFind expected)
        {
            var w=new World(Catalog.Load(),seed,mapId:map);
            var camps=w.Treasures.Where(t=>t.definition.crates.coin>0).ToList();
            foreach(var site in camps)
            {
                w.Fog.Reveal(0,w.Get(site.entity).position,9);
                Assert.AreEqual(expected,w.TreasureFind(0,site));
            }
            float Value(World world)
            {
                if(expected==ExpeditionFind.FieldGlass)return world.VisionRange(Pathfinder(world));
                if(expected==ExpeditionFind.TrailRations)return world.Speed(Pathfinder(world));
                bool river=expected==ExpeditionFind.RiverNets;
                var source=world.Entities.First(e=>river?e.def.id=="fish":e.def.id==(expected==ExpeditionFind.LoggingSaws?"tree":"mine"));
                var worker=river?world.Spawn(world.Rules.entities.First(e=>e.fishingBoat).id,0,source.position):
                    world.Entities.First(e=>e.owner==0&&e.Worker);
                return world.GatherRate(worker,source);
            }
            float initial=Value(w);
            Claim(w,camps[0]);
            var copy=World.Restore(w.Rules,w.CaptureState());
            Assert.AreEqual(expected,copy.Players[0].expeditionFind);
            Assert.AreEqual(ExpeditionFind.None,copy.Players[1].expeditionFind);
            Assert.Greater(Value(copy),initial);
            copy.Fog.Reveal(0,w.Get(camps[1].entity).position,9);
            Assert.AreEqual(ExpeditionFind.Provisions,copy.TreasureFind(0,copy.Treasures.First(t=>t.entity==camps[1].entity)));
        }

        [Test]
        public void FlightStopsAtRockWall()
        {
            var w=new World(Catalog.Load());
            var animal=w.Spawn("deer",-1,new Vector2(60,78));
            animal.facing=Vector2.right;
            animal.herdRunUntil=1.65f;
            for(int i=0;i<20;i++)
            {
                w.Tick();
                Assert.IsTrue(w.Navigation.IsWalkable(animal.position,animal.def.radius));
                Assert.Less(animal.position.x,63);
            }
        }

        [TestCase(-1)][TestCase(1)]
        public void FirstHarvestDrivesUnworkedDeerAwayFromHunterWithNoJumpAcrossSave(int direction)
        {
            var w=new World(Catalog.Load());
            var worker=w.Entities.First(e=>e.owner==0&&e.Worker);
            var prey=w.Spawn("deer",-1,new Vector2(49,75));
            var other=w.Spawn("deer",-1,prey.position+Vector2.up*3);
            worker.position=prey.position-Vector2.right*(direction*1.4f);
            w.Fog.Tick(w.Entities);
            var result=w.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{worker.id},
                order=OrderKind.Gather,target=prey.id});
            Assert.IsTrue(result.accepted,result.reason);
            var start=other.position;
            for(int i=0;i<4;i++)w.Tick();
            Assert.Less(prey.remaining,prey.def.amount);
            Assert.Greater(other.herdRunUntil,w.Time);
            Assert.Less((other.position-start).magnitude,1.5f);
            var copy=World.Restore(w.Rules,w.CaptureState());
            for(int i=0;i<15;i++){w.Tick();copy.Tick();}
            Assert.AreEqual(other.position,copy.Get(other.id).position);
            Assert.Greater((other.position.x-start.x)*direction,3f);
            Assert.AreEqual(new Vector2(49,75),prey.position);
        }
    }
}
