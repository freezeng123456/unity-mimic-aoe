using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class RegionalTradeTests
    {
        [TestCase(MapTopology.TwinTrails)]
        [TestCase(MapTopology.SaltBasin)]
        [TestCase(MapTopology.CoralIsles)]
        [TestCase(MapTopology.CedarPass)]
        [TestCase(MapTopology.BisonRange)]
        [TestCase(MapTopology.ThreeBridges)]
        [TestCase(MapTopology.PearlSound)]
        public void SeededOpeningsAndTradeSurviveRestore(string map)
        {
            var rules=Catalog.Load();
            foreach(int seed in new[]{-19,0,37,314159})
            foreach(int players in new[]{2,4})
            {
                var world=new World(rules,seed,Enumerable.Repeat("france",players).ToArray(),new[]{0,1,0,1}.Take(players).ToArray(),5,map);
                var layout=world.Layout;
                Assert.AreEqual(map==MapTopology.ThreeBridges?4:3,world.TradeSockets.Count);
                foreach(var site in world.TradeSockets)
                {
                    var point=world.Get(site.entity).position;
                    world.Fog.Reveal(0,point,15);
                    Assert.AreEqual("",world.CanBuild(0,"trade_post",point),map+" "+seed+" "+players+" "+point);
                }
                if(players==2)
                    foreach(var award in world.Treasures.GroupBy(t=>t.definition.entity))
                    {
                        var points=award.Select(t=>world.Get(t.entity).position).ToArray();
                        Assert.AreEqual(2,points.Length);
                        Assert.Less((points[0]+points[1]-new Vector2(128,128)).sqrMagnitude,.01f,map+" "+award.Key);
                    }
                if(map==MapTopology.CoralIsles)
                {
                    var regions=new[]{layout.Starts[0].Town,layout.Starts[1].Town,layout.TradeRoute[4],layout.ObjectiveSites[0],layout.ObjectiveSites[1]};
                    Assert.AreEqual(5,regions.Select(layout.LandRegion).Distinct().Count());
                }
                if(map==MapTopology.SaltBasin)foreach(var start in layout.Starts)
                    Assert.Less(Vector2.Distance(start.Resources[28].Position,new Vector2(64,64)),21);
                if(seed==314159)
                {
                    var copy=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
                    CollectionAssert.AreEqual(world.TradeRoute,copy.TradeRoute);
                    CollectionAssert.AreEqual(world.TradeSockets.Select(x=>x.waypoint),copy.TradeSockets.Select(x=>x.waypoint));
                }
            }
        }

        [Test] public void AlliedTrailLinkRequiresBothActivePostsAndEndsWhenOneIsLost()
        {
            var w=new World(Catalog.Load(),314159,new[]{"france","ottoman","river","coast"},new[]{0,1,0,1},5,MapTopology.TwinTrails);
            var a=w.Get(w.TradeSockets[0].entity);var b=w.Get(w.TradeSockets[2].entity);
            w.Spawn("trade_post",0,a.position);
            var other=w.Spawn("trade_post",2,b.position,false);
            Assert.IsFalse(w.LinkedTrail(0,a.id));
            other.construction=1;
            Assert.IsTrue(w.LinkedTrail(0,a.id));
            Assert.IsTrue(w.LinkedTrail(2,b.id));
            Assert.IsFalse(w.LinkedTrail(1,a.id));
            Assert.IsFalse(w.LinkedTrail(0,w.TradeSockets[1].entity));
            w.Remove(other);
            Assert.IsFalse(w.LinkedTrail(0,a.id));
        }

        [TestCase(MapTopology.TwinTrails)]
        [TestCase(MapTopology.SaltBasin)]
        [TestCase(MapTopology.CoralIsles)]
        public void ActualCaravanCreditsEachPostOnceOnFirstPass(string map)
        {
            var w=new World(Catalog.Load(),314159,"france","ottoman",5,map);
            foreach(var socket in w.TradeSockets)w.Spawn("trade_post",0,w.Get(socket.entity).position);
            if(map==MapTopology.CoralIsles)foreach(var dock in w.Layout.DockSites[0])w.Spawn("dock",0,dock);
            for(int i=0;i<1800&&w.Events.Count(e=>e.kind=="TradeDelivery"&&e.message=="XP")<3;i++)w.Tick();
            var receipts=w.Events.Where(e=>e.kind=="TradeDelivery"&&e.message=="XP").ToArray();
            Assert.AreEqual(3,receipts.Length);
            for(int i=0;i<3;i++)
            {
                var reward=receipts.Single(e=>e.target==w.TradeSockets[i].entity);
                Assert.AreEqual(w.Rules.landmarks.tradeXp*(map==MapTopology.TwinTrails&&i!=1?1.5f:1),reward.amount,.01f);
            }
            Assert.AreEqual(map==MapTopology.SaltBasin?30:0,w.Players[0].tradeIncome.coin);
            Assert.AreEqual(map==MapTopology.CoralIsles?90:0,w.Players[0].tradeIncome.food);
        }
    }
}
