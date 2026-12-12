using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TradeTraditionTests : TraditionScenario
    {
        [Test] public void BellsFollowConnectedHousesAndChargeForTheActualResponders()
        {
            var first=Begin("coast",new Vector2(35,87));
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,first)).accepted);
            var bridge=At("house",first,16);
            At("house",bridge,16);
            At("house",bridge,42);
            var before=p.resources.food;
            Use(first);
            Assert.AreEqual(3,w.Entities.Count(e=>e.owner==0&&e.def.id=="militiaman"&&e.hold));
            Assert.AreEqual(120,before-p.resources.food);
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,first)).accepted);
        }

        [TestCase(3,250)] [TestCase(4,400)] [TestCase(5,550)]
        public void BankDebtOutlivesItsBranchAndConsumesFutureProduction(int age,int amount)
        {
            var bank=Begin("river");p.age=age;
            float before=p.resources.coin;
            Use(bank);
            Assert.AreEqual(before+amount,p.resources.coin);
            Assert.AreEqual(amount*1.2f,p.tradition.debt,.001);
            var branch=At("bank",bank,11);
            w.Remove(bank);Restore();
            w.TickEconomy(2);
            Assert.Less(p.tradition.debt,amount*1.2f);
            Assert.AreEqual(before+amount,p.resources.coin,.002);
            Until(()=>w.Time>=p.tradition.readyAt);
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,w.Get(branch.id))).accepted);
            w.TickEconomy(800);
            Assert.AreEqual(0,p.tradition.debt);
            Assert.Greater(p.resources.coin,before+amount);
        }

        [Test] public void FrenchHarvestWaitsForAnActualCaravanAfterReload()
        {
            Begin("france");
            var post=w.Spawn("trade_post",0,w.Get(w.TradeSockets[0].entity).position);
            var tree=At("tree",post,8,0,-1);
            var worker=At("coureur",tree,1.25f);
            w.Tick();
            Use(post);Order(worker,OrderKind.Gather,tree);
            float before=tree.remaining;
            w.TickEconomy(10);
            Order(worker,OrderKind.Stop);
            float stock=p.tradition.pelts;
            Assert.Greater(stock,0);
            Assert.AreEqual((before-tree.remaining)*.45f,stock,.001);
            Assert.AreEqual(0,w.Events.Count(e=>e.kind=="FurAuction"));
            Restore();
            Until(()=>w.Events.Exists(e=>e.kind=="FurAuction"),1800);
            Assert.AreEqual(stock,w.Events.Single(e=>e.kind=="FurAuction").amount,.001);
            Assert.AreEqual(0,p.tradition.pelts);
        }

        [TestCase(false)] [TestCase(true)]
        public void MailNeedsASafeReturnAndDoesNotSurviveCancellingTheRoute(bool cancel)
        {
            var station=Begin("wayfarer",new Vector2(45,25));
            var cart=At("caravan",town,6);
            At("escort",station,5);
            Use(station);
            Accept(new GameCommand{kind=CommandKind.TradeRoute,actors=new[]{cart.id},target=station.id});
            Until(()=>cart.returnPost>0);
            Assert.AreEqual(3,cart.routeLeg);
            Assert.AreEqual(Mathf.Round(cart.routeDistance*1.1f),cart.returnPost);
            Restore();cart=w.Get(cart.id);
            if(cancel)
            {
                Order(cart,OrderKind.Stop);
                Assert.IsFalse(w.Events.Any(e=>e.kind=="MailDelivered"));
            }
            else Until(()=>w.Events.Exists(e=>e.kind=="MailDelivered"));
            Assert.AreEqual(0,cart.returnPost);
        }

        [Test] public void SpanishDispatchOnlyAcceleratesTheFirstPendingDelivery()
        {
            var church=Begin("spanish");
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,church)).accepted);
            At("missionary",church,4);
            p.shipmentTokens=2;
            var card=p.deck.Select(id=>w.Rules.Card(id)).First(c=>c.age==1&&w.ShipmentReason(0,c.id)=="");
            Accept(new GameCommand{kind=CommandKind.Ship,item=card.id});
            float before=p.resources.coin;
            Use(church);
            Assert.AreEqual(before-45,p.resources.coin);
            Assert.AreEqual(Mathf.Min(18,card.travel),p.shipments[0].elapsed);
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,church)).accepted);
        }

        [Test] public void CavalryCarrySpoilsHomeOrLoseThem()
        {
            var stable=Begin("german");
            var rider=At("uhlan",stable,21);
            Use(stable);
            w.ApplyDamage(At("coureur",rider,2,0,1),10000,DamageKind.Melee,0,rider.id);
            Assert.AreEqual(45,rider.spoils);
            Restore();rider=w.Get(rider.id);
            float before=p.resources.coin;
            w.Tick(1);
            Assert.AreEqual(before,p.resources.coin);
            rider.position=stable.position+Vector2.right*6;
            w.Tick(1);
            Assert.AreEqual(before+45,p.resources.coin);
            Assert.AreEqual(0,rider.spoils);
            w.ApplyDamage(At("coureur",rider,2,0,1),10000,DamageKind.Melee,0,rider.id);
            w.Remove(rider,1);
            Assert.AreEqual(0,rider.spoils);
            w.Tick(1);
            Assert.AreEqual(before+45,p.resources.coin);
        }

        [Test] public void InsuranceSkimsRealCargoAndOnlyReimbursesEnemyDestruction()
        {
            var office=Begin("italian");
            Use(office);
            float before=p.resources.coin;
            Accept(new GameCommand{kind=CommandKind.ItalianTradeContract,actors=new[]{office.id},item="grain_cargo"});
            w.TickEconomy(51);
            Assert.AreEqual(before+130,p.resources.coin,.01);
            Assert.AreEqual(45,p.tradition.insurance);
            Restore();
            foreach(var killer in new[]{-1,1})
            {
                var house=At("house",office,10);
                house.paidConstruction=new Cost(0,100,0);
                w.Remove(house,killer);
                Assert.AreEqual(killer==-1?45:0,p.tradition.insurance);
            }
            Assert.AreEqual(before+175,p.resources.coin,.01);
        }

        [Test] public void InspectionTradesRevenueForLimitedVisionAtActualDelivery()
        {
            var customs=Begin("denmark");
            var destination=w.Entities.First(e=>e.owner==1&&e.def.id=="town").position;
            Use(customs);
            w.AwardXp(1,1800,0,"Test");
            Accept(new GameCommand{player=1,kind=CommandKind.Ship,item="france_coureurs_1"});
            Assert.AreNotEqual(VisibilityState.Visible,w.Fog.At(0,destination));
            Until(()=>p.tradition.inspectionUntil>w.Time);
            Assert.AreEqual(0,p.passiveIncome.coin);
            Assert.AreEqual(VisibilityState.Visible,w.Fog.At(0,destination));
            Restore();
            Until(()=>w.Fog.At(0,destination)!=VisibilityState.Visible);
            Assert.GreaterOrEqual(w.Time,p.tradition.inspectionUntil);
        }
    }
}
