using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class CaliforniaUtilityWagonTests
    {
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static GameCommand Train(EntityState capitol,string unit)=>
            new GameCommand{kind=CommandKind.Train,actors=new[]{capitol.id},item=unit};
        static GameCommand Build(EntityState wagon,string building,Vector2 point)=>
            new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item=building,point=point};

        internal static void RemoveUtilityWagons(RuleCatalog rules)
        {
            bool Utility(string id)=>id is World.CaliforniaTradingPostWagon or World.CaliforniaOutpostWagon;
            rules.entities=rules.entities.Where(unit=>!Utility(unit.id)).ToArray();
            var trail=rules.Tech(World.CaliforniaTrail);
            trail.units=trail.units.Where(id=>!Utility(id)).ToArray();
        }

        static World Statehood(RuleCatalog rules=null)
        {
            var world=Opening(rules:rules);
            Accept(world.Issue(Declare(Town(world))));
            world.Tick(15.1f);
            Deliver(world,World.CaliforniaStatehoodCard);
            world.Spawn(World.CaliforniaCapitol,0,Town(world).position+new Vector2(8,4));
            return world;
        }

        static EntityState Capitol(World world)=>world.Entities.Single(e=>e.def.id==World.CaliforniaCapitol);

        static EntityState OpenTradeSite(World world)
        {
            var town=Town(world);
            foreach(var site in world.TradeSockets.Select(s=>world.Get(s.entity))
                .OrderBy(s=>(s.position-town.position).sqrMagnitude))
            {
                world.Fog.Reveal(0,site.position,12);
                if(world.CanBuild(0,"trade_post",site.position)=="")return site;
            }
            throw new AssertionException("No free trade route site");
        }

        static void Arrive(World world,int wagonId)
        {
            for(int i=0;i<650&&world.Get(wagonId).Alive;i++)world.Tick(.1f);
            Assert.IsFalse(world.Get(wagonId).Alive,world.Get(wagonId).status);
        }

        [Test]
        public void TradingPostWagonLocksItsSocketAndResumesItsRouteAndFoundationAfterReload()
        {
            var world=Statehood();
            var capitol=Capitol(world);
            var trade=world.Rules.Entity(World.CaliforniaTradingPostWagon);
            var outpost=world.Rules.Entity(World.CaliforniaOutpostWagon);
            Assert.AreEqual(new Cost(0,200,0),world.UnitCost(0,trade));
            Assert.AreEqual(new Cost(0,250,0),world.UnitCost(0,outpost));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Research,actors=new[]{capitol.id},item=World.CaliforniaTrail}));
            world.Tick(10.1f);
            Assert.AreEqual(new Cost(0,150,0),world.UnitCost(0,trade));
            Assert.AreEqual(new Cost(0,187.5f,0),world.UnitCost(0,outpost));
            Accept(world.Issue(Train(capitol,trade.id)));
            Assert.AreEqual(new Cost(0,150,0),capitol.queue.Single().paid);
            world.Tick(10.1f);

            var wagon=world.Entities.Single(e=>e.def.id==trade.id);
            var backup=world.Spawn(trade.id,0,capitol.position+new Vector2(-4,-5));
            Assert.AreEqual(trade.hp*1.25f,world.MaxHp(wagon),.001f);
            Assert.AreEqual(trade.speed*1.25f,world.Speed(wagon),.001f);
            Assert.IsFalse(world.Issue(Build(wagon,"trade_post",Town(world).position)).accepted);
            var socket=OpenTradeSite(world);
            var wood=world.Players[0].resources.wood;
            Accept(world.Issue(Build(wagon,"trade_post",socket.position+new Vector2(.4f,0))));
            Assert.That(world.Issue(Build(backup,"trade_post",socket.position)).reason,Does.Contain("deploying"));
            Assert.AreEqual(socket.position,wagon.orders.Single().point);
            world=Reload(world);
            Arrive(world,wagon.id);
            var post=world.TradingPostAt(socket.id);
            Assert.IsTrue(post.wagonFoundation);
            Assert.IsFalse(post.Complete);
            Assert.AreEqual(wood,world.Players[0].resources.wood,.001f);
            world=Reload(world);
            world.Tick(20.1f);
            post=world.Get(post.id);
            Assert.IsTrue(post.Complete);
            world.Tick(120);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="TradeDelivery"&&e.entity==post.id&&e.player==0));
        }

        [Test]
        public void OutpostWagonReservesTheLastWatchtowerSlotThroughTrainingAndDeployment()
        {
            var world=Statehood();
            var capitol=Capitol(world);
            foreach(int i in Enumerable.Range(0,World.CaliforniaOutpostLimit-1))
                world.Spawn("tower",0,new Vector2(12+8*i,8));
            Accept(world.Issue(Train(capitol,World.CaliforniaOutpostWagon)));
            Assert.AreEqual(new Cost(0,250,0),capitol.queue.Single().paid);
            Assert.That(world.Issue(Train(capitol,World.CaliforniaOutpostWagon)).reason,Does.Contain("limit"));
            world=Reload(world);
            world.Tick(10.1f);
            capitol=Capitol(world);
            var wagon=world.Entities.Single(e=>e.def.id==World.CaliforniaOutpostWagon);
            Assert.That(world.Issue(Train(capitol,World.CaliforniaOutpostWagon)).reason,Does.Contain("limit"));
            var town=Town(world).position;
            world.Fog.Reveal(0,town,25);
            var site=Enumerable.Range(0,48).Select(i=>i*Mathf.PI/24)
                .Select(a=>world.BuildPoint(0,"tower",town+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*12))
                .First(p=>world.CaliforniaWagonDeploymentReason(0,p,wagon.id)=="");
            float wood=world.Players[0].resources.wood;
            Accept(world.Issue(Build(wagon,"tower",site)));
            Arrive(world,wagon.id);
            var tower=world.Entities.Single(e=>e.def.id=="tower"&&e.position==site);
            Assert.IsTrue(tower.wagonFoundation);
            Assert.AreEqual(wood,world.Players[0].resources.wood,.001f);
            world=Reload(world);
            world.Tick(world.Rules.Entity("tower").time+.1f);
            Assert.IsTrue(world.Get(tower.id).Complete);
            Assert.That(world.Issue(Train(Capitol(world),World.CaliforniaOutpostWagon)).reason,Does.Contain("limit"));
        }

        [Test]
        public void PreviousStatehoodSaveCanCommissionBothNewWagons()
        {
            var rules=Catalog.Load();
            var old=SnapshotCodec.Clone(rules);
            TexasStatehoodTests.RemoveStatehoodCard(old);
            RemoveUtilityWagons(old);
            var world=World.Restore(rules,Statehood(old).CaptureState());
            Accept(world.Issue(Train(Capitol(world),World.CaliforniaTradingPostWagon)));
            Accept(world.Issue(Train(Capitol(world),World.CaliforniaOutpostWagon)));
        }

        [Test]
        public void AiCommitsAPaidTradingWagonToAVisibleRouteSite()
        {
            var world=Statehood();
            OpenTradeSite(world);
            var brain=new SkirmishAI(world,0);
            brain.Tick(.2f);
            var capitol=Capitol(world);
            Assert.AreEqual(World.CaliforniaTradingPostWagon,capitol.queue.Single().item);
            Assert.AreEqual(new Cost(0,200,0),capitol.queue.Single().paid);
            world.Tick(10.1f);
            var wagon=world.Entities.Single(e=>e.def.id==World.CaliforniaTradingPostWagon);
            OpenTradeSite(world);
            brain.Tick(brain.Difficulty.DecisionSeconds+.1f);
            Assert.AreEqual(OrderKind.DeployCaliforniaWagon,wagon.orders.Single().kind);
            Assert.IsNotNull(world.SocketAt(wagon.orders.Single().point));
        }
    }
}
