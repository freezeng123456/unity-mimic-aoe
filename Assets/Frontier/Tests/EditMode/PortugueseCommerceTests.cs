using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PortugueseCommerceTests
    {
        [Test]
        public void FeitoriasScaleWithCompletedTownCentersAndStopWhenOneFalls()
        {
            var world = new World(Catalog.Load(),314159,World.Portuguese,"france",5);
            var town = world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var p = world.Players[0];
            CollectionAssert.Contains(p.deck,World.PortugueseFeitoriasCard);
            CollectionAssert.Contains(p.deck,World.PortugueseRoadCharterCard);
            Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules,"france",world.Rules.Card(World.PortugueseFeitoriasCard)));
            Earn(world,0);
            Accept(Ship(world,0,World.PortugueseFeitoriasCard));
            world.Tick(34);
            Assert.AreEqual(new Cost(),p.passiveIncome);
            world.Tick(2);
            Assert.IsTrue(world.HasFeitoriaIncome(town));
            MeasureIncome(world,1,10);

            p.resources=world.AgeCommitmentCost(0,2);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id},
                choice=world.AgeChoices(0,2)[0].id}));
            Advance(world,()=>world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id==World.CoveredWagon),120);
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.CoveredWagon);
            world.Fog.Reveal(0,town.position,23);
            var site=new[]{new Vector2(24,43),new Vector2(40,28),new Vector2(24,14),new Vector2(40,20)}
                .First(point=>world.CoveredWagonDeploymentReason(0,point,wagon.id)=="");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{wagon.id},item="town",point=site}));
            Advance(world,()=>world.Entities.Any(e=>e.Alive&&e.wagonFoundation&&e.def.id=="town"),60);
            var second=world.Entities.Single(e=>e.Alive&&e.wagonFoundation&&e.def.id=="town");
            Assert.IsFalse(world.HasFeitoriaIncome(second));
            MeasureIncome(world,1,10);
            world=Restore(world);
            var finished=world.Get(second.id);
            Advance(world,()=>finished.Complete,120);
            MeasureIncome(world,2,10);
            world.Remove(finished,1);
            MeasureIncome(world,1,10);
            TestContext.WriteLine("FEITORIAS_10SECONDS one=5F/2.4W/2.4C two=10F/4.8W/4.8C afterLoss=5F/2.4W/2.4C");
        }

        [Test]
        public void TeamCharterAllowsAnAgeOneAllyToFinishBothFreeUpgradesAndRivalsGetDeliveries()
        {
            var world=TeamWorld();
            int rival=PlacePost(world,1,1).id;
            int ally=PlacePost(world,2,2).id;
            world.Players[0].age=2;
            world.Players[2].resources=new Cost();
            Earn(world,0);
            Accept(Ship(world,0,World.PortugueseRoadCharterCard));
            Assert.IsFalse(world.Issue(Upgrade(world,ally,1)).accepted);
            world.Tick(36);
            Assert.IsTrue(world.HasPortugueseRoadCharter(2));
            Assert.IsFalse(world.HasPortugueseRoadCharter(1));
            Assert.AreEqual(1,world.Players[2].age);
            Assert.IsFalse(world.Issue(Upgrade(world,rival,1)).accepted);
            Assert.IsFalse(world.Issue(Upgrade(world,ally,2)).accepted);

            Accept(world.Issue(Upgrade(world,ally,1)));
            Assert.IsFalse(world.Issue(Upgrade(world,rival,1)).accepted);
            world.Tick(35);
            Assert.AreEqual(1,world.TradeRouteTier);
            Assert.IsTrue(world.CanSelectTradeResources(1));
            Accept(world.Issue(Upgrade(world,ally,2)));
            world.Tick(8);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Resign}));
            Assert.IsFalse(world.IsMatchEnded);
            Assert.IsTrue(world.HasPortugueseRoadCharter(2));
            var forged=world.CaptureState();
            forged.players[0].technologies=forged.players[0].technologies.Where(id=>id!=World.PortugueseRoadCharter).ToArray();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));

            world=Restore(world);
            Assert.AreEqual(ally,world.TradeRouteUpgradePost.id);
            Assert.AreEqual(new Cost(),world.TradeRouteUpgradePost.queue.Single().paid);
            world.Tick(47);
            Assert.AreEqual(2,world.TradeRouteTier);
            Assert.AreEqual(new Cost(),world.Players[2].spent);
            Assert.AreEqual(2*world.Rules.landmarks.caravanSpeed,world.TradeRouteSpeed,.001f);
            world=Restore(world);
            int eventCount=world.Events.Count;
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.TradeMode,actors=new[]{rival},index=(int)ResourceKind.Coin}));
            Advance(world,()=>world.Events.Skip(eventCount).Any(e=>e.kind=="TradeDelivery"&&e.entity==rival),95);
            var delivery=world.Events.Skip(eventCount).First(e=>e.kind=="TradeDelivery"&&e.entity==rival);
            Assert.AreEqual(world.Rules.landmarks.tradeResources.coin,delivery.amount,.01f);
            TestContext.WriteLine($"ROAD_CHARTER allyAge={world.Players[2].age} routeTier={world.TradeRouteTier} allyPaid=0 rivalCoins={delivery.amount:F1}");
        }

        [Test]
        public void APreviouslyPaidUpgradeKeepsItsReceiptAndRefundWhenTheTeamCharterArrives()
        {
            var world=TeamWorld();
            var ally=PlacePost(world,2,2);
            world.Players[0].age=2;
            var member=world.Players[2];
            member.age=2;
            member.resources=new Cost(200,200,0);
            Earn(world,0);
            Earn(world,2);
            Accept(Ship(world,0,World.PortugueseRoadCharterCard));
            StringAssert.Contains("active or in transit",Ship(world,2,World.PortugueseRoadCharterCard).reason);
            world.Tick(10);
            Accept(world.Issue(Upgrade(world,ally.id,1)));
            world.Tick(26);
            Assert.IsTrue(world.HasPortugueseRoadCharter(2));
            Assert.AreEqual(new Cost(200,200,0),ally.queue.Single().paid);
            world=Restore(world);
            Accept(world.Issue(new GameCommand{player=2,kind=CommandKind.CancelQueue,actors=new[]{ally.id},index=0}));
            Assert.AreEqual(new Cost(200,200,0),world.Players[2].refunded);
            Accept(world.Issue(Upgrade(world,ally.id,1)));
            Assert.AreEqual(new Cost(200,200,0),world.Players[2].resources);
            Assert.AreEqual(new Cost(),world.TradeRouteUpgradePost.queue.Single().paid);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EarlyAiUsesTheTeamCharterWhenTheTeamOwnsTheMajority(bool majority)
        {
            var world=TeamWorld();
            var sponsor=world.Players[0];
            sponsor.age=2;
            Earn(world,0);
            Accept(Ship(world,0,World.PortugueseRoadCharterCard));
            world.Tick(36);
            PlacePost(world,2,0);
            PlacePost(world,majority?0:1,1);
            PlacePost(world,3,2);
            world.Players[2].resources=new Cost();
            Assert.IsTrue(new MatchSimulation(world,2).Step());
            if(majority)
            {
                Assert.IsNotNull(world.TradeRouteUpgradePost);
                Assert.AreEqual(2,world.TradeRouteUpgradePost.owner);
                Assert.AreEqual(new Cost(),world.TradeRouteUpgradePost.queue.Single().paid);
            }
            else Assert.IsNull(world.TradeRouteUpgradePost);
        }

        [Test]
        public void PortugueseAiUsesFeitoriasAndASecondTownFromTheNormalOpening()
        {
            var world=new World(Catalog.Load(),314159,World.Portuguese,"france",5,MapTopology.Frontier);
            var simulation=new MatchSimulation(world,0,1);
            EntityState second=null;
            float recordedAt=0;
            for(int step=0;step<6500&&!world.IsMatchEnded;step++)
            {
                simulation.Step();
                var founded=world.Events.FirstOrDefault(e=>e.kind=="TownFoundationStarted"&&e.player==0);
                if(founded==null)continue;
                second=world.Get(founded.entity);
                if(world.HasFeitoriaIncome(second)){recordedAt=world.Time;break;}
            }
            var arrival=world.Events.FirstOrDefault(e=>e.kind=="ShipmentArrived"&&e.player==0&&e.message=="Feitorias arrived");
            Assert.IsNotNull(arrival);
            Assert.IsTrue(world.HasFeitoriaIncome(second));
            Assert.Greater(world.Players[0].passiveIncome.wood,0);
            TestContext.WriteLine($"PORTUGUESE_OPENING charterArrived={arrival.time:F1}s secondTownIncome={recordedAt:F1}s passiveWood={world.Players[0].passiveIncome.wood:F1}");
        }

        internal static RuleCatalog CatalogBeforePortugueseCommerce(RuleCatalog current)
        {
            var older=SpanishUnctionTests.CatalogBeforeSpanishUnction(current);
            older.techs=older.techs.Where(tech=>tech.id is not (World.PortugueseFeitorias or World.PortugueseRoadCharter)).ToArray();
            older.cards=older.cards.Where(card=>card.id is not (World.PortugueseFeitoriasCard or World.PortugueseRoadCharterCard)).ToArray();
            return older;
        }

        [Test]
        public void AnOrdinary275SaveRetainsItsEarlierDeckAndAQueuedPaidUpgrade()
        {
            var rules=CatalogBeforePortugueseCommerce(Catalog.Load());
            var world=new World(rules,314159,World.Portuguese,"coast",5);
            var post=PlacePost(world,0,0);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(200,200,0);
            Accept(world.Issue(Upgrade(world,post.id,1)));
            world.Tick(4);
            var restored=World.Restore(Catalog.Load(),SnapshotCodec.Clone(world.CaptureState()));
            CollectionAssert.AreEqual(world.Players[0].deck,restored.Players[0].deck);
            Assert.AreEqual(new Cost(200,200,0),restored.TradeRouteUpgradePost.queue.Single().paid);
            restored.Tick(31);
            Assert.AreEqual(1,restored.TradeRouteTier);
        }

        static World TeamWorld()=>new World(Catalog.Load(),314159,new[]{World.Portuguese,"france",World.Portuguese,"coast"},
            new[]{0,1,0,1},2,MapTopology.Frontier);
        static EntityState PlacePost(World world,int owner,int index)=>
            world.Spawn("trade_post",owner,world.Get(world.TradeSockets[index].entity).position);
        static World Restore(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        static void Earn(World world,int player)=>world.AwardXp(player,world.Rules.initialXp,0,"Commerce fixture");
        static CommandResult Ship(World world,int player,string card)=>world.Issue(new GameCommand{player=player,kind=CommandKind.Ship,item=card});
        static GameCommand Upgrade(World world,int post,int tier)=>new GameCommand{player=world.Get(post).owner,kind=CommandKind.UpgradeTradeRoute,actors=new[]{post},index=tier};
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Advance(World world,Func<bool> done,int maxSeconds)
        {
            for(int i=0;i<maxSeconds*10&&!done()&&!world.IsMatchEnded;i++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition was not reached at "+world.Time);
        }

        static void MeasureIncome(World world,int towns,float seconds)
        {
            var player=world.Players[0];
            Cost before=player.passiveIncome;
            float xp=player.xp;
            world.Tick(seconds);
            Cost delta=player.passiveIncome;
            Assert.AreEqual(.5f*towns*seconds,delta.food-before.food,.02f);
            Assert.AreEqual(.24f*towns*seconds,delta.wood-before.wood,.02f);
            Assert.AreEqual(.24f*towns*seconds,delta.coin-before.coin,.02f);
            Assert.AreEqual(xp,player.xp,.01f);
        }
    }
}
