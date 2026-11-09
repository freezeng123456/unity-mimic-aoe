using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class JapaneseConsulateResearch112Tests
    {
        [Test]
        public void ClanOfferingsReachEachCastleOnceAndSurviveMeijiWhileWaitingForHousing()
        {
            var world=Japan(out var consulate);
            Relation(world,consulate,"isolation");
            Assert.IsFalse(world.Issue(Recruit(consulate,World.ClanOfferings)).accepted);
            var first=world.Spawn(World.JapaneseCastle,0,new Vector2(35,18));
            var second=world.Spawn(World.JapaneseCastle,0,new Vector2(51,24));
            int firstId=first.id,secondId=second.id;
            int[] occupants=new int[world.Players[0].populationCap];
            for(int i=0;i<occupants.Length;i++)
                occupants[i]=world.Spawn("ashigaru",0,new Vector2(25+i%7*1.4f,42+i/7*1.4f)).id;

            float export=world.Players[0].export;
            var offering=World.GetConsulateResearchOrder(World.ClanOfferings);
            Accept(world.Issue(Recruit(consulate,offering.id)));
            Assert.AreEqual(export-offering.exportCost,world.Players[0].export,.001f);
            Assert.IsFalse(world.Issue(Recruit(consulate,offering.id)).accepted);
            Assert.IsFalse(world.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{consulate.id},index=0}).accepted);
            Accept(world.Issue(Recruit(consulate,World.MeijiRestorationTechnology)));

            world=World.Restore(world.Rules,world.CaptureState());
            Until(world,()=>world.Players[0].technologies.Contains(offering.id),35);
            Assert.AreEqual(World.ClanOfferingJob,world.Get(firstId).queue.Single().kind);
            Assert.AreEqual(World.ClanOfferingJob,world.Get(secondId).queue.Single().kind);
            Assert.AreEqual(0,world.Players[0].reservedPopulation);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="ClanOfferingArrived"));
            Until(world,()=>world.HasMeijiRestoration(0),World.MeijiRestorationSeconds+5);
            world=World.Restore(world.Rules,world.CaptureState());

            for(int i=0;i<4;i++)world.Remove(world.Get(occupants[i]));
            Until(world,()=>world.Events.Count(e=>e.kind=="ClanOfferingArrived")==2,6);
            var arrivals=world.Events.Where(e=>e.kind=="ClanOfferingArrived").ToArray();
            Assert.AreEqual(2,arrivals.Length);
            CollectionAssert.AreEquivalent(new[]{firstId,secondId},arrivals.Select(e=>e.entity).ToArray());
            Assert.IsTrue(arrivals.All(e=>e.message=="meiji_grenadier"));
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="meiji_grenadier"));
            Assert.IsFalse(world.Issue(Recruit(world.Get(consulate.id),offering.id)).accepted);
        }

        [Test]
        public void SpanishResearchOrdersKeepPaidQueueAndPermanentBenefitsAcrossChangingRelations()
        {
            var world=Japan(out var consulate);
            Relation(world,consulate,"spanish");
            var marine=World.GetConsulateResearchOrder(World.MerchantMarine);
            var trade=World.GetConsulateResearchOrder(World.NanbanTrade);
            float export=world.Players[0].export;
            Accept(world.Issue(Recruit(consulate,marine.id)));
            Accept(world.Issue(Recruit(consulate,trade.id)));
            Assert.AreEqual(export-marine.exportCost-trade.exportCost,world.Players[0].export,.001f);
            Assert.IsFalse(world.Issue(Recruit(consulate,trade.id)).accepted);

            var forged=world.CaptureState();
            var row=forged.entities.Single(e=>e.state.id==consulate.id);
            row.queue[1]=SnapshotCodec.Clone(row.queue[0]);
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));

            Until(world,()=>world.Players[0].technologies.Contains(marine.id),35);
            Assert.AreEqual(1.35f,world.ConsulateShipmentRate(0),.001f);
            const string card="japanese_orchard_food_1";
            Assert.IsTrue(world.Players[0].deck.Contains(card));
            world.AwardXp(0,400,0,"Test shipment readiness");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=card}));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=card}));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.ConsulateRelation,actors=new[]{consulate.id},item="dutch"}));
            float paid=world.Players[0].export;
            world=World.Restore(world.Rules,world.CaptureState());
            Until(world,()=>world.ActiveConsulateRelation(0)=="dutch"&&world.Players[0].technologies.Contains(trade.id),35);
            Assert.AreEqual(1.15f,world.ConsulateShipmentRate(0),.001f);
            Assert.AreEqual(paid,world.Players[0].export,.001f);
            Assert.IsFalse(world.Issue(Recruit(world.Get(consulate.id),marine.id)).accepted);
            Assert.IsFalse(world.Issue(Recruit(world.Get(consulate.id),trade.id)).accepted);

            var inTransit=world.Players[0].shipments.Single();
            float progress=inTransit.elapsed;
            world.Tick(.1f);
            Assert.AreEqual(progress+.115f,inTransit.elapsed,.001f);
            Until(world,()=>world.Players[0].shipments.Count==0,35);
            var crates=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id=="crate_food").Select(e=>e.remaining).ToArray();
            float food=world.Rules.Card(card).crates.food;
            CollectionAssert.AreEquivalent(new[]{food,food*1.25f},crates);
            Assert.AreEqual(paid,world.Players[0].export,.001f);
        }

        [Test]
        public void BushidoResearchEnlargesPaidBatchesAndPreservesTheirExactReservationOnRestore()
        {
            var world=Japan(out var consulate);
            var barracks=world.Spawn("barracks",0,new Vector2(41,18));
            var daimyo=world.Spawn(World.Daimyo,0,new Vector2(42,33));
            world.Spawn("shrine",0,new Vector2(30,16));
            world.Spawn("shrine",0,new Vector2(30,38));
            var unit=world.Rules.Entity("ashigaru");
            Assert.AreEqual(unit.batch,world.TrainingBatchLimit(0,unit));
            Relation(world,consulate,"isolation");
            Accept(world.Issue(Recruit(consulate,World.BushidoPrinciples)));
            Until(world,()=>world.Players[0].technologies.Contains(World.BushidoPrinciples),35);
            int batch=Math.Min(10,unit.batch*2);
            Assert.AreEqual(batch,world.TrainingBatchLimit(0,unit));
            var worker=world.Rules.Entity("villager");
            Assert.AreEqual(worker.batch,world.TrainingBatchLimit(0,worker));
            var boat=world.Rules.Entity(World.Fune);
            Assert.AreEqual(boat.batch,world.TrainingBatchLimit(0,boat));

            var payment=world.Players[0].spent;
            foreach(var producer in new[]{barracks,daimyo})
            {
                Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{producer.id},item=unit.id,count=99}));
                Assert.AreEqual(batch,producer.queue.Single().count);
                Assert.AreEqual(world.UnitCost(0,unit)*batch,producer.queue.Single().paid);
            }
            Assert.AreEqual(payment+world.UnitCost(0,unit)*(batch*2),world.Players[0].spent);
            Assert.AreEqual(batch*2*unit.population,world.Players[0].reservedPopulation);
            int daimyoId=daimyo.id;
            world=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(batch,world.Get(daimyoId).queue.Single().count);
            Assert.AreEqual(batch*2*unit.population,world.Players[0].reservedPopulation);
        }

        private static World Japan(out EntityState consulate)
        {
            var world=new World(Catalog.Load(),314159,World.Japanese,"coast",5,MapTopology.Frontier);
            foreach(var entity in world.Entities.Where(e=>e.def.id!="town"))world.Remove(entity);
            world.Players[0].age=4;
            world.Players[0].resources=new Cost(10000,10000,10000);
            world.Players[0].export=2000;
            consulate=world.Spawn(World.Consulate,0,new Vector2(42,26));
            return world;
        }

        private static GameCommand Recruit(EntityState site,string id)=>
            new GameCommand{player=0,kind=CommandKind.ConsulateRecruit,actors=new[]{site.id},item=id};

        private static void Relation(World world,EntityState site,string id)
        {
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.ConsulateRelation,actors=new[]{site.id},item=id}));
            Until(world,()=>world.ActiveConsulateRelation(0)==id,35);
        }

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        private static void Until(World world,Func<bool> done,float seconds)
        {
            float deadline=world.Time+seconds;
            while(!done()&&world.Time<deadline&&!world.IsMatchEnded)world.Tick();
            Assert.IsTrue(done(),"Expected state within "+seconds+" seconds");
        }
    }
}
