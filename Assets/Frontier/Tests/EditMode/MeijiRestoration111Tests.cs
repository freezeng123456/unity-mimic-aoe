using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class MeijiRestoration111Tests
    {
        const string Reform="meiji_restoration", Imperial="meiji_imperial_army", Gatling="meiji_gatling";
        const string AshigaruCard="japanese_ashigaru_company_2", YumiCard="japanese_yumi_detachment_2";
        static readonly string[] Traditional={"ashigaru","yumi","samurai","naginata","yabusame"};
        static readonly string[] Modern={"meiji_musketeer","meiji_rifleman","meiji_grenadier","meiji_uhlan","meiji_dragoon"};
        static readonly Vector2 ConsulatePoint=new Vector2(42,25);

        [Test]
        public void RestorationRequiresIndustrialJapanActiveIsolationAndOnePaidCommitment()
        {
            var world=Japan(out var consulate);
            var player=world.Players[0];
            var soldier=world.Spawn(Traditional[0],0,new Vector2(42,20));
            float balance=player.export;
            Assert.IsFalse(world.Issue(Recruit(consulate,Reform)).accepted);
            Assert.IsFalse(world.Issue(Recruit(consulate,Reform,1)).accepted);
            Assert.AreEqual(balance,player.export);

            EstablishIsolation(world,consulate,wait:false);
            Assert.IsFalse(world.Issue(Recruit(consulate,Reform)).accepted);
            Until(world,()=>world.ActiveConsulateRelation(0)=="isolation",35);
            player.age=3;
            Assert.IsFalse(world.Issue(Recruit(consulate,Reform)).accepted);
            player.age=4;
            player.export=World.MeijiRestorationCost-.1f;
            Assert.IsFalse(world.Issue(Recruit(consulate,Reform)).accepted);

            player.export=World.MeijiRestorationCost;
            var wallet=player.resources;
            Accept(world.Issue(Recruit(consulate,Reform)));
            Assert.AreEqual(0,player.export,.001f);
            Assert.AreEqual(wallet,player.resources);
            Assert.AreEqual(Reform,consulate.queue.Single().item);
            Assert.AreEqual(World.MeijiRestorationSeconds,consulate.queue.Single().duration);
            Assert.IsFalse(world.Issue(Recruit(consulate,Reform)).accepted);
            Assert.IsFalse(world.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{consulate.id},index=0}).accepted);
            Until(world,()=>consulate.queue[0].elapsed>=World.MeijiRestorationSeconds-1,World.MeijiRestorationSeconds);
            Assert.IsFalse(world.HasMeijiRestoration(0));
            Assert.AreEqual(Traditional[0],soldier.def.id);
            Assert.AreEqual(0,player.export,.001f);
            Until(world,()=>world.HasMeijiRestoration(0),3);
            Assert.AreEqual(Modern[0],soldier.def.id);
            Assert.AreEqual(4,player.age,"Restoration is an Industrial Age reform");
            Assert.IsEmpty(consulate.queue);
            Assert.IsFalse(world.Issue(Recruit(consulate,Reform)).accepted);
        }

        [Test]
        public void LivingArmyModernizesInPlaceWithoutHealingOrLosingItsOrdersAndGarrison()
        {
            var world=Japan(out var consulate);
            var player=world.Players[0];
            EstablishIsolation(world,consulate);
            var castle=world.Spawn(World.JapaneseCastle,0,new Vector2(41,38));
            var troops=Traditional.Select((id,i)=>world.Spawn(id,0,new Vector2(41+i*3,43))).ToArray();
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Garrison,
                actors=new[]{troops[2].id},target=castle.id}));
            Until(world,()=>troops[2].garrisonedIn==castle.id,20);
            for(int i=0;i<troops.Length;i++)troops[i].hp=world.MaxHp(troops[i])*(.25f+i*.1f);
            int population=player.usedPopulation, losses=player.losses, trained=player.trained;
            Accept(world.Issue(Recruit(consulate,Reform)));
            Until(world,()=>consulate.queue[0].elapsed>=World.MeijiRestorationSeconds-.4f,World.MeijiRestorationSeconds);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{troops[0].id},point=new Vector2(75,43)}));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{troops[4].id}}));
            var destination=troops[0].orders.Peek().point;
            Until(world,()=>world.HasMeijiRestoration(0),3);
            for(int i=0;i<troops.Length;i++)
            {
                Assert.AreSame(troops[i],world.Get(troops[i].id));
                Assert.IsTrue(troops[i].Alive);
                Assert.AreEqual(Modern[i],troops[i].def.id);
                Assert.AreEqual(.25f+i*.1f,troops[i].hp/world.MaxHp(troops[i]),.001f,Modern[i]);
            }
            Assert.AreEqual(population,player.usedPopulation);
            Assert.AreEqual(losses,player.losses);
            Assert.AreEqual(trained,player.trained);
            Assert.AreEqual(castle.id,troops[2].garrisonedIn);
            CollectionAssert.Contains(castle.occupants,troops[2].id);
            Assert.AreEqual(OrderKind.Move,troops[0].orders.Peek().kind);
            Assert.AreEqual(destination,troops[0].orders.Peek().point);
            Assert.IsTrue(troops[4].hold);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ungarrison,actors=new[]{castle.id}}));
            Assert.AreEqual(0,troops[2].garrisonedIn);
            Assert.AreEqual(Modern[2],world.Get(troops[2].id).def.id);
        }

        [Test]
        public void PaidOrdersAndEnRouteShipmentsDeliverModernTroopsExactlyOnce()
        {
            var world=Japan(out var consulate);
            var player=world.Players[0];
            var barracks=world.Spawn("barracks",0,new Vector2(42,34));
            var commander=world.Spawn(World.Daimyo,0,new Vector2(50,30));
            var stable=world.Spawn("stable",0,new Vector2(34,44));
            player.deck.Clear();
            player.deck.AddRange(new[]{AshigaruCard,YumiCard});
            world.AwardXp(0,1200,0,"Meiji shipment setup");
            EstablishIsolation(world,consulate);
            Accept(world.Issue(Recruit(consulate,Reform)));
            Until(world,()=>consulate.queue[0].elapsed>=World.MeijiRestorationSeconds-4,World.MeijiRestorationSeconds);

            Accept(world.Issue(Train(barracks,Traditional[0],2)));
            Accept(world.Issue(Train(commander,Traditional[1])));
            Accept(world.Issue(Train(stable,Traditional[4])));
            Accept(world.Issue(Ship(AshigaruCard)));
            int reserved=player.reservedPopulation;
            var paid=player.spent;
            var wallet=player.resources;
            var seats=player.shipmentTokens;
            Assert.AreEqual(1,player.shipments.Count);

            Until(world,()=>world.HasMeijiRestoration(0),7);
            Assert.AreEqual(reserved,player.reservedPopulation);
            Assert.AreEqual(paid,player.spent);
            Assert.AreEqual(wallet,player.resources);
            Assert.AreEqual(seats,player.shipmentTokens);
            Assert.AreEqual(1,player.shipments.Count);
            Assert.AreEqual(Traditional[0],barracks.queue.Single().item);
            Assert.AreEqual(Traditional[1],commander.queue.Single().item);
            Assert.AreEqual(Traditional[4],stable.queue.Single().item);
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()),"Legacy paid receipts remain valid after reform");
            Assert.IsFalse(world.Issue(Train(barracks,Traditional[0])).accepted);
            Assert.IsFalse(world.Issue(Train(stable,Traditional[4])).accepted);
            Accept(world.Issue(Ship(YumiCard)));
            Until(world,()=>barracks.queue.Count==0&&commander.queue.Count==0&&stable.queue.Count==0&&player.shipments.Count==0,100);
            Assert.AreEqual(0,player.reservedPopulation);
            Assert.AreEqual(paid,player.spent);
            Assert.AreEqual(wallet,player.resources);
            Assert.AreEqual(2+world.Rules.Card(AshigaruCard).count,Alive(world,Modern[0]));
            Assert.AreEqual(1+world.Rules.Card(YumiCard).count,Alive(world,Modern[1]));
            Assert.AreEqual(1,Alive(world,Modern[4]));
            Assert.IsTrue(Traditional.All(id=>Alive(world,id)==0));
            Assert.AreEqual(2,world.Events.Count(e=>e.kind=="ShipmentArrived"&&e.player==0));
        }

        [Test]
        public void ReformRetainsEconomicIdentityAndClosesTraditionalProductionAndDiplomacy()
        {
            var world=Japan(out var consulate);
            var player=world.Players[0];
            var barracks=world.Spawn("barracks",0,new Vector2(42,34));
            var stable=world.Spawn("stable",0,new Vector2(35,41));
            var shogunate=world.Spawn("shogunate",0,new Vector2(40,45));
            var old=world.Spawn(Traditional[0],0,new Vector2(38,19));
            var orchard=world.Spawn(World.CherryOrchard,-1,new Vector2(39,14));
            var worker=world.Spawn("villager",0,new Vector2(39,17));
            Assert.IsFalse(world.Issue(Train(barracks,Modern[0])).accepted);
            Assert.IsFalse(world.Issue(Train(stable,Modern[3])).accepted);
            Assert.AreEqual("",world.ProductionReason(0,shogunate,World.Daimyo));
            EstablishIsolation(world,consulate);
            CompleteReform(world,consulate);

            Assert.AreEqual(World.Japanese,player.civilization);
            Assert.AreEqual(Modern[0],old.def.id);
            Assert.AreEqual("",world.ActiveConsulateRelation(0));
            Assert.AreEqual("",world.PendingConsulateRelation(0));
            Assert.IsFalse(world.Issue(Relation(consulate,"portuguese")).accepted);
            Assert.IsFalse(world.Issue(Relation(consulate,"isolation")).accepted);
            Assert.IsFalse(world.Issue(Recruit(consulate,"consulate_yamabushi")).accepted);
            Assert.IsFalse(world.Issue(Train(shogunate,World.Daimyo)).accepted);
            Assert.IsFalse(world.Issue(Train(barracks,Traditional[0])).accepted);
            Assert.IsFalse(world.Issue(Train(stable,Traditional[3])).accepted);
            Assert.AreEqual("",world.ProductionReason(0,barracks,Modern[0]));
            Assert.AreEqual("",world.ProductionReason(0,barracks,Modern[2]));
            Assert.AreEqual("",world.ProductionReason(0,stable,Modern[3]));
            Assert.IsTrue(world.CanGather(worker,orchard));

            float start=world.Time, export=player.export, xp=player.xp;
            world.AwardXp(0,20,old.id,"Meiji XP probe");
            Assert.AreEqual(10,player.xp-xp,.001f);
            Assert.AreEqual(10,world.Events.Last(e=>e.kind=="Experience"&&e.entity==old.id).amount,.001f);
            for(int i=0;i<20;i++)world.Tick();
            Assert.AreEqual((world.Time-start)*World.MeijiExportPerSecond,player.export-export,.03f);
        }

        [Test]
        public void CompressedSaveReplayAndLanReplicateAnInProgressRestorationThroughConversion()
        {
            var world=Japan(out var consulate);
            var soldier=world.Spawn(Traditional[0],0,new Vector2(40,19));
            int id=soldier.id;
            soldier.hp=world.MaxHp(soldier)*.6f;
            EstablishIsolation(world,consulate);
            var simulation=new MatchSimulation(world);
            var identity=ReplayIdentity.Create(world.Rules,"meiji-111","meiji-build","meiji-unity");
            using var recorder=new ReplayRecorder(simulation,identity,segmentId:"meiji111-segment",anchorInterval:500);
            var tracker=new LanQueueTracker();
            var replica=new LanReplica(world.Rules);
            var initial=LanProjection.Full(world,"meiji-match","meiji-epoch",1,0,tracker.Capture(world));
            replica.Install(Wire("full",initial));
            Accept(recorder.Issue(Recruit(consulate,Reform)));
            Step(simulation,110);
            var pending=LanProjection.Full(world,"meiji-match","meiji-epoch",2,simulation.StepCount,tracker.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta",LanProjection.Delta(initial,pending,world.Events))),replica.Error);
            Assert.AreEqual(Reform,replica.World.Get(consulate.id).queue.Single().item);
            Assert.AreEqual(Traditional[0],replica.World.Get(id).def.id);
            Assert.AreEqual(State(world,false),State(replica.World,false));

            var tampered=world.CaptureState();
            tampered.entities.Single(e=>e.state.id==consulate.id).queue[0].duration++;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,tampered));
            var cold=RestoreFromSlot(simulation);
            Assert.AreEqual(State(world),State(cold.World));
            Step(simulation,700);
            Step(cold,700);
            Assert.IsTrue(world.HasMeijiRestoration(0));
            Assert.AreEqual(Modern[0],cold.World.Get(id).def.id);
            Assert.AreEqual(State(world),State(cold.World));

            var final=LanProjection.Full(world,"meiji-match","meiji-epoch",3,simulation.StepCount,tracker.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta",LanProjection.Delta(pending,final,world.Events))),replica.Error);
            Assert.AreEqual(State(world,false),State(replica.World,false));
            Assert.AreEqual(Modern[0],replica.World.Get(id).def.id);
            using var replay=new ReplaySession(world.Rules,recorder.Finish(),identity);
            Assert.IsTrue(replay.Seek(110),replay.Error);
            Assert.IsFalse(replay.World.HasMeijiRestoration(0));
            Assert.AreEqual(Traditional[0],replay.World.Get(id).def.id);
            Assert.IsTrue(replay.Seek(simulation.StepCount),replay.Error);
            Assert.AreEqual(State(world),State(replay.World));
        }

        [Test]
        public void GatlingRequiresPaidExportAndImperialArmyRequiresTheImperialAge()
        {
            var world=Japan(out var consulate);
            var player=world.Players[0];
            Assert.IsFalse(world.Issue(Recruit(consulate,Gatling)).accepted);
            EstablishIsolation(world,consulate);
            CompleteReform(world,consulate);
            var troop=world.Spawn(Modern[1],0,new Vector2(35,20));
            float attack=world.Attack(troop), health=world.MaxHp(troop);
            Assert.IsFalse(world.Issue(Recruit(consulate,Imperial)).accepted);
            var offer=World.MeijiGatlingOffer;
            var def=world.Rules.Entity(Gatling);
            Assert.IsFalse(world.Issue(Train(world.Spawn(World.JapaneseCastle,0,new Vector2(45,36)),Gatling)).accepted);
            player.export=offer.exportCost-.1f;
            Assert.IsFalse(world.Issue(Recruit(consulate,Gatling)).accepted);
            player.export=offer.exportCost;
            Accept(world.Issue(Recruit(consulate,Gatling)));
            Assert.AreEqual(0,player.export,.001f);
            Assert.AreEqual(def.population*offer.count,player.reservedPopulation);
            Until(world,()=>consulate.queue.Count==0,offer.seconds+8);
            Assert.AreEqual(offer.count,Alive(world,Gatling));
            Assert.AreEqual(0,player.reservedPopulation);

            player.age=5;
            player.export=World.MeijiImperialCost;
            Accept(world.Issue(Recruit(consulate,Imperial)));
            Assert.AreEqual(0,player.export,.001f);
            Assert.IsFalse(world.Issue(Recruit(consulate,Imperial)).accepted);
            Assert.AreEqual(attack,world.Attack(troop),.001f);
            Until(world,()=>player.technologies.Contains(Imperial),World.MeijiImperialSeconds+5);
            Assert.Greater(world.Attack(troop),attack);
            Assert.Greater(world.MaxHp(troop),health);
            Assert.IsFalse(world.Issue(Recruit(consulate,Imperial)).accepted);
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()));
        }

        [Test]
        public void LosingTheConsulateBreaksAnUnfinishedReformButCannotUndoACompletedOne()
        {
            var world=Japan(out var consulate);
            var player=world.Players[0];
            EstablishIsolation(world,consulate);
            Accept(world.Issue(Recruit(consulate,Reform)));
            float afterPayment=player.export;
            world.Remove(consulate,1);
            Assert.AreEqual(afterPayment,player.export,.001f);
            Assert.AreEqual("",world.ActiveConsulateRelation(0));
            Assert.IsFalse(world.HasMeijiRestoration(0));
            var rebuilt=world.Spawn(World.Consulate,0,ConsulatePoint);
            Assert.IsFalse(world.Issue(Recruit(rebuilt,Reform)).accepted);
            EstablishIsolation(world,rebuilt);
            CompleteReform(world,rebuilt);
            world.Remove(rebuilt,1);
            Assert.IsTrue(world.HasMeijiRestoration(0));
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()));
            var newSite=world.Spawn(World.Consulate,0,ConsulatePoint);
            Assert.IsFalse(world.Issue(Relation(newSite,"dutch")).accepted);
            Assert.IsFalse(world.Issue(Recruit(newSite,Reform)).accepted);
            Assert.AreEqual("",world.ConsulateRecruitReason(0,newSite,Gatling));
        }

        [Test]
        public void AuthoredActorsRetainTheirBindingsAndLaterScenarioReinforcementsModernize()
        {
            var rules=Catalog.Load();
            var document=new ScenarioDocument{id="meiji-111",name="Restoration and reinforcements",rulesHash=SnapshotCodec.RulesHash(rules),
                enableElimination=false,starts=new[]{
                    new ScenarioStart{player=0,team=0,civilization=World.Japanese,age=4,town=new Vector2(24,28),
                        explorer=new Vector2(31,32),workers=new[]{new Vector2(29,25)}},
                    new ScenarioStart{player=1,team=1,civilization="coast",town=new Vector2(104,100),
                        explorer=new Vector2(97,96),workers=new[]{new Vector2(99,103)}}},
                objects=new[]{
                    new ScenarioPlacement{id="consulate",definition=World.Consulate,owner=0,position=ConsulatePoint},
                    new ScenarioPlacement{id="original-unit",definition=Traditional[0],owner=0,position=new Vector2(42,20)}},
                groups=new[]{new ScenarioGroup{id="original-army",objectIds=new[]{"original-unit"}}},
                triggers=new[]{new ScenarioTrigger{id="reinforcements",conditions=new[]{new ScenarioCondition{kind="time",time=115}},
                    actions=new[]{new ScenarioAction{kind="spawn",objectId="reinforcement",player=0,definition=Traditional[0],count=1,point=new Vector2(48,25)}}}}};
            var world=new World(rules,document,new[]{World.Japanese,"coast"},new[]{0,1},5);
            int original=world.ScenarioEntity("original-unit").id;
            world.Players[0].export=World.MeijiRestorationCost+world.ConsulateRelationCost(0);
            var consulate=world.ScenarioEntity("consulate");
            EstablishIsolation(world,consulate);
            CompleteReform(world,consulate);

            var saved=world.CaptureState();
            var wrong=SnapshotCodec.Clone(saved);
            wrong.entities.Single(row=>row.state.id==original).definition=Modern[1];
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,wrong));
            var restored=World.Restore(rules,saved);
            Assert.AreEqual(original,restored.ScenarioEntity("original-unit").id);
            Assert.AreEqual(original,restored.ScenarioEntity("original-army").id);
            Assert.AreEqual(Modern[0],restored.Get(original).def.id);
            Until(restored,()=>restored.ScenarioEntity("reinforcement")!=null,20);
            Assert.AreEqual(Modern[0],restored.ScenarioEntity("reinforcement").def.id);
            Assert.DoesNotThrow(()=>World.Restore(rules,restored.CaptureState()));
        }

        static World Japan(out EntityState consulate)
        {
            var world=new World(Catalog.Load(),314159,World.Japanese,"coast",5,MapTopology.Frontier);
            foreach(var entity in world.Entities.Where(e=>e.def.id!="town"))world.Remove(entity);
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(10000,10000,10000);
            player.export=4000;
            consulate=world.Spawn(World.Consulate,0,ConsulatePoint);
            return world;
        }

        static void EstablishIsolation(World world,EntityState consulate,bool wait=true)
        {
            Accept(world.Issue(Relation(consulate,"isolation")));
            if(wait)Until(world,()=>world.ActiveConsulateRelation(0)=="isolation",35);
        }
        static void CompleteReform(World world,EntityState consulate)
        {
            Accept(world.Issue(Recruit(consulate,Reform)));
            Until(world,()=>world.HasMeijiRestoration(0),World.MeijiRestorationSeconds+8);
        }
        static int Alive(World world,string id)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==id);
        static GameCommand Recruit(EntityState consulate,string item,int player=0)=>
            new GameCommand{player=player,kind=CommandKind.ConsulateRecruit,actors=new[]{consulate.id},item=item};
        static GameCommand Relation(EntityState consulate,string item)=>
            new GameCommand{player=0,kind=CommandKind.ConsulateRelation,actors=new[]{consulate.id},item=item};
        static GameCommand Train(EntityState producer,string item,int count=1)=>
            new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{producer.id},item=item,count=count};
        static GameCommand Ship(string item)=>new GameCommand{player=0,kind=CommandKind.Ship,item=item};
        static T Wire<T>(string kind,T value)=>LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind,value,"meiji-match","meiji-epoch")));
        static string State(World world,bool events=true)=>JsonUtility.ToJson(world.CaptureState(events));
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Step(MatchSimulation simulation,int steps)
        {
            for(int i=0;i<steps;i++)Assert.IsTrue(simulation.Step());
        }
        static void Until(World world,Func<bool> done,float seconds)
        {
            float deadline=world.Time+seconds;
            while(!done()&&world.Time<deadline&&!world.IsMatchEnded)world.Tick();
            Assert.IsTrue(done(),"Expected simulation state within "+seconds+" seconds");
        }
        static MatchSimulation RestoreFromSlot(MatchSimulation simulation)
        {
            const string version="0.25.0";
            string path=Path.Combine(Path.GetTempPath(),"frontier-meiji-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                var world=simulation.World;
                MatchSaveStore.Write(path,new SavedMatch{matchId="meiji-test",appVersion=version,world=world.CaptureState(),simulation=simulation.CaptureState()});
                var saved=MatchSaveStore.Read(path,version);
                return MatchSimulation.Restore(World.Restore(world.Rules,saved.world),saved.simulation);
            }
            finally{if(File.Exists(path))File.Delete(path);}
        }
    }
}
