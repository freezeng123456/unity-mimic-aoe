using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ItalianTradeTests
    {
        [TestCase(true,170)]
        [TestCase(false,145)]
        public void SavedContractPaysOnceUsingTradePostOwnershipAtDelivery(bool retainPost,int coins)
        {
            var world=Prepare(out var loggia);
            var second=world.Spawn(World.ItalianLoggia,0,new Vector2(42,25));
            var post=world.Spawn("trade_post",0,world.Get(world.TradeSockets[0].entity).position);
            var command=Contract(loggia,"grain_cargo");
            var player=world.Players[0];
            Assert.IsTrue(world.Issue(command).accepted);
            Assert.AreEqual(610,player.resources.food);
            Assert.AreEqual(220,player.resources.coin);
            Assert.IsFalse(world.Issue(Contract(second,"timber_cargo")).accepted);
            Assert.IsFalse(world.Issue(new GameCommand{player=1,kind=CommandKind.ItalianTradeContract,
                actors=new[]{loggia.id},item="grain_cargo"}).accepted);
            Tick(world,12);
            var saved=SnapshotCodec.Clone(world.CaptureState());
            var cold=World.Restore(world.Rules,saved);
            Assert.AreEqual(loggia.queue[0].elapsed,cold.Get(loggia.id).queue[0].elapsed);
            if(!retainPost)cold.Remove(cold.Get(post.id));
            Assert.AreEqual(220,cold.Players[0].resources.coin);
            Tick(cold,34);
            Assert.AreEqual(220+coins,cold.Players[0].resources.coin,.01f);
            Assert.AreEqual(coins,cold.Players[0].tradeIncome.coin,.01f);
            Assert.IsEmpty(cold.Get(loggia.id).queue);
            Tick(cold,51);
            Assert.AreEqual(1,cold.Events.Count(item=>item.kind=="ItalianContractDelivered"));
            Assert.AreEqual(220+coins,cold.Players[0].resources.coin,.01f);
        }

        [Test]
        public void CancellationRefundsPrincipalAndDestructionForfeitsIt()
        {
            var world=Prepare(out var loggia);
            var player=world.Players[0];
            Assert.IsTrue(world.Issue(Contract(loggia,"timber_cargo")).accepted);
            Tick(world,10);
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{loggia.id},index=0}).accepted);
            Assert.AreEqual(650,player.resources.wood);
            Tick(world,46);
            Assert.AreEqual(220,player.resources.coin);
            Assert.IsTrue(world.Issue(Contract(loggia,"grain_cargo")).accepted);
            world.Remove(loggia);
            Tick(world,47);
            Assert.AreEqual(610,player.resources.food);
            Assert.AreEqual(220,player.resources.coin);
            var replacement=world.Spawn(World.ItalianLoggia,0,new Vector2(33,26));
            Assert.IsTrue(world.Issue(Contract(replacement,"yard_timber")).accepted);
            Tick(world,51);
            Assert.AreEqual(830,player.resources.wood);
            Assert.AreEqual(0,player.resources.coin);
        }

        [Test]
        public void AIUsesSurplusForTheSamePaidContract()
        {
            var world=Prepare(out var loggia);
            var player=world.Players[0];
            var own=world.Entities.Where(entity=>entity.owner==0&&entity.Alive).ToList();
            var economy=new AiCivilizationEconomy(world,0);
            Assert.AreEqual(World.ItalianLoggia,economy.Building);
            economy.Tick(own,own.FindAll(entity=>entity.Worker),new(),new Cost(700,620,150),false,false);
            Assert.IsEmpty(loggia.queue);
            economy.Tick(own,own.FindAll(entity=>entity.Worker),new(),new Cost(100,0,100),false,false);
            Assert.AreEqual(World.ItalianContractJob,loggia.queue.Single().kind);
            Assert.AreEqual("grain_cargo",loggia.queue.Single().item);
            Assert.AreEqual(610,player.resources.food);
        }

        static GameCommand Contract(EntityState loggia,string id)=>new GameCommand
        {
            kind=CommandKind.ItalianTradeContract,actors=new[]{loggia.id},item=id
        };

        static World Prepare(out EntityState loggia)
        {
            var world=new World(Catalog.Load(),42,World.Italian,"malta",5,MapTopology.Winding);
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(800,650,220);
            loggia=world.Spawn(World.ItalianLoggia,0,new Vector2(33,26));
            return world;
        }

        static void Tick(World world,int seconds)
        {
            for(int i=0;i<seconds*10;i++)world.Tick();
        }
    }
}
