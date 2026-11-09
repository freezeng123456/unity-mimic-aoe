using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class JapanInformers108Tests
    {
        private const string Match="informers108-match", Epoch="informers108-epoch";
        private static readonly Vector2 Site=new Vector2(42,25);

        [Test]
        public void PaidGreatBuddhaAgeUpUnlocksInformersAndDeliversItsCavalry()
        {
            var world=new World(Catalog.Load(),314159,World.Japanese,"france",5,MapTopology.Frontier);
            foreach(var entity in world.Entities.Where(e=>e.def.id!="town").ToArray())world.Remove(entity);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var worker=world.Spawn("villager",0,Site-new Vector2(5,0));
            world.Fog.Tick(world.Entities);
            var route=world.AgeChoices(0,2).Single(c=>c.wonder==World.GreatBuddha);
            var player=world.Players[0];
            var cost=world.Rules.Age(2).cost;
            player.resources=cost+World.InformersCost;

            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id,worker.id},
                choice=route.id,point=Site}));
            var buddha=world.PendingAgeWonder(0);
            Assert.AreEqual(World.GreatBuddha,buddha.def.id);
            Assert.AreEqual(cost,buddha.paidConstruction);
            Assert.AreEqual(World.InformersCost,player.resources);
            Assert.IsFalse(world.Issue(Cast(0,buddha)).accepted);
            Assert.AreEqual(1,player.age);

            Advance(world,world.Time+120);
            Assert.IsTrue(buddha.Complete);
            Assert.AreEqual(2,player.age);
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="naginata"));
            Accept(world.Issue(Cast(0,buddha)));
            Assert.AreEqual(new Cost(),player.resources);
            Assert.AreEqual(World.InformersDuration,world.InformersActiveRemaining(0),.01f);
        }

        [Test]
        public void InformersSharesCurrentEnemySightAndKeepsStealthAndCooldownRules()
        {
            var world=Prepare(out var buddha,out var enemy);
            var hidden=world.Spawn("native_scout",1,enemy.position+Vector2.up*3);
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.ToggleStealth,actors=new[]{hidden.id}}));
            var original=enemy.position;
            var moved=new Vector2(99,60);
            world.Fog.Tick(world.Entities);
            var player=world.Players[0];
            player.resources=new Cost(0,0,199);
            Assert.IsFalse(world.Issue(Cast(0,buddha)).accepted);
            Assert.IsFalse(world.Issue(Cast(2,buddha)).accepted);
            Assert.AreEqual(0,world.InformersCooldownRemaining(0));
            Assert.AreEqual(VisibilityState.Unexplored,world.Fog.At(0,original));
            Assert.IsFalse(world.IsVisible(0,enemy));

            player.resources=new Cost(0,0,500);
            Accept(world.Issue(Cast(0,buddha)));
            Assert.AreEqual(300,player.resources.coin);
            Assert.AreEqual(World.InformersCooldown,world.InformersCooldownRemaining(0),.01f);
            var second=world.Spawn(World.GreatBuddha,0,buddha.position+new Vector2(0,9));
            Assert.IsFalse(world.Issue(Cast(0,second)).accepted);
            Assert.AreEqual(300,player.resources.coin);
            Assert.IsTrue(world.IsVisible(0,enemy));
            Assert.IsTrue(world.IsVisible(2,enemy));
            Assert.AreEqual(VisibilityState.Visible,world.Fog.At(0,hidden.position));
            Assert.IsFalse(world.IsVisible(0,hidden));
            Assert.AreEqual((1<<0)|(1<<2),world.Events.Single(e=>e.kind=="InformersUsed").visibilityMask);

            world.Remove(hidden);
            enemy.position=moved;
            Advance(world,.6f);
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(0,original));
            Assert.AreEqual(VisibilityState.Visible,world.Fog.At(0,moved));
            Assert.AreEqual(VisibilityState.Visible,world.Fog.At(2,moved));
            Advance(world,World.InformersDuration+.1f);
            Assert.AreEqual(0,world.InformersActiveRemaining(0));
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(0,moved));
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(2,moved));
            Assert.IsFalse(world.IsVisible(0,enemy));
            Assert.IsFalse(world.Issue(Cast(0,buddha)).accepted);
        }

        [Test]
        public void InformersVisionAndClockSurviveColdRestoreReplayAndLanDeltas()
        {
            var world=Prepare(out var buddha,out var enemy);
            var simulation=new MatchSimulation(world);
            var identity=ReplayIdentity.Create(world.Rules,"informers-108","informers-build","informers-unity");
            using var recorder=new ReplayRecorder(simulation,identity,segmentId:"informers-segment",anchorInterval:500);
            var replica=new LanReplica(world.Rules);
            var opening=LanProjection.Full(world,Match,Epoch,1,0);
            replica.Install(Wire("full",opening));

            Accept(recorder.Issue(Cast(0,buddha)));
            Step(simulation,20);
            var active=LanProjection.Full(world,Match,Epoch,2,simulation.StepCount);
            Assert.IsTrue(replica.Apply(Wire("delta",LanProjection.Delta(opening,active,world.Events))),replica.Error);
            Assert.Greater(replica.World.InformersActiveRemaining(0),0);
            Assert.AreEqual(VisibilityState.Visible,replica.World.Fog.At(2,enemy.position));

            var snapshot=world.CaptureState();
            var forged=SnapshotCodec.Clone(snapshot);
            forged.players[1].state.informersReadyAt=forged.players[0].state.informersReadyAt;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));
            var coldWorld=World.Restore(world.Rules,snapshot);
            var cold=MatchSimulation.Restore(coldWorld,simulation.CaptureState());
            Assert.AreEqual(State(world),State(coldWorld));

            int untilExpiry=Mathf.CeilToInt(World.InformersDuration*10)+10;
            Step(simulation,untilExpiry);
            Step(cold,untilExpiry);
            Assert.AreEqual(State(world),State(coldWorld));
            Assert.AreEqual(VisibilityState.Explored,coldWorld.Fog.At(2,enemy.position));

            var expired=LanProjection.Full(world,Match,Epoch,3,simulation.StepCount);
            Assert.IsTrue(replica.Apply(Wire("delta",LanProjection.Delta(active,expired,world.Events))),replica.Error);
            Assert.AreEqual(State(world,false),State(replica.World,false));
            using var replay=new ReplaySession(world.Rules,recorder.Finish(),identity);
            Assert.IsTrue(replay.Seek(20),replay.Error);
            Assert.AreEqual(VisibilityState.Visible,replay.World.Fog.At(2,enemy.position));
            Assert.IsTrue(replay.Seek(simulation.StepCount),replay.Error);
            Assert.AreEqual(State(world),State(replay.World));
        }

        private static World Prepare(out EntityState buddha,out EntityState enemy)
        {
            var world=new World(Catalog.Load(),314159,new[]{World.Japanese,"france","coast","ottoman"},
                new[]{0,1,0,2},5,MapTopology.Frontier);
            foreach(var entity in world.Entities.Where(e=>e.owner>=0&&e.def.id!="town"||World.Guardian(e)).ToArray())
                world.Remove(entity);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(0,0,500);
            buddha=world.Spawn(World.GreatBuddha,0,Site);
            enemy=world.Spawn("musketeer",1,new Vector2(67,59));
            world.Fog.RestoreState(new int[128*128*world.Players.Length]);
            world.Fog.Tick(world.Entities);
            return world;
        }

        private static GameCommand Cast(int player,EntityState buddha)=>
            new GameCommand{player=player,kind=CommandKind.Informers,actors=new[]{buddha.id}};

        private static T Wire<T>(string kind,T value)=>LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind,value,Match,Epoch)));
        private static string State(World world,bool events=true)=>JsonUtility.ToJson(world.CaptureState(events));
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        private static void Advance(World world,float to)
        {
            while(world.Time<to&&!world.IsMatchEnded)world.Tick();
            Assert.GreaterOrEqual(world.Time,to);
        }

        private static void Step(MatchSimulation simulation,int count)
        {
            for(int i=0;i<count;i++)Assert.IsTrue(simulation.Step());
        }
    }
}
