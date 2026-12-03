using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TeamResources245Tests
    {
        World world;

        [SetUp] public void OpenMatch()
        {
            world=new World(Catalog.Load(),314159,new[]{"coast","river","france","ottoman"},
                new[]{0,1,0,1},5,MapTopology.GeneratedRiver);
        }

        EntityState Town(int player)=>world.Entities.Single(e=>e.owner==player&&e.def.id=="town");
        GameCommand Train(int player)=>new GameCommand{player=player,kind=CommandKind.Train,
            actors=new[]{Town(player).id},item=world.WorkerDefinition(player).id};

        [Test] public void OpeningPilesAreOptionalAndPooledOnlyOnce()
        {
            var players=world.Players;
            var enemyPile=players[1].resources+players[3].resources;
            var extraFood=new Cost(20,0,0);
            var other=players[2].resources;
            players[0].resources+=extraFood;
            Assert.That(players[2].resources,Is.EqualTo(other));
            Assert.That(world.SharedTeamResources,Is.False);
            var expected=players[0].resources+other;
            world.EnableTeamResources();
            world.EnableTeamResources();
            Assert.That(players[0].resources,Is.EqualTo(expected));
            Assert.That(players[2].resources,Is.EqualTo(expected));
            Assert.That(players[1].resources,Is.EqualTo(enemyPile));
            Assert.That(players[3].resources,Is.EqualTo(enemyPile));
        }

        [Test] public void SameHostStepCanOnlySpendFundsOnceAndCancelReturnsThemToBothAllies()
        {
            world.EnableTeamResources();
            var players=world.Players;
            var cost=world.WorkerDefinition(0).cost;
            players[2].resources=cost;
            var enemyPile=players[1].resources;
            int reserve=players[2].reservedPopulation;
            var authority=new LanAuthority(world,"match","epoch",world.Issue,(paused,_)=>world.Paused=paused);
            authority.BindPeer("host",0,1);
            authority.BindPeer("ally",2,1);
            LanCommandRequest Request(string peer,int player)=>new LanCommandRequest{matchId="match",epoch="epoch",peerId=peer,
                generation=1,sequence=1,operation=LanOperation.Command,command=Train(player)};
            var host=Request("host",0);
            var ally=Request("ally",2);
            Assert.That(authority.Submit(host).terminal,Is.False);
            Assert.That(authority.Submit(ally).terminal,Is.False);
            var results=authority.Drain(1,1).ToArray();
            Assert.That(results.Length,Is.EqualTo(2));
            Assert.That(results[0].accepted,Is.True,results[0].reason);
            Assert.That(results[1].accepted,Is.False);
            Assert.That(authority.Submit(host).accepted,Is.True);
            Assert.That(Town(0).queue.Count,Is.EqualTo(1));
            Assert.That(Town(2).queue,Is.Empty);
            Assert.That(players[0].resources,Is.EqualTo(default(Cost)));
            Assert.That(players[2].resources,Is.EqualTo(default(Cost)));
            Assert.That(players[0].spent,Is.EqualTo(cost));
            Assert.That(players[2].spent,Is.EqualTo(default(Cost)));
            Assert.That(players[2].reservedPopulation,Is.EqualTo(reserve));

            var cancel=world.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{Town(0).id},index=0});
            Assert.That(cancel.accepted,Is.True,cancel.reason);
            Assert.That(players[2].resources,Is.EqualTo(cost));
            Assert.That(players[0].refunded,Is.EqualTo(cost));
            Assert.That(players[2].refunded,Is.EqualTo(default(Cost)));
            Assert.That(players[1].resources,Is.EqualTo(enemyPile));
        }

        [Test] public void GatheringChangesTheCommonBalanceAndCreditsOnlyTheWorkerOwner()
        {
            world.EnableTeamResources();
            var worker=world.Entities.First(e=>e.owner==2&&e.Worker);
            var berries=world.Spawn("berry",-1,worker.position+Vector2.right);
            world.Fog.Reveal(2,berries.position,5);
            var startingFood=world.Players[0].resources.food;
            var gather=world.Issue(new GameCommand{player=2,kind=CommandKind.Order,actors=new[]{worker.id},
                order=OrderKind.Gather,target=berries.id,point=berries.position});
            Assert.That(gather.accepted,Is.True,gather.reason);
            for(int i=0;i<30&&world.Players[2].gathered.food==0;i++)world.Tick();
            float gathered=world.Players[2].gathered.food;
            Assert.That(gathered,Is.GreaterThan(0));
            Assert.That(world.Players[0].gathered.food,Is.Zero);
            Assert.That(world.Players[0].resources.food,Is.EqualTo(startingFood+gathered).Within(.001));
        }

        [Test] public void SaveAndReplicaUseTheCurrentBalanceWithoutPoolingAgain()
        {
            world.EnableTeamResources();
            var train=world.Issue(Train(2));
            Assert.That(train.accepted,Is.True,train.reason);
            var queues=new LanQueueTracker();
            var initial=LanProjection.Full(world,"match","epoch",1,1,queues.Capture(world));
            var replica=new LanReplica(world.Rules);
            replica.Install(initial);
            var saved=SnapshotCodec.Clone(world.CaptureState());
            var restored=World.Restore(world.Rules,saved);
            Assert.That(restored.SharedTeamResources,Is.True);
            var expected=world.Players[2].resources;
            Assert.That(saved.players[0].state.resources,Is.EqualTo(expected));
            Assert.That(saved.players[2].state.resources,Is.EqualTo(expected));
            Assert.That(restored.Players[0].resources,Is.EqualTo(expected));
            var cancel=new GameCommand{player=2,kind=CommandKind.CancelQueue,actors=new[]{Town(2).id},index=0};
            Assert.That(restored.Issue(cancel).accepted,Is.True);
            Assert.That(world.Issue(cancel).accepted,Is.True);
            var next=LanProjection.Full(world,"match","epoch",2,2,queues.Capture(world));
            Assert.That(replica.Apply(LanProjection.Delta(initial,next,world.Events)),Is.True,replica.Error);
            Assert.That(replica.World.Players[0].resources,Is.EqualTo(world.Players[0].resources));
            Assert.That(replica.World.Players[2].resources,Is.EqualTo(restored.Players[2].resources));
            saved.players[2].state.resources.food++;
            StringAssert.Contains("team resource balances disagree",Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,saved)).Message);
        }

        [Test] public void EarlierSaveJsonStillLoadsIndependentBalances()
        {
            var saved=world.CaptureState();
            string legacy=JsonUtility.ToJson(saved).Replace(",\"sharedTeamResources\":false","");
            StringAssert.Contains("\"civilization\":\"coast\",\"resources\":{",legacy);
            StringAssert.Contains("},\"xp\":",legacy);
            var restored=World.Restore(world.Rules,JsonUtility.FromJson<WorldSnapshot>(legacy));
            Assert.That(restored.SharedTeamResources,Is.False);
            for(int i=0;i<world.Players.Length;i++)
                Assert.That(restored.Players[i].resources,Is.EqualTo(world.Players[i].resources));
            Assert.That(restored.Players[0].resources.food,Is.GreaterThan(0));
        }
    }
}
