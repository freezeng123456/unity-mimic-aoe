using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class JapaneseConsulate109Tests
    {
        private static readonly Vector2 ConsulateSite=new Vector2(42,25);

        [Test]
        public void PaidToshoguAndRealVillagerGatheringFundTheFirstRelation()
        {
            var world=Japan();
            var player=world.Players[0];
            player.age=1;
            var worker=world.Spawn("villager",0,new Vector2(37,25));
            var orchard=world.Spawn(World.CherryOrchard,-1,new Vector2(36,18));
            var crate=world.Spawn("crate_food",0,new Vector2(37,33));
            var foreign=world.Spawn("villager",1,new Vector2(101,91));
            var berries=world.Spawn("berry",-1,new Vector2(97,91));
            world.Fog.Tick(world.Entities);
            Assert.IsFalse(world.Issue(Build(worker,ConsulateSite)).accepted);
            Assert.IsFalse(world.Issue(Build(foreign,new Vector2(94,91))).accepted);
            world.Players[1].age=2;
            Assert.IsFalse(world.Issue(Build(foreign,new Vector2(94,91))).accepted);

            Accept(world.Issue(Gather(worker,crate)));
            Accept(world.Issue(Gather(foreign,berries)));
            Until(world,()=>player.gathered.food>1&&world.Players[1].gathered.food>1,20);
            Assert.AreEqual(0,player.export,"Collected crates are not Export");
            Assert.AreEqual(0,world.Players[1].export,"Foreign gathering does not earn Japanese Export");
            float collected=player.gathered.food;
            Accept(world.Issue(Gather(worker,orchard)));
            Until(world,()=>player.export>.1f,20);
            Assert.AreEqual((player.gathered.food-collected)*World.ConsulateExportPerGatheredResource,player.export,.001f);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Stop,actors=new[]{worker.id}}));

            var town=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
            var toshogu=world.AgeChoices(0,2).Single(choice=>choice.wonder=="toshogu_shrine");
            float earned=player.export;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id,worker.id},choice=toshogu.id,point=new Vector2(42,34)}));
            Until(world,()=>player.age==2,140);
            Assert.AreEqual(earned+100,player.export,.001f);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="ExportGranted"&&e.player==0));

            var cost=world.EntityCost(0,world.Rules.Entity(World.Consulate));
            var spent=player.spent;
            Accept(world.Issue(Build(worker,ConsulateSite)));
            var consulate=world.Entities.Single(e=>e.Alive&&e.def.id==World.Consulate);
            Assert.AreEqual(spent+cost,player.spent);
            Assert.AreEqual(cost,consulate.paidConstruction);
            Assert.IsFalse(world.Issue(Relation(consulate,"portuguese")).accepted);
            Until(world,()=>consulate.Complete,90);
            Assert.IsFalse(world.Issue(Build(worker,new Vector2(50,25))).accepted,"One Consulate per player");
            float before=player.export;
            BeginRelation(world,consulate,"portuguese");
            Assert.AreEqual(before-50,player.export,.001f);
            Assert.AreEqual("",world.ActiveConsulateRelation(0));
            Assert.IsFalse(world.Issue(Relation(consulate,"dutch")).accepted,"Only one negotiation is allowed");
            Assert.AreEqual(before-50,player.export,.001f);
            Until(world,()=>world.ActiveConsulateRelation(0)=="portuguese",35);
        }

        [Test]
        public void RelationsChangeOnlyTheirOwnBonusAndNeverStack()
        {
            var world=Japan();
            var consulate=ReadyConsulate(world);
            var soldier=world.Spawn("ashigaru",0,new Vector2(36,21));
            var worker=world.Spawn("villager",0,new Vector2(37,19));
            var mine=world.Spawn("mine",-1,new Vector2(32,19));
            var orchard=world.Spawn(World.CherryOrchard,-1,new Vector2(37,15));
            var barracks=world.Rules.Entity("barracks");
            Cost buildingCost=world.EntityCost(0,barracks);
            float hp=world.MaxHp(soldier),attack=world.Attack(soldier);
            float coinRate=world.GatherRate(worker,mine),foodRate=world.GatherRate(worker,orchard);
            soldier.hp=hp*.4f;
            foreach(string relation in new[]{"portuguese","spanish","dutch","isolation","spanish","portuguese"})
            {
                string old=world.ActiveConsulateRelation(0);
                float before=world.Players[0].export;
                BeginRelation(world,consulate,relation);
                Assert.AreEqual(before-(string.IsNullOrEmpty(old)?50:75),world.Players[0].export,.001f);
                Assert.AreEqual(old,world.ActiveConsulateRelation(0),"Existing benefits last through negotiation");
                CheckBonuses(old);
                Until(world,()=>world.ActiveConsulateRelation(0)==relation,35);
                Assert.AreEqual("",world.PendingConsulateRelation(0));
                CheckBonuses(relation);
                if(relation=="spanish")CheckShipmentSpeed();
            }
            world.Remove(consulate,1);
            Assert.AreEqual("",world.ActiveConsulateRelation(0));
            CheckBonuses("");

            void CheckBonuses(string relation)
            {
                Assert.AreEqual(buildingCost*(relation=="portuguese"?.85f:1),world.EntityCost(0,barracks));
                Assert.AreEqual(hp,world.MaxHp(soldier),.001f);
                Assert.AreEqual(.4f,soldier.hp/world.MaxHp(soldier),.001f);
                Assert.AreEqual(coinRate*(relation=="dutch"?1.10f:1),world.GatherRate(worker,mine),.001f);
                Assert.AreEqual(foodRate,world.GatherRate(worker,orchard),.001f);
                Assert.AreEqual(attack*(relation=="isolation"?1.07f:1),world.Attack(soldier),.001f);
                Assert.AreEqual(relation=="spanish"?1.2f:1,world.ConsulateShipmentRate(0),.001f);
            }

            void CheckShipmentSpeed()
            {
                const string card="japanese_orchard_food_1";
                world.Players[0].deck.Clear();
                world.Players[0].deck.Add(card);
                world.AwardXp(0,1200,0,"Consulate test");
                Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=card}));
                var shipment=world.Players[0].shipments.Single();
                float start=world.Time;
                for(int i=0;i<20;i++)world.Tick();
                Assert.AreEqual((world.Time-start)*1.2f,shipment.elapsed,.001f);
            }
        }

        [TestCase("portuguese","consulate_besteiro")]
        [TestCase("spanish","consulate_tercio")]
        [TestCase("dutch","consulate_blue_guard")]
        [TestCase("isolation","consulate_yamabushi")]
        public void EachRelationLandsItsOwnPaidContingent(string relation,string unit)
        {
            var world=Japan();
            var consulate=ReadyConsulate(world);
            var player=world.Players[0];
            BeginRelation(world,consulate,relation);
            Assert.IsFalse(world.Issue(Recruit(consulate,unit)).accepted,"Pending relation is not yet available");
            Until(world,()=>world.ActiveConsulateRelation(0)==relation,35);
            var offer=World.ConsulateRelations.Single(candidate=>candidate.id==relation).offers.Single(candidate=>candidate.unit==unit);
            var definition=world.Rules.Entity(unit);
            string different=World.ConsulateRelations.First(candidate=>candidate.id!=relation).offers.First().id;
            Assert.IsFalse(world.Issue(Recruit(consulate,different)).accepted);
            var later=World.ConsulateRelations.Single(candidate=>candidate.id==relation).offers.First(candidate=>candidate.age>2);
            player.age=2;
            Assert.IsFalse(world.Issue(Recruit(consulate,later.id)).accepted,"The advanced contingent is age gated");
            float before=player.export;
            Accept(world.Issue(Recruit(consulate,offer.id)));
            Assert.AreEqual(before-offer.exportCost,player.export,.001f);
            Assert.AreEqual(offer.count*definition.population,player.reservedPopulation);
            Assert.AreEqual(World.ConsulateContingentJob,consulate.queue.Single().kind);
            Assert.IsFalse(world.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{consulate.id},index=0}).accepted);
            Until(world,()=>consulate.queue.Count==0,offer.seconds+10);
            var arrivals=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==unit).ToArray();
            Assert.AreEqual(offer.count,arrivals.Length);
            Assert.IsTrue(arrivals.All(e=>Vector2.Distance(consulate.position,e.position)<10));
            Assert.AreEqual(before-offer.exportCost,player.export,.001f);
            Assert.AreEqual(0,player.reservedPopulation);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="ConsulateContingentArrived"));
        }

        [Test]
        public void PaidContingentAndRelationSwitchPersistThroughColdSaveAndLanDelta()
        {
            var host=Japan();
            var consulate=ReadyConsulate(host);
            BeginRelation(host,consulate,"spanish");
            Until(host,()=>host.ActiveConsulateRelation(0)=="spanish",35);

            var tracker=new LanQueueTracker();
            var first=LanProjection.Full(host,"consulate-match","consulate-epoch",1,0,tracker.Capture(host));
            var replica=new LanReplica(host.Rules);
            replica.Install(ThroughWire("full",first));
            Accept(host.Issue(Recruit(consulate,"consulate_tercio")));
            BeginRelation(host,consulate,"dutch");
            var next=LanProjection.Full(host,"consulate-match","consulate-epoch",2,0,tracker.Capture(host));
            Assert.IsTrue(replica.Apply(ThroughWire("delta",LanProjection.Delta(first,next,host.Events))),replica.Error);
            Assert.AreEqual("spanish",replica.World.ActiveConsulateRelation(0));
            Assert.AreEqual("dutch",replica.World.PendingConsulateRelation(0));
            Assert.AreEqual(host.Players[0].export,replica.World.Players[0].export);
            Assert.AreEqual("consulate_tercio",replica.World.Get(consulate.id).queue.Single().item);

            var corrupt=host.CaptureState();
            corrupt.entities.Single(e=>e.state.id==consulate.id).queue[0].item="villager";
            Assert.Throws<ArgumentException>(()=>World.Restore(host.Rules,corrupt));
            var cold=RestoreFromSlot(host);
            Assert.AreEqual(JsonUtility.ToJson(host.CaptureState()),JsonUtility.ToJson(cold.CaptureState()));
            Until(host,()=>host.ActiveConsulateRelation(0)=="dutch",35);
            Assert.AreEqual(1,consulate.queue.Count,"A bought contingent remains after relations change");
            Until(host,()=>consulate.queue.Count==0,10);
            Until(cold,()=>cold.Get(consulate.id).queue.Count==0,45);
            Assert.AreEqual(JsonUtility.ToJson(host.CaptureState()),JsonUtility.ToJson(cold.CaptureState()));
            Assert.AreEqual(4,host.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="consulate_tercio"));
            var final=LanProjection.Full(host,"consulate-match","consulate-epoch",3,0,tracker.Capture(host));
            Assert.IsTrue(replica.Apply(ThroughWire("delta",LanProjection.Delta(next,final,host.Events))),replica.Error);
            Assert.AreEqual("dutch",replica.World.ActiveConsulateRelation(0));
            Assert.AreEqual(4,replica.World.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="consulate_tercio"));
        }

        [Test]
        public void PopulationWaitAndDestroyedConsulateCannotDuplicateOrRefundTheContingent()
        {
            var world=Japan();
            var consulate=ReadyConsulate(world);
            var player=world.Players[0];
            BeginRelation(world,consulate,"isolation");
            Until(world,()=>world.ActiveConsulateRelation(0)=="isolation",35);
            var capacity=player.populationCap;
            for(int i=0;i<capacity;i++)world.Spawn("villager",0,new Vector2(29+i%6,15+i/6));
            float before=player.export;
            Assert.IsFalse(world.Issue(Recruit(consulate,"consulate_yamabushi")).accepted);
            Assert.AreEqual(before,player.export,.001f);
            var housing=world.Spawn(World.Shrine,0,new Vector2(42,15));
            Accept(world.Issue(Recruit(consulate,"consulate_yamabushi")));
            float charged=player.export;
            world.Remove(housing,1);
            for(int i=0;i<360;i++)world.Tick();
            Assert.AreEqual(1,consulate.queue.Count,"An accepted contingent waits for lost housing");
            Assert.AreEqual(charged,player.export,.001f);
            world.Spawn(World.Shrine,0,new Vector2(42,15));
            Until(world,()=>consulate.queue.Count==0,5);
            Assert.AreEqual(4,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="consulate_yamabushi"));
            Assert.AreEqual(charged,player.export,.001f);
            Accept(world.Issue(Recruit(consulate,"consulate_yamabushi")));
            BeginRelation(world,consulate,"dutch");
            charged=player.export;
            world.Remove(consulate,1);
            Assert.AreEqual(0,player.reservedPopulation);
            Assert.AreEqual(charged,player.export,.001f);
            Assert.AreEqual("",world.ActiveConsulateRelation(0));
            Assert.AreEqual("",world.PendingConsulateRelation(0));
            var worker=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            Accept(world.Issue(Build(worker,ConsulateSite)));
            var rebuilt=world.Entities.Single(e=>e.Alive&&e.def.id==World.Consulate);
            Until(world,()=>rebuilt.Complete,90);
            Assert.IsEmpty(rebuilt.queue);
            Assert.AreEqual(4,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="consulate_yamabushi"));
            Assert.IsFalse(world.Issue(Recruit(rebuilt,"consulate_yamabushi")).accepted);
            Assert.AreEqual(charged,player.export,.001f);
        }

        [Test]
        public void ContingentWaitsAtBlockedExitAndLandsOnceAfterColdRestore()
        {
            var world=Japan();
            var consulate=ReadyConsulate(world);
            BeginRelation(world,consulate,"dutch");
            Until(world,()=>world.ActiveConsulateRelation(0)=="dutch",35);
            var offer=World.GetConsulateOffer("consulate_ruyter");
            Accept(world.Issue(Recruit(consulate,offer.id)));
            float charged=world.Players[0].export;
            var clearNavigation=world.Navigation.CaptureState();
            world.Navigation.SetBlocked(consulate.position,14,true);
            Until(world,()=>consulate.status=="Contingent exit blocked",offer.seconds+4);
            Assert.AreEqual(offer.seconds,consulate.queue.Single().elapsed,.001f);
            Assert.IsFalse(world.Entities.Any(e=>e.Alive&&e.def.id==offer.unit));

            var loaded=RestoreFromSlot(world);
            var loadedConsulate=loaded.Get(consulate.id);
            for(int i=0;i<30;i++)loaded.Tick();
            Assert.AreEqual(1,loadedConsulate.queue.Count);
            Assert.AreEqual(charged,loaded.Players[0].export,.001f);
            loaded.Navigation.RestoreState(clearNavigation);
            Until(loaded,()=>loadedConsulate.queue.Count==0,5);
            for(int i=0;i<30;i++)loaded.Tick();
            Assert.AreEqual(1,loaded.Events.Count(e=>e.kind=="ConsulateContingentArrived"));
            Assert.AreEqual(offer.count,loaded.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==offer.unit));
            Assert.AreEqual(charged,loaded.Players[0].export,.001f);
        }

        private static World Japan()
        {
            var world=new World(Catalog.Load(),314159,World.Japanese,"coast",5,MapTopology.Frontier);
            foreach(var entity in world.Entities.Where(e=>e.def.id!="town"))world.Remove(entity);
            world.Players[0].age=3;
            world.Players[0].resources=new Cost(10000,10000,10000);
            return world;
        }

        private static EntityState ReadyConsulate(World world)
        {
            world.Players[0].export=2000;
            return world.Spawn(World.Consulate,0,ConsulateSite);
        }

        private static GameCommand Build(EntityState worker,Vector2 point)=>
            new GameCommand{player=worker.owner,kind=CommandKind.Build,actors=new[]{worker.id},item=World.Consulate,point=point};
        private static GameCommand Gather(EntityState worker,EntityState source)=>
            new GameCommand{player=worker.owner,kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{worker.id},target=source.id};
        private static GameCommand Recruit(EntityState consulate,string offer)=>
            new GameCommand{player=consulate.owner,kind=CommandKind.ConsulateRecruit,actors=new[]{consulate.id},item=offer};
        private static GameCommand Relation(EntityState consulate,string relation)=>
            new GameCommand{player=consulate.owner,kind=CommandKind.ConsulateRelation,actors=new[]{consulate.id},item=relation};
        private static void BeginRelation(World world,EntityState consulate,string relation)
        {
            Accept(world.Issue(Relation(consulate,relation)));
            Assert.AreEqual(relation,world.PendingConsulateRelation(0));
        }
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static T ThroughWire<T>(string kind,T payload)=>
            LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind,payload,"consulate-match","consulate-epoch")));
        private static World RestoreFromSlot(World world)
        {
            string path=Path.Combine(Path.GetTempPath(),"frontier-consulate-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                MatchSaveStore.Write(path,new SavedMatch{matchId="consulate-test",appVersion="0.25.0",
                    world=world.CaptureState(),simulation=new MatchSimulation(world).CaptureState()});
                return World.Restore(world.Rules,MatchSaveStore.Read(path,"0.25.0").world);
            }
            finally{if(File.Exists(path))File.Delete(path);}
        }
        private static void Until(World world,Func<bool> done,float seconds)
        {
            float deadline=world.Time+seconds;
            while(!done()&&world.Time<deadline&&!world.IsMatchEnded)world.Tick();
            Assert.IsTrue(done(),"Expected simulation state within "+seconds+" seconds");
        }
    }
}
