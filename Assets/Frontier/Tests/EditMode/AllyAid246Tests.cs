using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AllyAid246Tests
    {
        World world;

        [SetUp] public void SetUp()
        {
            world=new World(Catalog.Load(),314159,new[]{"coast","river","france","ottoman"},
                new[]{0,1,0,1},5,MapTopology.Frontier);
        }

        static GameCommand Send(ResourceKind resource,int amount=100,int receiver=2)
            =>new GameCommand{player=0,kind=CommandKind.SendAllyAid,target=receiver,count=amount,index=(int)resource};

        [TestCase(ResourceKind.Food,1,80,1,0,0)]
        [TestCase(ResourceKind.Wood,3,84,0,1,0)]
        [TestCase(ResourceKind.Coin,5,88,0,0,1)]
        public void ATransferRecordsTwoBalancesAndTheAgeBasedLoss(ResourceKind resource,int age,int arrival,int food,int wood,int coin)
        {
            var sender=world.Players[0];
            var ally=world.Players[2];
            sender.age=age;
            var start=new Cost(100,100,100);
            var unit=new Cost(food,wood,coin);
            sender.resources=ally.resources=start;
            var enemy=world.Players[1].resources;
            var result=world.Issue(Send(resource));
            Assert.IsTrue(result.accepted,result.reason);
            Assert.AreEqual(start+unit*-100,sender.resources);
            Assert.AreEqual(start+unit*arrival,ally.resources);
            Assert.AreEqual(enemy,world.Players[1].resources);
            Assert.AreEqual(default(Cost),sender.spent);
            Assert.AreEqual(default(Cost),ally.gathered);
            var receipts=world.Events.Where(e=>e.kind.StartsWith("AllyAid")).ToArray();
            CollectionAssert.AreEqual(new[]{"AllyAidSent","AllyAidReceived"},receipts.Select(e=>e.kind));
            Assert.AreEqual(sender.resources,receipts[0].economy.balanceAfter);
            Assert.AreEqual(ally.resources,receipts[1].economy.balanceAfter);
            Assert.IsTrue(receipts.All(e=>e.visibilityMask==5));
            var restored=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(ally.resources,restored.Players[2].resources);
        }

        [Test] public void InvalidTransfersDoNotChangeResourcesOrWriteAReceipt()
        {
            world.Players[0].resources=new Cost(99.9998f,300,300);
            string baseline=JsonUtility.ToJson(world.CaptureState());
            var stale=Send(ResourceKind.Wood);stale.choice="2";
            var actor=Send(ResourceKind.Coin);actor.actors=new[]{1};
            foreach(var command in new[]{Send(ResourceKind.Food),Send(ResourceKind.Wood,receiver:1),
                Send(ResourceKind.Coin,receiver:0),Send(ResourceKind.None),Send(ResourceKind.Wood,-500),
                Send(ResourceKind.Wood,World.MaximumAllyAid+1),stale,actor})
                Assert.IsFalse(world.Issue(command).accepted);
            Assert.AreEqual(baseline,JsonUtility.ToJson(world.CaptureState()));
            world.Paused=true;
            Assert.IsFalse(world.Issue(Send(ResourceKind.Wood)).accepted);
            world.Paused=false;
            Assert.IsTrue(world.Issue(new GameCommand{player=2,kind=CommandKind.Resign}).accepted);
            Assert.IsFalse(world.Issue(Send(ResourceKind.Wood)).accepted);
        }

        [Test] public void SharedStockpilesCannotLoseResourcesThroughAid()
        {
            world.EnableTeamResources();
            var before=world.Players[0].resources;
            Assert.IsFalse(world.Issue(Send(ResourceKind.Wood)).accepted);
            var request=Send(ResourceKind.Wood);request.kind=CommandKind.RequestAllyAid;
            Assert.IsFalse(new MatchSimulation(world,2).Issue(request).accepted);
            Assert.AreEqual(before,world.Players[0].resources);
            Assert.AreEqual(before,world.Players[2].resources);
        }

        [Test] public void AnAiRequestUsesItsActualSurplusAndReplaysExactly()
        {
            var ally=world.Players[2];
            ally.resources=new Cost(100,3000,3000);
            var simulation=new MatchSimulation(world,2);
            var request=Send(ResourceKind.Food);request.kind=CommandKind.RequestAllyAid;
            StringAssert.Contains("own settlement",simulation.Issue(request).reason);
            Assert.AreEqual(100,ally.resources.food);
            Assert.IsFalse(new MatchSimulation(world).Issue(request).accepted,"Do not debit a human ally by request");
            ally.resources.food=3000;
            float before=world.Players[0].resources.food;
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","ally-aid-test","ally-aid-test-engine");
            using var recorder=new ReplayRecorder(simulation,identity,segmentId:"ally-aid-246");
            var result=recorder.Issue(request);
            Assert.IsTrue(result.accepted,result.reason);
            Assert.AreEqual(before+80,world.Players[0].resources.food);
            Assert.AreEqual(2900,ally.resources.food);
            Assert.IsTrue(simulation.Step());
            using var replay=new ReplaySession(world.Rules,recorder.Capture(),identity);
            replay.Advance(20);
            Assert.IsTrue(replay.Verified,replay.Error);
            Assert.AreEqual(JsonUtility.ToJson(world.CaptureState()),JsonUtility.ToJson(replay.World.CaptureState()));
        }
    }
}
