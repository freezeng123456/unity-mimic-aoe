using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class JapaneseDojo112Tests
    {
        [Test]
        public void TwoFortressShipmentsDeliverRickshawsAndEachBuildsOneDojo()
        {
            var world=Japan(2,out var town);
            var player=world.Players[0];
            var cards=new[]{World.RenpeikanDojoCard,World.GenbukanDojoCard};
            player.deck.Clear();player.deck.AddRange(cards);
            world.AwardXp(0,1200,0,"Dojo shipment test");
            var firstSite=town.position+new Vector2(11,4);
            var secondSite=town.position+new Vector2(-11,4);
            var settler=world.Spawn("villager",0,town.position+new Vector2(5,-5));
            Assert.IsFalse(world.CanConstruct(settler,World.Dojo));
            Assert.IsFalse(world.Issue(Build(settler,firstSite)).accepted);
            Assert.IsFalse(world.Issue(Ship(cards[0])).accepted);
            player.age=3;
            var spent=player.spent;
            foreach(var card in cards)
            {
                Assert.AreEqual(World.DojoRickshaw,world.Rules.Card(card).unit);
                Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules,"coast",world.Rules.Card(card)));
                Accept(world.Issue(Ship(card)));
                Assert.IsFalse(world.Issue(Ship(card)).accepted);
            }
            Until(world,()=>Alive(world,World.DojoRickshaw)==2,100);
            var rickshaws=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==World.DojoRickshaw).ToArray();
            Assert.IsTrue(world.CanConstruct(rickshaws[0],World.Dojo));
            Assert.IsFalse(world.Issue(Build(rickshaws[0],town.position)).accepted);
            Accept(world.Issue(Build(rickshaws[0],firstSite)));
            Assert.IsFalse(world.Issue(Build(rickshaws[1],firstSite)).accepted);
            Until(world,()=>world.Entities.Any(e=>e.Alive&&e.def.id==World.Dojo),35);
            var foundation=world.Entities.Single(e=>e.Alive&&e.def.id==World.Dojo);
            Assert.IsFalse(world.CanConstruct(rickshaws[1],foundation));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Build,player=0,
                actors=new[]{rickshaws[1].id},target=foundation.id}).accepted);
            Accept(world.Issue(Build(rickshaws[1],secondSite)));
            Until(world,()=>world.Entities.Count(e=>e.Alive&&e.Complete&&e.def.id==World.Dojo)==2,125);
            Assert.AreEqual(0,Alive(world,World.DojoRickshaw));
            Assert.AreEqual(spent,player.spent);
            Assert.AreEqual(2,world.Events.Count(e=>e.kind=="DojoFoundationStarted"));
            var extra=world.Spawn(World.DojoRickshaw,0,town.position+new Vector2(6,-8));
            StringAssert.Contains("limit",world.DojoRickshawDeploymentReason(0,town.position+new Vector2(0,12),extra.id));
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()));
        }

        [Test]
        public void AFormationRepeatsWithoutResourcesAndPausingDoesNotResetIt()
        {
            var world=Japan(3,out var town);
            var player=world.Players[0];
            var dojo=world.Spawn(World.Dojo,0,town.position+new Vector2(11,4));
            var funds=player.resources;
            var before=player.spent;
            var xp=player.xp;
            Assert.IsFalse(world.Issue(Mode(dojo,"")).accepted);
            Assert.IsFalse(world.Issue(Mode(dojo,"morutaru")).accepted);
            Assert.AreEqual(5,World.DojoDrills.Count);
            Accept(world.Issue(Mode(dojo,"ashigaru")));
            world.TickEconomy(50);
            var job=World.DojoDrillJob(dojo);
            Assert.AreEqual(50,job.elapsed,.001f);
            Accept(world.Issue(Mode(dojo,"")));
            Assert.IsTrue(World.DojoPaused(dojo));
            world.TickEconomy(1000);
            Assert.AreEqual(50,job.elapsed,.001f);
            Assert.AreEqual(0,Alive(world,"ashigaru"));
            Accept(world.Issue(Mode(dojo,"ashigaru")));
            Assert.AreEqual(50,job.elapsed,.001f);
            Assert.IsFalse(World.DojoPaused(dojo));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,player=0,actors=new[]{dojo.id},index=0}).accepted);
            Accept(world.Issue(Mode(dojo,"yumi")));
            job=World.DojoDrillJob(dojo);
            Assert.AreEqual(0,job.elapsed);
            Assert.AreEqual(134,job.duration);
            for(int i=1;i<=2;i++)
            {
                world.TickEconomy(job.duration);
                Assert.AreEqual(i*5,Alive(world,"yumi"));
                Assert.AreEqual(0,job.elapsed);
            }
            Assert.AreEqual(0,player.reservedPopulation);
            Assert.AreEqual(funds,player.resources);
            Assert.AreEqual(before,player.spent);
            Assert.AreEqual(xp,player.xp);
        }

        [Test]
        public void CompletedFormationWaitsForHousingAndSurvivesColdRestore()
        {
            var world=Japan(3,out var town);
            var player=world.Players[0];
            var dojo=world.Spawn(World.Dojo,0,town.position+new Vector2(11,4));
            for(int i=0;i<player.populationCap-4;i++)world.Spawn("yumi",0,new Vector2(15+i*.3f,17));
            Accept(world.Issue(Mode(dojo,"ashigaru")));
            var job=World.DojoDrillJob(dojo);
            world.TickEconomy(job.duration);
            Assert.AreEqual("Dojo waiting for housing",dojo.status);
            Assert.AreEqual(0,Alive(world,"ashigaru"));
            Assert.AreEqual(job.duration,job.elapsed);
            Assert.AreEqual(0,player.reservedPopulation);

            var tracker=new LanQueueTracker();
            var replica=new LanReplica(world.Rules);
            var waiting=LanProjection.Full(world,"dojo-match","dojo-epoch",1,0,tracker.Capture(world));
            replica.Install(Wire("full",waiting));
            Assert.AreEqual(job.duration,World.DojoDrillJob(replica.World.Get(dojo.id)).elapsed);

            var snapshot=world.CaptureState();
            var row=snapshot.entities.Single(e=>e.state.id==dojo.id);
            row.queue[0].population=5;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,snapshot));
            row.queue[0].population=0;
            var restored=World.Restore(world.Rules,snapshot);
            restored.Remove(restored.Entities.First(e=>e.Alive&&e.owner==0&&e.def.id=="yumi"));
            restored.TickEconomy(.1f);
            Assert.AreEqual(5,Alive(restored,"ashigaru"));
            Assert.AreEqual(0,World.DojoDrillJob(restored.Get(dojo.id)).elapsed);
            Assert.AreEqual(0,restored.Players[0].reservedPopulation);

            world.Remove(world.Entities.First(e=>e.Alive&&e.owner==0&&e.def.id=="yumi"));
            world.TickEconomy(.1f);
            var delivered=LanProjection.Full(world,"dojo-match","dojo-epoch",2,1,tracker.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta",LanProjection.Delta(waiting,delivered,world.Events))),replica.Error);
            Assert.AreEqual(5,Alive(replica.World,"ashigaru"));
            Assert.AreEqual(0,World.DojoDrillJob(replica.World.Get(dojo.id)).elapsed);
        }

        [Test]
        public void ExistingDojoProgressCarriesAcrossMeijiAndSpawnsModernTroops()
        {
            var world=Japan(4,out var town);
            var dojo=world.Spawn(World.Dojo,0,town.position+new Vector2(11,4));
            var consulate=world.Spawn(World.Consulate,0,town.position+new Vector2(-11,4));
            world.Players[0].export=1000;
            Accept(world.Issue(Mode(dojo,"yumi")));
            var job=World.DojoDrillJob(dojo);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.ConsulateRelation,actors=new[]{consulate.id},item="isolation"}));
            Until(world,()=>world.ActiveConsulateRelation(0)=="isolation",35);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.ConsulateRecruit,actors=new[]{consulate.id},item=World.MeijiRestorationTechnology}));
            Until(world,()=>world.HasMeijiRestoration(0),80);
            Assert.Greater(job.elapsed,100);
            Assert.Less(job.elapsed,job.duration);
            Assert.AreEqual("yumi",job.item);
            var restored=World.Restore(world.Rules,world.CaptureState());
            restored.TickEconomy(job.duration-job.elapsed+.1f);
            Assert.AreEqual(5,Alive(restored,"meiji_rifleman"));
            Assert.AreEqual(0,Alive(restored,"yumi"));
        }

        static World Japan(int age,out EntityState town)
        {
            var world=new World(Catalog.Load(),314159,World.Japanese,"coast",5,MapTopology.Frontier);
            foreach(var actor in world.Entities.Where(e=>e.def.id!="town"))world.Remove(actor);
            world.Players[0].age=age;
            town=world.Entities.Single(e=>e.Alive&&e.def.id=="town"&&e.owner==0);
            world.Fog.Tick(world.Entities);
            return world;
        }

        static int Alive(World world,string id)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==id);
        static GameCommand Ship(string item)=>new GameCommand{player=0,kind=CommandKind.Ship,item=item};
        static GameCommand Mode(EntityState dojo,string item)=>new GameCommand{player=0,kind=CommandKind.DojoMode,actors=new[]{dojo.id},item=item};
        static GameCommand Build(EntityState wagon,Vector2 point)=>new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{wagon.id},item=World.Dojo,point=point};
        static T Wire<T>(string kind,T value)=>LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind,value,"dojo-match","dojo-epoch")));
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Until(World world,Func<bool> done,float seconds)
        {
            float deadline=world.Time+seconds;
            while(!done()&&world.Time<deadline&&!world.IsMatchEnded)world.Tick();
            Assert.IsTrue(done(),"Expected simulation state within "+seconds+" seconds");
        }
    }
}
