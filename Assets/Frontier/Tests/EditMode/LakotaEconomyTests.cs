using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class LakotaEconomyTests
    {
        [Test]
        public void FreeMarketplaceBesideMineUsesItsFiniteStockAndRebuildKeepsIt()
        {
            var world=new World(Catalog.Load(),314159,World.Lakota,"france",5);
            var player=world.Players[0];
            var worker=world.Entities.First(actor=>actor.owner==0&&actor.Worker);
            var mine=world.Entities.Where(actor=>actor.def.id=="mine")
                .OrderBy(actor=>Vector2.Distance(actor.position,worker.position)).First();
            world.Fog.Reveal(0,mine.position,14);
            Assert.IsFalse(world.CanGather(worker,mine));
            Assert.IsFalse(world.Issue(Gather(worker,mine)).accepted);
            Assert.IsNotEmpty(world.CanBuild(0,World.LakotaTribalMarketplace,mine.position));
            var point=FindSite(world,World.LakotaTribalMarketplace,mine.position,6);
            var cash=player.resources;
            var market=Build(world,worker,World.LakotaTribalMarketplace,point);
            Assert.AreEqual(cash,player.resources,"The free market still uses a real build order");
            Assert.AreEqual(mine.id,world.TribalMarketplaceMine(market)?.id);
            Assert.IsFalse(world.CanGather(worker,mine),"Construction must finish first");
            Until(world,()=>market.Complete,90);
            var rival=world.Spawn("villager",1,mine.position+Vector2.right*3);
            world.Fog.Reveal(1,mine.position,8);
            Assert.IsTrue(world.CanGather(rival,mine),"Ordinary miners retain access to the uncovered deposit");
            Assert.IsFalse(world.CanGather(rival,market));
            // The rival's live melee attack triggers the normal gatherer
            // retreat. Isolate the worksite continuation from that response.
            world.Remove(rival);

            float stock=mine.remaining,coin=player.resources.coin;
            Accept(world.Issue(Gather(worker,market)));
            Assert.AreEqual(mine.id,worker.orders.Peek().target);
            var snapshot=world.CaptureState();
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(snapshot));
            Assert.AreEqual(JsonUtility.ToJson(snapshot),JsonUtility.ToJson(restored.CaptureState()));
            world=restored;player=world.Players[0];mine=world.Get(mine.id);worker=world.Get(worker.id);market=world.Get(market.id);
            for(int i=0;i<500&&player.resources.coin<=coin+2;i++)world.Tick(.1f);
            Assert.Greater(player.resources.coin,coin+2,
                $"t={world.Time:F2} worker={worker.position} hp={worker.hp:F2} {worker.status} orders={worker.orders.Count} " +
                $"market={market.position} edge={world.EdgeDistance(worker,market):F3} mine={mine.position} stock={mine.remaining:F3}");
            Assert.AreEqual(stock-mine.remaining,player.resources.coin-coin,.025f);
            stock=mine.remaining;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Demolish,actors=new[]{market.id}}));
            Assert.IsFalse(world.CanGather(worker,mine));
            market=Build(world,worker,World.LakotaTribalMarketplace,point);
            Assert.AreEqual(stock,world.TribalMarketplaceMine(market).remaining);
        }

        [Test]
        public void MarketplacePaysOnlyTenWorkersWhenElevenArriveTogether()
        {
            var world=new World(Catalog.Load(),314159,World.Lakota,"france",5);
            var builder=world.Entities.First(actor=>actor.owner==0&&actor.Worker);
            var mine=world.Entities.Where(actor=>actor.def.id=="mine")
                .OrderBy(actor=>Vector2.Distance(actor.position,builder.position)).First();
            world.Fog.Reveal(0,mine.position,14);
            var point=FindSite(world,World.LakotaTribalMarketplace,mine.position,6);
            var market=Build(world,builder,World.LakotaTribalMarketplace,point);
            Until(world,()=>market.Complete,90);

            const int participants=11;
            var workers=new EntityState[participants];
            for(int i=0;i<participants;i++)
            {
                float angle=i*2*Mathf.PI/participants;
                var at=market.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*2.6f;
                workers[i]=world.Spawn(world.WorkerDefinition(0).id,0,at);
                Assert.Less(world.EdgeDistance(workers[i],market),1.5f);
            }
            Tick(world,.1f);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=workers.Select(worker=>worker.id).ToArray(),
                order=OrderKind.Gather,target=market.id}));
            float stock=mine.remaining;
            float yieldPerWorker=world.GatherRate(workers[0],mine)*.1f;
            world.TickEconomy(.1f);
            Assert.AreEqual(World.TribalMarketplaceWorkerLimit*yieldPerWorker,stock-mine.remaining,.02f);
            StringAssert.Contains("Waiting for a Tribal Marketplace",workers.Last().status);
        }

        private static Vector2 FindSite(World world,string building,Vector2 center,int radius)
            =>Enumerable.Range(-radius,radius*2+1).SelectMany(y=>Enumerable.Range(-radius,radius*2+1).Select(x=>center+new Vector2(x,y)))
                .Where(point=>world.CanBuild(0,building,point)=="")
                .OrderBy(point=>(point-center).sqrMagnitude).First();

        private static EntityState Build(World world,EntityState worker,string building,Vector2 point)
        {
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{worker.id},item=building,point=point}));
            return world.Entities.Last(actor=>actor.Alive&&actor.owner==0&&actor.def.id==building);
        }

        private static GameCommand Gather(EntityState worker,EntityState source)=>new GameCommand
            {player=worker.owner,kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Gather,target=source.id};
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static void Tick(World world,float seconds)
        {
            for(int i=0;i<Mathf.RoundToInt(seconds*10);i++)world.Tick(.1f);
        }
        private static void Until(World world,Func<bool> done,float seconds)
        {
            for(int i=0;i<Mathf.RoundToInt(seconds*10)&&!done();i++)world.Tick(.1f);
            Assert.IsTrue(done());
        }
    }
}
