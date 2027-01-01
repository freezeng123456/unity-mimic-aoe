using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FrontierRegionTests
    {
        [TestCase(MapTopology.ThreeBridges)]
        [TestCase(MapTopology.PearlSound)]
        public void FourPlayerQuaysNeverConsumeTheLastLanding(string map)
        {
            for(int seed=-10;seed<20;seed++)
            {
                var layout=MapLayout.Create(map,seed,4);
                for(int i=0;i<4;i++)
                {
                    Assert.IsNotEmpty(layout.DockSites[i]);
                    Assert.IsNotEmpty(layout.LandingSites[i]);
                    foreach(var beach in layout.LandingSites[i])
                        foreach(var dock in layout.DockSites[i])
                            Assert.GreaterOrEqual(Vector2.Distance(dock,beach),10);
                }
            }
        }

        [TestCase(MapTopology.CedarPass)]
        [TestCase(MapTopology.BisonRange)]
        public void OverlandTradeAndTreasureCanBeReachedFromAllFourHomes(string map)
        {
            foreach(var seed in new[]{-19,7,37,314159})
            {
                var w=new World(Catalog.Load(),seed,new[]{"france","ottoman","indian","chinese"},new[]{0,1,2,3},5,map);
                var layout=w.Layout;
                for(int i=1;i<layout.TradeRoute.Length;i++)
                    Assert.IsTrue(w.Navigation.ClearLine(layout.TradeRoute[i-1],layout.TradeRoute[i],.5f));
                foreach(var start in layout.Starts)
                    foreach(var site in w.TradeSockets.Select(t=>t.entity).Concat(w.Treasures.Select(t=>t.entity)))
                    {
                        var p=w.Get(site).position;
                        var path=w.Navigation.FindPath(start.Explorer,p,.4f);
                        Assert.IsNotEmpty(path,map+" "+seed+" "+p);
                        Assert.Less((path.Last()-p).sqrMagnitude,.01f);
                    }
            }
        }

        [Test]
        public void EscortAndFishIncomeRequireRealParticipation()
        {
            var w=new World(Catalog.Load(),mapId:MapTopology.CedarPass);
            var spot=w.Get(w.TradeSockets[0].entity).position;
            var post=w.Spawn("trade_post",0,spot);
            w.Spawn("villager",0,spot+Vector2.left*4);
            w.Spawn("musketeer",0,spot+Vector2.right*4);
            w.Tick();
            Assert.IsFalse(w.CedarEscort(post));
            w.Spawn("musketeer",0,spot+Vector2.up*4);
            for(int i=0;i<150&&w.Players[0].tradeIncome.coin==0;i++)w.Tick();
            Assert.AreEqual(35,w.Players[0].tradeIncome.coin);

            w=new World(Catalog.Load(),mapId:MapTopology.PearlSound);
            w.Spawn("trade_post",0,w.Get(w.TradeSockets[1].entity).position);
            var fish=w.Entities.First(e=>e.def.id=="fish");
            var ship=w.Spawn("fishing_boat",0,fish.position+Vector2.right);
            w.Fog.Tick(w.Entities);
            Assert.AreEqual(0,w.PearlCatch(0));
            var result=w.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,
                target=fish.id,actors=new[]{ship.id},player=0});
            Assert.IsTrue(result.accepted,result.reason);
            for(int i=0;i<180&&w.Players[0].tradeIncome.coin==0;i++)w.Tick();
            Assert.AreEqual(6,w.Players[0].tradeIncome.coin);
            Assert.Greater(w.Players[0].gathered.food,0);
        }

        [Test]
        public void HuntingHoldsThePaymentForAnActualCaravan()
        {
            var w=new World(Catalog.Load(),mapId:MapTopology.BisonRange);
            var prey=w.Entities.First(e=>e.def.id==World.LakotaBison);
            var worker=w.Entities.First(e=>e.owner==0&&e.Worker);
            worker.position=prey.position+Vector2.right*1.3f;
            w.Fog.Tick(w.Entities);
            var result=w.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,
                target=prey.id,actors=new[]{worker.id},player=0});
            Assert.IsTrue(result.accepted,result.reason);
            for(int i=0;i<140;i++)w.Tick();
            var p=w.Players[0];
            Assert.Greater(p.rangePelts,1);
            Assert.AreEqual(0,p.tradeIncome.coin);
            w=World.Restore(w.Rules,w.CaptureState());
            w.Spawn("trade_post",0,w.Get(w.TradeSockets[1].entity).position);
            for(int i=0;i<520&&w.Players[0].tradeIncome.coin==0;i++)w.Tick();
            Assert.GreaterOrEqual(w.Players[0].tradeIncome.coin,Mathf.FloorToInt(p.rangePelts));
            Assert.Less(w.Players[0].rangePelts,1);
        }

        [TestCase(MapTopology.GeneratedDelta)]
        [TestCase(MapTopology.GeneratedRiver)]
        [TestCase(MapTopology.ThreeBridges)]
        [TestCase(MapTopology.Scenario)]
        public void BothBanksCanBuildAndBothHalvesOfTheTradeLoopPayOncePerLap(string map)
        {
            var rules=Catalog.Load();
            var w=map==MapTopology.Scenario
                ?new World(rules,ScenarioEditorSession.FromMap(rules,MapTopology.ThreeBridges,314159,2),
                    new[]{"coast","coast"},new[]{0,1})
                :new World(rules,314159,"france","ottoman",5,map);
            Assert.AreEqual(4,w.NeutralAllies.Count);
            Assert.AreEqual(4,w.TradeSockets.Count);
            Assert.AreEqual(3,w.TradeMonopolyRequiredPosts);
            if(!w.HasScenario)Assert.IsTrue(w.ConfigureMapObjective(World.TradeMonopolyMode).accepted);
            for(int i=0;i<4;i++)
            {
                var slot=w.TradeSockets[i];
                var point=w.Get(slot.entity).position;
                Assert.Less(Vector2.Distance(point,w.TradeRoute[slot.waypoint]),6);
                if(i%2==1)Assert.Less(Vector2.Distance(point+w.Get(w.TradeSockets[i-1].entity).position,new Vector2(128,128)),.01f);
                int owner=i%2;
                w.Fog.Reveal(owner,point,15);
                Assert.AreEqual("",w.CanBuild(owner,"trade_post",point));
                w.Spawn("trade_post",owner,point);
            }
            w=World.Restore(w.Rules,w.CaptureState());
            int cursor=w.Events.Count;
            for(int ticks=0;ticks<4200;ticks++)
            {
                w.Tick(.1f);
                while(cursor<w.Events.Count)
                {
                    var entry=w.Events[cursor++];
                    if(entry.kind!="TradeDelivery"||entry.target!=w.TradeSockets[0].entity)continue;
                    int laps=w.Events.Count(e=>e.kind=="TradeDelivery"&&e.target==entry.target);
                    foreach(var stop in w.TradeSockets)
                        Assert.AreEqual(laps,w.Events.Count(e=>e.kind=="TradeDelivery"&&e.target==stop.entity));
                    if(laps==2)return;
                }
            }
            Assert.Fail("The caravan did not complete the return trip");
        }

        [Test]
        public void BridgeIntelligenceRevertsToExploredRatherThanGivingPermanentVision()
        {
            var w=new World(Catalog.Load(),mapId:MapTopology.ThreeBridges);
            // The caravan starts at waypoint zero. Use its first outbound trade stop.
            var socket=w.TradeSockets.Where(x=>x.waypoint>0).OrderBy(x=>x.waypoint).First();
            var post=w.Spawn("trade_post",0,w.Get(socket.entity).position);
            Vector2 center=w.Layout.Bridges[2].Center;
            for(int i=0;i<900&&w.Players[0].bridgeWatchUntil==0;i++)w.Tick();
            Assert.AreEqual(VisibilityState.Visible,w.Fog.At(0,center));
            Assert.AreNotEqual(VisibilityState.Visible,w.Fog.At(1,center));
            w=World.Restore(w.Rules,w.CaptureState());
            w.Remove(w.Get(post.id));
            for(int i=0;i<190;i++)w.Tick();
            Assert.AreEqual(VisibilityState.Explored,w.Fog.At(0,center));
        }
    }
}
