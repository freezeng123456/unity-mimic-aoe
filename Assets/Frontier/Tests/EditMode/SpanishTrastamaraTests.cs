using System;
using System.Linq;
using NUnit.Framework;

namespace Frontier.Tests
{
    public sealed class SpanishTrastamaraTests
    {
        [Test]
        public void DeliveriesSetTheQuoteAndARefundAllowsARevisedQuoteBeforeCompletion()
        {
            var world=Opening();
            var player=world.Players[0];
            var town=Town(world);
            Ship(world,World.SpanishUnctionCard);
            StepUntil(world,()=>player.shipments.Count==0,37);
            player.resources=new Cost(850,0,0);
            QueueAge(world,town,"spanish_quartermaster_2");
            StepUntil(world,()=>player.age==2,92);
            Assert.AreEqual(0,player.spanishAgeArrivals);
            Ship(world,"spanish_rodelero_company_2");
            StepUntil(world,()=>player.shipments.Count==0,40);
            Ship(world,World.SpanishTrastamaraCard);
            world.Tick(4.8f);
            Assert.AreEqual(0,world.SpanishTrastamaraQuote(0,3));
            StepUntil(world,()=>player.shipments.Count==0,1);
            Assert.AreEqual(2,world.SpanishTrastamaraQuote(0,3));
            Ship(world,"spanish_settlers_1");
            var quote=world.AgeCommitmentCost(0,3);
            player.resources=quote;
            Assert.AreEqual(2040,quote.food+quote.coin,.002f);
            QueueAge(world,town,"spanish_bishop_3");
            var entry=town.queue.Single();
            Assert.AreEqual(2,entry.spanishAgeQuote);
            Assert.AreEqual(91.3f,entry.duration,.002f);
            Assert.AreEqual(new Cost(),player.resources);
            var cold=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            var coldTown=cold.Get(town.id);
            var coldPlayer=cold.Players[0];
            StepUntil(cold,()=>coldPlayer.shipments.Count==0,35);
            Assert.AreEqual(3,cold.SpanishTrastamaraQuote(0,3));
            Assert.AreEqual(91.3f,coldTown.queue.Single().duration,.002f);
            Accept(cold.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{coldTown.id},index=0}));
            Assert.AreEqual(quote,coldPlayer.resources);
            QueueAge(cold,coldTown,"spanish_bishop_3");
            var replacement=coldTown.queue.Single();
            Assert.AreEqual(3,replacement.spanishAgeQuote);
            Assert.AreEqual(1960,replacement.paid.food+replacement.paid.coin,.002f);
            Assert.AreEqual(81.95f,replacement.duration,.002f);
            StepUntil(cold,()=>coldPlayer.age==3,84);
            Assert.IsTrue(coldPlayer.spanishTrastamaraRedeemed);
            Assert.AreEqual(0,cold.SpanishTrastamaraQuote(0,4));
            Assert.AreEqual(cold.Rules.Age(4).cost,cold.AgeCommitmentCost(0,4));
            TestContext.WriteLine($"TRASTAMARA_REQUOTE first=2040/91.30s replacement=1960/{replacement.duration:F2}s next=full");
        }

        [Test]
        public void ACharterDeliveredDuringAnAgeDoesNotChangeItsReceiptOrCarryOldArrivalsForward()
        {
            var world=Opening();
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(10000,10000,10000);
            var town=Town(world);
            QueueAge(world,town,"spanish_bishop_3");
            Ship(world,World.SpanishTrastamaraCard);
            StepUntil(world,()=>player.shipments.Count==0,6);
            Assert.AreEqual(110,town.queue.Single().duration);
            Assert.AreEqual(world.Rules.Age(3).cost,town.queue.Single().paid);
            StepUntil(world,()=>player.age==3,111);
            Assert.IsFalse(player.spanishTrastamaraRedeemed);
            Assert.AreEqual(0,world.SpanishTrastamaraQuote(0,4));
            Ship(world,"spanish_rodelero_company_2");
            StepUntil(world,()=>player.shipments.Count==0,40);
            QueueAge(world,town,"spanish_trade_consul_4");
            Assert.AreEqual(1,town.queue.Single().spanishAgeQuote);
            Assert.AreEqual(118.95f,town.queue.Single().duration,.002f);
            var edited=SnapshotCodec.Clone(world.CaptureState());
            var editedJob=edited.entities.Single(e=>e.state.id==town.id).queue.Single();
            editedJob.spanishAgeQuote=2;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,edited));
            editedJob.spanishAgeQuote=0;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,edited));
        }

        [Test]
        public void DefaultSpanishUsesARealCharterAndPaysForFortressFromTheNormalOpening()
        {
            var world=Opening();
            var simulation=new MatchSimulation(world,0,1);
            for(int step=0;step<10000&&!world.IsMatchEnded&&world.Players[0].age<3;step++)simulation.Step();
            var shipment=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="ShipmentArrived"&&e.message=="House of Trastámara arrived");
            var queue=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="SpanishTrastamaraCommitted");
            var firstFortress=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="AgeAdvanced"&&e.message=="Reached age 3");
            string report=$"time {world.Time:F1} age {world.Players[0].age} charter {shipment?.time:F1} queue {queue?.time:F1} completion {firstFortress?.time:F1}";
            TestContext.WriteLine(report);
            Assert.IsNotNull(shipment,report);
            Assert.IsNotNull(queue,report);
            Assert.IsNotNull(firstFortress,report);
            Assert.GreaterOrEqual(queue.time,shipment.time);
            Assert.AreEqual(110*(1-.085f*queue.amount),firstFortress.time-queue.time,.25f);
            Assert.IsTrue(world.Players[0].spanishTrastamaraRedeemed);
            TestContext.WriteLine($"TRASTAMARA_AI delivery={shipment.time:F1}s queued={queue.time:F1}s completed={firstFortress.time:F1}s counted={queue.amount}");
        }

        [Test]
        public void ADeliveryAtTheLimitStillLeavesAPositiveAgeDuration()
        {
            var world=Opening();
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(1200,0,1000);
            player.spanishAgeArrivals=World.SpanishTrastamaraLimit;
            player.shipsSent=World.SpanishTrastamaraLimit;
            Ship(world,World.SpanishTrastamaraCard);
            StepUntil(world,()=>player.shipments.Count==0,6);
            QueueAge(world,Town(world),"spanish_bishop_3");
            var job=Town(world).queue.Single();
            Assert.AreEqual(11,job.spanishAgeQuote);
            Assert.AreEqual(7.15f,job.duration,.002f);
            Assert.AreEqual(1320,job.paid.food+job.paid.coin,.002f);
            StepUntil(world,()=>player.age==3,9);
        }

        [Test]
        public void PreviousRulesRestoreAnOrdinaryPaidAgeWithoutInventingShipmentCredit()
        {
            var old=Opening(CatalogBeforeSpanishTrastamara(Catalog.Load()));
            old.Players[0].age=2;
            old.Players[0].resources=new Cost(5000,0,5000);
            QueueAge(old,Town(old),"spanish_bishop_3");
            var newer=World.Restore(Catalog.Load(),SnapshotCodec.Clone(old.CaptureState()));
            CollectionAssert.AreEqual(old.Players[0].deck,newer.Players[0].deck);
            Assert.AreEqual(0,newer.SpanishTrastamaraQuote(0,3));
            Assert.AreEqual(110,Town(newer).queue.Single().duration);
            StepUntil(newer,()=>newer.Players[0].age==3,112);
        }

        internal static RuleCatalog CatalogBeforeSpanishTrastamara(RuleCatalog rules)
        {
            var older=SpanishReconquistaTests.CatalogBeforeSpanishReconquista(rules);
            older.techs=older.techs.Where(t=>t.id!=World.SpanishTrastamara).ToArray();
            older.cards=older.cards.Where(c=>c.id!=World.SpanishTrastamaraCard).ToArray();
            return older;
        }

        private static World Opening(RuleCatalog rules=null)=>new World(rules??Catalog.Load(),314159,World.Spanish,"france",5,MapTopology.Frontier);
        private static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        private static void QueueAge(World world,EntityState town,string option)=>Accept(world.Issue(new GameCommand{
            player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=option}));
        private static void Ship(World world,string card)
        {
            var player=world.Players[0];
            if(player.shipmentTokens==0)world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Shipment quote fixture");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=card}));
        }
        private static void StepUntil(World world,Func<bool> done,int seconds)
        {
            for(int step=0;step<seconds*10&&!done();step++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition not met at "+world.Time);
        }
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
