using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TraditionAiTests : TraditionScenario
    {
        [Test] public void CashShortageTriggersOneAdvanceAndProsperityDoesNot()
        {
            var bank=Begin("river");
            var ai=new SkirmishAI(w,0);
            ai.Tick(.1f);
            Assert.AreEqual(0,p.tradition.debt);
            p.resources.coin=0;
            for(int i=0;i<50&&p.tradition.debt==0;i++){ai.Tick(.1f);w.Tick();}
            Assert.Greater(p.tradition.debt,0);
            Assert.AreEqual(1,w.Events.Count(e=>e.kind=="TraditionUsed"&&e.entity==bank.id));
        }

        [Test] public void SchoolWaitsForWorkersAndRestoresRecruitmentWhenTheyAreLost()
        {
            var mosque=Begin("ottoman");
            var ai=new SkirmishAI(w,0);
            ai.Tick(.1f);
            Assert.IsFalse(w.SchoolRecruiting(0));
            for(int i=0;i<4;i++)At("house",town,12+6*i,11);
            for(int i=0;i<24;i++)At("yoruk",town,6+i%7,6+i/7);
            for(int i=0;i<60&&!w.SchoolRecruiting(0);i++){ai.Tick(.1f);w.Tick();}
            Assert.IsTrue(w.SchoolRecruiting(0));
            Assert.AreEqual(mosque.id,w.TraditionSite(0).id);
            foreach(var worker in w.Entities.Where(e=>e.owner==0&&e.Worker).Skip(8).ToArray())w.Remove(worker,1);
            w.Time=p.tradition.readyAt;
            for(int i=0;i<60&&w.SchoolRecruiting(0);i++){ai.Tick(.1f);w.Tick();}
            Assert.IsFalse(w.SchoolRecruiting(0));
            Assert.AreEqual("yoruk",w.AutoRecruitUnit(0).id);
        }

        [TestCase(ResourceKind.Food)] [TestCase(ResourceKind.Wood)] [TestCase(ResourceKind.Coin)]
        public void ShrineConsidersOnlyTheResourceItWouldGiveUp(ResourceKind surplus)
        {
            var food=Begin(World.Japanese,new Vector2(40,87));
            var wood=At(World.Shrine,food,16);
            var coin=At(World.Shrine,wood,16);
            // A richer herd must not draw export production to an underfunded resource.
            At("deer",food,3,0,-1);At("deer",food,4,0,-1);
            At("deer",wood,4,0,-1);At("deer",coin,4,0,-1);
            w.Fog.Tick(w.Entities);
            p.export=65;
            p.resources=new Cost(surplus==ResourceKind.Food?600:77,
                surplus==ResourceKind.Wood?600:40,surplus==ResourceKind.Coin?600:50);
            var ai=new SkirmishAI(w,0);
            ai.Tick(.1f);
            var active=w.TraditionSite(0);
            Assert.IsNotNull(active);
            Assert.AreEqual(surplus,w.ShrineOutputResource(active));
            Assert.Greater(w.PilgrimExport(active),0);
            w.Time=p.tradition.readyAt;
            p.resources=new Cost(20,20,20);
            ai.Tick(2);
            Assert.IsNull(w.TraditionSite(0));
            Assert.AreEqual(0,w.PilgrimExport(active));
            w.Time=p.tradition.readyAt;ai.Tick(2);
            Assert.IsNull(w.TraditionSite(0));
        }

        [Test] public void FrenchAiChoosesThePostClosestToItsWorkers()
        {
            var far=Begin("france",new Vector2(45,92));
            var near=At("trade_post",town,12);
            var ai=new SkirmishAI(w,0);
            ai.Tick(.1f);
            Assert.AreNotEqual(far.id,p.tradition.site);
            Assert.AreEqual(near.id,p.tradition.site);
        }
    }
}
